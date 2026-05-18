# P2 MIDDLE WPF 개발 노트

> 작성일: 2026-05-18  
> 저장소: https://github.com/ocean334512-coder/20260518_MIDDLE_PBA_WPF.git

---

## 프로젝트 개요

- **플랫폼**: WPF (.NET Framework 4.7.2, C# 7.3, SDK-style csproj)
- **패턴**: Code-Behind (MVVM 미사용)
- **주요 패키지**: Newtonsoft.Json 13.0.4
- **통신**: Board = TCP/IP (`ControlBoardComm`), LCR = RS232 (`LcrMeterComm`)

---

## 파일 구조

```
P2_MIDDLE_WPF/
├── App.xaml / App.xaml.cs          # 앱 시작 시 AppState.LoadFromFile() 호출
├── AppState.cs                      # 전역 COM 설정 싱글턴
├── Communications/
│   ├── ControlBoardComm.cs          # Board TCP/IP 통신
│   └── LcrMeterComm.cs             # LCR Meter RS232 통신 (SCPI)
├── Models/
│   ├── OsTestRow.cs                 # O/S TEST 그리드 행 (RowTestState 포함)
│   ├── ConToConRow.cs               # CON TO CON 그리드 행
│   ├── SpecRow.cs                   # LCR TEST 그리드 행 (SwInput, LcrType, 측정값)
│   ├── RecipeData.cs                # JSON 레시피 직렬화 모델
│   ├── IpSettingItem.cs / SerialSettingItem.cs
│   └── TestResultRow.cs
├── TestSteps/
│   └── OpenShortTest.cs             # O/S 검사 실행 로직
└── Windows/
    ├── MainWindow.xaml(.cs)
    ├── ComSettingWindow.xaml(.cs)
    ├── SettingWindow.xaml(.cs)      # 핵심 설정창
    └── CommLogWindow.xaml(.cs)      # TX/RX 실시간 로그창
```

---

## 주요 구현 내용

### 1. Board 통신 프로토콜 (ControlBoardComm)

**패킷 구조**
```
[Header: I T M] [LEN High] [LEN Low] [CMD] [ITEM] [DATA...] [CRC]
CRC = (CMD + ITEM + DATA 합계) & 0xFF ^ 0x55
```

**CMD 상수**

| 상수 | 값 | 용도 |
|------|----|------|
| CMD_TESTER_INFO | 0x00 | 펌웨어 버전 |
| CMD_TESTER_INIT | 0x01 | 초기화 |
| CMD_TEST_OPEN_SHORT | 0xA1 | O/S 검사 |
| CMD_SWITCH_CONTROL | 0xA2 | 릴레이 스위치 제어 |
| CMD_TEST_PRESSURE | 0xA3 | 압력 센서 |
| CMD_TEST_LED_VOLT | 0xA5 | LED 전압 |

---

### 2. OPEN/SHORT 검사 프로토콜 (CMD=0xA1)

**송신 DATA (62 bytes)**
```
[main_CON][main_PIN][shared_test_CON][test_PIN_1..30][0xFF×29]
```

- `data[0]` = main CON (1~3)
- `data[1]` = main PIN
- `data[2]` = test CON (단일 공유값)
- `data[3~32]` = test PIN 번호들 (최대 30개)
- 나머지 = 0xFF 패딩

**수신 결과 파싱**
```csharp
results[i] = resp[3 + i]  // i번째 test pin 결과
// RESULT_OPEN   = 0x01 → OPEN 검사 PASS
// RESULT_SHORT  = 0x02 → SHORT 검사 PASS
// RESULT_UNUSED = 0xFF → 미사용
```

**SettingWindow 행 구조 (OsTestRow)**

| 컬럼 | 내용 |
|------|------|
| Check | 검사 여부 체크박스 |
| Num | 핀 번호 (자동 생성) |
| Short Pin | SHORT 검사 대상 핀 (예: `1,2,3`) |
| Open Pin | OPEN 검사 대상 핀 (예: `5,6,7`) |

---

### 3. 스위치 제어 프로토콜 (CMD=0xA2)

```
PC→Tester: [CMD=0xA2][ITEM=0x00][DATA=릴레이번호]
Tester→PC: ACK (DATA 에코)
DATA=0x00 → 릴레이 전체 초기화
DATA=N    → N번 릴레이 ON
```

**사용 예시 (SettingWindow SW 입력)**
```
SW 입력: "2,3"
  ① SwitchInit()      → DATA=0x00 (전체 OFF)
  ② SwitchRelayOn(2)  → DATA=0x02
  ③ SwitchRelayOn(3)  → DATA=0x03
```

---

### 4. LCR Meter 통신 (LcrMeterComm, SCPI 프로토콜)

**기기**: GW Instek LCR-6100, RS232, 115200 baud

**측정 흐름**
```
① TRIG:SOUR BUS  (트리거 BUS 모드 설정)
② FUNC {mode}    (측정 모드 설정)
③ *TRG           (측정 실행 + 결과 수신)
```

**TYPE별 모드 및 단위**

| TYPE | SCPI 모드 | 응답 형식 | 단위 |
|------|-----------|-----------|------|
| R | DCR | `+value,rangeStatus,judgment` | Ω |
| C | Cp-D | `+cap,+D,rangeStatus,auxJudge,judgment` | F → nF 변환 |
| L | Ls-D | `+ls,+D,rangeStatus,judgment` | H |

---

### 5. SettingWindow 구성

#### O/S TEST 패널 (CON1 / CON2 / CON3)
- COUNT 입력 → SET 버튼으로 행 자동 생성
- OPEN/SHORT 체크박스 선택
- TEST 버튼 → 순차 검사 → 행별 색상 표시
  - **연두색**: PASS
  - **연빨간색**: FAIL
  - 흰색: 미검사

#### CON TO CON 패널
- 직접 입력: Main CON / Main PIN / Test CON / Test Pins
- `+ ADD` / `- DEL` 버튼으로 행 추가/삭제
- OPEN / SHORT 체크박스 + TEST 버튼
- 행별 PASS/FAIL 색상 표시

#### PRESSURE 패널 (별도 분리)
- I2C 센서 ID 검사
- TEST 버튼 + PASS/FAIL 표시
- **⚠ 프로토콜 미구현 (TODO)**

#### LCR TEST 패널 (구 SPEC)

| 컬럼 | 설명 |
|------|------|
| No, TEST, ITEM | 읽기 전용 |
| SW | 릴레이 스위치 번호 (예: `1,3,5`) |
| TYPE | R / L / C 드롭다운 |
| SETTING / MIN / MAX | 편집 가능 |
| TEST | 행별 개별 테스트 버튼 |
| 결과 | PASS(초록) / FAIL(빨강) / -(회색) |
| 측정값 | LCR 실측값 표시 |

**LCR 기본 항목 및 TYPE**

| No | TEST | ITEM | TYPE |
|----|------|------|------|
| 1~4 | R202~R205 | Ω | R |
| 5~6 | R207, RT201 | Ω | R |
| 7~10 | C203~C208 | nF/uF | C |
| 11 | L201 | Ω | L |
| 12~13 | D201, D202 | V | R |

---

### 6. 설정 파일 (JSON)

**COM 설정**: `ComSettings.json` (앱 실행 디렉터리)
```json
{
  "IpItems": [
    { "No": 1, "Enable": true, "Board": "Board1", "IpAddress": "192.168.0.10", "Port": "5000" }
  ],
  "SerialItems": [
    { "No": 1, "Enable": true, "DeviceName": "LCR", "CommPort": "COM3", "Baudrate": "115200" },
    { "No": 2, "Enable": true, "DeviceName": "JIG", "CommPort": "COM4", "Baudrate": "9600" }
  ]
}
```

**레시피**: `RecipeSettings.json` (저장 다이얼로그로 경로 지정)
- O/S TEST 행 데이터 (Con1Rows, Con2Rows, Con3Rows)
- CON TO CON 행 데이터 (ConToConRows)
- LCR TEST 행 데이터 (SpecRows: SwInput, LcrType, Setting, Min, Max)
- 체크박스 상태 (McOpen, McShort, TcOpen ... CtcOpen, CtcShort)

---

### 7. AppState (전역 싱글턴)

```csharp
AppState.GetFirstEnabledBoard()  // → (Ip, Port)? — Board TCP 접속 정보
AppState.GetLcrSerial()          // → SerialSettingItem — LCR 시리얼 설정
AppState.GetJigSerial()          // → SerialSettingItem — JIG 시리얼 설정
AppState.UpdateComSettings(...)  // COM 설정 업데이트 + JSON 저장
AppState.LoadFromFile()          // 앱 시작 시 JSON 로드
```

---

### 8. CommLogWindow (TX/RX 실시간 로그)

- 싱글턴 (`CommLogWindow.Instance`)
- 닫기 버튼 → 숨김 (싱글턴 유지)
- `AddTx(byte[])` → 청록색, `AddRx(byte[])` → 녹색, `AddError(string)` → 빨간색
- `FormatHex(byte[])` → `"49 54 4D 00 40 A1 00 ..."` 형식
- 스레드 안전 (`Dispatcher.BeginInvoke`)

---

## 미구현 / TODO

| 항목 | 위치 | 내용 |
|------|------|------|
| PRESSURE 검사 | `BtnPressureTest_Click` | I2C 센서 ID 읽기 프로토콜 미정 |
| LCR 측정 단위 변환 | `RunLcrRowTest` | C 측정 시 nF 단위 변환 검증 필요 |
| MainWindow START/STOP | `MainWindow.xaml.cs` | 실제 검사 시퀀스 연결 필요 |
| JIG 통신 | `JigComm.cs` | JIG 제어 프로토콜 미구현 |

---

## 빌드 주의사항

- **C# 7.3** 타겟: `using var`, target-typed `new()`, ternary `?:` 등 C# 8+ 문법 사용 불가
- 빌드 전 **Visual Studio에서 앱 종료** 필요 (`.exe` 파일 잠금 오류 방지)
- 기존 `RecipeSettings.xml` 파일이 있으면 삭제 후 실행 (JSON 불일치로 null 역직렬화)
