using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace P2_MIDDLE_WPF.Communications
{
    /// <summary>
    /// Control PCB Board TCP/IP 통신 클래스
    /// Protocol: Header(ITM) + LEN(2byte BE) + CMD + ITEM + DATA... + CRC
    /// </summary>
    public class ControlBoardComm : IDisposable
    {
        private TcpClient _client;
        private NetworkStream _stream;
        private readonly object _lock = new object();
        private readonly string _ip;
        private readonly int _port;
        private const int DEFAULT_TIMEOUT_MS = 5000;

        private static readonly byte[] HEADER = { 0x49, 0x54, 0x4D }; // 'I','T','M'
        private const byte CRC_XOR_KEY = 0x55;

        #region CMD 상수

        public const byte CMD_TESTER_INFO     = 0x00;
        public const byte CMD_TESTER_INIT     = 0x01;
        public const byte CMD_TEST_OPEN_SHORT = 0xA1;
        public const byte CMD_SWITCH_CONTROL  = 0xA2;
        public const byte CMD_TEST_PRESSURE   = 0xA3;
        public const byte CMD_TEST_COLOR      = 0xA4;
        public const byte CMD_TEST_LED_VOLT   = 0xA5;

        #endregion

        #region ITEM 상수

        public const byte ITEM_FIRMWARE_VERSION = 0x00;
        public const byte ITEM_TESTER_INIT      = 0x00;
        public const byte ITEM_OPEN_SHORT       = 0x00;
        public const byte ITEM_SWITCH_READ_ALL  = 0x00;
        public const byte ITEM_SWITCH_WRITE_ALL = 0x01;
        public const byte ITEM_PRESSURE         = 0x00;
        public const byte ITEM_COLOR            = 0x00;
        public const byte ITEM_LED_VOLTAGE      = 0x00;
        public const byte ITEM_DIODE_VOLTAGE    = 0x01;

        #endregion

        #region 결과 클래스

        public const byte RESULT_OPEN   = 0x01;
        public const byte RESULT_SHORT  = 0x02;
        public const byte RESULT_UNUSED = 0xFF;

        public class OpenShortResult
        {
            public byte   Connector { get; set; }
            public byte   PinNum    { get; set; }
            public byte[] Results   { get; set; }
        }

        #endregion

        public bool IsConnected => _client?.Connected ?? false;

        /// <summary>송신 패킷 로그 콜백 (전체 바이트 배열)</summary>
        public Action<byte[]> OnTx { get; set; }

        /// <summary>수신 패킷 로그 콜백 (전체 바이트 배열)</summary>
        public Action<byte[]> OnRx { get; set; }

        public ControlBoardComm(string ip, int port)
        {
            _ip   = ip;
            _port = port;
        }

        #region 연결 / 해제

        public bool Connect()
        {
            try
            {
                if (_client != null && _client.Connected) return true;
                _client = new TcpClient();
                var ar = _client.BeginConnect(_ip, _port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(DEFAULT_TIMEOUT_MS))
                {
                    _client.Close(); _client = null; return false;
                }
                _client.EndConnect(ar);
                _stream = _client.GetStream();
                _stream.ReadTimeout  = DEFAULT_TIMEOUT_MS;
                _stream.WriteTimeout = DEFAULT_TIMEOUT_MS;
                return true;
            }
            catch { _client = null; _stream = null; return false; }
        }

        public void Disconnect()
        {
            try { _stream?.Close(); _client?.Close(); }
            catch { }
            finally { _stream = null; _client = null; }
        }

        #endregion

        #region 패킷 빌드 / 파싱

        private byte[] BuildPacket(byte cmd, byte item, params byte[] data)
        {
            int payloadLen = 2 + (data?.Length ?? 0);
            byte[] packet = new byte[HEADER.Length + 2 + payloadLen + 1];
            int idx = 0;

            Array.Copy(HEADER, 0, packet, idx, HEADER.Length);
            idx += HEADER.Length;

            packet[idx++] = (byte)((payloadLen >> 8) & 0xFF);
            packet[idx++] = (byte)(payloadLen & 0xFF);
            packet[idx++] = cmd;
            packet[idx++] = item;

            if (data != null && data.Length > 0)
            {
                Array.Copy(data, 0, packet, idx, data.Length);
                idx += data.Length;
            }

            int sum = cmd + item;
            if (data != null)
                for (int i = 0; i < data.Length; i++) sum += data[i];
            packet[idx] = (byte)((sum & 0xFF) ^ CRC_XOR_KEY);

            return packet;
        }

        private byte[] SendAndReceive(byte cmd, byte item, byte[] data = null, int timeoutMs = DEFAULT_TIMEOUT_MS)
        {
            lock (_lock)
            {
                byte[] packet = BuildPacket(cmd, item, data);
                OnTx?.Invoke(packet);
                _stream.Write(packet, 0, packet.Length);
                _stream.Flush();
                return ReadResponse(cmd, item, timeoutMs);
            }
        }

        private byte[] ReadResponse(byte expectedCmd, byte expectedItem, int timeoutMs)
        {
            _stream.ReadTimeout = timeoutMs;
            DateTime deadline = DateTime.Now.AddMilliseconds(timeoutMs);

            int headerIdx = 0;
            while (DateTime.Now < deadline)
            {
                int b = _stream.ReadByte();
                if (b < 0) return null;
                if (b == HEADER[headerIdx]) { headerIdx++; if (headerIdx == HEADER.Length) break; }
                else headerIdx = (b == HEADER[0]) ? 1 : 0;
            }
            if (headerIdx != HEADER.Length) return null;

            int lenHigh   = _stream.ReadByte();
            int lenLow    = _stream.ReadByte();
            int payloadLen = (lenHigh << 8) | lenLow;
            if (payloadLen < 2) return null;

            byte[] payload = new byte[payloadLen];
            int read = 0;
            while (read < payloadLen && DateTime.Now < deadline)
            {
                int r = _stream.Read(payload, read, payloadLen - read);
                if (r <= 0) return null;
                read += r;
            }

            int crc = _stream.ReadByte();
            int sum = 0;
            for (int i = 0; i < payloadLen; i++) sum += payload[i];
            if (crc != (byte)((sum & 0xFF) ^ CRC_XOR_KEY)) return null;
            if (payload[0] != expectedCmd || payload[1] != expectedItem) return null;

            // 수신 전체 패킷 재구성하여 로그
            if (OnRx != null)
            {
                byte[] fullRx = new byte[HEADER.Length + 2 + payloadLen + 1];
                Array.Copy(HEADER, fullRx, HEADER.Length);
                fullRx[3] = (byte)((payloadLen >> 8) & 0xFF);
                fullRx[4] = (byte)(payloadLen & 0xFF);
                Array.Copy(payload, 0, fullRx, 5, payloadLen);
                fullRx[5 + payloadLen] = (byte)crc;
                OnRx.Invoke(fullRx);
            }

            byte[] respData = new byte[payloadLen - 2];
            if (respData.Length > 0)
                Array.Copy(payload, 2, respData, 0, respData.Length);
            return respData;
        }

        #endregion

        #region Open/Short 테스트 (CMD 0xA1)

        /// <summary>
        /// Open/Short 테스트
        /// </summary>
        /// <param name="connector">커넥터 번호 (1~3)</param>
        /// <param name="pinNum">테스트할 주 핀 번호</param>
        /// <param name="testPins">비교 핀 배열 (connector, pinNum 쌍). 최대 30개</param>
        /// <summary>
        /// PC→Tester: [main_CON][main_PIN][test_CON][test_PIN_1..30][0xFF×29]
        /// Tester→PC: [main_CON][main_PIN][test_CON][RESULT_1..30][0xFF×29]
        /// </summary>
        public OpenShortResult TestOpenShort(byte connector, byte pinNum, (byte con, byte pin)[] testPins)
        {
            // DATA = 2(main) + 1(shared test CON) + 30(test PINs) + 29(padding) = 62 bytes
            byte[] data = new byte[62];
            for (int i = 0; i < data.Length; i++) data[i] = 0xFF;

            data[0] = connector; // main CON
            data[1] = pinNum;    // main PIN

            if (testPins.Length > 0)
            {
                data[2] = testPins[0].con; // shared test CON (same for all test pins)
                for (int i = 0; i < testPins.Length && i < 30; i++)
                    data[3 + i] = testPins[i].pin; // individual test PIN numbers
            }

            byte[] resp = SendAndReceive(CMD_TEST_OPEN_SHORT, ITEM_OPEN_SHORT, data);
            if (resp == null) return null;

            // 응답: [main_CON][main_PIN][test_CON][RESULT_1..30]
            byte[] results = new byte[30];
            for (int i = 0; i < 30 && (3 + i) < resp.Length; i++)
                results[i] = resp[3 + i];

            return new OpenShortResult
            {
                Connector = resp.Length > 0 ? resp[0] : (byte)0,
                PinNum    = resp.Length > 1 ? resp[1] : (byte)0,
                Results   = results
            };
        }

        #endregion

        #region Tester 초기화 (CMD 0x01)

        public bool TesterInitialize()
        {
            byte[] resp = SendAndReceive(CMD_TESTER_INIT, ITEM_TESTER_INIT);
            return resp != null;
        }

        #endregion

        #region 스위치 제어 (CMD 0xA2)

        // PC→Tester: [CMD=0xA2][ITEM=0x00][DATA=릴레이번호]
        // DATA=0x00 → 릴레이 전체 초기화
        // DATA=N    → N번 릴레이 ON
        // Tester→PC: ACK (동일한 DATA 에코)

        /// <summary>모든 릴레이를 초기화(OFF)합니다.</summary>
        public bool SwitchInit()
        {
            byte[] resp = SendAndReceive(CMD_SWITCH_CONTROL, ITEM_SWITCH_READ_ALL, new byte[] { 0x00 });
            return resp != null;
        }

        /// <summary>특정 릴레이 번호를 ON합니다.</summary>
        public bool SwitchRelayOn(byte relayNum)
        {
            byte[] resp = SendAndReceive(CMD_SWITCH_CONTROL, ITEM_SWITCH_READ_ALL, new byte[] { relayNum });
            return resp != null;
        }

        /// <summary>
        /// SW 입력 문자열("2,3,5")을 파싱하여 릴레이를 초기화 후 순차적으로 ON합니다.
        /// </summary>
        public bool ApplySwitchInput(string swInput, Action<string> onError = null)
        {
            if (!SwitchInit())
            {
                onError?.Invoke("릴레이 초기화 실패");
                return false;
            }

            if (string.IsNullOrWhiteSpace(swInput)) return true;

            foreach (var part in swInput.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!byte.TryParse(part.Trim(), out byte num)) continue;
                if (!SwitchRelayOn(num))
                {
                    onError?.Invoke($"SWITCH {num} ON 실패");
                    return false;
                }
            }
            return true;
        }

        #endregion

        public void Dispose() => Disconnect();
    }
}
