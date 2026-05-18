using System.Windows;

namespace P2_MIDDLE_WPF.Windows
{
    public partial class IpSettingsWindow : Window
    {
        public string IpAddress
        {
            get => txtIpAddress.Text.Trim();
            set => txtIpAddress.Text = value;
        }

        public string PortNumber
        {
            get => txtPort.Text.Trim();
            set => txtPort.Text = value;
        }

        public bool Enable
        {
            get => chkEnable.IsChecked == true;
            set => chkEnable.IsChecked = value;
        }

        public IpSettingsWindow()
        {
            InitializeComponent();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
