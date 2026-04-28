using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// Çalışma kayıtlarını ve genel olayları düz metin dosyalarına append eden servis.
    ///
    /// İki tip kayıt vardır:
    ///   1. RunLog özeti  → RunLogs/runlogs_YYYYMMDD.log   (her batch tek satır pipe-delimited)
    ///   2. Olay akışı    → RunLogs/events_YYYYMMDD.log    (zaman damgalı serbest metin)
    ///
    /// İleride DB'ye taşınırken bu sınıfı IRunLogService implementasyonu olan
    /// SqlRunLogService ile değiştirmek yeterli.
    /// </summary>
    public class FileRunLogService : IRunLogService
    {
        private readonly string _baseDir;
        private readonly object _lock = new object();

        public FileRunLogService(string baseDir = null)
        {
            _baseDir = baseDir ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RunLogs");
            Directory.CreateDirectory(_baseDir);
        }

        public string AktifDosyaYolu
        {
            get { return GetEventFile(); }
        }

        // -----------------------------------------------------------------
        // RunLog özeti (her batch sonu tek satır)
        // -----------------------------------------------------------------
        public void Kaydet(RunLog log)
        {
            if (log == null) return;

            string file = Path.Combine(_baseDir,
                "runlogs_" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log");

            // Özet satır + JSON benzeri detay (sonradan parse etmek kolay olsun)
            var sb = new StringBuilder();
            sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.Append(" | ").Append(log.IsEmriId);
            sb.Append(" | ").Append(log.FormNo);
            sb.Append(" | M").Append(log.MakinaId);
            sb.Append(" | Adım=").Append(log.AdimNo);
            sb.Append(" | Sonuc=").Append(log.Sonuc);
            sb.Append(" | Plan=").Append(log.PlanlananSn).Append("sn");
            sb.Append(" | Gerçek=").Append(log.GercekCalismaSn).Append("sn");
            sb.Append(" | Duruş=").Append(log.ToplamDurusSn).Append("sn");
            sb.Append(" | EkSüre=").Append(log.ToplamEkSureSn).Append("sn");
            sb.Append(" | Durus#=").Append(log.Duruslar.Count);
            sb.Append(" | EkSure#=").Append(log.EkSureler.Count);
            sb.Append(" | Op=").Append(log.Operator ?? "-");
            sb.Append(" | Aciklama=").Append(log.AdimAciklama);

            // Detay (multi-line, tab indent — log dosyasında okunabilir)
            if (log.Duruslar.Count > 0)
            {
                sb.AppendLine();
                foreach (var d in log.Duruslar)
                {
                    sb.Append("\tDURUS  ");
                    sb.Append(d.Baslangic.ToString("HH:mm:ss"));
                    sb.Append(" → ");
                    sb.Append(d.Bitis.HasValue ? d.Bitis.Value.ToString("HH:mm:ss") : "...");
                    sb.Append(" (").Append(d.SureSn).Append("sn) ");
                    sb.Append(d.Sebep).Append(" — ").AppendLine(d.Aciklama ?? "");
                }
            }
            if (log.EkSureler.Count > 0)
            {
                if (log.Duruslar.Count == 0) sb.AppendLine();
                foreach (var e in log.EkSureler)
                {
                    sb.Append("\tEKSURE ");
                    sb.Append(e.Zaman.ToString("HH:mm:ss"));
                    sb.Append(" +").Append(e.EklenenSn).Append("sn — ");
                    sb.AppendLine(e.Sebep ?? "");
                }
            }

            AppendLine(file, sb.ToString());
        }

        // -----------------------------------------------------------------
        // Genel olay akışı (UI tarafından canlı izlenen)
        // -----------------------------------------------------------------
        public void OlayYaz(string isEmriId, int? makinaId, string tip, string aciklama)
        {
            string file = GetEventFile();
            string makineStr = makinaId.HasValue ? "M" + makinaId.Value : "-";
            string opertor = OperatorManager.GirisYapildi ? OperatorManager.AktifOperator : "-";
            string line = string.Format(CultureInfo.InvariantCulture,
                "{0} | {1} | {2} | {3} | {4} | Op={5}",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                isEmriId ?? "-",
                makineStr,
                tip,
                aciklama ?? "",
                opertor);
            AppendLine(file, line);

            // Her olayda fotoğraf çek
            try { CameraService.FotoCek(tip, isEmriId ?? ""); }
            catch { /* kamera hatası sessizce geçilir */ }
        }

        private string GetEventFile()
        {
            return Path.Combine(_baseDir,
                "events_" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log");
        }

        private void AppendLine(string file, string line)
        {
            lock (_lock)
            {
                File.AppendAllText(file, line + Environment.NewLine, Encoding.UTF8);
            }
        }

        /// <summary>
        /// Bugünkü olay dosyasının son N satırını döner (UI'da göstermek için).
        /// </summary>
        public string[] SonOlaylar(int n = 200)
        {
            string file = GetEventFile();
            if (!File.Exists(file)) return new string[0];
            var all = File.ReadAllLines(file, Encoding.UTF8);
            return all.Skip(Math.Max(0, all.Length - n)).ToArray();
        }
    }
}
