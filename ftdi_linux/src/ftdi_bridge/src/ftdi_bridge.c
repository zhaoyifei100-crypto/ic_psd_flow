#include "ftdi_bridge.h"

#include <ftd2xx.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>
#include <unistd.h>

#define MPSSE_SET_BITS_LOW 0x80
#define MPSSE_SEND_IMMEDIATE 0x87
#define MPSSE_DISABLE_DIVIDE_BY_5 0x8A
#define MPSSE_DISABLE_3PHASE 0x8D
#define MPSSE_ENABLE_3PHASE 0x8C
#define MPSSE_ENABLE_DRIVE_ZERO 0x9E
#define MPSSE_DISABLE_ADAPTIVE_CLOCK 0x97
#define MPSSE_SET_CLOCK_DIVISOR 0x86

#define MPSSE_OUT_BYTES_POS_EDGE 0x10
#define MPSSE_OUT_BYTES_NEG_EDGE 0x11
#define MPSSE_IN_BYTES_POS_EDGE 0x20
#define MPSSE_IN_BYTES_NEG_EDGE 0x24
#define MPSSE_IO_BYTES_IN_POS_OUT_NEG 0x31
#define MPSSE_IO_BYTES_IN_NEG_OUT_POS 0x34
#define MPSSE_OUT_BITS_NEG_EDGE 0x13
#define MPSSE_IN_BITS_POS_EDGE 0x22

#define MPSSE_MAX_TRANSFER 65536U
#define IO_TIMEOUT_MS 1000U

struct ftdi_bridge {
    FT_HANDLE handle;
    uint32_t clock_hz;
    uint8_t spi_mode;
    uint8_t cs_mask;
    uint8_t active_low;
    uint8_t low_value;
    uint8_t low_direction;
    int spi_configured;
    int i2c_configured;
};

static int d2xx_status(FT_STATUS status)
{
    return status == FT_OK ? FTDI_BRIDGE_OK : -(1000 + (int)status);
}

static uint64_t monotonic_ms(void)
{
    struct timespec ts;
    clock_gettime(CLOCK_MONOTONIC, &ts);
    return (uint64_t)ts.tv_sec * 1000U + (uint64_t)ts.tv_nsec / 1000000U;
}

static int write_all(ftdi_bridge_t *context, const uint8_t *data, uint32_t length)
{
    DWORD written = 0;
    FT_STATUS status;

    status = FT_Write(context->handle, (void *)data, (DWORD)length, &written);
    if (status != FT_OK)
        return d2xx_status(status);
    return written == length ? FTDI_BRIDGE_OK : FTDI_BRIDGE_ERROR_SHORT_TRANSFER;
}

static int read_exact(ftdi_bridge_t *context, uint8_t *data, uint32_t length,
                      uint32_t timeout_ms)
{
    uint32_t total = 0;
    uint64_t deadline = monotonic_ms() + timeout_ms;

    while (total < length) {
        DWORD queued = 0;
        DWORD received = 0;
        FT_STATUS status = FT_GetQueueStatus(context->handle, &queued);
        if (status != FT_OK)
            return d2xx_status(status);
        if (queued != 0) {
            DWORD request = queued;
            if (request > length - total)
                request = length - total;
            status = FT_Read(context->handle, data + total, request, &received);
            if (status != FT_OK)
                return d2xx_status(status);
            total += received;
            continue;
        }
        if (monotonic_ms() >= deadline)
            return FTDI_BRIDGE_ERROR_TIMEOUT;
        usleep(1000);
    }
    return FTDI_BRIDGE_OK;
}

static int set_low(ftdi_bridge_t *context, uint8_t value, uint8_t direction)
{
    const uint8_t command[] = {MPSSE_SET_BITS_LOW, value, direction};
    int status = write_all(context, command, sizeof(command));
    if (status == FTDI_BRIDGE_OK) {
        context->low_value = value;
        context->low_direction = direction;
    }
    return status;
}

