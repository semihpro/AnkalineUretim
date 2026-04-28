# Nasıl Kullanılır? — Yeni Başlayanlar İçin Rehber

Bu rehber boya fabrikamızda çalışmaya yeni başlayan bir operatörün uygulamayı sıfırdan öğrenmesi için hazırlanmıştır. Bilgisayar ve PLC ile daha önce çalışmamış olsanız bile bu rehberi takip ederek üretiminizi yönetebilirsiniz.

> **Hızlı tavsiye:** İlk birkaç gününüzde bu dokümanı yanınızda bulundurun. "Hızlı Referans Kartı" bölümü en altta — tek sayfa olarak bastırıp masaüstünüze koyabilirsiniz.

---

## Bölüm 1 — Bu Uygulama Ne İşe Yarar?

### Kısaca

Fabrikadaki **karıştırma makinalarını** bilgisayardan kontrol etmek ve **üretim kayıtlarını** otomatik tutmak için kullanılır.

Eskiden:
- Karıştırıcıyı elle başlatıp süre tutuyordunuz
- Hangi reçeteyi hangi lot ile yaptığınızı kağıda yazıyordunuz
- Duruşları unutuyordunuz, lab kıvam reddinde ekstra süreyi hatırlamak zordu

Şimdi:
- Bilgisayar size hangi reçetede olduğunuzu, hangi adımda kaldığınızı söylüyor
- Süre otomatik tutulur, dolduğunda makine kendiliğinden durur
- Her duruş, her ek süre otomatik kayıt altına alınır
- Vardiya sonunda raporu tek tıkla alabilirsiniz

### Hangi Makinaları Kontrol Eder?

İki adet karıştırma (dispers) makinasını kontrol eder:
- **Makine 1** — Genelde ana üretim hattı için
- **Makine 2** — Yardımcı üretim veya astar hattı için

Aynı anda her iki makinada farklı reçete çalışabilir (paralel üretim).

---

## Bölüm 2 — İlk Bakış: Ekran Tanıtımı

Uygulamayı açtığınızda üç sekme görürsünüz. Bunlara yukarıdan tıklayarak geçiş yaparsınız:

```
╔═══════════════════════════════════════════════════════════════════╗
║  [ Bağlantı & Sensörler ]   [ Üretim ]   [ Olay Kayıtları ]       ║
╠═══════════════════════════════════════════════════════════════════╣
║                                                                   ║
║         (seçtiğiniz sekmenin içeriği burada görünür)              ║
║                                                                   ║
╚═══════════════════════════════════════════════════════════════════╝
```

### Sekme 1: Bağlantı & Sensörler

> **Buradan ne yaparım?** PLC'ye (makinaların beyni) bağlanır, sensörlerden gelen anlık değerleri izlersiniz.

Bu sekmede şunları görürsünüz:
- **IP / Port / Yenileme** kutucukları → makinanın kimlik bilgileri (genelde değiştirmezsiniz)
- **Bağlan** butonu → tıklayınca yeşil "Bağlı" yazısı görmelisiniz
- **Okumayı Başlat** butonu → tıklayınca sensör değerleri canlı akmaya başlar
- **Analog Değerler** → 4 büyük sayı kutusu (sıcaklık, devir, akım gibi sensörler — birazdan açıklarız)
- **Dijital Girişler X0–X7** → 8 küçük lamba (kapak açık mı, acil stop basıldı mı vb.)

### Sekme 2: Üretim

> **Buradan ne yaparım?** İş emrini seçer, makinaları başlatır, durdurursunuz. **Günlük olarak en çok kullanacağınız sekme buradır.**

Bu sekmede dört bölüm vardır:
1. **Üst kısım — İş Emri seçimi** → bugün hangi reçeteyi üreteceksiniz?
2. **Sol kutu — Hammaddeler** → kaç kg neyi tartacaksınız (5 satırlık tablo)
3. **Sağ kutu — Proses Adımları** → bu reçetede hangi adımlar var (5 adım)
4. **Alt kısım — Makine 1 ve Makine 2 panelleri** → büyük geri sayım sayacı + butonlar

### Sekme 3: Olay Kayıtları

