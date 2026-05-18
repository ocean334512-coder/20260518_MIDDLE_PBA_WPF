using System;
using System.Collections.Generic;
using System.Linq;
using P2_MIDDLE_WPF.Communications;
using P2_MIDDLE_WPF.Models;

namespace P2_MIDDLE_WPF.TestSteps
{
    public enum OpenShortMode { Open, Short }

    public class PinTestInfo
    {
        public byte Connector { get; set; }
        public byte PinNum    { get; set; }
        public List<TestPin> TestPins { get; set; } = new List<TestPin>();
    }

    public class TestPin
    {
        public byte Connector { get; set; }
        public byte PinNum    { get; set; }
    }

    public class PinTestResult
    {
        public byte   Connector     { get; set; }
        public byte   PinNum        { get; set; }
        public bool   Pass          { get; set; }
        public string ErrorMessage  { get; set; }
    }

    /// <summary>
    /// OPEN / SHORT 검사
    /// GridRowData(Check, Num, ShortPin, OpenPin)에서 핀 정보를 읽어 ControlBoardComm으로 전송 → 판정
    /// OPEN 판정: 응답 0x01 = PASS / SHORT 판정: 응답 0x02 = PASS
    /// </summary>
    public class OpenShortTest
    {
        private readonly ControlBoardComm _board;
        private readonly List<PinTestInfo> _pinTests;
        private readonly OpenShortMode _mode;
        private readonly Action<string> _logTx;
        private readonly Action<string> _logRx;

        public string Name { get; }
        public List<PinTestResult> DetailResults { get; private set; } = new List<PinTestResult>();

        public OpenShortTest(string name, ControlBoardComm board, OpenShortMode mode,
            List<PinTestInfo> pinTests,
            Action<string> logTx = null, Action<string> logRx = null)
        {
            Name      = name;
            _board    = board;
            _mode     = mode;
            _pinTests = pinTests;
            _logTx    = logTx;
            _logRx    = logRx;
        }

        public (bool Pass, string ErrorMessage) Execute()
        {
            try
            {
                DetailResults.Clear();
                byte expectedResult = (_mode == OpenShortMode.Open)
                    ? ControlBoardComm.RESULT_OPEN
                    : ControlBoardComm.RESULT_SHORT;
                string modeStr = (_mode == OpenShortMode.Open) ? "OPEN" : "SHORT";
                bool allPass = true;
                var failMessages = new List<string>();

                foreach (var pinTest in _pinTests)
                {
                    var testPins = pinTest.TestPins
                        .Select(p => (p.Connector, p.PinNum))
                        .ToArray();

                    _logTx?.Invoke($"{modeStr} CON{pinTest.Connector} PIN{pinTest.PinNum} → {testPins.Length}핀");

                    var result = _board.TestOpenShort(pinTest.Connector, pinTest.PinNum, testPins);

                    if (result == null)
                    {
                        allPass = false;
                        string msg = $"CON{pinTest.Connector} PIN{pinTest.PinNum}: 응답 없음";
                        failMessages.Add(msg);
                        DetailResults.Add(new PinTestResult
                        {
                            Connector    = pinTest.Connector,
                            PinNum       = pinTest.PinNum,
                            Pass         = false,
                            ErrorMessage = "응답 없음"
                        });
                        continue;
                    }

                    var pinFails = new List<string>();
                    for (int i = 0; i < testPins.Length; i++)
                    {
                        byte actual  = result.Results[i];
                        bool pinPass = (actual == expectedResult);

                        if (!pinPass)
                        {
                            string actualStr = actual == ControlBoardComm.RESULT_OPEN   ? "OPEN"   :
                                               actual == ControlBoardComm.RESULT_SHORT  ? "SHORT"  :
                                               actual == ControlBoardComm.RESULT_UNUSED ? "UNUSED" :
                                               $"0x{actual:X2}";
                            pinFails.Add($"CON{testPins[i].Item1} PIN{testPins[i].Item2}={actualStr}");
                        }
                    }

                    bool rowPass = pinFails.Count == 0;
                    _logRx?.Invoke($"CON{pinTest.Connector} PIN{pinTest.PinNum}: {(rowPass ? "PASS" : "FAIL: " + string.Join(", ", pinFails))}");

                    DetailResults.Add(new PinTestResult
                    {
                        Connector    = pinTest.Connector,
                        PinNum       = pinTest.PinNum,
                        Pass         = rowPass,
                        ErrorMessage = rowPass ? null : string.Join("; ", pinFails)
                    });

                    if (!rowPass) { allPass = false; failMessages.AddRange(pinFails); }
                }

                if (allPass)
                    return (true, null);

                string errSummary = $"{failMessages.Count}핀 NG: {string.Join(", ", failMessages.Take(5))}"
                    + (failMessages.Count > 5 ? $" ...외 {failMessages.Count - 5}건" : "");
                return (false, errSummary);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// GridRowData 리스트를 PinTestInfo 리스트로 변환합니다.
        /// </summary>
        /// <param name="conNumber">커넥터 번호 (1=MAIN, 2=TOP, 3=CARTRIDGE)</param>
        /// <param name="gridRows">DataGrid 행 데이터</param>
        /// <param name="mode">OPEN이면 OpenPin, SHORT이면 ShortPin 컬럼 사용</param>
        public static List<PinTestInfo> BuildPinTestList(byte conNumber, List<GridRowData> gridRows, OpenShortMode mode)
        {
            var result = new List<PinTestInfo>();
            if (gridRows == null) return result;

            foreach (var row in gridRows)
            {
                if (!row.Check) continue;
                if (!byte.TryParse(row.Num, out byte mainPin)) continue;

                string pinStr = (mode == OpenShortMode.Open) ? row.OpenPin : row.ShortPin;
                if (string.IsNullOrWhiteSpace(pinStr)) continue;

                var testPins = ParseTestPins(conNumber, pinStr);
                if (testPins.Count == 0) continue;

                result.Add(new PinTestInfo
                {
                    Connector = conNumber,
                    PinNum    = mainPin,
                    TestPins  = testPins
                });
            }

            return result;
        }

        private static List<TestPin> ParseTestPins(byte conNumber, string pinStr)
        {
            var pins = new List<TestPin>();
            foreach (var part in pinStr.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (byte.TryParse(part.Trim(), out byte pin))
                    pins.Add(new TestPin { Connector = conNumber, PinNum = pin });
            }
            return pins;
        }
    }
}
