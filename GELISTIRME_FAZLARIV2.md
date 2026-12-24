# Grave Robbers — Geliştirme Fazları V2

İlk hedef, yeni bir ekibin yardım almadan mezarı bulması, ganimeti kamyonete yüklemesi, ilk satışını yapması ve yolculuğu bitirebilmesi. İkinci hedef, aynı akışın kayıt açıldığında ve ekip değiştiğinde de çalışması.

Bu liste kod ve proje belgelerinin incelemesine dayanıyor. Bu turda oyun çalıştırılmadı. [V1](GELISTIRME_FAZLARI.md) uygulama geçmişini, bu dosya çıkışa kalan işleri izler. Bir maddeyi kapatırken ilgili sürümü ve gözlenen sonucu ekle.

| Öncelik | Ne zaman ele alınır? |
|---|---|
| P0 | İlerleme, kayıt veya oturum kaybı riski. İlk dış testten önce çöz. |
| P1 | Oynanış, anlaşılabilirlik ve denge. Sürüm adayından önce tamamla. |
| P2 | Görsel, işitsel ve animasyon rötuşları. Oynanışı engelleyenleri yükselt. |

**Durumlar** — **Kod** doğrudan görülen davranış, **bildirim** oyuncunun aktardığı sorun, **kontrol** henüz doğrulanmamış senaryo, **karar** tasarım tercihi, **eksik** mevcut planda tamamlanmamış iş.

## Faz 1 — Kaydı ve finali güvenilir hâle getir · P0

**İlk uygulama · 01–02** — F dolu depoyla da kaydeder. Kamyonet kayıt alınan istasyondayken aynı duraktaki başarılı işlemler kaydı günceller. HOST GAME geçerli kayıt bulursa devam veya onaylı yeni oyun sunar. Yeni oyunun ilk istasyon kaydı eski kaydın yerini alır. Unity derlemesi hatasız. Aşağıdaki maddeler oyun içinde yeniden açma ve iki oyunculu kontrol için açık tutuldu. 04 kapsamında Y seçeneği görev eksikken de görünür.

- [ ] **01 · Kod** — Normal istasyonda depo doluyken F devre dışı. İkmalden sonra yapılan alışveriş de son kayda yansımayabilir. Sürücüye dolu depoyla da kayıt imkânı ver. Satış, yükseltme, çıkış ve yeniden açılış sonrasında bütçe, görevler ve bölge eşleşsin.
- [ ] **02 · Eksik** — Menüde yeni oyun ile son istasyondan devamı ayır. Geçerli kayıt yokken devam seçilemesin. Yeni oyun eski ilerlemeyi değiştirmeden önce onay istesin. Kayıt başarısızsa oyuncuya bildir.
- [x] **03 · Uygulama** — İstasyon kaydına üretici sürümü, depo, kamyonet kasasındaki serbest yük, bidon miktarı, silah mühimmatı, satılmış raf ve mezar ödülleri, kazı vuruşları, tabutlar ve tamamlanan yetenekler eklendi. Elde, kılıfta veya yerde kalan eşyaların konumu kaydedilmez. Satılmamış ve alınmamış saat kasada değilse sandıktan tekrar alınabilir. Görev tamamlandıysa aynı ödül yeniden üretilmez.
- [ ] **03 · Kontrol** — Yarım kazı, açılmış tabut, satılan saat, avludan açılan yetenek ve kısmi dolu bidonla iki kez kaydet ve devam et. Yeni bölgede kazı sayacı korunsun, kasadaki yük rafta çoğalmasın, satış tekrarlanamasın. Yeni oyunda kazı sıfırlansın. Eski veya uyumsuz kayıtta yalnızca temel rota ve görev verileri geri yüklenir.
- [x] **04 · Uygulama** — Kayıp Saat eksikken son durakta Y ile devam ve M ile görev rotası birlikte gösterilir. Harita oyuncunun bulunduğu bölümle hedef yönündeki komşu bölümü çizer. Görüntü dışındaki hedef için yol yönü ve kuş uçuşu mesafe gösterilir. Unity derlemesi hatasız.
- [ ] **04 · Kontrol** — İlk mezarlığı atla, son durakta N tuşuna iki kez basınca finalin açılmadığını kontrol et. Y ile devam ettikten sonra M ile geri dön, mezarı kaz ve saati al. Son durakta N ile finali doğrula.
- [x] **05 · Uygulama** — Kayıp Saat tamamlandıktan sonra sürücünün son onayında sunucu iki görev saatinin durumunu belirler. Her iki saat de kasadaysa veya kamyonete en fazla 6 m mesafedeki canlı ekip üyelerinin elindeyse Sessizlik, diğer durumlarda Gece Hattı gösterilir. Elde taşınan saat kayıtla geri gelmez. Devam için kasaya koyup kaydet.
- [ ] **05 · Kontrol** — İki özgün saatle, birini satarak, birini yere bırakarak ve kasadan kayıt yükleyerek finali tekrarla. Raftaki benzer saat sayılmasın. İki oyuncunun sonuç ekranındaki saat durumları eşleşsin.
- [x] **06 · Uygulama** — Sunucu 5 saniye sonunda hayatta bir ekip arkadaşı varsa canlanmaya izin verir. Tek başına ölüm veya ekibin tümünün düşmesi turu bitirir. Yenilgi menüsünde ev sahibi bu turun son istasyonundan devam edebilir veya yeni oyun açabilir. Misafir bağlantı ekranına dönebilir. Unity derlemesi hatasız.
- [ ] **06 · Kontrol** — Kayıtsız yeni turda eski kayıt tekrar seçeneği olarak sunulmasın. İstasyondan devam edilen turda yeniden yenilince aynı kayıt açılabilsin. İki oyuncuyla son canlı oyuncunun geri sayım sırasında ölmesini ve bağlantısının kopmasını ayrı ayrı dene. Misafirin yeniden katılmasını doğrula.

