// AppendagePico v2.0 - Raspberry Pi Pico (RP2040) port of AppendageUnified.
// Same line-based ASCII protocol, so the Arduino GH plugin works unchanged.
// Build with the Earle Philhower "arduino-pico" core (rp2040:rp2040:rpipico).
//
// PICO DIFFERENCES vs Arduino:
//   * Pin numbers = GPIO numbers (GP0..GP28). 3.3V logic.
//   * Analog (AR) only on GP26 / GP27 / GP28 (ADC0..2). Send those pin numbers.
//   * analogRead scaled to 10-bit (0..1023) and analogWrite to 0..255 so the
//     protocol / value ranges are identical to Arduino (plugin needs no change).
//   * Servo / PWM / stepper (STEP/DIR/EN) work on any GPIO.
//
//   ID?                 -> ID,AppendageUnified,2.0,<mode>   (mode = UNSET|IO|STEP)
//   MODE,IO | MODE,STEP -> OK
//   AR,<pin>            -> AR,<pin>,<0-1023>
//   AW,<pin>,<v>        -> OK
//   DR,<pin>            -> DR,<pin>,<0|1>
//   DW,<pin>,<v>        -> OK
//   SV,<pin>,<a>        -> OK
//   MV,<dir>,<step>,<en>,<dirVal>,<target>,<speed>,<accel>,<enVal> -> OK
//   POS,<step> / BUSY,<step> / ZERO,<step>
// Wrong-role (or pre-MODE) commands return ERR,mode.

#include <Servo.h>
#include <AccelStepper.h>

const char* DEVICE_ID  = "AppendageUnified";   // kept identical so the plugin accepts it
const char* FW_VERSION = "2.0";

enum Mode { MODE_UNSET, MODE_IO, MODE_STEP };
Mode mode = MODE_UNSET;

// --- IO state (Pico has GP0..GP28) ---
const int NUM_PINS = 30;
Servo servos[NUM_PINS];
bool  servoAttached[NUM_PINS];

// --- Stepper state ---
const int MAX_MOTORS = 4;
struct Motor { bool used; int stepPin, dirPin, enPin; AccelStepper* stepper; };
Motor motors[MAX_MOTORS];

String buf;

void setup() {
  Serial.begin(115200);
  buf.reserve(64);
  analogReadResolution(10);   // 0..1023  (match Arduino)
  analogWriteRange(255);      // 0..255   (match Arduino AW)
}

const char* modeName() {
  return mode == MODE_IO ? "IO" : (mode == MODE_STEP ? "STEP" : "UNSET");
}

int findMotor(int stepPin) {
  for (int i = 0; i < MAX_MOTORS; i++)
    if (motors[i].used && motors[i].stepPin == stepPin) return i;
  return -1;
}
int getMotor(int stepPin, int dirPin) {
  int i = findMotor(stepPin);
  if (i >= 0) {
    if (motors[i].dirPin != dirPin) {
      delete motors[i].stepper;
      motors[i].dirPin = dirPin;
      motors[i].stepper = new AccelStepper(AccelStepper::DRIVER, stepPin, dirPin);
    }
    return i;
  }
  for (int j = 0; j < MAX_MOTORS; j++)
    if (!motors[j].used) {
      motors[j].used = true; motors[j].stepPin = stepPin; motors[j].dirPin = dirPin;
      motors[j].stepper = new AccelStepper(AccelStepper::DRIVER, stepPin, dirPin);
      return j;
    }
  return -1;
}

void loop() {
  while (Serial.available()) {
    char c = Serial.read();
    if (c == '\n') { handleLine(buf); buf = ""; }
    else if (c != '\r') buf += c;
  }
  if (mode == MODE_STEP)
    for (int i = 0; i < MAX_MOTORS; i++)
      if (motors[i].used) motors[i].stepper->run();
}

