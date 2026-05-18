using System.ComponentModel;

namespace P2_MIDDLE_WPF.Models
{
    public enum RowTestState { None, Pass, Fail }

    public class OsTestRow : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void Notify(string p) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        private bool _check;
        public bool Check { get => _check; set { _check = value; Notify(nameof(Check)); } }

        public int Num { get; set; }

        private string _shortPin = "";
        public string ShortPin { get => _shortPin; set { _shortPin = value; Notify(nameof(ShortPin)); } }

        private string _openPin = "";
        public string OpenPin { get => _openPin; set { _openPin = value; Notify(nameof(OpenPin)); } }

        private RowTestState _rowState = RowTestState.None;
        public RowTestState RowState
        {
            get => _rowState;
            set { _rowState = value; Notify(nameof(RowState)); }
        }
    }
}