İlgili kod — [İstasyon](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Route.cs), [kayıt ve yenilgi](Assets/_Project/Scripts/Runtime/World/SeededRoute.Stops.cs), [saat görevleri](Assets/_Project/Scripts/Runtime/World/SeededRoute.Missions.cs), [menü](Assets/_Project/Scripts/Runtime/MainMenu/MainMenuScreen.cs).

## Faz 2 — Çok oyunculu oyunda kayıp ve çoğalmayı önle · P0

**07 · Uygulama** — Sunucu satışta eldeki eşyayı kontrol eder ve aynı mezar veya raf için ikinci kez ödeme yapmaz. Kayıt yüklenirken satılmış veya daha önce geri yüklenmiş mezar ödülleri atlanır. Ölü oyuncular ve ödülü verilmiş mezarlar için açma isteği reddedilir. Unity derlemesi hatasız.

**08 · Uygulama** — Komşu bölüm oyuncuya veya kamyonete 200 m kala yüklenir, 240 m uzaklaşınca başka ihtiyaç kalmadıysa kapanır. Sunucu hareketli yükün 0,35 saniye sonraki tahmini konumunu da hesaba katar. Gece Avcılarının ağ kayıtları yeni döngü açıldığında yer değiştirmez. Unity derlemesi hatasız.

- [ ] **08 · İki oyunculu kontrol** — 7319 ile ilk sınırın iki yanına eşya bırak. Biri beklerken diğeri sınırı geçsin. İki oyuncu da uzaklaşıp geri dönünce zemini, yükü ve kazı sayacını karşılaştır. Gece Y ile sonraki döngüyü aç, eski bölgeye dön ve Gece Avcılarının yeni zombilerle karışmadığını doğrula.

- [ ] **07 · İki oyunculu kontrol** — Aynı sandıkta eşzamanlı E girişinden sonra ödül sayısını, taşıyıcıyı ve satış öncesi/sonrası iki oyuncunun bakiyesini kaydet. Artış tam bir satış bedeli olmalı. İstasyon kaydını tekrar açınca satılan ödül geri gelmemeli.

| İş | Kontrol senaryosu | Kabul ölçütü |
|---|---|---|
| 07 | İki oyuncu aynı mezarı kazıp aynı sandığı açar ve aynı anda E'ye basar. | Tek ödül, tek taşıyıcı, tek satış ve doğru ortak bakiye. |
| 08 | 7319 tohumunda biri geride beklerken diğeri 540 m sınırını iki yönde geçer. | Yol, zemin, mezar durumu ve bırakılan eşya korunur. |
| 09 | Misafir kazı sırasında, satıştan sonra ve gece katılır. Şafak ve sonraki geceyi görür. | Kazı sayacı, görev, para, araç, kapılar, yakıt, saat, hava ve zombi durumu sunucuyla eşleşir. |
| 10 | Sürücü veya saat taşıyan oyuncu bağlantıyı keser. Ardından sunucu kapanır. | Koltuk boşalır, eşya erişilebilir kalır. Oturum kapanırsa misafir menüye açıklamayla döner. |
| 11 | Bir oyuncu ölür, ardından herkes düşer. Ayrı turlarda iki final de seçilir. | Canlanma, yenilgi ve final çakışmaz. Ölü oyuncu da ekip sonucunu görür. Herkes menüye döner. |
| 12 | İki ve dört oyuncuyla gecikmeli bağlantıda H, X, G, kasa yükleme, sürücü değişimi ve ani fren denenir. | Elde, kılıfta ve kasada aynı eşyanın iki kopyası oluşmaz. Araç ve yük konumları tutarlıdır. |

