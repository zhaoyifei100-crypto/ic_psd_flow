#include "ftdi_bridge.h"

#include <stdint.h>
#include <stdio.h>

static int write_reg(ftdi_bridge_t *bridge, uint16_t address, uint8_t value)
{
    uint8_t frame[3] = {
        (uint8_t)((address >> 8) & 0x7F),
        (uint8_t)(address & 0xFF),
        value
    };
    return ftdi_spi_write(bridge, frame, sizeof(frame));
}

static int read_reg3(ftdi_bridge_t *bridge, uint16_t address, uint8_t *value)
{
    uint8_t command[2] = {
        (uint8_t)(0x80 | ((address >> 8) & 0x7F)),
        (uint8_t)(address & 0xFF)
    };
    return ftdi_spi3_write_read(bridge, command, sizeof(command), value, 1);
}

static int report_error(const char *operation, int status)
{
    fprintf(stderr, "%s failed: %d (%s)\n", operation, status,
            ftdi_bridge_error_string(status));
    return 1;
}

int main(void)
{
    ftdi_bridge_t *bridge = NULL;
    uint8_t id[4];
    uint16_t product_id;
    int status;
    unsigned int i;

    status = ftdi_bridge_open_index(1, &bridge);
    if (status != 0)
        return report_error("ftdi_bridge_open_index(B)", status);

    status = ftdi_bridge_config_spi(bridge, 1000000, 0, 3, 1);
    if (status != 0) {
        ftdi_bridge_close(bridge);
        return report_error("ftdi_bridge_config_spi", status);
    }

    printf("FT4232H B: mode=0 clock=1MHz CS=BDBUS3 active-low\n");
    printf("Selecting AD9144 3-wire mode: 0x000 <- 0xA5, 0x24\n");
    status = write_reg(bridge, 0x000, 0xA5);
    if (status == 0)
        status = write_reg(bridge, 0x000, 0x24);
    if (status != 0) {
        ftdi_bridge_close(bridge);
        return report_error("AD9144 3-wire configuration", status);
    }

    for (i = 0; i < 4; ++i) {
        status = read_reg3(bridge, (uint16_t)(0x003 + i), &id[i]);
        if (status != 0) {
            ftdi_bridge_close(bridge);
            return report_error("AD9144 ID read", status);
        }
        printf("reg 0x%03X = 0x%02X\n", 0x003 + i, id[i]);
    }

    status = ftdi_bridge_close(bridge);
    if (status != 0)
        return report_error("ftdi_bridge_close", status);

    product_id = (uint16_t)(((uint16_t)id[2] << 8) | id[1]);
    printf("chip_type=0x%02X product_id=0x%04X grade=0x%X revision=0x%X\n",
           id[0], product_id, id[3] >> 4, id[3] & 0x0F);
    if (id[0] != 0x04 || product_id != 0x9144) {
        fprintf(stderr, "FAIL: AD9144 identity mismatch\n");
        return 1;
    }
    printf("PASS: AD9144 Chip ID read through libftdi_bridge.so\n");
    return 0;
}
