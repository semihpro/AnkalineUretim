using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.Linq;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// SQLite tabanlı IRecipeRepository implementasyonu.
    /// SampleRecipeRepository'nin yerini alır — aynı interface, kalıcı veri.
    /// </summary>
    public class SqliteRecipeRepository : IRecipeRepository
    {
        // ─────────────────────────────────────────────────────────
        // IRecipeRepository
        // ─────────────────────────────────────────────────────────

        public IList<Recipe> Listele()
        {
            var recipes = new List<Recipe>();
            using (var conn = DatabaseManager.CreateConnection())
            {
                using (var cmd = new SQLiteCommand("SELECT * FROM Recipes ORDER BY CreatedAt DESC", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        recipes.Add(MapRecipe(reader));
                }

                // Her reçete için hammaddeler, adımlar yükle
                foreach (var recipe in recipes)
                {
                    LoadRawMaterials(conn, recipe);
                    LoadProcessSteps(conn, recipe);
                }
            }
            return recipes;
        }

        public Recipe Getir(string id)
        {
            Recipe recipe = null;
            using (var conn = DatabaseManager.CreateConnection())
            {
                using (var cmd = new SQLiteCommand("SELECT * FROM Recipes WHERE Id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                            recipe = MapRecipe(reader);
                    }
                }

                if (recipe != null)
                {
                    LoadRawMaterials(conn, recipe);
                    LoadProcessSteps(conn, recipe);
                }
            }
            return recipe;
        }

        // ─────────────────────────────────────────────────────────
        // Recipe CRUD
        // ─────────────────────────────────────────────────────────

        public void Kaydet(Recipe recipe)
        {
            using (var conn = DatabaseManager.CreateConnection())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    // Upsert — varsa güncelle, yoksa ekle
                    var existing = GetRecipeById(conn, recipe.Id);
                    if (existing != null)
                        UpdateRecipe(conn, recipe);
                    else
                        InsertRecipe(conn, recipe);

                    // Hammaddeler — sil ve yeniden ekle (basit yaklaşım)
                    DeleteRawMaterials(conn, recipe.Id);
                    foreach (var hm in recipe.Hammaddeler)
                    {
                        InsertRawMaterial(conn, recipe.Id, hm);
                        // Her hammaddenin lotlarını da ekle
                        foreach (var lot in hm.Lotlar)
                            InsertMaterialLot(conn, hm.Id, lot);
                    }

                    // Adımlar
                    DeleteProcessSteps(conn, recipe.Id);
                    foreach (var step in recipe.Adimlar)
                        InsertProcessStep(conn, recipe.Id, step);

                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public void Sil(string id)
        {
            using (var conn = DatabaseManager.CreateConnection())
            {
                // CASCADE ile alt tablolar da silinir
                using (var cmd = new SQLiteCommand("DELETE FROM Recipes WHERE Id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ─────────────────────────────────────────────────────────
        // Lot Yönetimi
        // ─────────────────────────────────────────────────────────

        /// <summary>Bir hammaddeye lot ekler. Dönen Id ile lot kaydedilir.</summary>
        public int LotEkle(int rawMaterialId, MaterialLot lot)
        {
            using (var conn = DatabaseManager.CreateConnection())
            {
                var sql = @"INSERT INTO MaterialLots (RawMaterialId, LotNo, MiktarKg, YukleyenOperator, YuklenmeTarihi)
                            VALUES (@rmId, @lotNo, @kg, @op, @tarih);
                            SELECT last_insert_rowid();";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@rmId", rawMaterialId);
                    cmd.Parameters.AddWithValue("@lotNo", lot.LotNo);
                    cmd.Parameters.AddWithValue("@kg", (double)lot.MiktarKg);
                    cmd.Parameters.AddWithValue("@op", (object)lot.YukleyenOperator ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@tarih", lot.YuklenmeTarihi.ToString("yyyy-MM-dd HH:mm:ss"));
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        /// <summary>Bir lotu siler.</summary>
        public void LotSil(int lotId)
        {
            using (var conn = DatabaseManager.CreateConnection())
            {
                using (var cmd = new SQLiteCommand("DELETE FROM MaterialLots WHERE Id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", lotId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>Bir hammaddenin tüm lotlarını getirir.</summary>
        public List<MaterialLot> LotlariGetir(int rawMaterialId)
        {
            var lots = new List<MaterialLot>();
            using (var conn = DatabaseManager.CreateConnection())
            {
                using (var cmd = new SQLiteCommand(
                    "SELECT * FROM MaterialLots WHERE RawMaterialId = @rmId ORDER BY Id", conn))
                {
                    cmd.Parameters.AddWithValue("@rmId", rawMaterialId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            lots.Add(MapMaterialLot(reader));
                    }
                }
            }
            return lots;
        }

        // ─────────────────────────────────────────────────────────
        // Dolum Yönetimi
        // ─────────────────────────────────────────────────────────

        public int DolumEkle(FillingEntry entry)
        {
            using (var conn = DatabaseManager.CreateConnection())
            {
                var sql = @"INSERT INTO FillingEntries (RecipeId, AmbalajTipi, Adet, BirimKg, ToplamKg, DolumTarihi)
                            VALUES (@rId, @tip, @adet, @birim, @toplam, @tarih);
                            SELECT last_insert_rowid();";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@rId", entry.RecipeId);
                    cmd.Parameters.AddWithValue("@tip", entry.AmbalajTipi);
                    cmd.Parameters.AddWithValue("@adet", entry.Adet);
                    cmd.Parameters.AddWithValue("@birim", (double)entry.BirimKg);
                    cmd.Parameters.AddWithValue("@toplam", (double)entry.ToplamKg);
                    cmd.Parameters.AddWithValue("@tarih", entry.DolumTarihi.ToString("yyyy-MM-dd HH:mm:ss"));
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        public void DolumSil(int entryId)
        {
            using (var conn = DatabaseManager.CreateConnection())
            {
                using (var cmd = new SQLiteCommand("DELETE FROM FillingEntries WHERE Id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", entryId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public List<FillingEntry> DolumlariGetir(string recipeId)
        {
            var entries = new List<FillingEntry>();
            using (var conn = DatabaseManager.CreateConnection())
            {
                using (var cmd = new SQLiteCommand(
                    "SELECT * FROM FillingEntries WHERE RecipeId = @rId ORDER BY Id", conn))
                {
                    cmd.Parameters.AddWithValue("@rId", recipeId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            entries.Add(MapFillingEntry(reader));
                    }
                }
            }
            return entries;
        }

        // ─────────────────────────────────────────────────────────
        // Seed — Örnek veri yükleme (demo için)
        // ─────────────────────────────────────────────────────────

        /// <summary>
        /// DB boşsa SampleRecipeRepository'deki verileri SQLite'a aktarır.
        /// Uygulama ilk çalıştığında bir kez çalışır.
        /// </summary>
        public void SeedIfEmpty()
        {
            using (var conn = DatabaseManager.CreateConnection())
            {
                using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Recipes", conn))
                {
                    long count = (long)cmd.ExecuteScalar();
                    if (count > 0) return;
                }
            }

            // In-memory reçeteleri alıp SQLite'a kaydet
            var sample = new SampleRecipeRepository();
            foreach (var recipe in sample.Listele())
                Kaydet(recipe);
        }

        // ─────────────────────────────────────────────────────────
        // Private Helpers
        // ─────────────────────────────────────────────────────────

        private Recipe GetRecipeById(SQLiteConnection conn, string id)
        {
            using (var cmd = new SQLiteCommand("SELECT * FROM Recipes WHERE Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read()) return MapRecipe(reader);
                }
            }
            return null;
        }

        private void InsertRecipe(SQLiteConnection conn, Recipe r)
        {
            var sql = @"INSERT INTO Recipes (Id, FormNo, UrunAdi, UrunKodu, UretimTarihi, UretimNo, ToplamKg, ProsesNotu, Notlar, Status, FireKg, IlaveKg)
                        VALUES (@id, @form, @ad, @kod, @tarih, @no, @kg, @proses, @not, @status, @fire, @ilave)";
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@id", r.Id);
                cmd.Parameters.AddWithValue("@form", (object)r.FormNo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ad", r.UrunAdi);
                cmd.Parameters.AddWithValue("@kod", (object)r.UrunKodu ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@tarih", r.UretimTarihi.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@no", (object)r.UretimNo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@kg", (double)r.ToplamKg);
                cmd.Parameters.AddWithValue("@proses", (object)r.ProsesNotu ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@not", (object)r.Notlar ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@status", "Aktif");
                cmd.Parameters.AddWithValue("@fire", 0.0);
                cmd.Parameters.AddWithValue("@ilave", 0.0);
                cmd.ExecuteNonQuery();
            }
        }

        private void UpdateRecipe(SQLiteConnection conn, Recipe r)
        {
            var sql = @"UPDATE Recipes SET FormNo=@form, UrunAdi=@ad, UrunKodu=@kod, UretimTarihi=@tarih,
                        UretimNo=@no, ToplamKg=@kg, ProsesNotu=@proses, Notlar=@not,
                        UpdatedAt=datetime('now','localtime') WHERE Id=@id";
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@id", r.Id);
                cmd.Parameters.AddWithValue("@form", (object)r.FormNo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ad", r.UrunAdi);
                cmd.Parameters.AddWithValue("@kod", (object)r.UrunKodu ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@tarih", r.UretimTarihi.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@no", (object)r.UretimNo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@kg", (double)r.ToplamKg);
                cmd.Parameters.AddWithValue("@proses", (object)r.ProsesNotu ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@not", (object)r.Notlar ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        private void InsertRawMaterial(SQLiteConnection conn, string recipeId, RawMaterial hm)
        {
            var sql = @"INSERT INTO RawMaterials (RecipeId, SiraNo, Yuzde, Ad, MiktarKg, IlaveKg)
                        VALUES (@rId, @sira, @yuzde, @ad, @kg, @ilave);
                        SELECT last_insert_rowid();";
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@rId", recipeId);
                cmd.Parameters.AddWithValue("@sira", hm.SiraNo);
                cmd.Parameters.AddWithValue("@yuzde", (double)hm.Yuzde);
                cmd.Parameters.AddWithValue("@ad", hm.Ad);
                cmd.Parameters.AddWithValue("@kg", (double)hm.MiktarKg);
                cmd.Parameters.AddWithValue("@ilave", (double)hm.Ilave);
                // Yeni eklenen Id'yi modele geri yaz
                hm.Id = Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private void DeleteRawMaterials(SQLiteConnection conn, string recipeId)
        {
            using (var cmd = new SQLiteCommand("DELETE FROM RawMaterials WHERE RecipeId = @rId", conn))
            {
                cmd.Parameters.AddWithValue("@rId", recipeId);
                cmd.ExecuteNonQuery();
            }
        }

        private void InsertMaterialLot(SQLiteConnection conn, int rawMaterialId, MaterialLot lot)
        {
            var sql = @"INSERT INTO MaterialLots (RawMaterialId, LotNo, MiktarKg, YukleyenOperator, YuklenmeTarihi)
                        VALUES (@rmId, @lotNo, @kg, @op, @tarih);
                        SELECT last_insert_rowid();";
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@rmId", rawMaterialId);
                cmd.Parameters.AddWithValue("@lotNo", lot.LotNo);
                cmd.Parameters.AddWithValue("@kg", (double)lot.MiktarKg);
                cmd.Parameters.AddWithValue("@op", (object)lot.YukleyenOperator ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@tarih", lot.YuklenmeTarihi.ToString("yyyy-MM-dd HH:mm:ss"));
                lot.Id = Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private void InsertProcessStep(SQLiteConnection conn, string recipeId, ProcessStep step)
        {
            var sql = @"INSERT INTO ProcessSteps (RecipeId, AdimNo, Tip, Aciklama, MakinaId, HedefSureSn, HedefHiz, HammaddeSiraNolari, Durum)
                        VALUES (@rId, @no, @tip, @ac, @mak, @sure, @hiz, @hmSiralar, @durum)";
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@rId", recipeId);
                cmd.Parameters.AddWithValue("@no", step.AdimNo);
                cmd.Parameters.AddWithValue("@tip", step.Tip.ToString());
                cmd.Parameters.AddWithValue("@ac", (object)step.Aciklama ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@mak", step.MakinaId.HasValue ? (object)step.MakinaId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@sure", step.HedefSureSn);
                cmd.Parameters.AddWithValue("@hiz", step.HedefHiz.HasValue ? (object)(double)step.HedefHiz.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@hmSiralar",
                    step.HammaddeSiraNolari.Count > 0
                        ? string.Join(",", step.HammaddeSiraNolari)
                        : (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@durum", step.Durum.ToString());
                cmd.ExecuteNonQuery();
            }
        }

        private void DeleteProcessSteps(SQLiteConnection conn, string recipeId)
        {
            using (var cmd = new SQLiteCommand("DELETE FROM ProcessSteps WHERE RecipeId = @rId", conn))
            {
                cmd.Parameters.AddWithValue("@rId", recipeId);
                cmd.ExecuteNonQuery();
            }
        }

        private void LoadRawMaterials(SQLiteConnection conn, Recipe recipe)
        {
            recipe.Hammaddeler = new List<RawMaterial>();
            using (var cmd = new SQLiteCommand(
                "SELECT * FROM RawMaterials WHERE RecipeId = @rId ORDER BY SiraNo", conn))
            {
                cmd.Parameters.AddWithValue("@rId", recipe.Id);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        recipe.Hammaddeler.Add(MapRawMaterial(reader));
                }
            }

            // Her hammadde için lotları yükle
            foreach (var hm in recipe.Hammaddeler)
            {
                hm.Lotlar = new List<MaterialLot>();
                using (var cmd = new SQLiteCommand(
                    "SELECT * FROM MaterialLots WHERE RawMaterialId = @rmId ORDER BY Id", conn))
                {
                    cmd.Parameters.AddWithValue("@rmId", hm.Id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            hm.Lotlar.Add(MapMaterialLot(reader));
                    }
                }
            }
        }

        private void LoadProcessSteps(SQLiteConnection conn, Recipe recipe)
        {
            recipe.Adimlar = new List<ProcessStep>();
            using (var cmd = new SQLiteCommand(
                "SELECT * FROM ProcessSteps WHERE RecipeId = @rId ORDER BY AdimNo", conn))
            {
                cmd.Parameters.AddWithValue("@rId", recipe.Id);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        recipe.Adimlar.Add(MapProcessStep(reader));
                }
            }
        }

        // ─────────────────────────────────────────────────────────
        // Mapping
        // ─────────────────────────────────────────────────────────

        private static Recipe MapRecipe(SQLiteDataReader r)
        {
            return new Recipe
            {
                Id = r["Id"].ToString(),
                FormNo = r["FormNo"] as string,
                UrunAdi = r["UrunAdi"].ToString(),
                UrunKodu = r["UrunKodu"] as string,
                UretimTarihi = DateTime.TryParse(r["UretimTarihi"]?.ToString(), out var dt) ? dt : DateTime.Today,
                UretimNo = r["UretimNo"] as string,
                ToplamKg = Convert.ToDecimal(r["ToplamKg"]),
                ProsesNotu = r["ProsesNotu"] as string,
                Notlar = r["Notlar"] as string
            };
        }

        private static RawMaterial MapRawMaterial(SQLiteDataReader r)
        {
            return new RawMaterial
            {
                Id = Convert.ToInt32(r["Id"]),
                SiraNo = Convert.ToInt32(r["SiraNo"]),
                Yuzde = Convert.ToDecimal(r["Yuzde"]),
                Ad = r["Ad"].ToString(),
                MiktarKg = Convert.ToDecimal(r["MiktarKg"]),
                Ilave = Convert.ToDecimal(r["IlaveKg"])
            };
        }

        private static MaterialLot MapMaterialLot(SQLiteDataReader r)
        {
            return new MaterialLot
            {
                Id = Convert.ToInt32(r["Id"]),
                RawMaterialId = Convert.ToInt32(r["RawMaterialId"]),
                LotNo = r["LotNo"].ToString(),
                MiktarKg = Convert.ToDecimal(r["MiktarKg"]),
                YukleyenOperator = r["YukleyenOperator"] as string,
                YuklenmeTarihi = DateTime.TryParse(r["YuklenmeTarihi"]?.ToString(), out var dt)
                    ? dt : DateTime.Now
            };
        }

        private static ProcessStep MapProcessStep(SQLiteDataReader r)
        {
            var step = new ProcessStep
            {
                AdimNo = Convert.ToInt32(r["AdimNo"]),
                Aciklama = r["Aciklama"] as string,
                MakinaId = r["MakinaId"] != DBNull.Value ? (int?)Convert.ToInt32(r["MakinaId"]) : null,
                HedefSureSn = Convert.ToInt32(r["HedefSureSn"]),
                HedefHiz = r["HedefHiz"] != DBNull.Value ? (decimal?)Convert.ToDecimal(r["HedefHiz"]) : null,
                HammaddeSiraNolari = new List<int>()
            };

            // Tip enum parse
            if (Enum.TryParse(r["Tip"].ToString(), out StepType tip))
                step.Tip = tip;

            // Durum enum parse
            if (Enum.TryParse(r["Durum"].ToString(), out StepStatus durum))
                step.Durum = durum;

            // "1,2,3" → List<int>
            var siralar = r["HammaddeSiraNolari"] as string;
            if (!string.IsNullOrWhiteSpace(siralar))
            {
                foreach (var s in siralar.Split(','))
                {
                    if (int.TryParse(s.Trim(), out int siraNo))
                        step.HammaddeSiraNolari.Add(siraNo);
                }
            }

            return step;
        }

        private static FillingEntry MapFillingEntry(SQLiteDataReader r)
        {
            return new FillingEntry
            {
                Id = Convert.ToInt32(r["Id"]),
                RecipeId = r["RecipeId"].ToString(),
                AmbalajTipi = r["AmbalajTipi"].ToString(),
                Adet = Convert.ToInt32(r["Adet"]),
                BirimKg = Convert.ToDecimal(r["BirimKg"]),
                ToplamKg = Convert.ToDecimal(r["ToplamKg"]),
                DolumTarihi = DateTime.TryParse(r["DolumTarihi"]?.ToString(), out var dt)
                    ? dt : DateTime.Now
            };
        }
    }
}