**09 · Uygulama** — Misafir araç konumuyla birlikte kapı ve yakıt durumunu ister. Görünmeyen zombiler sunucu durumunu izlemeyi sürdürür. İlk görev bilgisi geçmiş tamamlamaları tekrar duyurmaz. Unity derlemesi hatasız. İki oyunculu kontrol açık.

**10 · Uygulama** — Oyuncu ağdan ayrıldığında sunucu eldeki ve kılıftaki eşyaları bırakır, araç ve koltuk kaydını temizler. Bağlantısı kopan misafir, oyun menüsüne açıklamayla ve yeniden katılma seçeneğiyle döner. Unity derlemesi hatasız. Sunucu kapanma ve sürücü ayrılma senaryolarının iki oyunculu kontrolü açık.

**11 · Uygulama** — Ekipten en az biri hayattaysa ölüm geri sayımı sonunda canlanma sürer; tüm bağlı oyuncular ölü kaldığında yenilgi tetiklenir. Final kararı yalnızca duraktaki sürücüden, sunucuda bir kez işlenir. Final dönüşüyle kopma dönüşünün iki kez menü yüklemesini önleyen kilit eklendi. Konsolda derleme hatası görünmedi; Unity editör bağlantısı son derleme durumunu teyit ederken koptu. Ölüm ve iki finalin oyun içi kontrolü açık.

**12 · Kod incelemesi** — Eşya alma sunucuda atomik olarak sahiplenilir; takas beklenen yuva kimliklerini ve mevcut sahipliği doğrular. Kasaya yükleme eşyanın oyuncuda olmasını, menzili ve uygun yerleşimi denetler. Araç durumu yalnızca atanmış sürücüden veya kısa fren bırakma aralığında kabul edilir; yeni katılan istemci sunucu anlık görüntüsünü alır. Kod kontrolleri mevcut, gecikmeli iki ve dört oyunculu senaryo açık.

**13 · İçerik incelemesi** — Rota her biyomda iki mezarlık ve bir istasyon üretiyor. Aktif kazı, iki saat ödülü ve görev mektubu ilk mezarlıkta; sonraki mezarlıklar şu an dekoratif. Yol boyunca düşman var, ancak sonraki mezarlıkların kendilerine bağlı ayrı ödül, tehdit ve geri dönüş amacı görünmüyor. 13. madde içerik üretimi ve oyun içi denge kararı bekliyor.

- [ ] 07–12 sonuçlarını ayrı ayrı kaydet. Başarısız senaryoyu düzelttikten sonra aynı koşullarda tekrarla.

## Faz 3 — Tam turun içeriği ve dengesi · P1

- [ ] **13 · Kontrol** — İlk mezarlık dışındaki durakları tek tek incele. Her birinde erişilebilir ödül, farklı tehdit ve geri dönüş nedeni olsun. Görev mezarlarıyla dekor mezarlarını oyuncu ayırt edebilsin.
- [ ] **14 · Kontrol** — Yol haritasındaki 20 tohumda en az beş farklı bağlantı düzenini ve zorunlu duraklara yakıtla erişimi doğrula. Üç tema için park, giriş, çıkış ve tehdit yerleşimi farklı üçer düzenin hangilerinin hazır olduğunu kaydet.
- [ ] **15 · Kontrol** — Standart depoda 100 m ileri/geri toplam sürüşte yaklaşık 1 L, parkta sıfır tüketim bekle. 55 L depoya 20 L bidondan dolum sonrası 15 L kalsın. 12 ve 6 L uyarılarını, 0 L'de fren ve direksiyonu, yükseltilmiş depo sınırını kontrol et. Yakıtsız kalan ekip için kurtarma yolu sağla.
- [ ] **16 · Kontrol** — İlk satış geliriyle yakıt, mühimmat ve tedavi maliyetlerini karşılaştır. Ortak bütçeyle eşzamanlı alışverişte para eksiye düşmesin. Satın alınan malzemeler tezgâhta erişilebilir olsun.
- [ ] **17 · Eksik** — [Yaralanma planındaki](FAZ5_YARALANMA_SISTEMI.md) kanama, kirli yara, ezilme ve kırığı çıkış kapsamına göre uygula veya ertele. Mevcut sağlık artışı ve ağrı kesici etkisini ayrı değerlendir. İptal edilen tedavi malzeme harcamasın.
- [ ] **18 · Kontrol** — Kazı, silah ve motor sesine yönelme, görüş kaybı, devriye, yakın dövüş isabeti ve hasar anını her türde kontrol et. Gece mevcut zombiler güçlensin, Gece Avcısı şafakta görünmezken hasar veremesin. Bölge ve gece etkileri birlikteyken kaçış mümkün olsun.

## Faz 4 — Oyuncuya doğru bilgi ver · P1

