# for STM32F411CEUx
# in my case it's WeAct STM32F411CEU6 STM32 STM32F4 ARM Cortex M4 Blackpill Flety V3.1 - F411+8MB Flash

.PHONY: build clean

TARGET = build/firmware.elf

CC = arm-none-eabi-gcc

CFLAGS = -mcpu=cortex-m4 \
         -mthumb \
         -mfpu=fpv4-sp-d16 \
         -mfloat-abi=hard \
         -DSTM32F411xE \
         -O0 -g3 -Wall \
         -ffunction-sections -fdata-sections \
         -Iinc

LDFLAGS = -T STM32F411CEUx_FLASH.ld \
          -Wl,--gc-sections \
          -Wl,-Map=build/firmware.map \
          --specs=nosys.specs --specs=nano.specs

SRCS = startup_stm32f411xe.s \
       src/main.c

build:
	@mkdir -p build
	$(CC) $(CFLAGS) $(LDFLAGS) $(SRCS) -o $(TARGET)
	arm-none-eabi-size $(TARGET)

clean:
	rm -rf build
