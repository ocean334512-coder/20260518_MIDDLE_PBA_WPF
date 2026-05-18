using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using Newtonsoft.Json;
using P2_MIDDLE_WPF.Communications;
using P2_MIDDLE_WPF.Models;
using P2_MIDDLE_WPF.TestSteps;

namespace P2_MIDDLE_WPF.Windows
{
    public partial class SettingWindow : Window
    {
        private readonly ObservableCollection<OsTestRow>    _con1Rows     = new ObservableCollection<OsTestRow>();
        private readonly ObservableCollection<OsTestRow>    _con2Rows     = new ObservableCollection<OsTestRow>();
        private readonly ObservableCollection<OsTestRow>    _con3Rows     = new ObservableCollection<OsTestRow>();
        private readonly ObservableCollection<SpecRow>      _specRows     = new ObservableCollection<SpecRow>();
        private readonly ObservableCollection<ConToConRow>  _conToConRows = new ObservableCollection<ConToConRow>();

        private bool _pressureUse;

        public SettingWindow()
        {
            InitializeComponent();

            dgCon1.ItemsSource     = _con1Rows;
            dgCon2.ItemsSource     = _con2Rows;
            dgCon3.ItemsSource     = _con3Rows;
            dgSpec.ItemsSource     = _specRows;
            dgConToCon.ItemsSource = _conToConRows;

            InitDefaultSpecRows();
            LoadSettings();
        }

        // ---------- O/S Row generation ----------
        private void GenerateRows(ObservableCollection<OsTestRow> rows, int count)
        {
            rows.Clear();
            for (int i = 1; i <= count; i++)
                rows.Add(new OsTestRow { Num = i });
        }

