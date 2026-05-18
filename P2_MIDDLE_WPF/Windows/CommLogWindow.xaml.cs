using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace P2_MIDDLE_WPF.Windows
{
    public partial class CommLogWindow : Window
    {
        private static CommLogWindow _instance;
        private bool _paused;

        // 싱글턴 인스턴스 반환 (닫혀 있으면 새로 생성)
        public static CommLogWindow Instance
        {
            get
            {
                if (_instance == null || !_instance.IsLoaded)
                    _instance = new CommLogWindow();
                return _instance;
            }
        }

        public static void ShowInstance()
        {
            Instance.Show();
            Instance.Activate();
        }

        public CommLogWindow()
        {
            InitializeComponent();
        }

        // ─── 외부 호출 메서드 (스레드 안전) ───────────────────────────────

        public void AddTx(byte[] packet)
        {
            if (_paused) return;
            string hex = FormatHex(packet);
            Dispatcher.BeginInvoke(new Action(() =>
            {
                AppendLine($"[{Now}] TX → {hex}", Color.FromRgb(0x4A, 0xCF, 0xCF));
            }));
        }

        public void AddRx(byte[] packet)
        {
            if (_paused) return;
            string hex = FormatHex(packet);
            Dispatcher.BeginInvoke(new Action(() =>
            {
                AppendLine($"[{Now}] RX ← {hex}", Color.FromRgb(0x4A, 0xCF, 0x88));
            }));
        }

        public void AddError(string message)
        {
            if (_paused) return;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                AppendLine($"[{Now}] ERR  {message}", Color.FromRgb(0xCF, 0x4A, 0x4A));
            }));
        }

        // ─── UI 이벤트 ─────────────────────────────────────────────────────

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            rtbLog.Document.Blocks.Clear();
        }

        private void BtnPause_Click(object sender, RoutedEventArgs e)
        {
            _paused = !_paused;
            btnPause.Content = _paused ? "▶ 재개" : "■ 일시정지";
            btnPause.Background = _paused
                ? new SolidColorBrush(Color.FromRgb(0x80, 0x60, 0x20))
                : new SolidColorBrush(Color.FromRgb(0x4A, 0x6F, 0xA5));
        }

        private void ChkTopmost_Changed(object sender, RoutedEventArgs e)
        {
            Topmost = chkTopmost.IsChecked == true;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // 닫기 대신 숨기기 (싱글턴 유지)
            e.Cancel = true;
            Hide();
        }

        // ─── 내부 헬퍼 ─────────────────────────────────────────────────────

        private void AppendLine(string text, Color color)
        {
            var para = new Paragraph(new Run(text))
            {
                Margin    = new Thickness(0),
                Foreground = new SolidColorBrush(color)
            };
            rtbLog.Document.Blocks.Add(para);
            rtbLog.ScrollToEnd();
        }

        private static string FormatHex(byte[] data)
        {
            if (data == null || data.Length == 0) return "(empty)";
            return BitConverter.ToString(data).Replace('-', ' ');
        }

        private static string Now => DateTime.Now.ToString("HH:mm:ss.fff");
    }
}
