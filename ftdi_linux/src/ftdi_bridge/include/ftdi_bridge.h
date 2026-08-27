#ifndef FTDI_BRIDGE_H
#define FTDI_BRIDGE_H

#include <stddef.h>
#include <stdint.h>

#ifdef _WIN32
#define FTDI_BRIDGE_API __declspec(dllexport)
#else
#define FTDI_BRIDGE_API __attribute__((visibility("default")))
#endif

#ifdef __cplusplus
extern "C" {
#endif

typedef struct ftdi_bridge ftdi_bridge_t;

enum {
    FTDI_BRIDGE_OK = 0,
    FTDI_BRIDGE_ERROR_ARGUMENT = -1,
    FTDI_BRIDGE_ERROR_MEMORY = -2,
    FTDI_BRIDGE_ERROR_TIMEOUT = -3,
    FTDI_BRIDGE_ERROR_SHORT_TRANSFER = -4,
    FTDI_BRIDGE_ERROR_MPSSE_SYNC = -5,
    FTDI_BRIDGE_ERROR_STATE = -6,
    FTDI_BRIDGE_ERROR_I2C_NACK = -7
};

FTDI_BRIDGE_API int ftdi_bridge_open_index(uint32_t index,
                                           ftdi_bridge_t **out_context);
FTDI_BRIDGE_API int ftdi_bridge_close(ftdi_bridge_t *context);
FTDI_BRIDGE_API const char *ftdi_bridge_error_string(int status);

FTDI_BRIDGE_API int ftdi_bridge_config_spi(ftdi_bridge_t *context,
                                           uint32_t clock_hz,
                                           uint8_t mode,
                                           uint8_t chip_select_dbus,
                                           int active_low);

FTDI_BRIDGE_API int ftdi_bridge_config_i2c(ftdi_bridge_t *context,
                                           uint32_t clock_hz);

FTDI_BRIDGE_API int ftdi_i2c_write(ftdi_bridge_t *context,
                                   uint8_t slave_address,
                                   const uint8_t *data,
                                   uint32_t length);

FTDI_BRIDGE_API int ftdi_i2c_write_read(ftdi_bridge_t *context,
                                        uint8_t slave_address,
                                        const uint8_t *tx_data,
                                        uint32_t tx_length,
                                        uint8_t *rx_data,
                                        uint32_t rx_length);

FTDI_BRIDGE_API int ftdi_spi_write(ftdi_bridge_t *context,
                                   const uint8_t *data,
                                   uint32_t length);

FTDI_BRIDGE_API int ftdi_spi_transfer4(ftdi_bridge_t *context,
                                       const uint8_t *tx_data,
                                       uint8_t *rx_data,
                                       uint32_t length);

FTDI_BRIDGE_API int ftdi_spi3_write_read(ftdi_bridge_t *context,
                                         const uint8_t *command,
                                         uint32_t command_length,
                                         uint8_t *rx_data,
                                         uint32_t rx_length);

#ifdef __cplusplus
}
#endif

#endif
