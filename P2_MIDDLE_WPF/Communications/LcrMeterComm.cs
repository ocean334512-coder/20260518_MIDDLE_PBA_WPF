using System;
using System.Globalization;
using System.IO.Ports;
using System.Threading;

namespace P2_MIDDLE_WPF.Communications
{
    /// <summary>
    /// GW Instek LCR-6100 RS232 통신 클래스 (SCPI 텍스트 프로토콜)
    /// </summary>
    public class LcrMeterComm : IDisposable
    {
        private SerialPort _serial;
        private readonly object _lock = new object();

        private const int    DEFAULT_TIMEOUT_MS = 5000;
        private const string TERMINATOR         = "\n";

        #region 측정 모드 상수

        public const string MODE_DCR  = "DCR";   // 저항 (Ω)
        public const string MODE_CP_D = "Cp-D";  // 커패시턴스 (F)
        public const string MODE_LS_D = "Ls-D";  // 인덕턴스 (H)

        #endregion

        #region 측정 결과 클래스

        public class DcrResult
        {
            public double Resistance  { get; set; }
            public string RangeStatus { get; set; }
            public string Judgment    { get; set; }
            public string RawResponse { get; set; }
        }

        public class CpDResult
        {
            public double Capacitance       { get; set; }
            public double DissipationFactor { get; set; }
            public string RangeStatus       { get; set; }
            public string AuxJudgment       { get; set; }
            public string Judgment          { get; set; }
            public string RawResponse       { get; set; }

            public double CapacitancePF => Capacitance * 1e12;
            public double CapacitanceNF => Capacitance * 1e9;
            public double CapacitanceUF => Capacitance * 1e6;
        }

        public class LsDResult
        {
            public double Inductance        { get; set; }
            public double DissipationFactor { get; set; }
            public string RangeStatus       { get; set; }
            public string Judgment          { get; set; }
            public string RawResponse       { get; set; }

            public double InductanceUH => Inductance * 1e6;
            public double InductanceMH => Inductance * 1e3;
        }

        #endregion

        public bool IsConnected => _serial?.IsOpen ?? false;

        public LcrMeterComm(string portName, int baudRate = 115200)
        {
            _serial = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One)
            {
                ReadTimeout  = DEFAULT_TIMEOUT_MS,
                WriteTimeout = DEFAULT_TIMEOUT_MS,
                NewLine      = "\n"
            };
        }

        #region 연결 / 해제

        public bool Connect()
        {
            try
            {
                if (_serial.IsOpen) return true;
                _serial.Open();
                _serial.DiscardInBuffer();
                _serial.DiscardOutBuffer();
                return true;
            }
            catch { return false; }
        }

        public void Disconnect()
        {
            try { if (_serial != null && _serial.IsOpen) _serial.Close(); }
            catch { }
        }

        #endregion

        #region 기본 송수신

        private void SendCommand(string command)
        {
            lock (_lock)
            {
                _serial.DiscardInBuffer();
                _serial.Write(command + TERMINATOR);
                Thread.Sleep(50);
            }
        }

        private string SendQuery(string command)
        {
            lock (_lock)
            {
                _serial.DiscardInBuffer();
                _serial.Write(command + TERMINATOR);
                try   { return _serial.ReadLine().Trim(); }
                catch (TimeoutException) { return null; }
            }
        }

        #endregion

        #region 기기 정보

        /// <summary>기기 ID 조회 (*IDN?)</summary>
        public string GetIdentification() => SendQuery("*IDN?");

        #endregion

        #region 주파수 설정

        public void SetFrequency(double frequencyHz)
            => SendCommand($"FREQ {frequencyHz.ToString(CultureInfo.InvariantCulture)}");

        public double? GetFrequency()
        {
            string resp = SendQuery("FREQ?");
            return resp != null && double.TryParse(resp, NumberStyles.Float,
                CultureInfo.InvariantCulture, out double freq) ? (double?)freq : null;
        }

