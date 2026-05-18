using System.ComponentModel;

namespace P2_MIDDLE_WPF.Models
{
    public class ConToConRow : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void Notify(string p) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        private bool _check;
        public bool Check { get => _check; set { _check = value; Notify(nameof(Check)); } }

        private string _mainCon = "";
        public string MainCon { get => _mainCon; set { _mainCon = value; Notify(nameof(MainCon)); } }

        private string _mainPin = "";
        public string MainPin { get => _mainPin; set { _mainPin = value; Notify(nameof(MainPin)); } }

        private string _testCon = "";
        public string TestCon { get => _testCon; set { _testCon = value; Notify(nameof(TestCon)); } }

        private string _testPins = "";
        public string TestPins { get => _testPins; set { _testPins = value; Notify(nameof(TestPins)); } }

        private RowTestState _rowState = RowTestState.None;
        public RowTestState RowState
        {
            get => _rowState;
            set { _rowState = value; Notify(nameof(RowState)); }
        }
    }
}
