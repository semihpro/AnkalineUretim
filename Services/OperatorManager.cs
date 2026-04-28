using System;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// Aktif operatör bilgisini uygulama genelinde tutar.
    /// Şimdilik şifresiz — ileride kullanıcı yönetimi eklenecek.
    /// </summary>
    public static class OperatorManager
    {
        /// <summary>Şu an giriş yapmış operatör adı.</summary>
        public static string AktifOperator { get; set; }

        /// <summary>Giriş zamanı.</summary>
        public static DateTime GirisZamani { get; set; }

        /// <summary>Tanımlı operatörler (ileride DB'den çekilecek).</summary>
        public static readonly string[] Operatorler = { "Semih", "Caner", "Demet" };

        /// <summary>Operatör giriş yaptı mı?</summary>
        public static bool GirisYapildi
        {
            get { return !string.IsNullOrEmpty(AktifOperator); }
        }

        /// <summary>Operatör çıkış yapar.</summary>
        public static void CikisYap()
        {
            AktifOperator = null;
        }
    }
}