- [x] **19 · Kod** — [MissionRadio](Assets/_Project/Scripts/Runtime/Interaction/MissionRadio.cs) Rauf etiketini ayrı gösterir. İlerleme varsa açılış atlanır. Görev değişince bekleyen açılış çağrısı iptal edilir.
- [x] **20 · Kod** — Yan görev çağrısı ana saat repliğini bekler. Gümüş saat önce alınırsa kararmış saate yönlendirme yapılır.
- [ ] **19–20 · Kontrol** — Her iki görev sırasını, ilerlemiş kaydı ve kazı sırasında geç katılımı iki ekranda kontrol et.
- [ ] **21 · Kontrol** — İlk kez oynayan ekip küreği, M haritasını, E ile kasa yüklemeyi ve tüccarı yardımsız bulsun. Dokuz ürünün fiyatı, tuşu ve satın alınamama nedeni okunabilsin.
- [ ] **22 · Kontrol** — Menü ve oyun içi dil tutarlılığını, Türkçe karakterleri, küçük çözünürlükte uzun final satırlarını, altyazı ve etkileşim çakışmalarını düzelt. Ayarlarda ses, fare hassasiyeti ve görüntü seçeneklerinin kalıcılığını kontrol et.

## Faz 5 — Animasyon, çevre ve ses rötuşları · P2

- [ ] **23 · Bildirim** — Kılıflama için kod değişti, görsel doğrulama açık. Kılıç, balta, çekiç, orak ve kazığı iki elden H ile takıp çek. Dolu kılıf ve X takasında bilek, parmak, sap ve gövde temasını yerel ve uzak kameradan incele.
- [ ] **24 · Kontrol** — Biniş, iniş, kapı kolu, kontak ve direksiyon geçişlerinde kamera camdan geçmesin. Sağ el anahtarı bırakıp direksiyona dönsün. Kazı, tedavi ve bırakma yarıda kesilince poz kilitlenmesin.
- [ ] **25 · Bildirim** — Önceki Blender sahnesindeki sorunları Unity'deki kullanılan mezarlık modellerinde yeniden kontrol et. Kamyonet kapıdan yol izine hizalı geçsin. Eşik, tel, lamba ve mezar yolu kesmesin. Yan duvar taşları kesişmesin, yatay demirler kopmasın. Baş taşları ortalansın, mezar toprağı ve taş malzemeleri ayırt edilsin.
- [ ] **26 · Kontrol** — Gece Avcısı ve Takipçi uzaktan ayırt edilsin. Ayak sürüme, saldırı, sendeleme ve ölüm pozlarında zemine gömülme veya kayma olmasın.
- [ ] **27 · Eksik** — Motor, yağmur, rüzgâr, kazı ve saldırı seslerini kabin içinden ve dışından dengele. Gece farları, sis ve biyom geçişlerini sürücü görüşünden incele. Düşman yaklaşması gürültü içinde de anlaşılabilsin.

## Faz 6 — Sürüm adayı ve kapalı test

- [ ] **28 · Performans** — Hedef PC ve kare hızı bütçesini belirle. Editör dışında gündüz, yağmurlu gece, yoğun zombi ve bölge geçişinde kare süresi, bellek, çöp toplama ve ağ trafiğini ölç. Aynı rotaya dönüşlerde sürekli bellek artışı olmasın.
- [ ] **29 · Dağıtım** — Temiz PC kurulumunda menüden oyun kurma, uzak bağlantı, kayıt açma ve tekrar başlatmayı dene. Steam Playtest için davet veya doğrudan bağlantı yöntemini belgeleyip oyun paketinde dene. Geliştirici arayüzleri oyuncuya görünmesin.
- [ ] **30 · Çıkış ölçütü** — Açık P0 kalmasın. Yeni ekipler ilk satışı ve finali yardım almadan tamamlasın. Son 10 tam turda ilerlemeyi kilitleyen hata görülmesin. Her iki son, yenilgi, kayıt dönüşü ve geç katılım bu turlarda kapsansın.

### Hata kaydı

Her bulgu için iş numarası, sürüm, tohum, bölge, oyuncu sayısı, sunucu veya misafir rolü, tekrar adımları, beklenen ve gözlenen sonuç, görüntü veya günlük, düzeltme sürümü ve tekrar kontrol sonucunu yaz.

### Çıkış kapsamı dışında değerlendirilebilecek işler

[Tasarım belgesindeki](grave_robbers_gdd.md) bina yağması ve lanetli sunak ile ek temaları ilk tam turdan sonra değerlendir. [Yol haritasındaki](YOL_HARITASI.md) kapsam kararlarına göre bunlar ilk oynanabilir sürümü geciktirmemeli. Ayrıntılı deneme adımları için [öncelik listesine](GELISTIRME_ONCELIKLERI.md) bak.
