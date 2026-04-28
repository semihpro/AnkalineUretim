using System;

namespace WindowsFormsApp1.Models
{
    /// <summary>
    /// Üretim makinesi tanımı.
    /// N adet dinamik makine desteklenir — sol panel listesinde gösterilir.
    /// Her makine aynı anda en fazla bir aktif batch çalıştırır.
    /// </summary>
    public class Machine
    {
        public int Id { get; set; }                              // 1, 2, 3, ...
        public string Ad { get; set; }                           // "Makina 1", "Dispers 2" vb.
        public MachineDurum Durum { get; set; } = MachineDurum.Bos;

        public string AktifBatchId { get; set; }                 // Şu an çalışan batch (null = boş)
        public string AktifOperator { get; set; }                // Makinadaki operatör

        // Modbus bağlantı bilgileri (opsiyonel — her makine farklı IP/port olabilir)
        public string ModbusIp { get; set; }
        public int ModbusPort { get; set; } = 502;
        public int ModbusSlaveId { get; set; } = 1;

        // Makine kapasitesi (opsiyonel)
        public decimal? MaksKapasiteKg { get; set; }

        public bool Aktif { get; set; } = true;                  // Pasif makine listede gösterilmez
        public DateTime OlusturmaTarihi { get; set; }

        public Machine()
        {
            OlusturmaTarihi = DateTime.Now;
        }

        /// <summary>
        /// Makine meşgul mü?
        /// </summary>
        public bool Mesgul
        {
            get { return !string.IsNullOrEmpty(AktifBatchId); }
        }

        public override string ToString()
        {
            return string.Format("{0} [{1}]", Ad, Durum);
        }
    }

    public enum MachineDurum
    {
        Bos,               // Makine boşta, batch atanabilir
        Calisiyor,         // Aktif üretim var
        Beklemede,         // Batch beklemede (lab, malzeme vb.)
        Ariza,             // Makine arızalı
        Bakim              // Planlı bakımda
    }
}
