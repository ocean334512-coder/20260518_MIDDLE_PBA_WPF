using System.ComponentModel;

namespace P2_MIDDLE_WPF.Models
{
    public class SpecRow : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void Notify(string p) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        public int    No       { get; set; }
        public string Test     { get; set; }
        public string Item     { get; set; }

        private string _swInput = "";
        public string SwInput { get => _swInput; set { _swInput = value; Notify(nameof(SwInput)); } }

        private string _lcrType = "R";
        public string LcrType { get => _lcrType; set { _lcrType = value; Notify(nameof(LcrType)); } }

        private string _setting = "";
        public string Setting { get => _setting; set { _setting = value; Notify(nameof(Setting)); } }

        private string _min = "";
        public string Min { get => _min; set { _min = value; Notify(nameof(Min)); } }

        private string _max = "";
        public string Max { get => _max; set { _max = value; Notify(nameof(Max)); } }

        private RowTestState _testState = RowTestState.None;
        public RowTestState TestState
        {
            get => _testState;
            set { _testState = value; Notify(nameof(TestState)); Notify(nameof(TestStateText)); }
        }

        public string TestStateText =>
            _testState == RowTestState.Pass ? "PASS" :
            _testState == RowTestState.Fail ? "FAIL" : "-";

        private string _measuredValue = "";
        public string MeasuredValue
        {
            get => _measuredValue;
            set { _measuredValue = value; Notify(nameof(MeasuredValue)); }
        }
    }
}
