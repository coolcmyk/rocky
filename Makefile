.DEFAULT_GOAL := all
.PHONY: all firmware renode clean help build print_cflags

FIRMWARE_CPU_FLAGS := -mcpu=cortex-m4 -mthumb -mfpu=fpv4-sp-d16 -mfloat-abi=hard

all: firmware

firmware:
	$(MAKE) -C firmware all

renode: firmware
	command -v renode >/dev/null || { echo "renode is required (install Renode first)" >&2; exit 1; }
	renode renode/rocky.resc

help:
	@echo "make firmware  Build the STM32F411 ELF for the Rocky Renode board."
	@echo "make renode    Build the ELF and start Renode."
	@echo "make clean     Remove firmware build outputs."

print_cflags:
	@printf '%s\n' '$(FIRMWARE_CPU_FLAGS)'

build: firmware

clean:
	$(MAKE) -C firmware clean