void handleLine(String line) {
  line.trim();
  if (line.length() == 0) return;

  String p[9];
  int n = 0, start = 0, len = line.length();
  for (int i = 0; i <= len && n < 9; i++) {
    if (i == len || line[i] == ',') { p[n++] = line.substring(start, i); start = i + 1; }
  }
  String cmd = p[0];

  if (cmd == "ID?") {
    Serial.print("ID,"); Serial.print(DEVICE_ID);
    Serial.print(","); Serial.print(FW_VERSION);
    Serial.print(","); Serial.println(modeName());
    return;
  }
  if (cmd == "MODE" && n >= 2) {
    if (p[1] == "IO") { mode = MODE_IO; Serial.println("OK"); }
    else if (p[1] == "STEP") { mode = MODE_STEP; Serial.println("OK"); }
    else Serial.println("ERR,mode");
    return;
  }

  bool ioCmd   = (cmd == "AR" || cmd == "AW" || cmd == "DR" || cmd == "DW" || cmd == "SV");
  bool stepCmd = (cmd == "MV" || cmd == "POS" || cmd == "BUSY" || cmd == "ZERO");
  if (ioCmd   && mode != MODE_IO)   { Serial.println("ERR,mode"); return; }
  if (stepCmd && mode != MODE_STEP) { Serial.println("ERR,mode"); return; }

  if (cmd == "AR" && n >= 2) {
    int pin = p[1].toInt();
    int v = analogRead(pin);
    Serial.print("AR,"); Serial.print(pin); Serial.print(","); Serial.println(v);
  }
  else if (cmd == "AW" && n >= 3) {
    int pin = p[1].toInt(); int v = p[2].toInt();
    pinMode(pin, OUTPUT); analogWrite(pin, v);
    Serial.println("OK");
  }
  else if (cmd == "DR" && n >= 2) {
    int pin = p[1].toInt();
    pinMode(pin, INPUT);
    int v = digitalRead(pin);
    Serial.print("DR,"); Serial.print(pin); Serial.print(","); Serial.println(v);
  }
  else if (cmd == "DW" && n >= 3) {
    int pin = p[1].toInt(); int v = p[2].toInt();
    pinMode(pin, OUTPUT); digitalWrite(pin, v ? HIGH : LOW);
    Serial.println("OK");
  }
  else if (cmd == "SV" && n >= 3) {
    int pin = p[1].toInt(); int ang = p[2].toInt();
    if (pin >= 0 && pin < NUM_PINS) {
      if (!servoAttached[pin]) { servos[pin].attach(pin); servoAttached[pin] = true; }
      servos[pin].write(ang);
      Serial.println("OK");
    } else Serial.println("ERR,pin");
  }
  else if (cmd == "MV" && n >= 9) {
    int  dirPin  = p[1].toInt();
    int  stepPin = p[2].toInt();
    int  enPin   = p[3].toInt();
    int  dirVal  = p[4].toInt();
    long target  = p[5].toInt();
    long speed   = p[6].toInt();
    long accel   = p[7].toInt();
    int  enVal   = p[8].toInt();
    int idx = getMotor(stepPin, dirPin);
    if (idx < 0) { Serial.println("ERR,full"); return; }
    Motor &m = motors[idx];
    m.enPin = enPin;
    pinMode(enPin, OUTPUT);
    digitalWrite(enPin, enVal ? HIGH : LOW);
    m.stepper->setPinsInverted(dirVal == 0, false, false);
    if (speed < 1) speed = 1;
    if (accel < 1) accel = 1;
    m.stepper->setMaxSpeed((float)speed);
    m.stepper->setAcceleration((float)accel);
    m.stepper->moveTo(target);
    Serial.println("OK");
  }
  else if (cmd == "POS" && n >= 2) {
    int idx = findMotor(p[1].toInt());
    long pos = (idx >= 0) ? motors[idx].stepper->currentPosition() : 0;
    Serial.print("POS,"); Serial.print(p[1].toInt()); Serial.print(","); Serial.println(pos);
  }
  else if (cmd == "BUSY" && n >= 2) {
    int idx = findMotor(p[1].toInt());
    bool busy = (idx >= 0) ? (motors[idx].stepper->distanceToGo() != 0) : false;
    Serial.print("BUSY,"); Serial.print(p[1].toInt()); Serial.print(","); Serial.println(busy ? 1 : 0);
  }
  else if (cmd == "ZERO" && n >= 2) {
    int idx = findMotor(p[1].toInt());
    if (idx >= 0) motors[idx].stepper->setCurrentPosition(0);
    Serial.println("OK");
  }
  else Serial.println("ERR,cmd");
}