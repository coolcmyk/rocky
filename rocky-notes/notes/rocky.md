![[Pasted image 20261224175229.png]]
https://www.st.com/resource/en/application_note/an4488-getting-started-with-stm32f4xxxx-mcu-hardware-development-stmicroelectronics.pdf



VSS = Ground reference for digital side
VSSA = Ground reference for Analog side

Decoupling Capacitor:
- Important for MCU
- Provide local energy storage


| Pin      | Meaning                                                    |
| -------- | ---------------------------------------------------------- |
| **VDD**  | Powers the MCU’s digital circuitry                         |
| **VSS**  | Ground: 0 V                                                |
| **VDDA** | Powers analog circuitry, such as the ADC                   |
| **VSSA** | Analog ground                                              |
| **VBAT** | Backup supply for the real-time clock and backup registers |