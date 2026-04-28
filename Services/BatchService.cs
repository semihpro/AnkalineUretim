using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// Batch CRUD ve yaşam döngüsü yönetimi.
    /// Tüm DB işlemleri bu servis üzerinden yapılır.
    /// </summary>
    public class BatchService
    {
        // ═══════════════════════════════════════════════════════════
        // MAKİNE İŞLEMLERİ
        // ═══════════════════════════════════════════════════════════

        /// <summary>Aktif makineleri listeler.</summary>
        public List<Machine> MakineleriGetir()
        {
            var list = new List<Machine>();
            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand("SELECT * FROM Machines WHERE Aktif = 1 ORDER BY Id", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    list.Add(ReadMachine(r));
            }
            return list;
        }

        /// <summary>Tek makine getirir.</summary>
        public Machine MakinaGetir(int id)
        {
            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand("SELECT * FROM Machines WHERE Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read()) return ReadMachine(r);
                }
            }
            return null;
        }

        /// <summary>Makine durumunu günceller.</summary>
        public void MakinaDurumGuncelle(int makinaId, MachineDurum durum, string aktifBatchId = null, string operatorAd = null)
        {
            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(@"
                UPDATE Machines SET Durum = @durum, AktifBatchId = @batchId, AktifOperator = @op
                WHERE Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@durum", durum.ToString());
                cmd.Parameters.AddWithValue("@batchId", (object)aktifBatchId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@op", (object)operatorAd ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@id", makinaId);
                cmd.ExecuteNonQuery();
            }
        }

        // ═══════════════════════════════════════════════════════════
        // BATCH İŞLEMLERİ
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Yeni batch oluşturur. Recipe'den adımları kopyalar.
        /// </summary>
        public Batch BatchOlustur(Recipe recipe, int makinaId, decimal hedefKg, string operatorAd)
        {
            string batchId = GenerateBatchId(recipe.Id);

            var batch = new Batch
            {
                Id = batchId,
                RecipeId = recipe.Id,
                MakinaId = makinaId,
                HedefKg = hedefKg,
                Durum = BatchDurum.Hazirlaniyor,
                Operator = operatorAd,
                OlusturmaTarihi = DateTime.Now
            };

            // Adımları kopyala
            foreach (var ps in recipe.Adimlar)
            {
                batch.Adimlar.Add(BatchStep.FromProcessStep(ps, batchId));
            }

            // Hammaddeleri kopyala (oranla hesapla)
            decimal oran = hedefKg / (recipe.ToplamKg > 0 ? recipe.ToplamKg : 1);
            foreach (var hm in recipe.Hammaddeler)
            {
                batch.Hammaddeler.Add(new RawMaterial
                {
                    SiraNo = hm.SiraNo,
                    Yuzde = hm.Yuzde,
                    Ad = hm.Ad,
                    MiktarKg = Math.Round(hm.MiktarKg * oran, 3),
                    Ilave = 0
                });
            }

            // DB'ye kaydet
            SaveBatchToDB(batch);

            return batch;
        }

        /// <summary>Batch'i başlatır.</summary>
        public void BatchBaslat(Batch batch)
        {
            batch.Durum = BatchDurum.Uretimde;
            batch.BaslamaTarihi = DateTime.Now;

            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(@"
                UPDATE Batches SET Durum = 'Uretimde', BaslamaTarihi = @t WHERE Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@t", batch.BaslamaTarihi.Value.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@id", batch.Id);
                cmd.ExecuteNonQuery();
            }

            MakinaDurumGuncelle(batch.MakinaId, MachineDurum.Calisiyor, batch.Id, batch.Operator);
        }

        /// <summary>Üretilen miktarı günceller.</summary>
        public void UretilenKgGuncelle(Batch batch, decimal uretilenKg)
        {
            batch.UretilenKg = uretilenKg;
            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand("UPDATE Batches SET UretilenKg = @kg WHERE Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@kg", (double)uretilenKg);
                cmd.Parameters.AddWithValue("@id", batch.Id);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Kalan üründen devam batch'i oluşturur (Part 2, 3, ...).
        /// Ana batch'in reçetesini kullanır, kalan miktarla oranlar.
        /// </summary>
        public Batch DevamBatchOlustur(Batch anaBatch, Recipe recipe, int makinaId, decimal kalanKg, string operatorAd)
        {
            // Sonraki part numarasını bul
            int sonrakiPart = 2;
            string parentId = anaBatch.ParentBatchId ?? anaBatch.Id;
            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(
                "SELECT MAX(PartNo) FROM Batches WHERE (Id = @pid OR ParentBatchId = @pid)", conn))
            {
                cmd.Parameters.AddWithValue("@pid", parentId);
                var result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                    sonrakiPart = Convert.ToInt32(result) + 1;
            }

            string batchId = GenerateBatchId(recipe.Id);

            var batch = new Batch
            {
                Id = batchId,
                RecipeId = recipe.Id,
                MakinaId = makinaId,
                HedefKg = kalanKg,
                Durum = BatchDurum.Hazirlaniyor,
                Operator = operatorAd,
                OlusturmaTarihi = DateTime.Now,
                PartNo = sonrakiPart,
                ParentBatchId = parentId
            };

            // Adımları kopyala
            foreach (var ps in recipe.Adimlar)
                batch.Adimlar.Add(BatchStep.FromProcessStep(ps, batchId));

            // Hammaddeleri kalan oranla hesapla
            decimal oran = kalanKg / (recipe.ToplamKg > 0 ? recipe.ToplamKg : 1);
            foreach (var hm in recipe.Hammaddeler)
            {
                batch.Hammaddeler.Add(new RawMaterial
                {
                    SiraNo = hm.SiraNo,
                    Yuzde = hm.Yuzde,
                    Ad = hm.Ad,
                    MiktarKg = Math.Round(hm.MiktarKg * oran, 3),
                    Ilave = 0
                });
            }

            SaveBatchToDB(batch);
            return batch;
        }

        /// <summary>Batch'i tamamlar.</summary>
        public void BatchTamamla(Batch batch)
        {
            batch.Durum = BatchDurum.Tamamlandi;
            batch.BitisTarihi = DateTime.Now;

            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(@"
                UPDATE Batches SET Durum = 'Tamamlandi', BitisTarihi = @t WHERE Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@t", batch.BitisTarihi.Value.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@id", batch.Id);
                cmd.ExecuteNonQuery();
            }

            MakinaDurumGuncelle(batch.MakinaId, MachineDurum.Bos, null, null);
        }

        /// <summary>Batch'i iptal eder.</summary>
        public void BatchIptal(Batch batch, string sebep)
        {
            batch.Durum = BatchDurum.Iptal;
            batch.BitisTarihi = DateTime.Now;
            batch.Notlar = (batch.Notlar ?? "") + "\n[İPTAL] " + sebep;

            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(@"
                UPDATE Batches SET Durum = 'Iptal', BitisTarihi = @t, Notlar = @n WHERE Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@t", batch.BitisTarihi.Value.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@n", batch.Notlar);
                cmd.Parameters.AddWithValue("@id", batch.Id);
                cmd.ExecuteNonQuery();
            }

            MakinaDurumGuncelle(batch.MakinaId, MachineDurum.Bos, null, null);
        }

        /// <summary>Batch'i bekemeye alır.</summary>
        public void BatchBeklet(Batch batch)
        {
            batch.Durum = BatchDurum.Beklemede;
            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand("UPDATE Batches SET Durum = 'Beklemede' WHERE Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", batch.Id);
                cmd.ExecuteNonQuery();
            }
            MakinaDurumGuncelle(batch.MakinaId, MachineDurum.Beklemede, batch.Id, batch.Operator);
        }

        /// <summary>Bir makinadaki aktif batch'i getirir.</summary>
        public Batch AktifBatchGetir(int makinaId)
        {
            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT * FROM Batches
                WHERE MakinaId = @mid AND Durum IN ('Hazirlaniyor','Uretimde','Beklemede')
                ORDER BY OlusturmaTarihi DESC LIMIT 1", conn))
            {
                cmd.Parameters.AddWithValue("@mid", makinaId);
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        var batch = ReadBatch(r);
                        LoadBatchDetails(batch, conn);
                        return batch;
                    }
                }
            }
            return null;
        }

        /// <summary>Bir recipe'ye ait tüm batch'leri listeler.</summary>
        public List<Batch> BatchleriListele(string recipeId = null)
        {
            var list = new List<Batch>();
            string sql = recipeId != null
                ? "SELECT * FROM Batches WHERE RecipeId = @rid ORDER BY OlusturmaTarihi DESC"
                : "SELECT * FROM Batches ORDER BY OlusturmaTarihi DESC";

            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(sql, conn))
            {
                if (recipeId != null)
                    cmd.Parameters.AddWithValue("@rid", recipeId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        list.Add(ReadBatch(r));
                }
            }
            return list;
        }

        // ═══════════════════════════════════════════════════════════
        // BATCHSTEP İŞLEMLERİ
        // ═══════════════════════════════════════════════════════════

        /// <summary>Adım durumunu günceller.</summary>
        public void AdimDurumGuncelle(BatchStep adim)
        {
            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(@"
                UPDATE BatchSteps SET
                    Durum = @durum, KalanSureSn = @kalan, GercekCalismaSn = @gercek,
                    ToplamDurusSn = @durus, ToplamEkSureSn = @eksure,
                    BaslamaZamani = @baslama, BitisZamani = @bitis,
                    KismiOnay = @kismi, Operator = @op, Notlar = @not
                WHERE Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@durum", adim.Durum.ToString());
                cmd.Parameters.AddWithValue("@kalan", adim.KalanSureSn);
                cmd.Parameters.AddWithValue("@gercek", adim.GercekCalismaSn);
                cmd.Parameters.AddWithValue("@durus", adim.ToplamDurusSn);
                cmd.Parameters.AddWithValue("@eksure", adim.ToplamEkSureSn);
                cmd.Parameters.AddWithValue("@baslama", adim.BaslamaZamani.HasValue
                    ? adim.BaslamaZamani.Value.ToString("yyyy-MM-dd HH:mm:ss") : (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@bitis", adim.BitisZamani.HasValue
                    ? adim.BitisZamani.Value.ToString("yyyy-MM-dd HH:mm:ss") : (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@kismi", adim.KismiOnay ? 1 : 0);
                cmd.Parameters.AddWithValue("@op", (object)adim.Operator ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@not", (object)adim.Notlar ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@id", adim.Id);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>KalanSureSn'yi hızlıca günceller (her saniye timer'dan çağrılır).</summary>
        public void KalanSureGuncelle(int batchStepId, int kalanSn, int gercekCalismaSn)
        {
            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(@"
                UPDATE BatchSteps SET KalanSureSn = @k, GercekCalismaSn = @g WHERE Id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@k", kalanSn);
                cmd.Parameters.AddWithValue("@g", gercekCalismaSn);
                cmd.Parameters.AddWithValue("@id", batchStepId);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>Duruş kaydı ekler.</summary>
        public void DurusEkle(BatchStep adim, StopRecord durus)
        {
            adim.Duruslar.Add(durus);

            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(@"
                INSERT INTO BatchStopRecords (BatchStepId, Baslangic, Bitis, Sebep, Aciklama, SureSn)
                VALUES (@sid, @bas, @bit, @seb, @ack, @sure)", conn))
            {
                cmd.Parameters.AddWithValue("@sid", adim.Id);
                cmd.Parameters.AddWithValue("@bas", durus.Baslangic.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@bit", durus.Bitis.HasValue
                    ? durus.Bitis.Value.ToString("yyyy-MM-dd HH:mm:ss") : (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@seb", durus.Sebep.ToString());
                cmd.Parameters.AddWithValue("@ack", (object)durus.Aciklama ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@sure", durus.SureSn);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>Ek süre kaydı ekler. Negatif EklenenSn = süre düşürme.</summary>
        public void EkSureEkle(BatchStep adim, ExtendedTimeRecord ek)
        {
            adim.EkSureler.Add(ek);
            adim.ToplamEkSureSn += ek.EklenenSn;
            adim.KalanSureSn += ek.EklenenSn;
            if (adim.KalanSureSn < 0) adim.KalanSureSn = 0;

            using (var conn = DatabaseManager.CreateConnection())
            {
                using (var cmd = new SQLiteCommand(@"
                    INSERT INTO BatchExtendedTimes (BatchStepId, Zaman, EklenenSn, Sebep)
                    VALUES (@sid, @z, @sn, @seb)", conn))
                {
                    cmd.Parameters.AddWithValue("@sid", adim.Id);
                    cmd.Parameters.AddWithValue("@z", ek.Zaman.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.Parameters.AddWithValue("@sn", ek.EklenenSn);
                    cmd.Parameters.AddWithValue("@seb", (object)ek.Sebep ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }

                // BatchStep'teki toplam ek süre ve kalan süreyi de güncelle
                using (var cmd2 = new SQLiteCommand(@"
                    UPDATE BatchSteps SET ToplamEkSureSn = @te, KalanSureSn = @k WHERE Id = @id", conn))
                {
                    cmd2.Parameters.AddWithValue("@te", adim.ToplamEkSureSn);
                    cmd2.Parameters.AddWithValue("@k", adim.KalanSureSn);
                    cmd2.Parameters.AddWithValue("@id", adim.Id);
                    cmd2.ExecuteNonQuery();
                }
            }
        }

        /// <summary>Lab red sonrası yeni adım ekler (Kaynak = "LabRed").
        /// sureSn > 0 ise Karistirma, sureSn == 0 ise LabNumune tipi oluşturur.</summary>
        public BatchStep LabRedAdimEkle(Batch batch, int sonraAdimNo, string aciklama, int sureSn, decimal? hiz)
        {
            StepType tip = sureSn > 0 ? StepType.Karistirma : StepType.LabNumune;

            var yeniAdim = new BatchStep
            {
                BatchId = batch.Id,
                AdimNo = sonraAdimNo,
                Tip = tip,
                Aciklama = aciklama,
                HedefSureSn = sureSn,
                KalanSureSn = sureSn,
                HedefHiz = hiz,
                Durum = StepStatus.Bekliyor,
                Kaynak = "LabRed"
            };

            // Sonraki adımların numaralarını kaydır
            foreach (var a in batch.Adimlar)
            {
                if (a.AdimNo >= sonraAdimNo)
                    a.AdimNo++;
            }

            // DB'ye kaydet
            using (var conn = DatabaseManager.CreateConnection())
            {
                // Mevcut adımları kaydır
                using (var cmd = new SQLiteCommand(@"
                    UPDATE BatchSteps SET AdimNo = AdimNo + 1
                    WHERE BatchId = @bid AND AdimNo >= @no", conn))
                {
                    cmd.Parameters.AddWithValue("@bid", batch.Id);
                    cmd.Parameters.AddWithValue("@no", sonraAdimNo);
                    cmd.ExecuteNonQuery();
                }

                // Yeni adımı ekle
                using (var cmd = new SQLiteCommand(@"
                    INSERT INTO BatchSteps (BatchId, AdimNo, Tip, Aciklama, HedefSureSn, HedefHiz,
                        HammaddeSiraNolari, Durum, KalanSureSn, Kaynak)
                    VALUES (@bid, @no, @tip, @ack, @sure, @hiz, NULL, 'Bekliyor', @kalan, 'LabRed')", conn))
                {
                    cmd.Parameters.AddWithValue("@bid", batch.Id);
                    cmd.Parameters.AddWithValue("@no", sonraAdimNo);
                    cmd.Parameters.AddWithValue("@tip", tip.ToString());
                    cmd.Parameters.AddWithValue("@ack", aciklama);
                    cmd.Parameters.AddWithValue("@sure", sureSn);
                    cmd.Parameters.AddWithValue("@hiz", hiz.HasValue ? (object)(double)hiz.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@kalan", sureSn);
                    cmd.ExecuteNonQuery();

                    yeniAdim.Id = (int)conn.LastInsertRowId;
                }
            }

            batch.Adimlar.Add(yeniAdim);
            batch.Adimlar = batch.Adimlar.OrderBy(a => a.AdimNo).ToList();

            return yeniAdim;
        }

        // ═══════════════════════════════════════════════════════════
        // LAB SONUÇ İŞLEMLERİ
        // ═══════════════════════════════════════════════════════════

        public void LabSonucKaydet(LabResult lab)
        {
            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(@"
                INSERT INTO LabResults (BatchStepId, BatchId, NumuneNo, Sonuc, TestAdi,
                    StandartDeger, OlculenDeger, Birim, Notlar, Operator, NumuneZamani, SonucZamani)
                VALUES (@sid, @bid, @no, @sonuc, @test, @std, @olc, @birim, @not, @op, @nz, @sz)", conn))
            {
                cmd.Parameters.AddWithValue("@sid", lab.BatchStepId);
                cmd.Parameters.AddWithValue("@bid", lab.BatchId);
                cmd.Parameters.AddWithValue("@no", lab.NumuneNo);
                cmd.Parameters.AddWithValue("@sonuc", lab.Sonuc.ToString());
                cmd.Parameters.AddWithValue("@test", (object)lab.TestAdi ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@std", (object)lab.StandartDeger ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@olc", (object)lab.OlculenDeger ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@birim", (object)lab.Birim ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@not", (object)lab.Notlar ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@op", (object)lab.Operator ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@nz", lab.NumuneZamani.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@sz", lab.SonucZamani.HasValue
                    ? lab.SonucZamani.Value.ToString("yyyy-MM-dd HH:mm:ss") : (object)DBNull.Value);
                cmd.ExecuteNonQuery();

                lab.Id = (int)conn.LastInsertRowId;
            }
        }

        // ═══════════════════════════════════════════════════════════
        // MAKİNE TRANSFERİ
        // ═══════════════════════════════════════════════════════════

        public void MakinaTransfer(Batch batch, int yeniMakinaId, TransferSebep sebep, string aciklama)
        {
            int eskiMakinaId = batch.MakinaId;

            var transfer = new BatchTransfer
            {
                BatchId = batch.Id,
                EskiMakinaId = eskiMakinaId,
                YeniMakinaId = yeniMakinaId,
                Sebep = sebep,
                Aciklama = aciklama,
                Operator = OperatorManager.AktifOperator,
                TransferAnindakiAdimNo = batch.AktifAdimNo,
                KalanSureSn = batch.Adimlar.Count > 0
                    ? batch.Adimlar.First(a => a.AdimNo == batch.AktifAdimNo).KalanSureSn
                    : 0
            };

            // DB kaydet
            using (var conn = DatabaseManager.CreateConnection())
            {
                using (var cmd = new SQLiteCommand(@"
                    INSERT INTO BatchTransfers (BatchId, EskiMakinaId, YeniMakinaId, Sebep,
                        Aciklama, Operator, TransferAnindakiAdimNo, KalanSureSn)
                    VALUES (@bid, @eski, @yeni, @seb, @ack, @op, @adim, @kalan)", conn))
                {
                    cmd.Parameters.AddWithValue("@bid", batch.Id);
                    cmd.Parameters.AddWithValue("@eski", eskiMakinaId);
                    cmd.Parameters.AddWithValue("@yeni", yeniMakinaId);
                    cmd.Parameters.AddWithValue("@seb", sebep.ToString());
                    cmd.Parameters.AddWithValue("@ack", (object)aciklama ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@op", (object)OperatorManager.AktifOperator ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@adim", transfer.TransferAnindakiAdimNo);
                    cmd.Parameters.AddWithValue("@kalan", transfer.KalanSureSn);
                    cmd.ExecuteNonQuery();
                }

                // Batch'in makinesini güncelle
                using (var cmd = new SQLiteCommand("UPDATE Batches SET MakinaId = @mid WHERE Id = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@mid", yeniMakinaId);
                    cmd.Parameters.AddWithValue("@id", batch.Id);
                    cmd.ExecuteNonQuery();
                }
            }

            // Eski makinayı boşalt, yeni makinaya ata
            MakinaDurumGuncelle(eskiMakinaId, MachineDurum.Bos, null, null);
            MakinaDurumGuncelle(yeniMakinaId, MachineDurum.Calisiyor, batch.Id, batch.Operator);

            batch.MakinaId = yeniMakinaId;
        }

        // ═══════════════════════════════════════════════════════════
        // DB OKUMA / YAZMA YARDIMCILARI
        // ═══════════════════════════════════════════════════════════

        private void SaveBatchToDB(Batch batch)
        {
            using (var conn = DatabaseManager.CreateConnection())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    // Batch kaydet
                    using (var cmd = new SQLiteCommand(@"
                        INSERT INTO Batches (Id, RecipeId, MakinaId, HedefKg, UretilenKg, Durum, Operator, OlusturmaTarihi, PartNo, ParentBatchId)
                        VALUES (@id, @rid, @mid, @kg, @ukg, @durum, @op, @tarih, @part, @parent)", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", batch.Id);
                        cmd.Parameters.AddWithValue("@rid", batch.RecipeId);
                        cmd.Parameters.AddWithValue("@mid", batch.MakinaId);
                        cmd.Parameters.AddWithValue("@kg", (double)batch.HedefKg);
                        cmd.Parameters.AddWithValue("@ukg", (double)batch.UretilenKg);
                        cmd.Parameters.AddWithValue("@durum", batch.Durum.ToString());
                        cmd.Parameters.AddWithValue("@op", (object)batch.Operator ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@tarih", batch.OlusturmaTarihi.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.Parameters.AddWithValue("@part", batch.PartNo);
                        cmd.Parameters.AddWithValue("@parent", (object)batch.ParentBatchId ?? DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }

                    // Hammaddeleri kaydet
                    foreach (var hm in batch.Hammaddeler)
                    {
                        using (var cmd = new SQLiteCommand(@"
                            INSERT INTO RawMaterials (RecipeId, SiraNo, Yuzde, Ad, MiktarKg, IlaveKg)
                            VALUES (@rid, @sira, @yuzde, @ad, @miktar, @ilave)", conn))
                        {
                            // RecipeId olarak BatchId kullanıyoruz (batch bazlı hammadde)
                            cmd.Parameters.AddWithValue("@rid", batch.Id);
                            cmd.Parameters.AddWithValue("@sira", hm.SiraNo);
                            cmd.Parameters.AddWithValue("@yuzde", (double)hm.Yuzde);
                            cmd.Parameters.AddWithValue("@ad", hm.Ad);
                            cmd.Parameters.AddWithValue("@miktar", (double)hm.MiktarKg);
                            cmd.Parameters.AddWithValue("@ilave", (double)hm.Ilave);
                            cmd.ExecuteNonQuery();
                            hm.Id = (int)conn.LastInsertRowId;
                        }
                    }

                    // Adımları kaydet
                    foreach (var adim in batch.Adimlar)
                    {
                        using (var cmd = new SQLiteCommand(@"
                            INSERT INTO BatchSteps (BatchId, AdimNo, Tip, Aciklama, HedefSureSn, HedefHiz,
                                HammaddeSiraNolari, Durum, KalanSureSn, Kaynak)
                            VALUES (@bid, @no, @tip, @ack, @sure, @hiz, @hm, @durum, @kalan, @kaynak)", conn))
                        {
                            cmd.Parameters.AddWithValue("@bid", batch.Id);
                            cmd.Parameters.AddWithValue("@no", adim.AdimNo);
                            cmd.Parameters.AddWithValue("@tip", adim.Tip.ToString());
                            cmd.Parameters.AddWithValue("@ack", (object)adim.Aciklama ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@sure", adim.HedefSureSn);
                            cmd.Parameters.AddWithValue("@hiz", adim.HedefHiz.HasValue
                                ? (object)(double)adim.HedefHiz.Value : DBNull.Value);
                            cmd.Parameters.AddWithValue("@hm", (object)adim.HammaddeSiraNolari ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@durum", adim.Durum.ToString());
                            cmd.Parameters.AddWithValue("@kalan", adim.KalanSureSn);
                            cmd.Parameters.AddWithValue("@kaynak", adim.Kaynak);
                            cmd.ExecuteNonQuery();
                            adim.Id = (int)conn.LastInsertRowId;
                        }
                    }

                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        private void LoadBatchDetails(Batch batch, SQLiteConnection conn)
        {
            // Adımları yükle
            using (var cmd = new SQLiteCommand(@"
                SELECT * FROM BatchSteps WHERE BatchId = @bid ORDER BY AdimNo", conn))
            {
                cmd.Parameters.AddWithValue("@bid", batch.Id);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        batch.Adimlar.Add(ReadBatchStep(r));
                }
            }

            // Her adımın duruş ve ek süre kayıtlarını yükle
            foreach (var adim in batch.Adimlar)
            {
                using (var cmd = new SQLiteCommand(
                    "SELECT * FROM BatchStopRecords WHERE BatchStepId = @id ORDER BY Baslangic", conn))
                {
                    cmd.Parameters.AddWithValue("@id", adim.Id);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            adim.Duruslar.Add(new StopRecord
                            {
                                Baslangic = DateTime.Parse(r["Baslangic"].ToString()),
                                Bitis = r["Bitis"] != DBNull.Value ? DateTime.Parse(r["Bitis"].ToString()) : (DateTime?)null,
                                Sebep = (StopReason)Enum.Parse(typeof(StopReason), r["Sebep"].ToString()),
                                Aciklama = r["Aciklama"] as string
                            });
                        }
                    }
                }

                using (var cmd = new SQLiteCommand(
                    "SELECT * FROM BatchExtendedTimes WHERE BatchStepId = @id ORDER BY Zaman", conn))
                {
                    cmd.Parameters.AddWithValue("@id", adim.Id);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            adim.EkSureler.Add(new ExtendedTimeRecord
                            {
                                Zaman = DateTime.Parse(r["Zaman"].ToString()),
                                EklenenSn = Convert.ToInt32(r["EklenenSn"]),
                                Sebep = r["Sebep"] as string
                            });
                        }
                    }
                }
            }

            // Hammaddeleri yükle (batch bazlı — RecipeId olarak BatchId kullanılıyor)
            using (var cmd = new SQLiteCommand(@"
                SELECT * FROM RawMaterials WHERE RecipeId = @bid ORDER BY SiraNo", conn))
            {
                cmd.Parameters.AddWithValue("@bid", batch.Id);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var hm = new RawMaterial
                        {
                            Id = Convert.ToInt32(r["Id"]),
                            SiraNo = Convert.ToInt32(r["SiraNo"]),
                            Yuzde = Convert.ToDecimal(r["Yuzde"]),
                            Ad = r["Ad"].ToString(),
                            MiktarKg = Convert.ToDecimal(r["MiktarKg"]),
                            Ilave = Convert.ToDecimal(r["IlaveKg"])
                        };
                        batch.Hammaddeler.Add(hm);
                    }
                }
            }

            // Lotları yükle
            foreach (var hm in batch.Hammaddeler)
            {
                using (var cmd = new SQLiteCommand(@"
                    SELECT * FROM MaterialLots WHERE RawMaterialId = @rid ORDER BY YuklenmeTarihi", conn))
                {
                    cmd.Parameters.AddWithValue("@rid", hm.Id);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            hm.Lotlar.Add(new MaterialLot
                            {
                                Id = Convert.ToInt32(r["Id"]),
                                RawMaterialId = hm.Id,
                                BatchId = r["BatchId"] as string,
                                LotNo = r["LotNo"].ToString(),
                                MiktarKg = Convert.ToDecimal(r["MiktarKg"]),
                                YukleyenOperator = r["YukleyenOperator"] as string,
                                YuklenmeTarihi = DateTime.Parse(r["YuklenmeTarihi"].ToString())
                            });
                        }
                    }
                }
            }
        }

        private Machine ReadMachine(SQLiteDataReader r)
        {
            return new Machine
            {
                Id = Convert.ToInt32(r["Id"]),
                Ad = r["Ad"].ToString(),
                Durum = (MachineDurum)Enum.Parse(typeof(MachineDurum), r["Durum"].ToString()),
                AktifBatchId = r["AktifBatchId"] as string,
                AktifOperator = r["AktifOperator"] as string,
                ModbusIp = r["ModbusIp"] as string,
                ModbusPort = Convert.ToInt32(r["ModbusPort"]),
                ModbusSlaveId = Convert.ToInt32(r["ModbusSlaveId"]),
                MaksKapasiteKg = r["MaksKapasiteKg"] != DBNull.Value ? (decimal?)Convert.ToDecimal(r["MaksKapasiteKg"]) : null,
                Aktif = Convert.ToInt32(r["Aktif"]) == 1
            };
        }

        private Batch ReadBatch(SQLiteDataReader r)
        {
            return new Batch
            {
                Id = r["Id"].ToString(),
                RecipeId = r["RecipeId"].ToString(),
                MakinaId = Convert.ToInt32(r["MakinaId"]),
                HedefKg = Convert.ToDecimal(r["HedefKg"]),
                UretilenKg = r["UretilenKg"] != DBNull.Value ? Convert.ToDecimal(r["UretilenKg"]) : 0,
                Durum = (BatchDurum)Enum.Parse(typeof(BatchDurum), r["Durum"].ToString()),
                Operator = r["Operator"] as string,
                OlusturmaTarihi = DateTime.Parse(r["OlusturmaTarihi"].ToString()),
                BaslamaTarihi = r["BaslamaTarihi"] != DBNull.Value ? DateTime.Parse(r["BaslamaTarihi"].ToString()) : (DateTime?)null,
                BitisTarihi = r["BitisTarihi"] != DBNull.Value ? DateTime.Parse(r["BitisTarihi"].ToString()) : (DateTime?)null,
                PartNo = r["PartNo"] != DBNull.Value ? Convert.ToInt32(r["PartNo"]) : 1,
                ParentBatchId = r["ParentBatchId"] as string,
                Notlar = r["Notlar"] as string
            };
        }

        private BatchStep ReadBatchStep(SQLiteDataReader r)
        {
            return new BatchStep
            {
                Id = Convert.ToInt32(r["Id"]),
                BatchId = r["BatchId"].ToString(),
                AdimNo = Convert.ToInt32(r["AdimNo"]),
                Tip = (StepType)Enum.Parse(typeof(StepType), r["Tip"].ToString()),
                Aciklama = r["Aciklama"] as string,
                HedefSureSn = Convert.ToInt32(r["HedefSureSn"]),
                HedefHiz = r["HedefHiz"] != DBNull.Value ? (decimal?)Convert.ToDecimal(r["HedefHiz"]) : null,
                HammaddeSiraNolari = r["HammaddeSiraNolari"] as string,
                Durum = (StepStatus)Enum.Parse(typeof(StepStatus), r["Durum"].ToString()),
                KalanSureSn = Convert.ToInt32(r["KalanSureSn"]),
                GercekCalismaSn = Convert.ToInt32(r["GercekCalismaSn"]),
                ToplamDurusSn = Convert.ToInt32(r["ToplamDurusSn"]),
                ToplamEkSureSn = Convert.ToInt32(r["ToplamEkSureSn"]),
                BaslamaZamani = r["BaslamaZamani"] != DBNull.Value ? DateTime.Parse(r["BaslamaZamani"].ToString()) : (DateTime?)null,
                BitisZamani = r["BitisZamani"] != DBNull.Value ? DateTime.Parse(r["BitisZamani"].ToString()) : (DateTime?)null,
                KismiOnay = Convert.ToInt32(r["KismiOnay"]) == 1,
                Kaynak = r["Kaynak"].ToString(),
                Operator = r["Operator"] as string,
                Notlar = r["Notlar"] as string
            };
        }

        private string GenerateBatchId(string recipeId)
        {
            // B-{tarih}-{sıra}: B-20260428-001
            string prefix = "B-" + DateTime.Now.ToString("yyyyMMdd") + "-";
            int maxNo = 0;

            using (var conn = DatabaseManager.CreateConnection())
            using (var cmd = new SQLiteCommand(
                "SELECT Id FROM Batches WHERE Id LIKE @p ORDER BY Id DESC LIMIT 1", conn))
            {
                cmd.Parameters.AddWithValue("@p", prefix + "%");
                var result = cmd.ExecuteScalar();
                if (result != null)
                {
                    string lastId = result.ToString();
                    string numStr = lastId.Substring(prefix.Length);
                    int.TryParse(numStr, out maxNo);
                }
            }

            return prefix + (maxNo + 1).ToString("000");
        }
    }
}
