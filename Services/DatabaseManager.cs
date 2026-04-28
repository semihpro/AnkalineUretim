using System;
using System.Data.SQLite;
using System.IO;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// SQLite veritabanı yöneticisi.
    /// Uygulama başlangıcında çağrılır, tabloları oluşturur/günceller.
    /// DB dosyası exe yanında "production.db" olarak durur — taşınabilir.
    /// </summary>
    public static class DatabaseManager
    {
        private static string _dbPath;
        private static string _connectionString;

        /// <summary>
        /// Veritabanı dosyasının tam yolu.
        /// </summary>
        public static string DbPath
        {
            get
            {
                if (_dbPath == null)
                {
                    string dir = AppDomain.CurrentDomain.BaseDirectory;
                    _dbPath = Path.Combine(dir, "production.db");
                }
                return _dbPath;
            }
        }

        /// <summary>
        /// SQLite connection string.
        /// </summary>
        public static string ConnectionString
        {
            get
            {
                if (_connectionString == null)
                    _connectionString = "Data Source=" + DbPath + ";Version=3;";
                return _connectionString;
            }
        }

        /// <summary>
        /// Yeni bir bağlantı oluşturur. using ile kullanılmalı.
        /// </summary>
        public static SQLiteConnection CreateConnection()
        {
            var conn = new SQLiteConnection(ConnectionString);
            conn.Open();
            // WAL mode — daha iyi concurrent read performansı
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA journal_mode=WAL;";
                cmd.ExecuteNonQuery();
            }
            return conn;
        }

        /// <summary>
        /// Uygulama başlangıcında bir kez çağrılır.
        /// Tabloları yoksa oluşturur (IF NOT EXISTS).
        /// </summary>
        public static void Initialize()
        {
            // DB dosyası yoksa SQLite otomatik oluşturur
            using (var conn = CreateConnection())
            {
                // FK desteğini aç
                ExecuteNonQuery(conn, "PRAGMA foreign_keys = ON;");

                // Reçete şablon tabloları
                ExecuteNonQuery(conn, CreateRecipesTable);
                ExecuteNonQuery(conn, CreateRawMaterialsTable);
                ExecuteNonQuery(conn, CreateMaterialLotsTable);
                ExecuteNonQuery(conn, CreateProcessStepsTable);
                ExecuteNonQuery(conn, CreateFillingEntriesTable);
                ExecuteNonQuery(conn, CreateQualityTestsTable);

                // Faz 1 — Batch / Makine tabloları
                ExecuteNonQuery(conn, CreateMachinesTable);
                ExecuteNonQuery(conn, CreateBatchesTable);
                ExecuteNonQuery(conn, CreateBatchStepsTable);
                ExecuteNonQuery(conn, CreateBatchStopRecordsTable);
                ExecuteNonQuery(conn, CreateBatchExtendedTimesTable);
                ExecuteNonQuery(conn, CreateLabResultsTable);
                ExecuteNonQuery(conn, CreateBatchTransfersTable);

                // Migrations — mevcut DB'lere yeni sütunlar ekle
                MigrateAddColumn(conn, "Batches", "UretilenKg", "REAL NOT NULL DEFAULT 0");
                MigrateAddColumn(conn, "Batches", "PartNo", "INTEGER NOT NULL DEFAULT 1");
                MigrateAddColumn(conn, "Batches", "ParentBatchId", "TEXT");

                // Varsayılan makineler (ilk çalışmada)
                EnsureDefaultMachines(conn);
            }
        }

        /// <summary>Sütun yoksa ekler — idempotent migration.</summary>
        private static void MigrateAddColumn(SQLiteConnection conn, string table, string column, string type)
        {
            try
            {
                using (var cmd = new SQLiteCommand(
                    string.Format("ALTER TABLE {0} ADD COLUMN {1} {2}", table, column, type), conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
            catch { /* zaten var — yoksay */ }
        }

        /// <summary>
        /// İlk çalışmada 2 varsayılan makine oluşturur. Daha sonra ayarlardan eklenebilir.
        /// </summary>
        private static void EnsureDefaultMachines(SQLiteConnection conn)
        {
            using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Machines", conn))
            {
                long count = (long)cmd.ExecuteScalar();
                if (count == 0)
                {
                    ExecuteNonQuery(conn,
                        "INSERT INTO Machines (Ad, ModbusIp, ModbusPort, ModbusSlaveId) VALUES ('Makina 1', '192.168.1.58', 502, 1);");
                    ExecuteNonQuery(conn,
                        "INSERT INTO Machines (Ad, ModbusIp, ModbusPort, ModbusSlaveId) VALUES ('Makina 2', '192.168.1.59', 502, 1);");
                }
            }
        }

        private static void ExecuteNonQuery(SQLiteConnection conn, string sql)
        {
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                cmd.ExecuteNonQuery();
            }
        }

        // ─────────────────────────────────────────────────────────
        // DDL — Tablo Tanımları
        // ─────────────────────────────────────────────────────────

        private const string CreateRecipesTable = @"
CREATE TABLE IF NOT EXISTS Recipes (
    Id              TEXT PRIMARY KEY,
    FormNo          TEXT,
    UrunAdi         TEXT NOT NULL,
    UrunKodu        TEXT,
    UretimTarihi    TEXT,
    UretimNo        TEXT,
    ToplamKg        REAL NOT NULL DEFAULT 0,
    ProsesNotu      TEXT,
    Notlar          TEXT,
    Status          TEXT NOT NULL DEFAULT 'Aktif',
    FireKg          REAL NOT NULL DEFAULT 0,
    IlaveKg         REAL NOT NULL DEFAULT 0,
    CreatedAt       TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    UpdatedAt       TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);";

        private const string CreateRawMaterialsTable = @"
CREATE TABLE IF NOT EXISTS RawMaterials (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    RecipeId    TEXT NOT NULL REFERENCES Recipes(Id) ON DELETE CASCADE,
    SiraNo      INTEGER NOT NULL,
    Yuzde       REAL NOT NULL DEFAULT 0,
    Ad          TEXT NOT NULL,
    MiktarKg    REAL NOT NULL DEFAULT 0,
    IlaveKg     REAL NOT NULL DEFAULT 0
);";

        private const string CreateMaterialLotsTable = @"
CREATE TABLE IF NOT EXISTS MaterialLots (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    RawMaterialId   INTEGER NOT NULL REFERENCES RawMaterials(Id) ON DELETE CASCADE,
    BatchId         TEXT,
    LotNo           TEXT NOT NULL,
    MiktarKg        REAL NOT NULL DEFAULT 0,
    YukleyenOperator TEXT,
    YuklenmeTarihi  TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);";

        private const string CreateProcessStepsTable = @"
CREATE TABLE IF NOT EXISTS ProcessSteps (
    Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    RecipeId            TEXT NOT NULL REFERENCES Recipes(Id) ON DELETE CASCADE,
    AdimNo              INTEGER NOT NULL,
    Tip                 TEXT NOT NULL,
    Aciklama            TEXT,
    MakinaId            INTEGER,
    HedefSureSn         INTEGER NOT NULL DEFAULT 0,
    HedefHiz            REAL,
    HammaddeSiraNolari  TEXT,
    Durum               TEXT NOT NULL DEFAULT 'Bekliyor'
);";

        private const string CreateFillingEntriesTable = @"
CREATE TABLE IF NOT EXISTS FillingEntries (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    RecipeId        TEXT NOT NULL REFERENCES Recipes(Id) ON DELETE CASCADE,
    AmbalajTipi     TEXT NOT NULL,
    Adet            INTEGER NOT NULL DEFAULT 0,
    BirimKg         REAL NOT NULL DEFAULT 0,
    ToplamKg        REAL NOT NULL DEFAULT 0,
    DolumTarihi     TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);";

        private const string CreateQualityTestsTable = @"
CREATE TABLE IF NOT EXISTS QualityTests (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    RecipeId        TEXT NOT NULL REFERENCES Recipes(Id) ON DELETE CASCADE,
    TestAdi         TEXT NOT NULL,
    StandartDeger   TEXT,
    Birim           TEXT,
    OlculenDeger    TEXT,
    Sonuc           TEXT,
    KontrolTarihi   TEXT,
    KontrolEden     TEXT
);";

        // ─────────────────────────────────────────────────────────
        // Faz 1 — Makine ve Batch Tabloları
        // ─────────────────────────────────────────────────────────

        private const string CreateMachinesTable = @"
CREATE TABLE IF NOT EXISTS Machines (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    Ad              TEXT NOT NULL,
    Durum           TEXT NOT NULL DEFAULT 'Bos',
    AktifBatchId    TEXT,
    AktifOperator   TEXT,
    ModbusIp        TEXT,
    ModbusPort      INTEGER NOT NULL DEFAULT 502,
    ModbusSlaveId   INTEGER NOT NULL DEFAULT 1,
    MaksKapasiteKg  REAL,
    Aktif           INTEGER NOT NULL DEFAULT 1,
    OlusturmaTarihi TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);";

        private const string CreateBatchesTable = @"
CREATE TABLE IF NOT EXISTS Batches (
    Id              TEXT PRIMARY KEY,
    RecipeId        TEXT NOT NULL REFERENCES Recipes(Id),
    MakinaId        INTEGER NOT NULL REFERENCES Machines(Id),
    HedefKg         REAL NOT NULL DEFAULT 0,
    UretilenKg      REAL NOT NULL DEFAULT 0,
    Durum           TEXT NOT NULL DEFAULT 'Hazirlaniyor',
    Operator        TEXT,
    OlusturmaTarihi TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    BaslamaTarihi   TEXT,
    BitisTarihi     TEXT,
    PartNo          INTEGER NOT NULL DEFAULT 1,
    ParentBatchId   TEXT,
    Notlar          TEXT
);";

        private const string CreateBatchStepsTable = @"
CREATE TABLE IF NOT EXISTS BatchSteps (
    Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    BatchId             TEXT NOT NULL REFERENCES Batches(Id) ON DELETE CASCADE,
    AdimNo              INTEGER NOT NULL,
    Tip                 TEXT NOT NULL,
    Aciklama            TEXT,
    HedefSureSn         INTEGER NOT NULL DEFAULT 0,
    HedefHiz            REAL,
    HammaddeSiraNolari  TEXT,
    Durum               TEXT NOT NULL DEFAULT 'Bekliyor',
    KalanSureSn         INTEGER NOT NULL DEFAULT 0,
    GercekCalismaSn     INTEGER NOT NULL DEFAULT 0,
    ToplamDurusSn       INTEGER NOT NULL DEFAULT 0,
    ToplamEkSureSn      INTEGER NOT NULL DEFAULT 0,
    BaslamaZamani       TEXT,
    BitisZamani         TEXT,
    KismiOnay           INTEGER NOT NULL DEFAULT 0,
    Kaynak              TEXT NOT NULL DEFAULT 'Recete',
    Operator            TEXT,
    Notlar              TEXT
);";

        private const string CreateBatchStopRecordsTable = @"
CREATE TABLE IF NOT EXISTS BatchStopRecords (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    BatchStepId     INTEGER NOT NULL REFERENCES BatchSteps(Id) ON DELETE CASCADE,
    Baslangic       TEXT NOT NULL,
    Bitis           TEXT,
    Sebep           TEXT NOT NULL DEFAULT 'Manuel',
    Aciklama        TEXT,
    SureSn          INTEGER NOT NULL DEFAULT 0
);";

        private const string CreateBatchExtendedTimesTable = @"
CREATE TABLE IF NOT EXISTS BatchExtendedTimes (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    BatchStepId     INTEGER NOT NULL REFERENCES BatchSteps(Id) ON DELETE CASCADE,
    Zaman           TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    EklenenSn       INTEGER NOT NULL DEFAULT 0,
    Sebep           TEXT
);";

        private const string CreateLabResultsTable = @"
CREATE TABLE IF NOT EXISTS LabResults (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    BatchStepId     INTEGER NOT NULL REFERENCES BatchSteps(Id) ON DELETE CASCADE,
    BatchId         TEXT NOT NULL REFERENCES Batches(Id),
    NumuneNo        INTEGER NOT NULL DEFAULT 1,
    Sonuc           TEXT NOT NULL DEFAULT 'Bekliyor',
    TestAdi         TEXT,
    StandartDeger   TEXT,
    OlculenDeger    TEXT,
    Birim           TEXT,
    Notlar          TEXT,
    Operator        TEXT,
    NumuneZamani    TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    SonucZamani     TEXT
);";

        private const string CreateBatchTransfersTable = @"
CREATE TABLE IF NOT EXISTS BatchTransfers (
    Id                      INTEGER PRIMARY KEY AUTOINCREMENT,
    BatchId                 TEXT NOT NULL REFERENCES Batches(Id),
    EskiMakinaId            INTEGER NOT NULL,
    YeniMakinaId            INTEGER NOT NULL,
    Sebep                   TEXT NOT NULL DEFAULT 'Diger',
    Aciklama                TEXT,
    Operator                TEXT,
    TransferZamani          TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    TransferAnindakiAdimNo  INTEGER NOT NULL DEFAULT 0,
    KalanSureSn             INTEGER NOT NULL DEFAULT 0
);";
    }
}