static int set_chip_select(ftdi_bridge_t *context, int asserted,
                           uint8_t direction)
{
    uint8_t value = context->low_value;
    int drive_high = context->active_low ? !asserted : asserted;

    if (drive_high)
        value |= context->cs_mask;
    else
        value &= (uint8_t)~context->cs_mask;
    return set_low(context, value, direction);
}

static int purge_rx(ftdi_bridge_t *context)
{
    return d2xx_status(FT_Purge(context->handle, FT_PURGE_RX));
}

static int sync_mpsse(ftdi_bridge_t *context)
{
    const uint8_t bad_command = 0xAA;
    uint8_t response[2] = {0, 0};
    int status;

    status = purge_rx(context);
    if (status != FTDI_BRIDGE_OK)
        return status;
    status = write_all(context, &bad_command, 1);
    if (status != FTDI_BRIDGE_OK)
        return status;
    status = read_exact(context, response, 2, IO_TIMEOUT_MS);
    if (status != FTDI_BRIDGE_OK)
        return status;
    if (response[0] != 0xFA || response[1] != bad_command)
        return FTDI_BRIDGE_ERROR_MPSSE_SYNC;
    return FTDI_BRIDGE_OK;
}

static uint8_t spi_out_opcode(uint8_t mode)
{
    return (mode == 0 || mode == 3) ? MPSSE_OUT_BYTES_NEG_EDGE
                                     : MPSSE_OUT_BYTES_POS_EDGE;
}

static uint8_t spi_in_opcode(uint8_t mode)
{
    return (mode == 0 || mode == 3) ? MPSSE_IN_BYTES_POS_EDGE
                                     : MPSSE_IN_BYTES_NEG_EDGE;
}

static uint8_t spi_io_opcode(uint8_t mode)
{
    return (mode == 0 || mode == 3) ? MPSSE_IO_BYTES_IN_POS_OUT_NEG
                                     : MPSSE_IO_BYTES_IN_NEG_OUT_POS;
}

int ftdi_bridge_open_index(uint32_t index, ftdi_bridge_t **out_context)
{
    ftdi_bridge_t *context;
    FT_STATUS status;
    int result;

    if (out_context == NULL)
        return FTDI_BRIDGE_ERROR_ARGUMENT;
    *out_context = NULL;

    context = calloc(1, sizeof(*context));
    if (context == NULL)
        return FTDI_BRIDGE_ERROR_MEMORY;

    status = FT_Open((int)index, &context->handle);
    if (status != FT_OK) {
        free(context);
        return d2xx_status(status);
    }

    status = FT_ResetDevice(context->handle);
    if (status == FT_OK)
        status = FT_SetUSBParameters(context->handle, 65536, 65536);
    if (status == FT_OK)
        status = FT_SetChars(context->handle, 0, 0, 0, 0);
    if (status == FT_OK)
        status = FT_SetTimeouts(context->handle, 5000, 5000);
    if (status == FT_OK)
        status = FT_SetLatencyTimer(context->handle, 1);
    if (status == FT_OK)
        status = FT_SetFlowControl(context->handle, FT_FLOW_RTS_CTS, 0, 0);
    if (status == FT_OK)
        status = FT_SetBitMode(context->handle, 0, FT_BITMODE_RESET);
    if (status != FT_OK) {
        result = d2xx_status(status);
        FT_Close(context->handle);
        free(context);
        return result;
    }

    usleep(50000);
    status = FT_SetBitMode(context->handle, 0, FT_BITMODE_MPSSE);
    if (status != FT_OK) {
        result = d2xx_status(status);
        FT_Close(context->handle);
        free(context);
        return result;
    }
    usleep(50000);

    result = sync_mpsse(context);
    if (result != FTDI_BRIDGE_OK) {
        FT_Close(context->handle);
        free(context);
        return result;
    }

    *out_context = context;
    return FTDI_BRIDGE_OK;
}

int ftdi_bridge_close(ftdi_bridge_t *context)
{
    FT_STATUS status;
    if (context == NULL)
        return FTDI_BRIDGE_ERROR_ARGUMENT;
    status = FT_Close(context->handle);
    free(context);
    return d2xx_status(status);
}

