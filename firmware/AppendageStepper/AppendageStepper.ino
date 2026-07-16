// AppendageStepper v1.1 - AccelStepper-based, trapezoidal accel/decel, absolute positioning.
// Line protocol, non-blocking: AccelStepper.run() for every motor each loop.
//
//   ID?                                                                     -> ID,AppendageStepper,1.1
//   MV,<dirPin>,<stepPin>,<enPin>,<dirVal>,<target>,<speed>,<accel>,<enVal> -> OK
//        dirVal : DIR pin level for the increasing (+) direction (maps to setPinsInverted)
//        target : absolute target position in steps (boot = 0)
//        speed  : max speed, steps/s
//        accel  : acceleration, steps/s^2
//        enVal  : raw EN pin level (0|1), NOT inverted (driver-agnostic)
//   POS,<stepPin>   -> POS,<stepPin>,<current>
//   BUSY,<stepPin>  -> BUSY,<stepPin>,<0|1>      (1 = still moving)
//   ZERO,<stepPin>  -> OK                         (set current position = 0)
//
// STEP/DIR driven by AccelStepper (one cached instance per stepPin). EN handled raw.
// moveTo() re-plans every step, so mid-move retargeting (overshoot+return, decel+reverse)
// is handled by the library.

#include <AccelStepper.h>

const char* DEVICE_ID  = "AppendageStepper";
const char* FW_VERSION = "1.1";

const int MAX_MOTORS = 4;

struct Motor {
  bool          used;
  int           stepPin, dirPin, enPin;
  AccelStepper* stepper;
};

Motor motors[MAX_MOTORS];
String buf;

void setup() {
  Serial.begin(115200);
  buf.reserve(64);
}

int findMotor(int stepPin) {
  for (int i = 0; i < MAX_MOTORS; i++)
    if (motors[i].used && motors[i].stepPin == stepPin) return i;
  return -1;
}

// find or create the AccelStepper for (stepPin, dirPin)
int getMotor(int stepPin, int dirPin) {
  int i = findMotor(stepPin);
  if (i >= 0) {
    if (motors[i].dirPin != dirPin) {          // pins reassigned -> rebuild
      delete motors[i].stepper;
      motors[i].dirPin = dirPin;
      motors[i].stepper = new AccelStepper(AccelStepper::DRIVER, stepPin, dirPin);
    }
    return i;
  }
  for (int j = 0; j < MAX_MOTORS; j++)
    if (!motors[j].used) {
      motors[j].used    = true;
      motors[j].stepPin = stepPin;
      motors[j].dirPin  = dirPin;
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
    Serial.print(","); Serial.println(FW_VERSION);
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
    digitalWrite(enPin, enVal ? HIGH : LOW);              // EN raw, not inverted

    m.stepper->setPinsInverted(dirVal == 0, false, false); // dirVal = level for + dir

    if (speed < 1) speed = 1;
    if (accel < 1) accel = 1;
    m.stepper->setMaxSpeed((float)speed);
    m.stepper->setAcceleration((float)accel);
    m.stepper->moveTo(target);                             // absolute; re-plans if mid-move

    Serial.println("OK");
  }
  else if (cmd == "POS" && n >= 2) {
    int idx = findMotor(p[1].toInt());
    long pos = (idx >= 0) ? motors[idx].stepper->currentPosition() : 0;
    Serial.print("POS,"); Serial.print(p[1].toInt());
    Serial.print(","); Serial.println(pos);
  }
  else if (cmd == "BUSY" && n >= 2) {
    int idx = findMotor(p[1].toInt());
    bool busy = (idx >= 0) ? (motors[idx].stepper->distanceToGo() != 0) : false;
    Serial.print("BUSY,"); Serial.print(p[1].toInt());
    Serial.print(","); Serial.println(busy ? 1 : 0);
  }
  else if (cmd == "ZERO" && n >= 2) {
    int idx = findMotor(p[1].toInt());
    if (idx >= 0) motors[idx].stepper->setCurrentPosition(0);
    Serial.println("OK");
  }
  else {
    Serial.println("ERR,cmd");
  }
}