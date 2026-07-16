# Arduino for Grasshopper

Control an Arduino board directly from Grasshopper. A single unified firmware turns any board into either a general-purpose I/O device or a dedicated stepper driver, selected from the Device component.

## Components

| Component | Description |
|-----------|-------------|
| **Arduino Device** | Opens a serial connection to an Arduino and assigns its role (I/O or Stepper). |
| **Digital Read** | Reads a digital pin. Returns true/false. |
| **Digital Write** | Sets a digital pin HIGH or LOW. |
| **Analog Read** | Reads an analog pin (A0-A5). Returns 0-1023. |
| **Analog Write** | Writes a PWM value (0-255) to a PWM-capable pin (3, 5, 6, 9, 10, 11 on Uno). |
| **Servo** | Drives a hobby servo on a pin (2-13). Angle 0-180. |
| **Stepper** | Drives one stepper motor (STEP/DIR/EN) to an absolute target position with trapezoidal acceleration. |

## Firmware

Flash the unified firmware (`firmware/AppendageUnified/AppendageUnified.ino`) to your board once. The board then runs in one of two modes, chosen by the **Stepper Mode** input on the Device component:

- **I/O mode** - digital and analog read/write, servo control.
- **Stepper mode** - STEP/DIR/EN stepper driving (e.g., TMC2209) with acceleration.

A board is single-role per session. Components that do not match the board's current mode report a clear error.

## Getting started

1. Flash `AppendageUnified.ino` to your Arduino.
2. Add the **Arduino Device** component, select the serial port, and set **Stepper Mode** (false for I/O, true for stepper).
3. Wire up the I/O components (Digital / Analog / Servo) or the Stepper component to match the mode.

## Installation

**Rhino Package Manager (recommended)**

1. In Rhino 8, run `_PackageManager`.
2. Search for **arduino** and click Install.

**Manual**

Download the `.yak` from the [latest release](https://github.com/AndrewJinhoAhn/ArduinoGH/releases) and install it through the Package Manager.

## Requirements

- Rhino 8 (Windows)
- An Arduino board (Uno R3 / R4 and compatibles) flashed with the AppendageUnified firmware
- For stepper mode: a STEP/DIR stepper driver such as a TMC2209

## License

MIT