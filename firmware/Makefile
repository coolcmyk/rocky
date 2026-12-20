.DEFAULT_GOAL := all
.PHONY: all clean check-inputs

ROOT := ..
BUILD_DIR ?= build
TARGET ?= $(BUILD_DIR)/firmware.elf
MAP_FILE := $(BUILD_DIR)/firmware.map

CROSS_COMPILE ?= arm-none-eabi-
CC := $(CROSS_COMPILE)gcc
SIZE := $(CROSS_COMPILE)size
MICROROS_LIB ?= $(CURDIR)/libmicroros.a
MICROROS_INCLUDE ?= $(CURDIR)/include
STARTUP ?= startup_stm32f411xe.s
LINKER_SCRIPT ?= STM32F411CEUx_FLASH.ld
APP_SOURCE ?= dev_ws/main.c

CPU_FLAGS := -mcpu=cortex-m4 -mthumb -mfpu=fpv4-sp-d16 -mfloat-abi=hard
CPPFLAGS += -DSTM32F411xE -I$(CURDIR)/inc -I$(MICROROS_INCLUDE)
CFLAGS += $(CPU_FLAGS) -O0 -g3 -Wall -Wextra -ffunction-sections -fdata-sections
LDFLAGS += $(CPU_FLAGS) -T$(LINKER_SCRIPT) -Wl,--gc-sections \
	-Wl,-Map=$(MAP_FILE) --specs=nosys.specs --specs=nano.specs
LDLIBS += $(MICROROS_LIB) -lm

all: check-inputs $(TARGET)

check-inputs:
	@test -f "$(MICROROS_LIB)" || { \
		echo "Missing $(MICROROS_LIB)." >&2; \
		echo "Build a Cortex-M4F micro-ROS static library and set MICROROS_LIB to its path." >&2; \
		echo "The ROS 2 host install/ libraries cannot be linked into this firmware." >&2; \
		exit 1; \
	}
	@for input in "$(STARTUP)" "$(APP_SOURCE)" "$(LINKER_SCRIPT)"; do \
		test -f "$$input" || { echo "Missing firmware input: $$input" >&2; exit 1; }; \
	done

$(TARGET): $(STARTUP) $(APP_SOURCE) $(LINKER_SCRIPT)
	@mkdir -p $(BUILD_DIR)
	$(CC) $(CPPFLAGS) $(CFLAGS) $(LDFLAGS) $(STARTUP) $(APP_SOURCE) \
		$(LDLIBS) -o $@
	$(SIZE) $@

clean:
	rm -rf $(BUILD_DIR)
