using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Controls;
using Microsoft.Win32;
using Newtonsoft.Json;
using P2_MIDDLE_WPF.Models;

namespace P2_MIDDLE_WPF.Windows
{
    public partial class MainWindow : Window
    {
        private readonly ObservableCollection<TestResultRow> _rows = new ObservableCollection<TestResultRow>();
        private int _goodCount;
        private int _ngCount;
        private bool _isRunning;
        private bool _logVisible = true;
        private RecipeSettingsData _currentRecipe;

        public MainWindow()
        {
            InitializeComponent();
            dgResult.ItemsSource = _rows;
            AddLog("시스템 초기화 완료.");
        }

        // ---------- Toolbar ----------
        private void BtnCom_Click(object sender, RoutedEventArgs e)
        {
            var win = new ComSettingWindow { Owner = this };
            win.ShowDialog();
        }

        private void BtnSetting_Click(object sender, RoutedEventArgs e)
        {
            var win = new SettingWindow { Owner = this };
            win.ShowDialog();
        }

        // ---------- Recipe ----------
        private void BtnSelectRecipe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "레시피 파일 선택",
                Filter = "Recipe JSON (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "json"
            };

            if (dlg.ShowDialog(this) != true) return;

            try
            {
                string json = File.ReadAllText(dlg.FileName);
                _currentRecipe = JsonConvert.DeserializeObject<RecipeSettingsData>(json);

                lblRecipePath.Text = dlg.FileName;
                lblRecipePath.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x55, 0x77));
                AddLog($"레시피 로드 완료: {Path.GetFileName(dlg.FileName)}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"레시피 로드 실패: {ex.Message}", "오류",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                AddLogError($"레시피 로드 실패: {ex.Message}");
            }
        }

        // ---------- Start / Stop ----------
        private void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            if (_isRunning) return;
            _isRunning = true;
            _goodCount = 0;
            _ngCount = 0;
            _rows.Clear();
            UpdateCounts();
            SetStatus("TESTING", "#4A8FC4");
            SetResult("STAND  BY", "#6E9DC4");
            btnStart.IsEnabled = false;
            btnStop.IsEnabled = true;
            AddLog("테스트 시작.");
        }

        private void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            if (!_isRunning) return;
            _isRunning = false;
            SetStatus("STAND BY", "#6E9DC4");
            btnStart.IsEnabled = true;
            btnStop.IsEnabled = false;
            AddLog("테스트 중지.");
        }

        // ---------- Log ----------
        private void BtnLogShow_Click(object sender, RoutedEventArgs e)
        {
            _logVisible = !_logVisible;
            borderLog.Visibility = _logVisible ? Visibility.Visible : Visibility.Collapsed;
            btnLogShow.Content = _logVisible ? "LOG HIDE" : "LOG SHOW";
        }

        private void BtnLogClear_Click(object sender, RoutedEventArgs e)
        {
            rtbLog.Document.Blocks.Clear();
        }

        // ---------- Scroll sync for merged header ----------
        private void DgResult_Loaded(object sender, RoutedEventArgs e)
        {
            var sv = FindScrollViewer(dgResult);
            if (sv != null)
                sv.ScrollChanged += (s, args) =>
                {
                    if (args.HorizontalChange != 0)
                        headerTranslate.X = -args.HorizontalOffset;
                };
        }

        private static ScrollViewer FindScrollViewer(DependencyObject root)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is ScrollViewer sv) return sv;
                var r = FindScrollViewer(child);
                if (r != null) return r;
            }
            return null;
        }

        // ---------- Public helpers (called by test runner) ----------
        public void AddLog(string message)
        {
            var para = new Paragraph(new Run($"[{DateTime.Now:HH:mm:ss}] {message}"))
            {
                Margin = new Thickness(0),
                Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0xCC, 0xDD))
            };
            rtbLog.Document.Blocks.Add(para);
            rtbLog.ScrollToEnd();
        }

        public void AddLogError(string message)
        {
            var para = new Paragraph(new Run($"[{DateTime.Now:HH:mm:ss}] {message}"))
            {
                Margin = new Thickness(0),
                Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x88, 0x88))
            };
            rtbLog.Document.Blocks.Add(para);
            rtbLog.ScrollToEnd();
        }

        public void AddRow(TestResultRow row)
        {
            _rows.Add(row);
            if (row.Result == "OK")   _goodCount++;
            if (row.Result == "FAIL") _ngCount++;
            UpdateCounts();
        }

        public void SetFinalResult(bool pass)
        {
            if (pass)
            {
                SetResult("PASS", "#3DAA6E");
                SetStatus("PASS", "#3DAA6E");
            }
            else
            {
                SetResult("FAIL", "#CC4444");
                SetStatus("FAIL", "#CC4444");
            }
            _isRunning = false;
            btnStart.IsEnabled = true;
            btnStop.IsEnabled = false;
        }

        // ---------- Internal helpers ----------
        private void SetResult(string text, string hexColor)
        {
            lblResult.Text = text;
            borderResult.Background = (SolidColorBrush)new BrushConverter().ConvertFrom(hexColor);
        }

        private void SetStatus(string text, string hexColor)
        {
            lblStatus.Text = text;
            borderStatus.Background = (SolidColorBrush)new BrushConverter().ConvertFrom(hexColor);
        }

        private void UpdateCounts()
        {
            int total = _goodCount + _ngCount;
            lblGoodCount.Text = _goodCount.ToString();
            lblNgCount.Text   = _ngCount.ToString();
            lblGoodRate.Text  = total > 0 ? $"{(double)_goodCount / total * 100:F2}%" : "0.00%";
            lblNgRate.Text    = total > 0 ? $"{(double)_ngCount   / total * 100:F2}%" : "0.00%";
        }
    }
}