> **Buradan ne yaparım?** Bugün ne olduğunu görürsünüz: kim ne zaman ne başlattı, hangi makine ne zaman durdu, kaç dakika ek süre verildi vs.

Vardiya sonunda yöneticinize "bugün şunları yaptım" raporu verirken bu sekmeden faydalanabilirsiniz.

---

## Bölüm 3 — Adım Adım İlk Üretiminiz

İlk üretim turunuzu birlikte yapalım. Reçete: **POLİÜRETAN SERTLEŞTİRİCİ HD6800**, 1700 kg, 20 dakika dispers.

### Adım 1: Uygulamayı Aç

Masaüstündeki **ModbusTCP** simgesine çift tıklayın. Pencere açılır, üç sekmeli arayüzü görürsünüz.

### Adım 2: PLC'ye Bağlan

1. **Bağlantı & Sensörler** sekmesinde olduğunuza emin olun (en sol sekme).
2. **IP Adresi** kutusunda bir adres yazıyor (`192.168.1.5` gibi). Bu fabrikamızdaki PLC'nin adresi.
   > Eğer farklı bir IP yazıyorsa silip doğru olanı yazın. Doğru IP'yi vardiya amirinize sorun.
3. **Bağlan** butonuna tıklayın.
4. Sağ tarafta yazan kelime kırmızı "Bağlı Değil"den **yeşil "Bağlı"**ya dönmeli.

> **Eğer kırmızı kalırsa:** "Bağlantı hatası" mesajı çıkar. Bu durumda:
> - Network kablosu takılı mı?
> - PLC açık mı?
> - IP adresi doğru mu?
> Bu üçünü kontrol edip vardiya amirinizi çağırın.

### Adım 3: Sensör Okumayı Başlat (İsteğe Bağlı)

1. **Okumayı Başlat** butonuna tıklayın.
2. Aşağıdaki 4 büyük sayı (Analog) ve 8 LED (Dijital) anlık olarak güncellenmeye başlar.
3. Bu sensörler size makinanın "iyi mi kötü mü" durumunu gösterir. Sayılar oynamaya başladıysa her şey yolunda.

### Adım 4: İş Emrini Seç

1. **Üretim** sekmesine geçin.
2. En üstte "İş Emri Seç:" yazılı yerin yanındaki **açılır listeden** bugün üreteceğiniz reçeteyi seçin.
   > Örnek: `WO-2026-001 — POLİÜRETAN SERTLEŞTİRİCİ ...`
3. Yanındaki **Yükle** butonuna basın.
4. Ekran dolar:
   - Üstte ürün adı, kodu, toplam kg ve proses notu
   - Sol tabloda hammaddeler listelenir (S.No, %, Hammadde, Lot No, Miktar kg, Yüklendi)
   - Sağ tabloda proses adımları listelenir (Adım, Tip, Açıklama, Süre, Durum)

### Adım 5: Hammaddeleri Tart ve Lot No Gir

> Bu adımda makinaya **dokunmazsınız**. Tartım masasında çalışırsınız.

Reçetede yazan miktarları sırayla tartın. Her hammadde için:

1. Tartınızdaki miktarı **reçetede yazan miktarla** karşılaştırın (örn. Urun1 → 340 kg).
2. Hammaddenin orijinal etiketinden **Lot No**'yu okuyun.
3. Bilgisayara dönün, sol tablodaki o satıra tıklayıp **Lot No** sütununa lot numarasını yazın.
4. Aynı satırın en sağındaki **Yüklendi** kutucuğunu işaretleyin.
5. Hammaddeyi kazana boşaltın.

> **Neden Lot No giriyorum?** İleride bu üretimde bir sorun olursa "hangi tedarikçinin hangi paketi sorunluymuş?" sorusunu cevaplayabilmek için. Lot No girmek **yasal zorunluluktur**.

> **İlk seferde sadece 1 ve 2 nolu hammaddeleri** ekleyin. Reçete proses notu öyle diyor: "1 ve 2 nolu hammaddeler kazana alınır."

### Adım 6: Karıştırıcıyı Başlat (Adım 2 — 20 Dakika Dispers)