        #endregion

        #region 측정 모드 설정

        public void SetFunction(string mode) => SendCommand($"FUNC {mode}");
        public string GetFunction()           => SendQuery("FUNC?");

        public void SetModeDCR() => SetFunction(MODE_DCR);
        public void SetModeCpD() => SetFunction(MODE_CP_D);
        public void SetModeLsD() => SetFunction(MODE_LS_D);

        #endregion

        #region 트리거

        public void SetTriggerSourceBus() => SendCommand("TRIG:SOUR BUS");
        public string GetTriggerSource()  => SendQuery("TRIG:SOUR?");

        #endregion

        #region 측정 실행

        /// <summary>DCR (저항) 측정. 응답: "+value,rangeStatus,judgment"</summary>
        public DcrResult MeasureDCR()
        {
            string resp = SendQuery("*TRG");
            if (string.IsNullOrEmpty(resp)) return null;
            try
            {
                string[] p = resp.Split(',');
                if (p.Length < 3) return null;
                double.TryParse(p[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double r);
                return new DcrResult
                {
                    Resistance  = r,
                    RangeStatus = p[1].Trim(),
                    Judgment    = p[2].Trim(),
                    RawResponse = resp
                };
            }
            catch { return null; }
        }

        /// <summary>Cp-D (커패시턴스) 측정. 응답: "+cap,+D,rangeStatus,auxJudge,judgment"</summary>
        public CpDResult MeasureCpD()
        {
            string resp = SendQuery("*TRG");
            if (string.IsNullOrEmpty(resp)) return null;
            try
            {
                string[] p = resp.Split(',');
                if (p.Length < 5) return null;
                double.TryParse(p[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double cap);
                double.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double d);
                return new CpDResult
                {
                    Capacitance       = cap,
                    DissipationFactor = d,
                    RangeStatus       = p[2].Trim(),
                    AuxJudgment       = p[3].Trim(),
                    Judgment          = p[4].Trim(),
                    RawResponse       = resp
                };
            }
            catch { return null; }
        }

        /// <summary>Ls-D (인덕턴스) 측정. 응답: "+ls,+D,rangeStatus,judgment"</summary>
        public LsDResult MeasureLsD()
        {
            string resp = SendQuery("*TRG");
            if (string.IsNullOrEmpty(resp)) return null;
            try
            {
                string[] p = resp.Split(',');
                if (p.Length < 4) return null;
                double.TryParse(p[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double ls);
                double.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double d);
                return new LsDResult
                {
                    Inductance        = ls,
                    DissipationFactor = d,
                    RangeStatus       = p[2].Trim(),
                    Judgment          = p[3].Trim(),
                    RawResponse       = resp
                };
            }
            catch { return null; }
        }

        #endregion

        #region 편의 메서드 (모드 변경 + 측정)

        public DcrResult MeasureResistance(double? frequencyHz = null)
        {
            SetModeDCR();
            if (frequencyHz.HasValue) SetFrequency(frequencyHz.Value);
            Thread.Sleep(100);
            return MeasureDCR();
        }

        public CpDResult MeasureCapacitance(double? frequencyHz = null)
        {
            SetModeCpD();
            if (frequencyHz.HasValue) SetFrequency(frequencyHz.Value);
            Thread.Sleep(100);
            return MeasureCpD();
        }

        public LsDResult MeasureInductance(double? frequencyHz = null)
        {
            SetModeLsD();
            if (frequencyHz.HasValue) SetFrequency(frequencyHz.Value);
            Thread.Sleep(100);
            return MeasureLsD();
        }

        #endregion

        #region 초기화

        public bool Initialize()
        {
            try
            {
                SetTriggerSourceBus();
                string src = GetTriggerSource();
                return src != null && src.Contains("BUS");
            }
            catch { return false; }
        }

        #endregion

        public void Dispose()
        {
            Disconnect();
            if (_serial != null) { _serial.Dispose(); _serial = null; }
        }
    }
}
