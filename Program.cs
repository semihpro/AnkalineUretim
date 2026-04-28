using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // ── SQLite veritabanını başlat ──
            try
            {
                DatabaseManager.Initialize();

                // İlk çalıştırmada örnek reçeteleri yükle
                var repo = new SqliteRecipeRepository();
                repo.SeedIfEmpty();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Veritabanı başlatılamadı:\n" + ex.Message +
                    "\n\nUygulama in-memory modda devam edecek.",
                    "DB Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // ── Kamera servisini başlat ──
            try
            {
                CameraService.Baslat();
            }
            catch { /* Kamera yoksa sessizce devam */ }

            // ── Operatör giriş ekranı ──
            using (var login = new FrmLogin())
            {
                if (login.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                {
                    // Kapat'a bastıysa uygulamadan çık
                    return;
                }
            }

            // PLC ayarlarını yükle
            AppSettings.Load();

            // Doğrudan üretim ekranı — tab yapısı kaldırıldı
            var recipeRepo = new SqliteRecipeRepository();
            var logSvc = new FileRunLogService();
            Application.Run(new FrmUretimWizard(recipeRepo, logSvc));
        }
    }
}
