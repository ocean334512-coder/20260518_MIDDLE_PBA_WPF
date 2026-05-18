using System.Collections.Generic;

namespace P2_MIDDLE_WPF.Models
{
    public class RecipeSettingsData
    {
        public int Con1Count { get; set; } = 26;
        public int Con2Count { get; set; } = 16;
        public int Con3Count { get; set; } = 16;

        public List<GridRowData> Con1Rows { get; set; } = new List<GridRowData>();
        public List<GridRowData> Con2Rows { get; set; } = new List<GridRowData>();
        public List<GridRowData> Con3Rows { get; set; } = new List<GridRowData>();

        public bool PressureUse { get; set; }
        public bool McOpen      { get; set; }
        public bool McShort     { get; set; }
        public bool TcOpen      { get; set; }
        public bool TcShort     { get; set; }
        public bool CcOpen      { get; set; }
        public bool CcShort     { get; set; }
        public bool CpUse       { get; set; }
        public bool DiodeUse    { get; set; }

        public List<SpecRowData> SpecRows { get; set; } = new List<SpecRowData>();

        public bool   CtcOpen  { get; set; }
        public bool   CtcShort { get; set; }
        public List<ConToConRowData> ConToConRows { get; set; } = new List<ConToConRowData>();
    }

    public class GridRowData
    {
        public bool   Check    { get; set; }
        public string Num      { get; set; }
        public string ShortPin { get; set; } = "";
        public string OpenPin  { get; set; } = "";
    }

    public class SpecRowData
    {
        public string No      { get; set; }
        public string Test    { get; set; }
        public string Item    { get; set; }
        public string SwInput { get; set; } = "";
        public string LcrType { get; set; } = "R";
        public string Setting { get; set; } = "";
        public string Min     { get; set; } = "";
        public string Max     { get; set; } = "";
    }

    public class ConToConRowData
    {
        public bool   Check    { get; set; }
        public string MainCon  { get; set; } = "";
        public string MainPin  { get; set; } = "";
        public string TestCon  { get; set; } = "";
        public string TestPins { get; set; } = "";
    }
}