const char *ftdi_bridge_error_string(int status)
{
    switch (status) {
    case FTDI_BRIDGE_OK: return "success";
    case FTDI_BRIDGE_ERROR_ARGUMENT: return "invalid argument";
    case FTDI_BRIDGE_ERROR_MEMORY: return "out of memory";
    case FTDI_BRIDGE_ERROR_TIMEOUT: return "timeout";
    case FTDI_BRIDGE_ERROR_SHORT_TRANSFER: return "short USB transfer";
    case FTDI_BRIDGE_ERROR_MPSSE_SYNC: return "MPSSE synchronization failed";
    case FTDI_BRIDGE_ERROR_STATE: return "invalid bridge state";
    case FTDI_BRIDGE_ERROR_I2C_NACK: return "I2C slave did not acknowledge";
    default: return status <= -1000 ? "D2XX error" : "unknown error";
    }
}

int ftdi_bridge_config_spi(ftdi_bridge_t *context, uint32_t clock_hz,
                           uint8_t mode, uint8_t chip_select_dbus,
                           int active_low)
{
    uint32_t divisor;
    uint8_t command[6];
    uint8_t idle_value;
    int status;

    if (context == NULL || clock_hz == 0 || clock_hz > 30000000U ||
        mode > 3 || chip_select_dbus < 3 || chip_select_dbus > 7)
        return FTDI_BRIDGE_ERROR_ARGUMENT;

    divisor = 30000000U / clock_hz;
    if (divisor == 0)
        divisor = 1;
    divisor -= 1;
    if (divisor > 0xFFFFU)
        divisor = 0xFFFFU;

    command[0] = MPSSE_DISABLE_DIVIDE_BY_5;
    command[1] = MPSSE_DISABLE_ADAPTIVE_CLOCK;
    command[2] = MPSSE_DISABLE_3PHASE;
    command[3] = MPSSE_SET_CLOCK_DIVISOR;
    command[4] = (uint8_t)(divisor & 0xFF);
    command[5] = (uint8_t)((divisor >> 8) & 0xFF);
    status = write_all(context, command, sizeof(command));
    if (status != FTDI_BRIDGE_OK)
        return status;

    context->clock_hz = 30000000U / (divisor + 1U);
    context->spi_mode = mode;
    context->cs_mask = (uint8_t)(1U << chip_select_dbus);
    context->active_low = active_low ? 1 : 0;
    context->low_direction = 0x03U | context->cs_mask;
    idle_value = (mode >= 2) ? 0x01 : 0x00;
    if (context->active_low)
        idle_value |= context->cs_mask;
    context->low_value = idle_value;
    status = set_low(context, idle_value, context->low_direction);
    if (status == FTDI_BRIDGE_OK)
        context->spi_configured = 1;
    context->i2c_configured = 0;
    return status;
}

static int i2c_set_lines(ftdi_bridge_t *context, int scl_high, int sda_high)
{
    uint8_t value = 0;
    if (scl_high)
        value |= 0x01;
    if (sda_high)
        value |= 0x02;
    return set_low(context, value, 0x03);
}

static int i2c_start(ftdi_bridge_t *context)
{
    int status = i2c_set_lines(context, 1, 1);
    if (status == FTDI_BRIDGE_OK)
        status = i2c_set_lines(context, 1, 0);
    if (status == FTDI_BRIDGE_OK)
        status = i2c_set_lines(context, 0, 0);
    return status;
}

static int i2c_stop(ftdi_bridge_t *context)
{
    int status = i2c_set_lines(context, 0, 0);
    if (status == FTDI_BRIDGE_OK)
        status = i2c_set_lines(context, 1, 0);
    if (status == FTDI_BRIDGE_OK)
        status = i2c_set_lines(context, 1, 1);
    return status;
}

