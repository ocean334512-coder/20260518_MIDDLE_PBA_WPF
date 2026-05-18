using System.ComponentModel;

namespace P2_MIDDLE_WPF.Models
{
    public class SerialSettingItem : INotifyPropertyChanged
    {
        private bool _enable;
        private string _check = "";

        public event PropertyChangedEventHandler PropertyChanged;

        public int No { get; set; }
        public string DeviceName { get; set; }
        public string CommPort { get; set; }
        public string Baudrate { get; set; }

        public bool Enable
        {
            get => _enable;
            set { _enable = value; Notify(nameof(Enable)); }
        }

        public string Check
        {
            get => _check;
            set { _check = value; Notify(nameof(Check)); }
        }

        private void Notify(string prop) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
