using System.ComponentModel;

namespace P2_MIDDLE_WPF.Models
{
    public class TestResultRow : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        private void Notify(string p) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));

        public string Item     { get; set; }
        public string SubItem  { get; set; }
        public bool   IsSpec   { get; set; }

        private string _pressure; public string Pressure { get => _pressure; set { _pressure = value; Notify(nameof(Pressure)); } }
        private string _mcShort;  public string McShort  { get => _mcShort;  set { _mcShort  = value; Notify(nameof(McShort));  } }
        private string _mcOpen;   public string McOpen   { get => _mcOpen;   set { _mcOpen   = value; Notify(nameof(McOpen));   } }
        private string _tcShort;  public string TcShort  { get => _tcShort;  set { _tcShort  = value; Notify(nameof(TcShort));  } }
        private string _tcOpen;   public string TcOpen   { get => _tcOpen;   set { _tcOpen   = value; Notify(nameof(TcOpen));   } }
        private string _ccShort;  public string CcShort  { get => _ccShort;  set { _ccShort  = value; Notify(nameof(CcShort));  } }
        private string _ccOpen;   public string CcOpen   { get => _ccOpen;   set { _ccOpen   = value; Notify(nameof(CcOpen));   } }
        private string _r202;     public string R202     { get => _r202;     set { _r202     = value; Notify(nameof(R202));     } }
        private string _r203;     public string R203     { get => _r203;     set { _r203     = value; Notify(nameof(R203));     } }
        private string _r204a;    public string R204a    { get => _r204a;    set { _r204a    = value; Notify(nameof(R204a));    } }
        private string _r204b;    public string R204b    { get => _r204b;    set { _r204b    = value; Notify(nameof(R204b));    } }
        private string _r205;     public string R205     { get => _r205;     set { _r205     = value; Notify(nameof(R205));     } }
        private string _r207;     public string R207     { get => _r207;     set { _r207     = value; Notify(nameof(R207));     } }
        private string _rt201;    public string RT201    { get => _rt201;    set { _rt201    = value; Notify(nameof(RT201));    } }
        private string _c203;     public string C203     { get => _c203;     set { _c203     = value; Notify(nameof(C203));     } }
        private string _c204_6;   public string C204_6   { get => _c204_6;   set { _c204_6   = value; Notify(nameof(C204_6));   } }
        private string _c207;     public string C207     { get => _c207;     set { _c207     = value; Notify(nameof(C207));     } }
        private string _c208;     public string C208     { get => _c208;     set { _c208     = value; Notify(nameof(C208));     } }
        private string _l201;     public string L201     { get => _l201;     set { _l201     = value; Notify(nameof(L201));     } }
        private string _result;   public string Result   { get => _result;   set { _result   = value; Notify(nameof(Result));   } }
    }
}
