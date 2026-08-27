#!/usr/bin/env bash
set -eu

workspace=${1:-/home/gse/ftdi_linux}
source_dir="$workspace/library/libMPSSE_0.6_source/LibMPSSE"
output_dir="$workspace/build/linux_x86_64"
common_flags="-std=gnu17 -fPIC -I$source_dir -I$source_dir/Include -I/usr/local/include"

mkdir -p "$output_dir"

cc $common_flags -c "$source_dir/ftdi_infra.c" -o "$output_dir/ftdi_infra.o"
cc $common_flags -c "$source_dir/ftdi_mid.c" -o "$output_dir/ftdi_mid.o"
cc $common_flags -c "$source_dir/ftdi_i2c.c" -o "$output_dir/ftdi_i2c.o"
cc $common_flags -c "$source_dir/ftdi_spi.c" -o "$output_dir/ftdi_spi.o"

# LibMPSSE 0.6 is built as separate protocol libraries. Keeping them separate
# avoids mixing the I2C and SPI protocol-global state in this old release.
cc -shared -o "$output_dir/libMPSSE_i2c.so" \
    "$output_dir/ftdi_infra.o" "$output_dir/ftdi_mid.o" \
    "$output_dir/ftdi_i2c.o" -ldl -lpthread
cc -shared -o "$output_dir/libMPSSE_spi.so" \
    "$output_dir/ftdi_infra.o" "$output_dir/ftdi_mid.o" \
    "$output_dir/ftdi_spi.o" -ldl -lpthread

ar rcs "$output_dir/libMPSSE_i2c.a" \
    "$output_dir/ftdi_infra.o" "$output_dir/ftdi_mid.o" \
    "$output_dir/ftdi_i2c.o"
ar rcs "$output_dir/libMPSSE_spi.a" \
    "$output_dir/ftdi_infra.o" "$output_dir/ftdi_mid.o" \
    "$output_dir/ftdi_spi.o"

# Preserve the existing hw_bridge convention: unqualified libMPSSE is I2C.
cp "$output_dir/libMPSSE_i2c.so" "$output_dir/libMPSSE.so"
cp "$output_dir/libMPSSE_i2c.a" "$output_dir/libMPSSE.a"

echo "Built I2C and SPI LibMPSSE libraries in $output_dir"
