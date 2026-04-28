using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// Uygulamanın değiştirilebilir ayarları (PLC adresleri, slave id vb.)
    /// Basit key=value formatında bir dosyada saklanır:
    ///     bin/Debug/RunLogs/settings.cfg
    ///
    /// Kullanım:
    ///   AppSettings.Load();           // başlangıçta
    ///   ushort coil = AppSettings.M1RunCoil;
    ///   AppSettings.M1RunCoil = 1283;
    ///   AppSettings.Save();
    /// </summary>
    public static class AppSettings
    {
        // PLC bağlantı
        public static byte SlaveId { get; set; } = 1;

        // Makine 1 coil adresleri
        public static ushort M1RunCoil   { get; set; } = 1280; // Y0
        public static ushort M1FaultCoil { get; set; } = 1281; // Y1

        // Makine 2 coil adresleri — operatörün yaşadığı sorun için ayarlanabilir
        public static ushort M2RunCoil   { get; set; } = 1282; // Y2 (ama PLC'de farklı yere bağlı olabilir)
        public static ushort M2FaultCoil { get; set; } = 1283; // Y3

        // Modbus okuma blokları
        public static ushort AnalogStartAddress { get; set; } = 0x1064; // D100
        public static ushort AnalogCount        { get; set; } = 4;
        public static ushort DigitalInStart     { get; set; } = 1024;   // X0
        public static ushort DigitalInCount     { get; set; } = 8;
        public static ushort DigitalOutStart    { get; set; } = 1280;   // Y0
        public static ushort DigitalOutCount    { get; set; } = 4;

        // Bağlantı varsayılanları
        public static string DefaultIp         { get; set; } = "192.168.1.5";
        public static int    DefaultPort       { get; set; } = 502;
        public static int    DefaultRefreshMs  { get; set; } = 500;

        // Üretim ayarları
        public static bool LotGirisiZorunlu    { get; set; } = false;  // true: lot girmeden adım tamamlanamaz

        public static string SettingsFilePath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RunLogs", "settings.cfg"); }
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(SettingsFilePath)) return;
                var lines = File.ReadAllLines(SettingsFilePath);
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var raw in lines)
                {
                    var line = raw.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    dict[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }

                SlaveId            = GetByte(dict, "SlaveId", SlaveId);
                M1RunCoil          = GetUShort(dict, "M1RunCoil", M1RunCoil);
                M1FaultCoil        = GetUShort(dict, "M1FaultCoil", M1FaultCoil);
                M2RunCoil          = GetUShort(dict, "M2RunCoil", M2RunCoil);
                M2FaultCoil        = GetUShort(dict, "M2FaultCoil", M2FaultCoil);
                AnalogStartAddress = GetUShort(dict, "AnalogStartAddress", AnalogStartAddress);
                AnalogCount        = GetUShort(dict, "AnalogCount", AnalogCount);
                DigitalInStart     = GetUShort(dict, "DigitalInStart", DigitalInStart);
                DigitalInCount     = GetUShort(dict, "DigitalInCount", DigitalInCount);
                DigitalOutStart    = GetUShort(dict, "DigitalOutStart", DigitalOutStart);
                DigitalOutCount    = GetUShort(dict, "DigitalOutCount", DigitalOutCount);
                DefaultIp          = dict.TryGetValue("DefaultIp", out var ip) ? ip : DefaultIp;
                DefaultPort        = GetInt(dict, "DefaultPort", DefaultPort);
                DefaultRefreshMs   = GetInt(dict, "DefaultRefreshMs", DefaultRefreshMs);
                LotGirisiZorunlu   = GetBool(dict, "LotGirisiZorunlu", LotGirisiZorunlu);
            }
            catch { /* yükleme hatasında defaultlarla devam */ }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsFilePath));
                var lines = new List<string>
                {
                    "# ModbusTCP Uygulama Ayarları",
                    "# Bu dosya elle düzenlenebilir, ya da uygulamadan Ayarlar diyaloğu ile değiştirilebilir.",
                    "",
                    "SlaveId="            + SlaveId,
                    "",
                    "# Makine 1 — coil adresleri (PLC'de Y register'ları)",
                    "M1RunCoil="          + M1RunCoil   + "  # Y0 = 1280",
                    "M1FaultCoil="        + M1FaultCoil + "  # Y1 = 1281",
                    "",
                    "# Makine 2 — coil adresleri",
                    "M2RunCoil="          + M2RunCoil   + "  # Y2 = 1282",
                    "M2FaultCoil="        + M2FaultCoil + "  # Y3 = 1283",
                    "",
                    "# Modbus okuma blokları",
                    "AnalogStartAddress=" + AnalogStartAddress,
                    "AnalogCount="        + AnalogCount,
                    "DigitalInStart="     + DigitalInStart,
                    "DigitalInCount="     + DigitalInCount,
                    "DigitalOutStart="    + DigitalOutStart,
                    "DigitalOutCount="    + DigitalOutCount,
                    "",
                    "# Bağlantı varsayılanları",
                    "DefaultIp="          + DefaultIp,
                    "DefaultPort="        + DefaultPort,
                    "DefaultRefreshMs="   + DefaultRefreshMs,
                    "",
                    "# Üretim ayarları",
                    "LotGirisiZorunlu="   + LotGirisiZorunlu.ToString().ToLower() + "  # true: lot girmeden hammadde adımı tamamlanamaz"
                };
                File.WriteAllLines(SettingsFilePath, lines);
            }
            catch { /* sessiz başarısızlık — UI tarafında handle et */ }
        }

        private static byte GetByte(Dictionary<string, string> d, string k, byte def)
        {
            string v; if (!d.TryGetValue(k, out v)) return def;
            v = StripComment(v);
            byte parsed; return byte.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : def;
        }
        private static ushort GetUShort(Dictionary<string, string> d, string k, ushort def)
        {
            string v; if (!d.TryGetValue(k, out v)) return def;
            v = StripComment(v);
            ushort parsed;
            if (v.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return ushort.TryParse(v.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out parsed) ? parsed : def;
            return ushort.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : def;
        }
        private static int GetInt(Dictionary<string, string> d, string k, int def)
        {
            string v; if (!d.TryGetValue(k, out v)) return def;
            v = StripComment(v);
            int parsed; return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : def;
        }
        private static bool GetBool(Dictionary<string, string> d, string k, bool def)
        {
            string v; if (!d.TryGetValue(k, out v)) return def;
            v = StripComment(v).ToLower();
            if (v == "true" || v == "1") return true;
            if (v == "false" || v == "0") return false;
            return def;
        }
        private static string StripComment(string v)
        {
            int hash = v.IndexOf('#');
            return (hash >= 0 ? v.Substring(0, hash) : v).Trim();
        }
    }
}
