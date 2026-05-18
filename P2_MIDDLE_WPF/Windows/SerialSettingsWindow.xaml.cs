using System.IO.Ports;
using System.Linq;
using System.Windows;

namespace P2_MIDDLE_WPF.Windows
{
    public partial class SerialSettingsWindow : Window
    {
        public string DeviceName
        {
            get => lblDeviceName.Text;
            set => lblDeviceName.Text = $"[{value}] Port Setting";
        }

        public string CommPort
        {
            get => cboxCommPort.SelectedItem?.ToString() ?? cboxCommPort.Text;
            set
            {
                int idx = cboxCommPort.Items.IndexOf(value);
                if (idx >= 0) cboxCommPort.SelectedIndex = idx;
                else cboxCommPort.Text = value;
            }
        }

        public string Baudrate
        {
            get => cboxBaudrate.SelectedItem?.ToString() ?? cboxBaudrate.Text;
            set
            {
                int idx = cboxBaudrate.Items.IndexOf(value);
                if (idx >= 0) cboxBaudrate.SelectedIndex = idx;
                else cboxBaudrate.Text = value;
            }
        }

        public bool Enable
        {
            get => chkEnable.IsChecked == true;
            set => chkEnable.IsChecked = value;
        }

        public SerialSettingsWindow()
        {
            InitializeComponent();
            LoadComPorts();
            LoadBaudrates();
        }

        private void LoadComPorts()
        {
            var ports = SerialPort.GetPortNames().OrderBy(p => p).ToArray();
            foreach (var p in ports)
                cboxCommPort.Items.Add(p);
            if (cboxCommPort.Items.Count > 0)
                cboxCommPort.SelectedIndex = 0;
        }

        private void LoadBaudrates()
        {
            foreach (var b in new[] { "9600", "19200", "38400", "57600", "115200", "230400" })
                cboxBaudrate.Items.Add(b);
            cboxBaudrate.SelectedItem = "115200";
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e) => DialogResult = true;
        private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
