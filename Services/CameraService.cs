using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using AForge.Video;
using AForge.Video.DirectShow;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// Bilgisayar kamerasından anlık fotoğraf çeken servis.
    /// AForge.Video.DirectShow kullanır — avicap32'den çok daha güvenilir.
    /// Her önemli işlemde (lot giriş, adım tamamlama vb.) FotoCek çağrılır.
    /// Fotoğraflar exe yanındaki Fotograflar/ klasörüne kaydedilir.
    /// </summary>
    public static class CameraService
    {
        private static string _klasor;
        private static bool _initialized;
        private static bool _kameraVar;
        private static string _kameraMoniker; // Seçili kameranın MonikerString'i

        /// <summary>Kamera mevcut mu?</summary>
        public static bool KameraMevcut { get { return _kameraVar; } }

        /// <summary>Servisi başlat — klasörü oluştur ve kamera varlığını kontrol et.</summary>
        public static void Baslat()
        {
            _klasor = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fotograflar");
            if (!Directory.Exists(_klasor))
                Directory.CreateDirectory(_klasor);

            // Kamera var mı kontrol et
            try
            {
                var videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
                if (videoDevices.Count > 0)
                {
                    _kameraVar = true;
                    _kameraMoniker = videoDevices[0].MonikerString;
                }
                else
                {
                    _kameraVar = false;
                }
            }
            catch
            {
                _kameraVar = false;
            }

            _initialized = true;
        }

        /// <summary>
        /// Kameradan anlık fotoğraf çekip kaydeder.
        /// DirectShow üzerinden kamerayı açar, bir frame yakalar, JPG olarak kaydeder.
        /// </summary>
        /// <param name="olay">Olay açıklaması (ör: "LOT_GIRIS", "ADIM_TAMAM")</param>
        /// <param name="ekBilgi">Ek bilgi (ör: reçete adı, lot no)</param>
        /// <returns>Kaydedilen dosya yolu veya null (kamera yoksa / hata)</returns>
        public static string FotoCek(string olay, string ekBilgi = "")
        {
            if (!_initialized) Baslat();
            if (!_kameraVar) return null;

            string opertor = OperatorManager.AktifOperator ?? "Bilinmiyor";
            string zaman = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string temizOlay = TemizDosyaAdi(olay);
            string temizEk = string.IsNullOrEmpty(ekBilgi) ? "" : "_" + TemizDosyaAdi(ekBilgi);

            string dosyaAdi = string.Format("{0}_{1}_{2}{3}.jpg", zaman, opertor, temizOlay, temizEk);
            string jpgYol = Path.Combine(_klasor, dosyaAdi);

            Bitmap yakalananFrame = null;
            var frameGeldi = new ManualResetEvent(false);
            int frameSayaci = 0;

            VideoCaptureDevice kamera = null;
            try
            {
                kamera = new VideoCaptureDevice(_kameraMoniker);

                // Frame geldiğinde çağrılacak event
                kamera.NewFrame += (sender, eventArgs) =>
                {
                    frameSayaci++;
                    // İlk birkaç frame'i atla (genelde siyah/bozuk olur)
                    if (frameSayaci < 5) return;

                    // Frame'i klonla (event dışında kullanabilmek için)
                    if (yakalananFrame != null)
                        yakalananFrame.Dispose();
                    yakalananFrame = (Bitmap)eventArgs.Frame.Clone();
                    frameGeldi.Set();
                };

                kamera.Start();

                // En fazla 5 saniye bekle
                bool geldi = frameGeldi.WaitOne(5000);

                // Kamerayı durdur
                kamera.SignalToStop();
                kamera.WaitForStop();

                if (geldi && yakalananFrame != null)
                {
                    yakalananFrame.Save(jpgYol, ImageFormat.Jpeg);
                    yakalananFrame.Dispose();
                    yakalananFrame = null;

                    // Dosya gerçekten oluştuysa ve boş değilse
                    if (File.Exists(jpgYol) && new FileInfo(jpgYol).Length > 0)
                        return jpgYol;
                }

                return null;
            }
            catch
            {
                return null; // Kamera hatası sessizce geçilir
            }
            finally
            {
                if (yakalananFrame != null)
                    yakalananFrame.Dispose();

                if (kamera != null && kamera.IsRunning)
                {
                    kamera.SignalToStop();
                    // Kısa süre bekle, takılırsa zorla durdur
                    try
                    {
                        // WaitForStop bloklanabilir, Thread ile zaman aşımı koy
                        var stopThread = new Thread(() => { try { kamera.WaitForStop(); } catch { } });
                        stopThread.Start();
                        if (!stopThread.Join(3000))
                        {
                            try { kamera.Stop(); } catch { }
                        }
                    }
                    catch { }
                }

                frameGeldi.Dispose();
            }
        }

        /// <summary>Dosya adı için güvenli karakter dönüşümü.</summary>
        private static string TemizDosyaAdi(string metin)
        {
            if (string.IsNullOrEmpty(metin)) return "";
            char[] invalid = Path.GetInvalidFileNameChars();
            string temiz = metin;
            foreach (char c in invalid)
                temiz = temiz.Replace(c, '_');
            temiz = temiz.Replace(' ', '_');
            if (temiz.Length > 30) temiz = temiz.Substring(0, 30);
            return temiz;
        }
    }
}