        private void BtnCon1Set_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtCon1Count.Text, out int n) && n > 0)
                GenerateRows(_con1Rows, n);
        }
        private void BtnCon2Set_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtCon2Count.Text, out int n) && n > 0)
                GenerateRows(_con2Rows, n);
        }
        private void BtnCon3Set_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtCon3Count.Text, out int n) && n > 0)
                GenerateRows(_con3Rows, n);
        }

        // ---------- O/S TEST buttons ----------
        private async void BtnCon1Test_Click(object sender, RoutedEventArgs e)
            => await RunConTest(1, _con1Rows, chkMcOpen.IsChecked == true, chkMcShort.IsChecked == true,
                                borderCon1Result, lblCon1Result);

        private async void BtnCon2Test_Click(object sender, RoutedEventArgs e)
            => await RunConTest(2, _con2Rows, chkTcOpen.IsChecked == true, chkTcShort.IsChecked == true,
                                borderCon2Result, lblCon2Result);

        private async void BtnCon3Test_Click(object sender, RoutedEventArgs e)
            => await RunConTest(3, _con3Rows, chkCcOpen.IsChecked == true, chkCcShort.IsChecked == true,
                                borderCon3Result, lblCon3Result);

        private async Task RunConTest(int conIndex,
            ObservableCollection<OsTestRow> rows,
            bool doOpen, bool doShort,
            System.Windows.Controls.Border resultBorder,
            System.Windows.Controls.TextBlock resultLabel)
        {
            if (!doOpen && !doShort)
            {
                MessageBox.Show("OPEN 또는 SHORT TEST가 선택되어 있지 않습니다.", "알림",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var boardConn = AppState.GetFirstEnabledBoard();
            if (boardConn == null)
            {
                MessageBox.Show("COM 설정에서 Board IP를 먼저 설정하고 저장하세요.", "연결 설정 필요",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var gridRows = rows.Select(r => new GridRowData
            {
                Check    = r.Check,
                Num      = r.Num.ToString(),
                ShortPin = r.ShortPin ?? "",
                OpenPin  = r.OpenPin  ?? ""
            }).ToList();

            foreach (var r in rows) r.RowState = RowTestState.None;
            SetConResult(resultBorder, resultLabel, "TESTING", "#4A8FC4");

            string errorMsg = null;
            var logWin = CommLogWindow.Instance;
            CommLogWindow.ShowInstance();

            List<PinTestResult> openDetails  = null;
            List<PinTestResult> shortDetails = null;

            bool pass = await Task.Run(() =>
            {
                using (var board = new ControlBoardComm(boardConn.Value.Ip, boardConn.Value.Port))
                {
                    board.OnTx = bytes => logWin.AddTx(bytes);
                    board.OnRx = bytes => logWin.AddRx(bytes);

                    if (!board.Connect())
                    {
                        errorMsg = $"Board 연결 실패 ({boardConn.Value.Ip}:{boardConn.Value.Port})";
                        logWin.AddError(errorMsg);
                        return false;
                    }

                    byte connector = (byte)conIndex;
                    bool allPass   = true;

                    if (doOpen)
                    {
                        var pinList = OpenShortTest.BuildPinTestList(connector, gridRows, OpenShortMode.Open);
                        if (pinList.Count > 0)
                        {
                            var test   = new OpenShortTest($"CON{conIndex} OPEN", board, OpenShortMode.Open, pinList);
                            var result = test.Execute();
                            openDetails = new List<PinTestResult>(test.DetailResults);
                            if (!result.Pass) { allPass = false; errorMsg = result.ErrorMessage; }
                        }
                    }

                    if (doShort)
                    {
                        var pinList = OpenShortTest.BuildPinTestList(connector, gridRows, OpenShortMode.Short);
                        if (pinList.Count > 0)
                        {
                            var test   = new OpenShortTest($"CON{conIndex} SHORT", board, OpenShortMode.Short, pinList);
                            var result = test.Execute();
                            shortDetails = new List<PinTestResult>(test.DetailResults);
                            if (!result.Pass) { allPass = false; errorMsg = result.ErrorMessage; }
                        }
                    }

                    return allPass;
                }
            });

            ApplyRowResults(rows, openDetails);
            ApplyRowResults(rows, shortDetails);

            SetConResult(resultBorder, resultLabel,
                pass ? "PASS" : "FAIL",
                pass ? "#3DAA6E" : "#CC4444");

            if (!pass && !string.IsNullOrEmpty(errorMsg))
                MessageBox.Show(errorMsg, "테스트 실패", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // ---------- CON TO CON ----------
        private void BtnConToConAdd_Click(object sender, RoutedEventArgs e)
        {
            _conToConRows.Add(new ConToConRow());
        }

        private void BtnConToConDel_Click(object sender, RoutedEventArgs e)
        {
            if (dgConToCon.SelectedItem is ConToConRow row)
                _conToConRows.Remove(row);
        }

        private async void BtnConToConTest_Click(object sender, RoutedEventArgs e)
            => await RunConToConTest(chkCtcOpen.IsChecked == true, chkCtcShort.IsChecked == true,
                                     borderCtcResult, lblCtcResult);

        private async Task RunConToConTest(bool doOpen, bool doShort,
            System.Windows.Controls.Border resultBorder,
            System.Windows.Controls.TextBlock resultLabel)
        {
            if (!doOpen && !doShort)
            {
                MessageBox.Show("OPEN 또는 SHORT TEST가 선택되어 있지 않습니다.", "알림",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var boardConn = AppState.GetFirstEnabledBoard();
            if (boardConn == null)
            {
                MessageBox.Show("COM 설정에서 Board IP를 먼저 설정하고 저장하세요.", "연결 설정 필요",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var pinListSnapshot = BuildConToConPinList(_conToConRows);
            if (pinListSnapshot.Count == 0)
            {
                MessageBox.Show("Check된 항목이 없거나 유효한 핀 정보가 없습니다.", "알림",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            foreach (var r in _conToConRows) r.RowState = RowTestState.None;
            SetConResult(resultBorder, resultLabel, "TESTING", "#4A8FC4");

            string errorMsg = null;
            var logWin = CommLogWindow.Instance;
            CommLogWindow.ShowInstance();

            List<PinTestResult> openDetails  = null;
            List<PinTestResult> shortDetails = null;

            bool pass = await Task.Run(() =>
            {
                using (var board = new ControlBoardComm(boardConn.Value.Ip, boardConn.Value.Port))
                {
                    board.OnTx = bytes => logWin.AddTx(bytes);
                    board.OnRx = bytes => logWin.AddRx(bytes);

                    if (!board.Connect())
                    {
                        errorMsg = $"Board 연결 실패 ({boardConn.Value.Ip}:{boardConn.Value.Port})";
                        logWin.AddError(errorMsg);
                        return false;
                    }

                    bool allPass = true;

                    if (doOpen)
                    {
                        var test   = new OpenShortTest("CON-TO-CON OPEN", board, OpenShortMode.Open, pinListSnapshot);
                        var result = test.Execute();
                        openDetails = new List<PinTestResult>(test.DetailResults);
                        if (!result.Pass) { allPass = false; errorMsg = result.ErrorMessage; }
                    }

                    if (doShort)
                    {
                        var test   = new OpenShortTest("CON-TO-CON SHORT", board, OpenShortMode.Short, pinListSnapshot);
                        var result = test.Execute();
                        shortDetails = new List<PinTestResult>(test.DetailResults);
                        if (!result.Pass) { allPass = false; errorMsg = result.ErrorMessage; }
                    }

                    return allPass;
                }
            });

            ApplyConToConResults(_conToConRows, openDetails);
            ApplyConToConResults(_conToConRows, shortDetails);

            SetConResult(resultBorder, resultLabel,
                pass ? "PASS" : "FAIL",
                pass ? "#3DAA6E" : "#CC4444");

            if (!pass && !string.IsNullOrEmpty(errorMsg))
                MessageBox.Show(errorMsg, "테스트 실패", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private static List<PinTestInfo> BuildConToConPinList(ObservableCollection<ConToConRow> rows)
        {
            var result = new List<PinTestInfo>();
            foreach (var row in rows)
            {
                if (!row.Check) continue;
                if (!byte.TryParse(row.MainCon, out byte mainCon)) continue;
                if (!byte.TryParse(row.MainPin, out byte mainPin)) continue;
                if (!byte.TryParse(row.TestCon, out byte testCon)) continue;
                if (string.IsNullOrWhiteSpace(row.TestPins)) continue;

                var testPins = new List<TestPin>();
                foreach (var part in row.TestPins.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (byte.TryParse(part.Trim(), out byte pin))
                        testPins.Add(new TestPin { Connector = testCon, PinNum = pin });
                }
                if (testPins.Count == 0) continue;

                result.Add(new PinTestInfo
                {
                    Connector = mainCon,
                    PinNum    = mainPin,
                    TestPins  = testPins
                });
            }
            return result;
        }

        private static void ApplyConToConResults(ObservableCollection<ConToConRow> rows, List<PinTestResult> results)
        {
            if (results == null) return;
            foreach (var r in results)
            {
                ConToConRow row = null;
                foreach (var x in rows)
                {
                    if (!byte.TryParse(x.MainCon, out byte con) || con != r.Connector) continue;
                    if (!byte.TryParse(x.MainPin, out byte pin) || pin != r.PinNum)    continue;
                    row = x;
                    break;
                }
                if (row == null) continue;
                if (!r.Pass)
                    row.RowState = RowTestState.Fail;
                else if (row.RowState != RowTestState.Fail)
                    row.RowState = RowTestState.Pass;
            }
        }

        // ---------- Shared helpers ----------
        private void SetConResult(System.Windows.Controls.Border border,
                                  System.Windows.Controls.TextBlock label,
                                  string text, string hexColor)
        {
            label.Text = text;
            border.Background = (SolidColorBrush)new BrushConverter().ConvertFrom(hexColor);
        }

        private static void ApplyRowResults(ObservableCollection<OsTestRow> rows, List<PinTestResult> results)
        {
            if (results == null) return;
            foreach (var r in results)
            {
                var row = rows.FirstOrDefault(x => x.Num == r.PinNum);
                if (row == null) continue;
                if (!r.Pass)
                    row.RowState = RowTestState.Fail;
                else if (row.RowState != RowTestState.Fail)
                    row.RowState = RowTestState.Pass;
            }
        }

        // ---------- PRESSURE TEST ----------
        private async void BtnPressureTest_Click(object sender, RoutedEventArgs e)
        {
            var boardConn = AppState.GetFirstEnabledBoard();
            if (boardConn == null)
            {
                MessageBox.Show("COM 설정에서 Board IP를 먼저 설정하고 저장하세요.", "연결 설정 필요",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SetConResult(borderPressureResult, lblPressureResult, "TESTING", "#4A8FC4");
            lblPressureSensorId.Text = "";

            bool pass = false;
            string sensorId = null;

            await Task.Run(() =>
            {
                // TODO: I2C 센서 ID 읽기 프로토콜 구현 예정
                // using (var board = new ControlBoardComm(boardConn.Value.Ip, boardConn.Value.Port))
                // {
                //     board.Connect();
                //     var resp = board.ReadPressureSensorId(); // 미구현
                //     if (resp != null) { pass = true; sensorId = resp; }
                // }
            });

            SetConResult(borderPressureResult, lblPressureResult,
                pass ? "PASS" : "FAIL",
                pass ? "#3DAA6E" : "#CC4444");

            lblPressureSensorId.Text = sensorId != null
                ? $"Sensor ID: {sensorId}"
                : "프로토콜 미설정 (TODO)";
        }

        // ---------- LCR 행별 TEST ----------
        private async void BtnLcrRowTest_Click(object sender, RoutedEventArgs e)
        {
            if (!((sender as System.Windows.Controls.Button)?.DataContext is SpecRow row)) return;
            await RunLcrRowTest(row);
        }

        private async Task RunLcrRowTest(SpecRow row)
        {
            var boardConn = AppState.GetFirstEnabledBoard();
            if (boardConn == null)
            {
                MessageBox.Show("COM 설정에서 Board IP를 먼저 설정하고 저장하세요.", "연결 설정 필요",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var lcrSerial = AppState.GetLcrSerial();
            if (lcrSerial == null)
            {
                MessageBox.Show("COM 설정에서 LCR 시리얼 포트를 먼저 설정하고 저장하세요.", "연결 설정 필요",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            row.TestState     = RowTestState.None;
            row.MeasuredValue = "...";

            bool   pass      = false;
            double measured  = 0;
            string measUnit  = "";
            string errMsg    = null;
            var    logWin    = CommLogWindow.Instance;
            CommLogWindow.ShowInstance();

            string swInput  = row.SwInput  ?? "";
            string lcrType  = row.LcrType  ?? "R";
            string minStr   = row.Min      ?? "";
            string maxStr   = row.Max      ?? "";

            await Task.Run(() =>
            {
                try
                {
                    // ── 1) Board 연결 및 릴레이 스위치 설정 ──────────────────
                    using (var board = new ControlBoardComm(boardConn.Value.Ip, boardConn.Value.Port))
                    {
                        board.OnTx = bytes => logWin.AddTx(bytes);
                        board.OnRx = bytes => logWin.AddRx(bytes);

                        if (!board.Connect())
                        {
                            errMsg = $"Board 연결 실패 ({boardConn.Value.Ip}:{boardConn.Value.Port})";
                            return;
                        }

                        // 릴레이 초기화 후 SW 입력 순차 ON
                        if (!board.ApplySwitchInput(swInput, msg => errMsg = msg))
                            return;
                    }

                    // ── 2) LCR 측정 ─────────────────────────────────────────
                    if (!int.TryParse(lcrSerial.Baudrate, out int baud)) baud = 115200;

                    using (var lcr = new LcrMeterComm(lcrSerial.CommPort, baud))
                    {
                        if (!lcr.Connect())
                        {
                            errMsg = $"LCR 연결 실패 ({lcrSerial.CommPort})";
                            return;
                        }

                        lcr.Initialize(); // TRIG:SOUR BUS

                        switch (lcrType)
                        {
                            case "R":
                            {
                                var result = lcr.MeasureResistance();
                                if (result == null) { errMsg = "LCR 측정 실패 (R)"; return; }
                                measured = result.Resistance;
                                measUnit = "Ω";
                                break;
                            }
                            case "C":
                            {
                                var result = lcr.MeasureCapacitance();
                                if (result == null) { errMsg = "LCR 측정 실패 (C)"; return; }
                                measured = result.CapacitanceNF; // nF 단위
                                measUnit = "nF";
                                break;
                            }
                            case "L":
                            {
                                var result = lcr.MeasureInductance();
                                if (result == null) { errMsg = "LCR 측정 실패 (L)"; return; }
                                measured = result.Inductance;
                                measUnit = "H";
                                break;
                            }
                            default:
                                errMsg = $"알 수 없는 LCR 타입: {lcrType}";
                                return;
                        }
                    }

                    // ── 3) MIN/MAX 판정 ──────────────────────────────────────
                    if (!double.TryParse(minStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double minVal) ||
                        !double.TryParse(maxStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double maxVal))
                    {
                        errMsg = "MIN/MAX 값을 확인하세요.";
                        return;
                    }
                    pass = measured >= minVal && measured <= maxVal;
                }
                catch (Exception ex)
                {
                    errMsg = ex.Message;
                }
            });

            row.MeasuredValue = errMsg == null
                ? $"{measured:G5} {measUnit}"
                : "ERR";
            row.TestState = (errMsg == null)
                ? (pass ? RowTestState.Pass : RowTestState.Fail)
                : RowTestState.Fail;

            if (errMsg != null)
                MessageBox.Show(errMsg, "오류", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // ---------- Default SPEC rows ----------
        private void InitDefaultSpecRows()
        {
            _specRows.Clear();
            var defaults = new[]
            {
                new SpecRow { No = 1,  Test = "R202",      Item = "R202 [Ω]",       LcrType = "R", Setting = "560",   Min = "400", Max = "700" },
                new SpecRow { No = 2,  Test = "R203",      Item = "R203 [Ω]",       LcrType = "R", Setting = "560",   Min = "400", Max = "700" },
                new SpecRow { No = 3,  Test = "R204",      Item = "R204 [Ω]",       LcrType = "R", Setting = "560",   Min = "400", Max = "700" },
                new SpecRow { No = 4,  Test = "R205",      Item = "R205 [Ω]",       LcrType = "R", Setting = "560",   Min = "400", Max = "700" },
                new SpecRow { No = 5,  Test = "R207",      Item = "R207 [Ω]",       LcrType = "R", Setting = "10000", Min = "600", Max = "100000" },
                new SpecRow { No = 6,  Test = "RT201",     Item = "RT201 [Ω]",      LcrType = "R", Setting = "10000", Min = "600", Max = "100000" },
                new SpecRow { No = 7,  Test = "C203",      Item = "C203 [nF]",      LcrType = "C", Setting = "100",   Min = "50",  Max = "100" },
                new SpecRow { No = 8,  Test = "C204-C206", Item = "C204-C206 [uF]", LcrType = "C", Setting = "20.1",  Min = "10",  Max = "25" },
                new SpecRow { No = 9,  Test = "C207",      Item = "C207 [nF]",      LcrType = "C", Setting = "100",   Min = "60",  Max = "100" },
                new SpecRow { No = 10, Test = "C208",      Item = "C208 [uF]",      LcrType = "C", Setting = "10",    Min = "5",   Max = "15" },
                new SpecRow { No = 11, Test = "L201",      Item = "L201 [Ω]",       LcrType = "L", Setting = "0.5",   Min = "0.1", Max = "0.6" },
                new SpecRow { No = 12, Test = "D201",      Item = "D201 [V]",       LcrType = "R", Setting = "1.7",   Min = "1",   Max = "3" },
                new SpecRow { No = 13, Test = "D202",      Item = "D202 [V]",       LcrType = "R", Setting = "1.7",   Min = "1",   Max = "3" },
            };
            foreach (var r in defaults)
                _specRows.Add(r);
        }

        // ---------- Footer buttons ----------
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = "레시피 저장",
                Filter = "Recipe JSON (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "json",
                FileName = "RecipeSettings"
            };

            if (dlg.ShowDialog(this) != true) return;

            SaveSettings(dlg.FileName);
            MessageBox.Show("설정이 저장되었습니다.", "저장 완료",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnLoad_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "레시피 불러오기",
                Filter = "Recipe JSON (*.json)|*.json|All files (*.*)|*.*",
                DefaultExt = "json"
            };

            if (dlg.ShowDialog(this) != true) return;

            LoadSettingsFromFile(dlg.FileName);
            MessageBox.Show("설정을 불러왔습니다.", "로드 완료",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

        private void BtnCommLog_Click(object sender, RoutedEventArgs e)
            => CommLogWindow.ShowInstance();

        // ---------- Save / Load ----------
        private void SaveSettings(string filePath)
        {
            var data = new RecipeSettingsData
            {
                Con1Count = int.TryParse(txtCon1Count.Text, out int c1) ? c1 : _con1Rows.Count,
                Con2Count = int.TryParse(txtCon2Count.Text, out int c2) ? c2 : _con2Rows.Count,
                Con3Count = int.TryParse(txtCon3Count.Text, out int c3) ? c3 : _con3Rows.Count,

                Con1Rows = ToGridRowList(_con1Rows),
                Con2Rows = ToGridRowList(_con2Rows),
                Con3Rows = ToGridRowList(_con3Rows),

                PressureUse = _pressureUse,
                McOpen   = chkMcOpen.IsChecked  == true,
                McShort  = chkMcShort.IsChecked == true,
                TcOpen   = chkTcOpen.IsChecked  == true,
                TcShort  = chkTcShort.IsChecked == true,
                CcOpen   = chkCcOpen.IsChecked  == true,
                CcShort  = chkCcShort.IsChecked == true,
                CpUse    = chkRlc.IsChecked     == true,
                DiodeUse = chkDiode.IsChecked   == true,

                CtcOpen  = chkCtcOpen.IsChecked  == true,
                CtcShort = chkCtcShort.IsChecked == true,

                SpecRows = _specRows.Select(r => new SpecRowData
                {
                    No      = r.No.ToString(),
                    Test    = r.Test    ?? "",
                    Item    = r.Item    ?? "",
                    SwInput = r.SwInput ?? "",
                    LcrType = r.LcrType ?? "R",
                    Setting = r.Setting ?? "",
                    Min     = r.Min     ?? "",
                    Max     = r.Max     ?? ""
                }).ToList(),

                ConToConRows = _conToConRows.Select(r => new ConToConRowData
                {
                    Check    = r.Check,
                    MainCon  = r.MainCon  ?? "",
                    MainPin  = r.MainPin  ?? "",
                    TestCon  = r.TestCon  ?? "",
                    TestPins = r.TestPins ?? ""
                }).ToList()
            };

            try
            {
                string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                File.WriteAllText(filePath, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"저장 실패: {ex.Message}", "오류",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSettings()
        {
            string defaultPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RecipeSettings.json");
            if (!File.Exists(defaultPath))
            {
                GenerateRows(_con1Rows, int.TryParse(txtCon1Count.Text, out int a) ? a : 26);
                GenerateRows(_con2Rows, int.TryParse(txtCon2Count.Text, out int b) ? b : 16);
                GenerateRows(_con3Rows, int.TryParse(txtCon3Count.Text, out int c) ? c : 16);
                return;
            }

            LoadSettingsFromFile(defaultPath);
        }

        public void LoadSettingsFromFile(string filePath)
        {
            try
            {
                string json = File.ReadAllText(filePath);
                var data = JsonConvert.DeserializeObject<RecipeSettingsData>(json);
                if (data == null)
                {
                    GenerateRows(_con1Rows, int.TryParse(txtCon1Count.Text, out int a) ? a : 26);
                    GenerateRows(_con2Rows, int.TryParse(txtCon2Count.Text, out int b) ? b : 16);
                    GenerateRows(_con3Rows, int.TryParse(txtCon3Count.Text, out int c) ? c : 16);
                    return;
                }

                txtCon1Count.Text = data.Con1Count.ToString();
                txtCon2Count.Text = data.Con2Count.ToString();
                txtCon3Count.Text = data.Con3Count.ToString();

                RestoreGridRows(_con1Rows, data.Con1Rows);
                RestoreGridRows(_con2Rows, data.Con2Rows);
                RestoreGridRows(_con3Rows, data.Con3Rows);

                if (_con1Rows.Count == 0) GenerateRows(_con1Rows, data.Con1Count);
                if (_con2Rows.Count == 0) GenerateRows(_con2Rows, data.Con2Count);
                if (_con3Rows.Count == 0) GenerateRows(_con3Rows, data.Con3Count);

                _pressureUse         = data.PressureUse;
                chkMcOpen.IsChecked  = data.McOpen;
                chkMcShort.IsChecked = data.McShort;
                chkTcOpen.IsChecked  = data.TcOpen;
                chkTcShort.IsChecked = data.TcShort;
                chkCcOpen.IsChecked  = data.CcOpen;
                chkCcShort.IsChecked = data.CcShort;
                chkRlc.IsChecked     = data.CpUse;
                chkDiode.IsChecked   = data.DiodeUse;

                chkCtcOpen.IsChecked  = data.CtcOpen;
                chkCtcShort.IsChecked = data.CtcShort;

                if (data.SpecRows != null && data.SpecRows.Count > 0)
                {
                    _specRows.Clear();
                    foreach (var r in data.SpecRows)
                        _specRows.Add(new SpecRow
                        {
                            No      = int.TryParse(r.No, out int n) ? n : 0,
                            Test    = r.Test    ?? "",
                            Item    = r.Item    ?? "",
                            SwInput = r.SwInput ?? "",
                            LcrType = r.LcrType ?? "R",
                            Setting = r.Setting ?? "",
                            Min     = r.Min     ?? "",
                            Max     = r.Max     ?? ""
                        });
                }

                if (data.ConToConRows != null && data.ConToConRows.Count > 0)
                {
                    _conToConRows.Clear();
                    foreach (var r in data.ConToConRows)
                        _conToConRows.Add(new ConToConRow
                        {
                            Check    = r.Check,
                            MainCon  = r.MainCon  ?? "",
                            MainPin  = r.MainPin  ?? "",
                            TestCon  = r.TestCon  ?? "",
                            TestPins = r.TestPins ?? ""
                        });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"설정 로드 실패: {ex.Message}");
                GenerateRows(_con1Rows, int.TryParse(txtCon1Count.Text, out int a) ? a : 26);
                GenerateRows(_con2Rows, int.TryParse(txtCon2Count.Text, out int b) ? b : 16);
                GenerateRows(_con3Rows, int.TryParse(txtCon3Count.Text, out int c) ? c : 16);
            }
        }

        private static List<GridRowData> ToGridRowList(ObservableCollection<OsTestRow> rows) =>
            rows.Select(r => new GridRowData
            {
                Check    = r.Check,
                Num      = r.Num.ToString(),
                ShortPin = r.ShortPin ?? "",
                OpenPin  = r.OpenPin  ?? ""
            }).ToList();

        private static void RestoreGridRows(ObservableCollection<OsTestRow> rows, List<GridRowData> data)
        {
            if (data == null || data.Count == 0) return;
            rows.Clear();
            foreach (var r in data)
                rows.Add(new OsTestRow
                {
                    Check    = r.Check,
                    Num      = int.TryParse(r.Num, out int n) ? n : 0,
                    ShortPin = r.ShortPin ?? "",
                    OpenPin  = r.OpenPin  ?? ""
                });
        }
    }
}
