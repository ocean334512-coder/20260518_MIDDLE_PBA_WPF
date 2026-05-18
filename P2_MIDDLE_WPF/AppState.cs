using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using P2_MIDDLE_WPF.Models;

namespace P2_MIDDLE_WPF
{
    public static class AppState
    {
        public static readonly string ComSettingsFilePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ComSettings.json");

        private static List<IpSettingItem>     _ipSettings     = new List<IpSettingItem>();
        private static List<SerialSettingItem> _serialSettings = new List<SerialSettingItem>();

        public static IReadOnlyList<IpSettingItem>     IpSettings     => _ipSettings;
        public static IReadOnlyList<SerialSettingItem> SerialSettings => _serialSettings;

        // ─── 업데이트 + 파일 저장 ────────────────────────────────────────────
        public static void UpdateComSettings(
            IEnumerable<IpSettingItem>     ipItems,
            IEnumerable<SerialSettingItem> serialItems)
        {
            _ipSettings = ipItems.Select(x => new IpSettingItem
            {
                No        = x.No,
                Enable    = x.Enable,
                Check     = "",
                Board     = x.Board,
                IpAddress = x.IpAddress,
                Port      = x.Port
            }).ToList();

            _serialSettings = serialItems.Select(x => new SerialSettingItem
            {
                No         = x.No,
                Enable     = x.Enable,
                Check      = "",
                DeviceName = x.DeviceName,
                CommPort   = x.CommPort,
                Baudrate   = x.Baudrate
            }).ToList();

            SaveToFile();
        }

        // ─── JSON 파일 저장 ──────────────────────────────────────────────────
        private static void SaveToFile()
        {
            try
            {
                var data = new ComSettingsFileData
                {
                    IpItems = _ipSettings.Select(x => new IpSettingData
                    {
                        No        = x.No,
                        Enable    = x.Enable,
                        Board     = x.Board,
                        IpAddress = x.IpAddress,
                        Port      = x.Port
                    }).ToList(),

                    SerialItems = _serialSettings.Select(x => new SerialSettingData
                    {
                        No         = x.No,
                        Enable     = x.Enable,
                        DeviceName = x.DeviceName,
                        CommPort   = x.CommPort,
                        Baudrate   = x.Baudrate
                    }).ToList()
                };

                string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                File.WriteAllText(ComSettingsFilePath, json);
            }
            catch { }
        }

        // ─── JSON 파일 로드 (앱 시작 시 호출) ────────────────────────────────
        public static void LoadFromFile()
        {
            if (!File.Exists(ComSettingsFilePath)) return;

            try
            {
                string json = File.ReadAllText(ComSettingsFilePath);
                var data = JsonConvert.DeserializeObject<ComSettingsFileData>(json);
                if (data == null) return;

                if (data.IpItems != null)
                    _ipSettings = data.IpItems.Select(x => new IpSettingItem
                    {
                        No        = x.No,
                        Enable    = x.Enable,
                        Check     = "",
                        Board     = x.Board,
                        IpAddress = x.IpAddress,
                        Port      = x.Port
                    }).ToList();

                if (data.SerialItems != null)
                    _serialSettings = data.SerialItems.Select(x => new SerialSettingItem
                    {
                        No         = x.No,
                        Enable     = x.Enable,
                        Check      = "",
                        DeviceName = x.DeviceName,
                        CommPort   = x.CommPort,
                        Baudrate   = x.Baudrate
                    }).ToList();
            }
            catch { }
        }

        // ─── 조회 헬퍼 ──────────────────────────────────────────────────────
        public static (string Ip, int Port)? GetFirstEnabledBoard()
        {
            var item = _ipSettings.FirstOrDefault(x => x.Enable);
            if (item == null) return null;
            if (!int.TryParse(item.Port, out int port)) return null;
            return (item.IpAddress, port);
        }

        public static SerialSettingItem GetJigSerial() =>
            _serialSettings.FirstOrDefault(x => x.DeviceName == "JIG" && x.Enable);

        public static SerialSettingItem GetLcrSerial() =>
            _serialSettings.FirstOrDefault(x => x.DeviceName == "LCR" && x.Enable);
    }

    public class ComSettingsFileData
    {
        public List<IpSettingData>     IpItems     { get; set; } = new List<IpSettingData>();
        public List<SerialSettingData> SerialItems { get; set; } = new List<SerialSettingData>();
    }

    public class IpSettingData
    {
        public int    No        { get; set; }
        public bool   Enable    { get; set; }
        public string Board     { get; set; }
        public string IpAddress { get; set; }
        public string Port      { get; set; }
    }

    public class SerialSettingData
    {
        public int    No         { get; set; }
        public bool   Enable     { get; set; }
        public string DeviceName { get; set; }
        public string CommPort   { get; set; }
        public string Baudrate   { get; set; }
    }
}