static int i2c_write_byte(ftdi_bridge_t *context, uint8_t value)
{
    const uint8_t out_command[] = {
        MPSSE_OUT_BYTES_NEG_EDGE, 0x00, 0x00, value
    };
    const uint8_t ack_command[] = {
        MPSSE_SET_BITS_LOW, 0x02, 0x03,
        MPSSE_IN_BITS_POS_EDGE, 0x00,
        MPSSE_SEND_IMMEDIATE
    };
    uint8_t ack = 0xFF;
    int status = write_all(context, out_command, sizeof(out_command));
    if (status == FTDI_BRIDGE_OK)
        status = write_all(context, ack_command, sizeof(ack_command));
    if (status == FTDI_BRIDGE_OK)
        status = read_exact(context, &ack, 1, IO_TIMEOUT_MS);
    if (status == FTDI_BRIDGE_OK && (ack & 0x01U) != 0)
        status = FTDI_BRIDGE_ERROR_I2C_NACK;
    return status;
}

static int i2c_read_byte(ftdi_bridge_t *context, uint8_t *value, int nack)
{
    const uint8_t in_command[] = {
        MPSSE_SET_BITS_LOW, 0x02, 0x03,
        MPSSE_IN_BYTES_POS_EDGE, 0x00, 0x00,
        MPSSE_SEND_IMMEDIATE
    };
    uint8_t ack_command[] = {
        MPSSE_OUT_BITS_NEG_EDGE, 0x00, nack ? 0xFF : 0x00,
        MPSSE_SET_BITS_LOW, 0x02, 0x03
    };
    int status = write_all(context, in_command, sizeof(in_command));
    if (status == FTDI_BRIDGE_OK)
        status = read_exact(context, value, 1, IO_TIMEOUT_MS);
    if (status == FTDI_BRIDGE_OK)
        status = write_all(context, ack_command, sizeof(ack_command));
    return status;
}

int ftdi_bridge_config_i2c(ftdi_bridge_t *context, uint32_t clock_hz)
{
    uint64_t adjusted_clock;
    uint32_t divisor;
    uint8_t command[9];
    int status;

    if (context == NULL || clock_hz == 0 || clock_hz > 3400000U)
        return FTDI_BRIDGE_ERROR_ARGUMENT;
    adjusted_clock = ((uint64_t)clock_hz * 3U) / 2U;
    divisor = (uint32_t)(30000000U / adjusted_clock);
    if (divisor == 0)
        divisor = 1;
    divisor -= 1;
    if (divisor > 0xFFFFU)
        divisor = 0xFFFFU;

    command[0] = MPSSE_DISABLE_DIVIDE_BY_5;
    command[1] = MPSSE_DISABLE_ADAPTIVE_CLOCK;
    command[2] = MPSSE_ENABLE_3PHASE;
    command[3] = MPSSE_ENABLE_DRIVE_ZERO;
    command[4] = 0x03;
    command[5] = 0x00;
    command[6] = MPSSE_SET_CLOCK_DIVISOR;
    command[7] = (uint8_t)(divisor & 0xFF);
    command[8] = (uint8_t)((divisor >> 8) & 0xFF);
    status = write_all(context, command, sizeof(command));
    if (status == FTDI_BRIDGE_OK)
        status = i2c_set_lines(context, 1, 1);
    if (status == FTDI_BRIDGE_OK) {
        context->clock_hz = clock_hz;
        context->i2c_configured = 1;
        context->spi_configured = 0;
    }
    return status;
}

int ftdi_i2c_write(ftdi_bridge_t *context, uint8_t slave_address,
                    const uint8_t *data, uint32_t length)
{
    uint32_t index;
    int status;

    if (context == NULL || data == NULL || length == 0 || slave_address > 0x7F)
        return FTDI_BRIDGE_ERROR_ARGUMENT;
    if (!context->i2c_configured)
        return FTDI_BRIDGE_ERROR_STATE;
    status = purge_rx(context);
    if (status == FTDI_BRIDGE_OK)
        status = i2c_start(context);
    if (status == FTDI_BRIDGE_OK)
        status = i2c_write_byte(context, (uint8_t)(slave_address << 1));
    for (index = 0; status == FTDI_BRIDGE_OK && index < length; ++index)
        status = i2c_write_byte(context, data[index]);
    if (i2c_stop(context) != FTDI_BRIDGE_OK && status == FTDI_BRIDGE_OK)
        status = FTDI_BRIDGE_ERROR_SHORT_TRANSFER;
    return status;
}

