CC ?= cc
CFLAGS ?= -O2 -g -Wall -Wextra -Werror -std=gnu17
CPPFLAGS += -Iinclude -I/usr/local/include
LDFLAGS += -L/usr/local/lib -Wl,-rpath,/usr/local/lib

BUILD_DIR := build
LIB := $(BUILD_DIR)/libftdi_bridge.so
TEST := $(BUILD_DIR)/test_ad9144

.PHONY: all clean test

all: $(LIB) $(TEST)

$(BUILD_DIR):
	mkdir -p $@

$(BUILD_DIR)/ftdi_bridge.o: src/ftdi_bridge.c include/ftdi_bridge.h | $(BUILD_DIR)
	$(CC) $(CPPFLAGS) $(CFLAGS) -fPIC -c $< -o $@

$(LIB): $(BUILD_DIR)/ftdi_bridge.o
	$(CC) -shared $(LDFLAGS) $^ -lftd2xx -lpthread -ldl -o $@

$(BUILD_DIR)/test_ad9144.o: tests/test_ad9144.c include/ftdi_bridge.h | $(BUILD_DIR)
	$(CC) $(CPPFLAGS) $(CFLAGS) -c $< -o $@

$(TEST): $(BUILD_DIR)/test_ad9144.o $(LIB)
	$(CC) $(LDFLAGS) $< -L$(BUILD_DIR) -lftdi_bridge \
		-Wl,-rpath,'$$ORIGIN' -o $@

test: all
	$(TEST)

clean:
	rm -f $(BUILD_DIR)/*.o $(LIB) $(TEST)
