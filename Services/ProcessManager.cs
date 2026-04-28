using System;
using System.Windows.Forms;
using Modbus.Device;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// Tek bir makinadaki bir adımın yaşam döngüsünü yöneten state machine.
    /// FrmMain her makine için bir tane oluşturur (Makine 1 ve Makine 2).
    ///
    /// Olaylar:
    ///   StateChanged    → UI durumunu yeniler (Çalışıyor / Durdu / EkSüre / Tamamlandı)
    ///   Tick            → Her saniye geri sayım UI'sını günceller
    ///   StepCompleted   → Adım başarıyla bitti (RunLog Kaydet → otomatik)
    ///
    /// Modbus etkileşimi:
    ///   Start → WriteSingleCoil(Y_run, true)
    ///   Stop  → WriteSingleCoil(Y_run, false)
    /// </summary>
    public class ProcessManager
    {
        private static byte SLAVE_ID { get { return AppSettings.SlaveId; } }

        private readonly int _machineId;
        private ushort _yRunCoil;                   // Makine 1 → 1280, Makine 2 → 1282 (Settings'ten gelir)
        public ushort YRunCoil { get { return _yRunCoil; } set { _yRunCoil = value; } }
        private readonly IRunLogService _logSvc;
        private readonly Timer _countdownTimer;

        private ModbusIpMaster _master;             // FrmMain bağlantı kurduğunda set edilir

        // Aktif adım durumu
        private Recipe _aktifIsEmri;
        private ProcessStep _aktifAdim;
        private RunLog _aktifLog;
        private StopRecord _aciklamaBekleyenDurus;  // En son başlatılan duruş kaydı
        private DateTime _stepStartTime;
        private int _kalanSn;                        // Geri sayım
        private int _gercekCalismaSn;                // Motor gerçekten çalıştığı süre

        public event EventHandler StateChanged;
        public event EventHandler Tick;
        public event EventHandler<RunLog> StepCompleted;

        public int MakinaId { get { return _machineId; } }
        public Recipe AktifIsEmri { get { return _aktifIsEmri; } }
        public ProcessStep AktifAdim { get { return _aktifAdim; } }
        public RunLog AktifLog { get { return _aktifLog; } }
        public int KalanSn { get { return _kalanSn; } }

        public StepStatus Durum
        {
            get { return _aktifAdim != null ? _aktifAdim.Durum : StepStatus.Bekliyor; }
        }

        public ProcessManager(int machineId, ushort yRunCoil, IRunLogService logSvc)
        {
            _machineId = machineId;
            _yRunCoil = yRunCoil;
            _logSvc = logSvc;

            _countdownTimer = new Timer { Interval = 1000 };
            _countdownTimer.Tick += CountdownTimer_Tick;
        }

        /// <summary>FrmMain bağlantı kurduğunda çağrılır.</summary>
        public void SetMaster(ModbusIpMaster master) { _master = master; }

        // =================================================================
        // BAŞLAT
        // =================================================================
        public void StartStep(Recipe isEmri, ProcessStep adim, string operatorAdi)
        {
            if (_master == null)
                throw new InvalidOperationException("PLC bağlantısı yok. Önce 'Bağlan' butonuna basın.");
            if (adim.Tip != StepType.Karistirma)
                throw new InvalidOperationException("Bu adım tipi otomatik makinada çalıştırılamaz: " + adim.Tip);
            if (Durum == StepStatus.Calisiyor || Durum == StepStatus.Durduruldu || Durum == StepStatus.EkSure)
                throw new InvalidOperationException("Makine " + _machineId + " zaten meşgul.");

            _aktifIsEmri = isEmri;
            _aktifAdim = adim;
            _kalanSn = adim.HedefSureSn;
            _gercekCalismaSn = 0;
            _stepStartTime = DateTime.Now;

            _aktifLog = new RunLog
            {
                IsEmriId = isEmri.Id,
                FormNo = isEmri.FormNo,
                UrunKodu = isEmri.UrunKodu,
                AdimNo = adim.AdimNo,
                AdimAciklama = adim.Aciklama,
                MakinaId = _machineId,
                BaslamaZamani = _stepStartTime,
                PlanlananSn = adim.HedefSureSn,
                Operator = operatorAdi
            };

            // Modbus'a yaz: Y_run = ON
            _master.WriteSingleCoil(SLAVE_ID, _yRunCoil, true);

            adim.Durum = StepStatus.Calisiyor;
            _countdownTimer.Start();

            _logSvc.OlayYaz(isEmri.Id, _machineId, "BASLAT",
                string.Format("Adım {0}: {1} ({2} sn)", adim.AdimNo, adim.Aciklama, adim.HedefSureSn));

            Raise(StateChanged);
        }

        // =================================================================
        // MANUEL DURDUR (Pause)
        // =================================================================
        public void ManuelDurdur(StopReason sebep, string aciklama)
        {
            if (Durum != StepStatus.Calisiyor)
                return;

            _master.WriteSingleCoil(SLAVE_ID, _yRunCoil, false);
            _countdownTimer.Stop();

            _aciklamaBekleyenDurus = new StopRecord
            {
                Baslangic = DateTime.Now,
                Sebep = sebep,
                Aciklama = aciklama
            };
            _aktifLog.Duruslar.Add(_aciklamaBekleyenDurus);
            _aktifAdim.Durum = StepStatus.Durduruldu;

            _logSvc.OlayYaz(_aktifIsEmri.Id, _machineId, "DURUS",
                string.Format("Sebep: {0} — {1}", sebep, aciklama ?? ""));

            Raise(StateChanged);
        }

        // =================================================================
        // DEVAM ET (Resume)
        // =================================================================
        public void DevamEt()
        {
            if (Durum != StepStatus.Durduruldu)
                return;

            if (_aciklamaBekleyenDurus != null)
            {
                _aciklamaBekleyenDurus.Bitis = DateTime.Now;
                _aktifLog.ToplamDurusSn += _aciklamaBekleyenDurus.SureSn;
                _aciklamaBekleyenDurus = null;
            }

            _master.WriteSingleCoil(SLAVE_ID, _yRunCoil, true);
            _aktifAdim.Durum = StepStatus.Calisiyor;
            _countdownTimer.Start();

            _logSvc.OlayYaz(_aktifIsEmri.Id, _machineId, "DEVAM", "Operatör devam etti");
            Raise(StateChanged);
        }

        // =================================================================
        // EK SÜRE EKLE (Lab kıvam reddi vs.)
        // =================================================================
        public void EkSureEkle(int saniye, string sebep)
        {
            if (_aktifAdim == null) return;
            if (saniye <= 0) return;

            _aktifLog.EkSureler.Add(new ExtendedTimeRecord
            {
                Zaman = DateTime.Now,
                EklenenSn = saniye,
                Sebep = sebep
            });
            _aktifLog.ToplamEkSureSn += saniye;

            // Eğer adım otomatik tamamlanmış ise yeniden başlat
            if (_aktifAdim.Durum == StepStatus.Tamamlandi)
            {
                _aktifAdim.Durum = StepStatus.EkSure;
                _kalanSn = saniye;
                _master.WriteSingleCoil(SLAVE_ID, _yRunCoil, true);
                _countdownTimer.Start();
                _logSvc.OlayYaz(_aktifIsEmri.Id, _machineId, "EKSURE_BASLA",
                    string.Format("+{0} sn — {1}", saniye, sebep));
            }
            else
            {
                // Çalışıyorken/duraklamışken sadece kalan süreye ekle
                _kalanSn += saniye;
                _logSvc.OlayYaz(_aktifIsEmri.Id, _machineId, "EKSURE",
                    string.Format("+{0} sn (kalan {1}sn) — {2}", saniye, _kalanSn, sebep));
            }

            Raise(StateChanged);
        }

        // =================================================================
        // TAMAMLA (Manuel — operatör onayıyla bitir)
        // =================================================================
        public void Tamamla(RunResult sonuc, string notlar)
        {
            if (_aktifAdim == null) return;

            _master.WriteSingleCoil(SLAVE_ID, _yRunCoil, false);
            _countdownTimer.Stop();

            // Açık duruş varsa kapat
            if (_aciklamaBekleyenDurus != null && !_aciklamaBekleyenDurus.Bitis.HasValue)
            {
                _aciklamaBekleyenDurus.Bitis = DateTime.Now;
                _aktifLog.ToplamDurusSn += _aciklamaBekleyenDurus.SureSn;
                _aciklamaBekleyenDurus = null;
            }

            _aktifLog.BitisZamani = DateTime.Now;
            _aktifLog.GercekCalismaSn = _gercekCalismaSn;
            _aktifLog.Sonuc = sonuc;
            _aktifLog.Notlar = notlar;

            _aktifAdim.Durum = StepStatus.Tamamlandi;

            _logSvc.OlayYaz(_aktifIsEmri.Id, _machineId, "TAMAMLA",
                string.Format("Adım {0} → {1} (Plan {2}sn / Gerçek {3}sn / Duruş {4}sn)",
                    _aktifAdim.AdimNo, sonuc, _aktifLog.PlanlananSn, _aktifLog.GercekCalismaSn, _aktifLog.ToplamDurusSn));
            _logSvc.Kaydet(_aktifLog);

            // Event tetikle (UI yeni adıma geçsin)
            if (StepCompleted != null) StepCompleted(this, _aktifLog);

            // Hazır hale gelmek için aktif durumu temizle
            _aktifIsEmri = null;
            _aktifAdim = null;
            _aktifLog = null;
            _kalanSn = 0;
            _gercekCalismaSn = 0;

            Raise(StateChanged);
        }

        // =================================================================
        // ARIZA (Y_fault tetiklendi — FrmMain timer'ı çağırır)
        // =================================================================
        public void Ariziye_Geldi(string aciklama)
        {
            if (_aktifAdim == null) return;

            try { _master.WriteSingleCoil(SLAVE_ID, _yRunCoil, false); } catch { /* yutuyoruz */ }
            _countdownTimer.Stop();

            _aktifLog.Duruslar.Add(new StopRecord
            {
                Baslangic = DateTime.Now,
                Bitis = DateTime.Now,
                Sebep = StopReason.Ariza,
                Aciklama = aciklama
            });
            _aktifAdim.Durum = StepStatus.Ariza;

            _logSvc.OlayYaz(_aktifIsEmri != null ? _aktifIsEmri.Id : "-", _machineId, "ARIZA", aciklama);
            Raise(StateChanged);
        }

        // =================================================================
        // DAHILI: Geri sayım tick
        // =================================================================
        private void CountdownTimer_Tick(object sender, EventArgs e)
        {
            _kalanSn--;
            _gercekCalismaSn++;

            if (_kalanSn <= 0)
            {
                _kalanSn = 0;
                _countdownTimer.Stop();
                // Otomatik durdurma
                try { _master.WriteSingleCoil(SLAVE_ID, _yRunCoil, false); } catch { }
                _aktifAdim.Durum = StepStatus.Tamamlandi;
                _aktifLog.GercekCalismaSn = _gercekCalismaSn;
                // Lab onayı için TAMAMLANDI durumunda bekleriz — final Tamamla() ayrı çağırılır
                _logSvc.OlayYaz(_aktifIsEmri.Id, _machineId, "OTO_DUR",
                    "Süre doldu — Adım " + _aktifAdim.AdimNo + " bekleme modunda. Lab onayı veya 'Tamamla' bekleniyor.");
                Raise(StateChanged);
            }

            Raise(Tick);
        }

        private void Raise(EventHandler ev)
        {
            if (ev != null) ev(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            try { _countdownTimer.Stop(); _countdownTimer.Dispose(); } catch { }
        }
    }
}
