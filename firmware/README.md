# STM32F411 micro-ROS firmware

The firmware Makefile links an STM32F411 application against a **cross-compiled**
micro-ROS static library. The ROS 2 libraries in the workspace `install/`
directory are host libraries and cannot be linked into the Cortex-M firmware.

Provide these inputs under `firmware/` (or override the corresponding Make
variables):

- `startup_stm32f411xe.s`: vector table and reset handler
- `STM32F411CEUx_FLASH.ld`: linker script for the board's flash and SRAM
- `dev_ws/main.c`: firmware entry point and micro-ROS client
- `libmicroros.a`: micro-ROS library built for Cortex-M4F with the hard-float ABI
- `include/`: headers matching that library

Build with:

```sh
make firmware MICROROS_LIB=/path/to/libmicroros.a MICROROS_INCLUDE=/path/to/include
```

The output is `firmware/build/firmware.elf`. `make renode` loads that ELF
with the Rocky STM32F411 Renode platform. The app's custom transport must use
the UART selected in the firmware and a UART model exposed by
`renode/stm32f411CEUx.repl`.