1. **Üretim** sekmesinde aşağı kaydırın.
2. **Makine 1 — Aktif Adım** kutusunu görün. Şu an boş ("Adım: -" yazıyor).
3. **▶ Başlat** butonuna tıklayın (yeşil renkli, en soldaki).
4. Şu olaylar gerçekleşir:
   - Makine 1'in motoru çalışmaya başlar (kazandan ses gelir)
   - Büyük yazılı sayaç **20:00**'dan geriye saymaya başlar (`20:00 → 19:59 → 19:58 ...`)
   - Durum yazısı **"ÇALIŞIYOR"** olur, lambası yeşil yanar
   - Progress bar yavaş yavaş dolar

> **Tebrikler!** İlk başlatmanızı yaptınız.

### Adım 7: Bekle ve İzle

20 dakika boyunca makinayı bırakmayın, periyodik olarak kontrol edin:
- Sayaç düzgün geriye sayıyor mu?
- "ÇALIŞIYOR" yazısı yeşil mi?
- Karıştırıcı çalışıyor mu (kulağınızı verin)?

### Adım 8: Süre Doldu

Sayaç **00:00**'a düştüğünde:
- Makina **otomatik olarak durur** (bilgisayar Y0 sinyalini kapatır)
- Durum yazısı **"SÜRE DOLDU — Lab onayı / Tamamla bekleniyor"** olur (mavi)
- Bilgisayar size lab numunesi alma sırası geldiğini söyler

### Adım 9: Lab Numunesi Al

1. Numune kabını alın, kazandan numune alın.
2. Laboratuvara götürün veya lab teknisyenini çağırın.
3. Lab kıvam testi yapacaktır. İki sonuç olabilir:

#### Durum A: Lab "Uygun" Dedi

1. Bilgisayara dönün.
2. **✓ Tamamla** butonuna tıklayın (mavi renkli, en sağdaki).
3. Onay diyalogu çıkar → **Evet** deyin.
4. Adım kapanır, makine paneli "BEKLİYOR" durumuna döner.
5. Üretiminiz başarıyla tamamlandı!

#### Durum B: Lab "Kıvam Yetersiz, 5 Dakika Daha Karıştır" Dedi

1. Bilgisayara dönün.
2. **+ Ek Süre** butonuna tıklayın (sarı renkli).
3. Açılan kutucukta:
   - Dakika: **5** yazın
   - Sebep: **"Lab: kıvam yetersiz"** yazın
4. **Tamam** butonuna basın.
5. Sayaç 5:00'dan başlar, makine yeniden çalışmaya başlar.
6. 5 dakika sonra tekrar Adım 8'e dönün, lab tekrar kontrol etsin.
7. Uygun olduğunda Durum A'daki adımları izleyin.

### Adım 10: Sıradaki Adımları Tamamla

Reçetede 5 adım vardı. 1. ve 2. adımlar bitti. Sırada:

- **Adım 4 — Hammadde ekleme:** 3, 4, ve 5 nolu hammaddeleri tartıp ekleyin (Adım 5'tekine benzer).
- **Adım 5 — Final karıştırma 10 dk:** Yine **▶ Başlat** → 10 dakika geri sayım → **✓ Tamamla**.

Tüm adımlar bittiğinde üretim turunuz tamamlanmış demektir.

---

## Bölüm 4 — Sık Kullanılan İşlemler

### "Makinayı geçici olarak durdurmam lazım" (örn. çay molası, kapak kontrolü)

1. **❚❚ Durdur** butonuna basın (turuncu renkli).
2. Açılan kutucukta sebep seçin:
   - **Manuel** — operatör molası, normal durdurma
   - **KapakAcik** — kapak sensörü tetiklenmiş
   - **AcilStop** — acil durum
   - **MotorTermik** — motor aşırı yük yapmış
   - **Ariza** — başka bir mekanik problem
   - **Diger** — yukarıdakilerin dışında
3. Açıklama kutusuna kısaca ne olduğunu yazın (örn. "Çay molası", "Kapak sızdırıyordu, sıkıştırdım").
4. **Tamam**'a basın.
5. Makine durur, sayaç **donar** (geri saymaz). Durum **"DURDURULDU"** olur (turuncu).

### "Tekrar başlatmak istiyorum"

Durmuş bir makine için:
1. **▶ Devam** butonuna basın (yeşil, ortadaki).
2. Makine yeniden çalışmaya başlar, sayaç **kaldığı yerden** devam eder.

### "Lab kıvam reddi geldi, ek süre vermem lazım"

Yukarıda Adım 9 / Durum B'de anlatıldı. Özet:
**+ Ek Süre** → dakika gir → sebep yaz → **Tamam**.

### "Yanlış reçeteyi seçtim"

Daha **▶ Başlat** demediyseniz:
1. Üretim sekmesinde tekrar açılır listeden doğru reçeteyi seçin.
2. **Yükle** butonuna basın. Ekran yeni reçete ile dolar.

Eğer **▶ Başlat** demişseniz:
1. **❚❚ Durdur** → sebep "Diger" → açıklama "Yanlış reçete seçildi"
2. **✓ Tamamla** → onay diyalogunda **Evet**
3. Doğru reçeteyi seçip **Yükle** → yeniden başla

### "İki makinada aynı anda iki farklı reçete üretmek istiyorum"

1. Makine 1 için ilk reçeteyi seçin → **Yükle** → Makine 1'de **▶ Başlat**.
2. Makine 1 çalışırken üst tarafta açılır listeden ikinci reçeteyi seçin → **Yükle**.
3. Makine 2'de **▶ Başlat**.

Her iki makina paralel çalışır, her birinin sayacı bağımsız döner.

> **Dikkat:** Tab2 ekranında üstteki reçete bilgisi her zaman **son yüklenen** reçeteyi gösterir. Hangi makinanın hangi reçetede olduğunu Olay Kayıtları sekmesinden takip edebilirsiniz.

### "Bugünkü üretimleri raporlamak istiyorum"

1. **Olay Kayıtları** sekmesine geç.
2. **Yenile** butonuna bas → bugünkü tüm olaylar (en yenisi üstte) listelenir.
3. **Klasörü Aç** butonuna bas → Windows Explorer açılır.
4. `runlogs_YYYYMMDD.log` dosyasını yöneticinize gönderebilirsiniz (mail/USB).

---

## Bölüm 5 — Hata Durumlarında Ne Yapmalıyım?

### "Bağlantı hatası: ..." mesajı geldi

**Sebep:** Bilgisayar PLC'ye ulaşamadı.

**Yapılacaklar:**
1. Network kablosu (mavi RJ45) takılı mı?
2. PLC'nin elektriği var mı (üzerindeki yeşil LED yanıyor mu)?
3. Switch/router çalışıyor mu?
4. Çözemezseniz vardiya amirini çağırın. Çağırırken bu mesajı söyleyin: **"PLC bağlantı hatası, network kontrolü gerekli."**

### "Okuma hatası: ... Bağlantı kesildi." mesajı geldi

**Sebep:** Bağlantı bir süre kuruldu ama sonra koptu (kablo kazaen çıkmış olabilir).

**Yapılacaklar:**
1. Mesajı **Tamam** ile kapatın.
2. Network kablosunu kontrol edin.
3. Bağlantı & Sensörler sekmesinden tekrar **Bağlan** butonuna basın.
4. Üretim adımı **DURDURULDU** durumunda kalmış olabilir. Üretim sekmesine geçip **▶ Devam** ile sürdürebilirsiniz.

### Sayaç ilerliyor ama makine ses çıkarmıyor

**Sebep:** Bilgisayar makina başlat sinyalini gönderdi ama motorda mekanik bir sorun var.

**Yapılacaklar:**
1. **❚❚ Durdur** → sebep "Ariza" → açıklama "Motor başlamadı, mekanik kontrol gerekli."
2. Vardiya amirini ve bakım ekibini çağırın.
3. Sorun çözülene kadar **bu makinada üretim yapmayın**.

### Kapak açılınca makine durdu, sayaç durdu, alarmcılar çıktı

**Sebep:** Güvenlik sensörü tetiklendi (X4 girişi).

**Yapılacaklar:**
1. **Kapağı kapatın**, doğru oturduğundan emin olun.
2. Bilgisayarda Bağlantı sekmesinde **X4** lambası söndüğünü kontrol edin (gri olmalı).
3. **▶ Devam** butonuna basın.

### Yanlış miktar tarttım, hammaddeyi kazana attım, fark ettim

**Yapılacaklar:**
1. **❚❚ Durdur** (eğer makine çalışıyorsa) → sebep "Diger" → açıklama "Yanlış hammadde miktarı, üretim iptali."
2. **✓ Tamamla** → onay diyalogunda **Evet** (sonuç bölümü: "OperatorIptal")
3. Vardiya amirini çağırın. Atılan hammadde değerlendirilecek (atılacak mı, dengeleme mi yapılacak?).
4. Yeni iş emri açılır, baştan başlanır.

### Bilgisayar dondu / kapandı

**Yapılacaklar:**
1. **Panik yapmayın.** Üretim kayıtları sürekli dosyaya yazılır, **kaybolmaz**.
2. PLC tarafında ne olduğuna bakın — makine hâlâ çalışıyor mu?
3. Eğer makine çalışıyorsa: PLC'nin önündeki manuel STOP butonuna basabilirsiniz (acil durum).
4. Bilgisayarı kapatıp açın. Tekrar **Bağlan** → Üretim sekmesine geçin → reçeteyi yeniden yükleyin.
5. Olay Kayıtları sekmesinde önceki kayıtlar duruyor olacak.

---

## Bölüm 6 — Sık Sorulan Sorular

**S: Bilgisayar olmadan üretim yapabilir miyim?**
C: Teknik olarak evet (PLC üzerinde manuel butonlar var) ama **kayıt tutulmaz**. Bu durumda lot izlenebilirliği ve OEE kayıpları olur. Bilgisayar arızalı bile olsa olay kayıtlarını kağıda yazıp sonradan girilmesi tercih edilir.

**S: Aynı anda iki kişi farklı bilgisayardan girebilir mi?**
C: Şu anki versiyonda **hayır**, tek bilgisayar tek operatör. İleride çoklu kullanıcı desteği eklenecek.

**S: Reçete listesinde gördüğüm WO-2026-002 ne?**
C: Test/örnek bir reçete (Astar Boya). Şu anda gerçek üretim için kullanılmaz. Sadece prototip aşamasında ekrana ne geleceğini görmek için var.

**S: "Hedef Hız 3,4" ne demek?**
C: Karıştırıcının dakikadaki devir setpoint'i (örn. inverter kademe 3.4). Bu rakam reçeteye göre değişir. Şu anki versiyonda **otomatik gönderilmez** — operatör elle PLC panelinden ayarlamalıdır. İleriki versiyonda otomatik olacak.

**S: Bir adımı yanlışlıkla "Tamamla" dedim, geri alabilir miyim?**
C: **Hayır.** Tamamla işlemi geri alınamaz çünkü kalıcı kayıt yazıldı. Ancak ilgili adımı **yeniden başlatabilirsiniz** — bu sefer aynı reçeteyi tekrar yükleyip o adıma manuel başlamak gerekir. Yöneticinize bildirin, kayıt düzeltmesi yapılabilir.

**S: Geri sayım yanlış. 20 dakika geçti ama daha 18 dakika gösteriyor.**
C: Bu olası ama nadir bir durumdur. Genelde bilgisayar saati uyumsuzluğundan olur. Vardiya amirine bildirin.

**S: Lab numunesi alırken makina çalışmaya devam etmeli mi?**
C: **Hayır.** Süre dolduğunda makina otomatik durur. Numuneyi alıp lab cevabını bekleyin. Bu süre boyunca durum "SÜRE DOLDU" yazıyor, sayaç 00:00'da bekliyor.

**S: Olay kayıtlarını bilgisayardan silebilir miyim?**
C: **Lütfen silmeyin.** Bu kayıtlar yasal süreç için tutulur. Eski kayıtlar otomatik olarak farklı dosyalara yazılır (`events_20260427.log`, `events_20260428.log`...). Sadece yönetim diskte yer açmak istediğinde IT ile birlikte arşivler.

---

## Bölüm 7 — Hızlı Referans Kartı

> Bu bölümü tek sayfa olarak bastırıp masaüstünüze bırakabilirsiniz.

### Buton Renkleri ve İşlevleri

| Renk | Buton | Ne Zaman Kullanılır |
|---|---|---|
| 🟢 Yeşil | ▶ Başlat | Yeni adım başlatmak için (sadece BEKLİYOR durumunda) |
| 🟢 Yeşil | ▶ Devam | Duruşan adımı sürdürmek için |
| 🟠 Turuncu | ❚❚ Durdur | Çalışan makinayı geçici durdurmak için |
| 🟡 Sarı | + Ek Süre | Lab kıvam reddi → ek dakika eklemek için |
| 🔵 Mavi | ✓ Tamamla | Adımı tamamen bitirmek için (kayıt yazılır) |

### Durum Renkleri ve Anlamları

| Renk | Durum | Anlamı |
|---|---|---|
| ⚫ Gri | BEKLİYOR | Makine boşta, başlatabilirsiniz |
| 🟢 Yeşil | ÇALIŞIYOR | Makine motoru çalışıyor, sayaç geri sayıyor |
| 🟠 Turuncu | DURDURULDU | Geçici duruş (manuel/güvenlik), Devam ile sürdürün |
| 🔵 Mavi | SÜRE DOLDU | Hedef süre bitti, lab onayı veya Tamamla bekleniyor |
| 🟡 Sarı | EK SÜRE | Lab kıvam reddi → ek süre çalışıyor |
| 🔴 Kırmızı | ARIZA | Mekanik/elektriksel sorun, bakım çağırın |

### Tipik Üretim Akışı (Tek Bakışta)

```
1. Aç → Bağlantı sekmesi → Bağlan (yeşil "Bağlı")
2. Üretim sekmesi → Reçete seç → Yükle
3. Hammaddeleri tart, lot no gir, Yüklendi'yi işaretle, kazana at
4. Makine 1 (veya 2) → ▶ Başlat
5. Sayaç 00:00'a inene kadar bekle
6. Lab numunesi al
   ↓ Lab uygun dedi → ✓ Tamamla → ✅ BİTTİ
   ↓ Lab kıvam reddetti → + Ek Süre → 5 dk → tekrar 5'inci adımdan
7. Sıradaki adıma geç
8. Vardiya sonu → Olay Kayıtları → raporu yöneticiye ilet
```

### Acil Durum Telefonları

| Durum | Kim | Telefon |
|---|---|---|
| Mekanik arıza | Bakım ekibi | _________ |
| Elektrik/PLC arıza | Otomasyon | _________ |
| Üretim soruları | Vardiya amiri | _________ |
| Lab onay süreci | Lab teknisyeni | _________ |

> Boş bırakılan kısımları fabrikanın kendi telefonlarıyla doldurun.

---

## Bölüm 8 — İlk Hafta İçin İpuçları

İlk haftanız boyunca:

1. **Yalnız bırakılmayın.** Tecrübeli bir operatörle birlikte en az 3 üretim turu yapın.
2. **Her butona tıklamadan önce ne yapacağını düşünün.** Özellikle "Tamamla" geri alınmaz.
3. **Sayacı izleyin.** İlk turlarda sayaç akışı garip gelebilir; gözünüz alışana kadar yanından ayrılmayın.
4. **Lab kıvamına güvenin.** Lab "yetmedi" diyorsa **Ek Süre** verin, "Tamamla" demeyin. Kıvamı doğru çıkmamış ürün satışa giderse büyük zarar olur.
5. **Olay Kayıtları sekmesini günde 1-2 kez kontrol edin.** Beklenmedik bir kayıt görürseniz vardiya amirine sorun.
6. **Bu dokümanı yanınızda tutun.** Soru çıktığında önce buraya bakın, sonra sorun.

---

## Sonuç

Bu uygulamayı **bir gün** içinde temel düzeyde, **bir hafta** içinde ileri düzeyde kullanabilirsiniz. Korkmayın, deneme yapın — bilgisayar size kötü bir şey yaptıramaz, en kötü senaryoda Tamamla'yı yanlış basarsınız ve yeni bir tur açarsınız.

Sorularınız için her zaman vardiya amirinize danışın. **İyi üretimler!**
