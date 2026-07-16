// AppendageArduino - unified firmware for the Arduino GH plugin
// Line-based ASCII protocol. Every command ends with '\n', reply is one line.
//
//   ID?          -> ID,AppendageArduino,1.0     (WHOAMI / self-identify)
//   AR,<pin>     -> AR,<pin>,<0-1023>            (analogRead)
//   AW,<pin>,<v> -> OK                           (analogWrite / PWM 0-255)
//   DR,<pin>     -> DR,<pin>,<0|1>               (digitalRead)
//   DW,<pin>,<v> -> OK                           (digitalWrite)
//   SV,<pin>,<a> -> OK                           (servo write, 0-180)
//
// Non-blocking: loop() never blocks. Serial is read char-by-char into a buffer
// until '\n', so nothing stalls (no parseInt/readString/delay).

#include <Servo.h>

const char* DEVICE_ID  = "AppendageArduino";
const char* FW_VERSION = "1.0";

Servo servos[14];          // index by pin number (2..13 usable)
bool  servoAttached[14];

String buf;

void setup() {
  Serial.begin(115200);
  buf.reserve(32);
}

void loop() {
  while (Serial.available()) {
    char c = Serial.read();
    if (c == '\n') {
      handleLine(buf);
      buf = "";
    } else if (c != '\r') {
      buf += c;
    }
  }
  // other non-blocking work (steppers etc.) would go here later
}

void handleLine(String line) {
  line.trim();
  if (line.length() == 0) return;

  // split into up to 4 comma-separated tokens
  String parts[4];
  int n = 0;
  int start = 0;
  int len = line.length();
  for (int i = 0; i <= len && n < 4; i++) {
    if (i == len || line[i] == ',') {
      parts[n++] = line.substring(start, i);
      start = i + 1;
    }
  }

  String cmd = parts[0];

  if (cmd == "ID?") {
    Serial.print("ID,");
    Serial.print(DEVICE_ID);
    Serial.print(",");
    Serial.println(FW_VERSION);
  }
  else if (cmd == "AR" && n >= 2) {
    int pin = parts[1].toInt();
    int v = analogRead(pin);
    Serial.print("AR,"); Serial.print(pin);
    Serial.print(","); Serial.println(v);
  }
  else if (cmd == "AW" && n >= 3) {
    int pin = parts[1].toInt();
    int v = parts[2].toInt();
    pinMode(pin, OUTPUT);
    analogWrite(pin, v);
    Serial.println("OK");
  }
  else if (cmd == "DR" && n >= 2) {
    int pin = parts[1].toInt();
    pinMode(pin, INPUT);
    int v = digitalRead(pin);
    Serial.print("DR,"); Serial.print(pin);
    Serial.print(","); Serial.println(v);
  }
  else if (cmd == "DW" && n >= 3) {
    int pin = parts[1].toInt();
    int v = parts[2].toInt();
    pinMode(pin, OUTPUT);
    digitalWrite(pin, v ? HIGH : LOW);
    Serial.println("OK");
  }
  else if (cmd == "SV" && n >= 3) {
    int pin = parts[1].toInt();
    int ang = parts[2].toInt();
    if (pin >= 2 && pin <= 13) {
      if (!servoAttached[pin]) { servos[pin].attach(pin); servoAttached[pin] = true; }
      servos[pin].write(ang);
      Serial.println("OK");
    } else {
      Serial.println("ERR,pin");
    }
  }
  else {
    Serial.println("ERR,cmd");
  }
}