int ftdi_i2c_write_read(ftdi_bridge_t *context, uint8_t slave_address,
                         const uint8_t *tx_data, uint32_t tx_length,
                         uint8_t *rx_data, uint32_t rx_length)
{
    uint32_t index;
    int status;

    if (context == NULL || slave_address > 0x7F || rx_data == NULL ||
        rx_length == 0 || (tx_length != 0 && tx_data == NULL))
        return FTDI_BRIDGE_ERROR_ARGUMENT;
    if (!context->i2c_configured)
        return FTDI_BRIDGE_ERROR_STATE;
    status = purge_rx(context);
    if (status == FTDI_BRIDGE_OK)
        status = i2c_start(context);
    if (tx_length != 0) {
        if (status == FTDI_BRIDGE_OK)
            status = i2c_write_byte(context, (uint8_t)(slave_address << 1));
        for (index = 0; status == FTDI_BRIDGE_OK && index < tx_length; ++index)
            status = i2c_write_byte(context, tx_data[index]);
        if (status == FTDI_BRIDGE_OK)
            status = i2c_start(context);
    }
    if (status == FTDI_BRIDGE_OK)
        status = i2c_write_byte(context, (uint8_t)((slave_address << 1) | 1U));
    for (index = 0; status == FTDI_BRIDGE_OK && index < rx_length; ++index)
        status = i2c_read_byte(context, &rx_data[index], index + 1U == rx_length);
    if (i2c_stop(context) != FTDI_BRIDGE_OK && status == FTDI_BRIDGE_OK)
        status = FTDI_BRIDGE_ERROR_SHORT_TRANSFER;
    return status;
}

int ftdi_spi_write(ftdi_bridge_t *context, const uint8_t *data,
                    uint32_t length)
{
    uint8_t *command;
    uint32_t encoded;
    int status;

    if (context == NULL || data == NULL || length == 0 ||
        length > MPSSE_MAX_TRANSFER)
        return FTDI_BRIDGE_ERROR_ARGUMENT;
    if (!context->spi_configured)
        return FTDI_BRIDGE_ERROR_STATE;

    command = malloc((size_t)length + 3U);
    if (command == NULL)
        return FTDI_BRIDGE_ERROR_MEMORY;
    encoded = length - 1U;
    command[0] = spi_out_opcode(context->spi_mode);
    command[1] = (uint8_t)(encoded & 0xFF);
    command[2] = (uint8_t)((encoded >> 8) & 0xFF);
    memcpy(command + 3, data, length);

    status = set_chip_select(context, 1, context->low_direction);
    if (status == FTDI_BRIDGE_OK)
        status = write_all(context, command, length + 3U);
    if (set_chip_select(context, 0, context->low_direction) != FTDI_BRIDGE_OK &&
        status == FTDI_BRIDGE_OK)
        status = FTDI_BRIDGE_ERROR_SHORT_TRANSFER;
    free(command);
    return status;
}

