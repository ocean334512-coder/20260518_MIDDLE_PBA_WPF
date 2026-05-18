using System;
using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Linq;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using P2_MIDDLE_WPF.Models;

namespace P2_MIDDLE_WPF.Windows
{
    public partial class ComSettingWindow : Window
    {
        private const int IP_BOARD_COUNT = 9;

        private readonly ObservableCollection<IpSettingItem> _ipItems = new ObservableCollection<IpSettingItem>();
        private readonly ObservableCollection<SerialSettingItem> _serialItems = new ObservableCollection<SerialSettingItem>();

        public ComSettingWindow()
        {
            InitializeComponent();
            InitIpGrid();
            InitSerialGrid();
            RestoreFromAppState();
        }

        #region 초기화

        private void RestoreFromAppState()
        {
            // AppState에 저장된 IP 설정이 있으면 덮어씁니다
            if (AppState.IpSettings.Count == _ipItems.Count)
            {
                for (int i = 0; i < _ipItems.Count; i++)
                {
                    _ipItems[i].Enable    = AppState.IpSettings[i].Enable;
                    _ipItems[i].IpAddress = AppState.IpSettings[i].IpAddress;
                    _ipItems[i].Port      = AppState.IpSettings[i].Port;
                }
            }

            if (AppState.SerialSettings.Count == _serialItems.Count)
            {
                for (int i = 0; i < _serialItems.Count; i++)
                {
                    _serialItems[i].Enable   = AppState.SerialSettings[i].Enable;
                    _serialItems[i].CommPort = AppState.SerialSettings[i].CommPort;
                    _serialItems[i].Baudrate = AppState.SerialSettings[i].Baudrate;
                }
            }

            dgvIpSetting.Items.Refresh();
            dgvSerialSetting.Items.Refresh();
        }

        private void InitIpGrid()
        {
            for (int i = 1; i <= IP_BOARD_COUNT; i++)
            {
                _ipItems.Add(new IpSettingItem
                {
                    No = i,
                    Enable = false,
                    Check = "",
                    Board = $"Board {i}",
                    IpAddress = $"192.168.0.{100 + i}",
                    Port = "5000"
                });
            }
            dgvIpSetting.ItemsSource = _ipItems;
        }

        private void InitSerialGrid()
        {
            string[] devNames = { "JIG", "LCR" };
            var ports = SerialPort.GetPortNames().OrderBy(p => p).ToArray();

            for (int i = 0; i < devNames.Length; i++)
            {
                _serialItems.Add(new SerialSettingItem
                {
                    No = i + 1,
                    Enable = false,
                    Check = "",
                    DeviceName = devNames[i],
                    CommPort = i < ports.Length ? ports[i] : "COM1",
                    Baudrate = "115200"
                });
            }
            dgvSerialSetting.ItemsSource = _serialItems;
        }

        #endregion

        #region 더블클릭 편집

        private void DgvIpSetting_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = GetClickedRow<IpSettingItem>(dgvIpSetting, e);
            if (row == null) return;

            var dlg = new IpSettingsWindow
            {
                Owner = this,
                IpAddress = row.IpAddress,
                PortNumber = row.Port,
                Enable = row.Enable
            };

            if (dlg.ShowDialog() == true)
            {
                row.IpAddress = dlg.IpAddress;
                row.Port = dlg.PortNumber;
                row.Enable = dlg.Enable;
                row.Check = "";
                dgvIpSetting.Items.Refresh();
            }
        }

        private void DgvSerialSetting_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = GetClickedRow<SerialSettingItem>(dgvSerialSetting, e);
            if (row == null) return;

            var dlg = new SerialSettingsWindow
            {
                Owner = this,
                DeviceName = row.DeviceName,
                CommPort = row.CommPort,
                Baudrate = row.Baudrate,
                Enable = row.Enable
            };

            if (dlg.ShowDialog() == true)
            {
                row.CommPort = dlg.CommPort;
                row.Baudrate = dlg.Baudrate;
                row.Enable = dlg.Enable;
                row.Check = "";
                dgvSerialSetting.Items.Refresh();
            }
        }

        private T GetClickedRow<T>(DataGrid grid, MouseButtonEventArgs e) where T : class
        {
            var dep = e.OriginalSource as DependencyObject;
            var dataGridRow = dep == null ? null : ItemsControl.ContainerFromElement(grid, dep) as DataGridRow;
            return dataGridRow?.Item as T;
        }

        #endregion

        #region Connect Check

        private async void BtnConnectCheck_Click(object sender, RoutedEventArgs e)
        {
            btnConnectCheck.IsEnabled = false;
            btnConnectCheck.Content = "확인 중...";

            await CheckTcpConnectionsAsync();
            await CheckSerialConnectionsAsync();

            btnConnectCheck.Content = "Connect Check";
            btnConnectCheck.IsEnabled = true;
        }

        private async Task CheckTcpConnectionsAsync()
        {
            int ok = 0, fail = 0;
            foreach (var item in _ipItems)
            {
                if (!item.Enable)
                {
                    item.Check = "";
                    continue;
                }

                bool connected = await Task.Run(() => TryTcpConnect(item.IpAddress, item.Port, 1000));
                item.Check = connected ? "OK" : "FAIL";
                if (connected) ok++; else fail++;
            }
            dgvIpSetting.Items.Refresh();

            MessageBox.Show(
                $"TCP 연결 체크 완료\n\n성공: {ok}개\n실패: {fail}개",
                "TCP Connection Check",
                MessageBoxButton.OK,
                ok > 0 && fail == 0 ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }

        private async Task CheckSerialConnectionsAsync()
        {
            int ok = 0, fail = 0;
            foreach (var item in _serialItems)
            {
                if (!item.Enable)
                {
                    item.Check = "";
                    continue;
                }

                bool connected = await Task.Run(() => TrySerialConnect(item.CommPort, item.Baudrate));
                item.Check = connected ? "OK" : "FAIL";
                if (connected) ok++; else fail++;
            }
            dgvSerialSetting.Items.Refresh();

            MessageBox.Show(
                $"시리얼 연결 체크 완료\n\n성공: {ok}개\n실패: {fail}개",
                "Serial Connection Check",
                MessageBoxButton.OK,
                ok > 0 && fail == 0 ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }

        private bool TryTcpConnect(string ip, string portStr, int timeoutMs)
        {
            if (!int.TryParse(portStr, out int port) || port <= 0 || port > 65535) return false;
            try
            {
                using (var client = new TcpClient())
                {
                    var result = client.BeginConnect(ip, port, null, null);
                    bool success = result.AsyncWaitHandle.WaitOne(timeoutMs);
                    if (success && client.Connected) { client.EndConnect(result); return true; }
                    return false;
                }
            }
            catch { return false; }
        }

        private bool TrySerialConnect(string portName, string baudStr)
        {
            if (!int.TryParse(baudStr, out int baud) || baud <= 0) return false;
            try
            {
                using (var sp = new SerialPort(portName, baud))
                {
                    sp.Open();
                    bool ok = sp.IsOpen;
                    sp.Close();
                    return ok;
                }
            }
            catch { return false; }
        }

        #endregion

        #region Save / Cancel

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            AppState.UpdateComSettings(_ipItems, _serialItems);
            MessageBox.Show("설정이 저장되었습니다.", "Save",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        #endregion
    }
}
