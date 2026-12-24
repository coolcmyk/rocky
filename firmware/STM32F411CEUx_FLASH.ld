ENTRY(Reset_Handler)
_estack = ORIGIN(RAM) + LENGTH(RAM);

/*
 * we can basically access ORIGIN and LENGTH for each member of MEMORY
 *
 *
 * End of stack = Starting address + Length of RAM
 * => 0x20000000 + 128K (convert this first to hex)
 * => 128K => 2^17 => 17 / 4 => 4 remainder 1
 * => 0x | 2^1 (remainder of 1) | 0000 (4 zeros)
 * 
 * => 0x20000000 + 0x20000
 * => 0x20020000 => _estack
 * */

MEMORY
{
    /* REGION (attributes) : ORIGIN = address, LENGTH = size */
    FLASH (rx) : ORIGIN = 0x08000000, LENGTH = 512K
    RAM (rwx) : ORIGIN = 0x20000000, LENGTH = 128K
}

_Min_Heap_Size  = 0x200;  /* 512 bytes */
_Min_Stack_Size = 0x400;  /* 1024 bytes */

SECTIONS
{
  /* 1. Interrupt Vector Table (must be at the very start of Flash) */
  .isr_vector :
  {
    . = ALIGN(4);
    KEEP(*(.isr_vector))
    . = ALIGN(4);
  } >FLASH

  /* 2. Program code and read-only constants */
  .text :
  {
    . = ALIGN(4);
    *(.text)
    *(.text*)
    *(.rodata)
    *(.rodata*)
    . = ALIGN(4);
    _etext = .;
  } >FLASH

  /* Used by startup code to initialize .data in RAM */
  _sidata = LOADADDR(.data);

  /* 3. Initialized global/static variables (stored in Flash, copied to RAM) */
  .data :
  {
    . = ALIGN(4);
    _sdata = .;
    *(.data)
    *(.data*)
    . = ALIGN(4);
    _edata = .;
  } >RAM AT> FLASH

  /* 4. Uninitialized global/static variables (zero-filled in RAM at boot) */
  .bss :
  {
    . = ALIGN(4);
    _sbss = .;
    __bss_start__ = _sbss;
    *(.bss)
    *(.bss*)
    *(COMMON)
    . = ALIGN(4);
    _ebss = .;
    __bss_end__ = _ebss;
  } >RAM

  /* 5. Check that enough RAM remains for Heap and Stack */
  ._user_heap_stack :
  {
    . = ALIGN(8);
    PROVIDE ( end = . );
    PROVIDE ( _end = . );
    . = . + _Min_Heap_Size;
    . = . + _Min_Stack_Size;
    . = ALIGN(8);
  } >RAM
}


/* ENTRY */
/* MEMORY [x] */
/* _estack [x] */
/* SECTIONS / Words [x] */