int ftdi_spi_transfer4(ftdi_bridge_t *context, const uint8_t *tx_data,
                       uint8_t *rx_data, uint32_t length)
{
    uint8_t *command;
    uint32_t encoded;
    int status;

    if (context == NULL || tx_data == NULL || rx_data == NULL || length == 0 ||
        length > MPSSE_MAX_TRANSFER)
        return FTDI_BRIDGE_ERROR_ARGUMENT;
    if (!context->spi_configured)
        return FTDI_BRIDGE_ERROR_STATE;

    command = malloc((size_t)length + 4U);
    if (command == NULL)
        return FTDI_BRIDGE_ERROR_MEMORY;
    encoded = length - 1U;
    command[0] = spi_io_opcode(context->spi_mode);
    command[1] = (uint8_t)(encoded & 0xFF);
    command[2] = (uint8_t)((encoded >> 8) & 0xFF);
    memcpy(command + 3, tx_data, length);
    command[length + 3U] = MPSSE_SEND_IMMEDIATE;

    status = purge_rx(context);
    if (status == FTDI_BRIDGE_OK)
        status = set_chip_select(context, 1, context->low_direction);
    if (status == FTDI_BRIDGE_OK)
        status = write_all(context, command, length + 4U);
    if (status == FTDI_BRIDGE_OK)
        status = read_exact(context, rx_data, length, IO_TIMEOUT_MS);
    if (set_chip_select(context, 0, context->low_direction) != FTDI_BRIDGE_OK &&
        status == FTDI_BRIDGE_OK)
        status = FTDI_BRIDGE_ERROR_SHORT_TRANSFER;
    free(command);
    return status;
}

int ftdi_spi3_write_read(ftdi_bridge_t *context, const uint8_t *command_data,
                         uint32_t command_length, uint8_t *rx_data,
                         uint32_t rx_length)
{
    uint8_t *command;
    uint32_t tx_encoded;
    uint32_t rx_encoded;
    uint32_t index = 0;
    uint8_t drive_direction;
    uint8_t release_direction;
    uint8_t asserted_value;
    int status;

    if (context == NULL || command_data == NULL || rx_data == NULL ||
        command_length == 0 || rx_length == 0 ||
        command_length > MPSSE_MAX_TRANSFER || rx_length > MPSSE_MAX_TRANSFER)
        return FTDI_BRIDGE_ERROR_ARGUMENT;
    if (!context->spi_configured)
        return FTDI_BRIDGE_ERROR_STATE;

    command = malloc((size_t)command_length + 15U);
    if (command == NULL)
        return FTDI_BRIDGE_ERROR_MEMORY;

    drive_direction = (uint8_t)(0x03U | context->cs_mask);
    release_direction = (uint8_t)(0x01U | context->cs_mask);
    asserted_value = context->low_value;
    if (context->active_low)
        asserted_value &= (uint8_t)~context->cs_mask;
    else
        asserted_value |= context->cs_mask;
    if (context->spi_mode < 2)
        asserted_value &= (uint8_t)~0x01U;
    else
        asserted_value |= 0x01U;

    tx_encoded = command_length - 1U;
    rx_encoded = rx_length - 1U;
    command[index++] = MPSSE_SET_BITS_LOW;
    command[index++] = asserted_value;
    command[index++] = drive_direction;
    command[index++] = spi_out_opcode(context->spi_mode);
    command[index++] = (uint8_t)(tx_encoded & 0xFF);
    command[index++] = (uint8_t)((tx_encoded >> 8) & 0xFF);
    memcpy(command + index, command_data, command_length);
    index += command_length;
    command[index++] = MPSSE_SET_BITS_LOW;
    command[index++] = asserted_value;
    command[index++] = release_direction;
    command[index++] = spi_in_opcode(context->spi_mode);
    command[index++] = (uint8_t)(rx_encoded & 0xFF);
    command[index++] = (uint8_t)((rx_encoded >> 8) & 0xFF);
    command[index++] = MPSSE_SEND_IMMEDIATE;

    status = purge_rx(context);
    if (status == FTDI_BRIDGE_OK)
        status = write_all(context, command, index);
    if (status == FTDI_BRIDGE_OK)
        status = read_exact(context, rx_data, rx_length, IO_TIMEOUT_MS);

    context->low_direction = drive_direction;
    if (context->active_low)
        context->low_value = asserted_value | context->cs_mask;
    else
        context->low_value = asserted_value & (uint8_t)~context->cs_mask;
    if (set_low(context, context->low_value, drive_direction) != FTDI_BRIDGE_OK &&
        status == FTDI_BRIDGE_OK)
        status = FTDI_BRIDGE_ERROR_SHORT_TRANSFER;
    free(command);
    return status;
}
