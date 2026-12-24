
lower to higher level order

| Order | Layer               | Definition                                                                                                                                                                                                                                                                            |
| ----- | ------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1     | Hardware            | Bare-metal hardware, Physical microcontroller, memory, registers, and peripherals.                                                                                                                                                                                                    |
| 2     | CMSIS Core & Device | _Common Microcontroller Software Interface Standard_ (Interacting directly with the registers)                                                                                                                                                                                        |
| 3     | HAL / LL            | Hardware Abstraction Layer, abstraction API for the hardware, can be called through the C source code<br><br>* We can use native rust HAL in this level, rather than directly grafting C HAL with rust higher level code, <br>since it'll make a lot of jumps into unsafe code blocks |
| 4     | C                   | Prog lang, i can use Rust but for now i want to use C first                                                                                                                                                                                                                           |


**FFI stands for Foreign Function Interface.** : It's a mechanism that allows code written in one programming language to call functions written in another.

