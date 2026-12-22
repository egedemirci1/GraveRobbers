# Grave Robbers — Yakın dövüş silahları ve mezar sandıkları

**Durum** Tasarım ve üretim planı. Uygulamaya [MeleeTest](Assets/_Project/Scenes/MeleeTest.unity) sahnesinde başlanacak. Kontrol kutuları ilgili test geçtikten sonra işaretlenecek.

**Ana kural** Beş silahın da normal saldırısı ilk kullanımdan itibaren çalışır. Beş özel yetenek de başlangıçta kilitlidir. Mezarlardan çıkan sandıklar rastgele ödül verir. Yalnızca en yüksek kademedeki sandık yakın dövüş güçlendirmesi verir. Açılabilecek yetenek kaldığı sürece bu ödül garantidir.

Silah adları ve sayısal denge değerleri oyun testlerinde revize edilebilir. Güçlendirmelerin ekip sahipliği, oyun sonuna kadar kalıcılığı ve tekrarlanmaması kesin tasarım kararlarıdır.

## 1. Oyuncu ne yaşayacak?

1. Oyuncu baltayı aldığında yakın dövüşte hemen kullanabilir. Balta ipucunda küçük bir kilit ve “Fırlatma · Mühürlü sandıktan açılır” görünür.
2. Ekip mezarı kazar, tabutun kapağını açar ve içerideki sandığı görür. Sandığın biçimi ve kilidi nadirliğini belli eder. İçindeki ödül henüz görünmez.
3. Oyuncu yaklaşır ve E ile sandığı açar. Normal sandıktan tek bir rastgele ganimet çıkar. Mühürlü sandığın mührü kırılır ve ekip için rastgele bir silah yeteneği açılır.
4. Örneğin “Balta · Fırlatma açıldı” bildirimi kısa süre görünür. Baltanın sapındaki işaret belirir. Oyuncu artık sol tuşu basılı tutup bırakarak baltayı fırlatabilir.
5. Balta ağaca saplanır. Fırlatan oyuncu E ile elini kaldırır. Aynı balta dönerek avucuna uçar. Silahı başka biri alsa da ekibin açtığı yetenek çalışır.

**Kesin karar** Güçlendirmeler tüm ekibe aittir ve oyun bitene kadar kalıcıdır. Silah değiştirmek, ölmek veya bağlantının kesilmesi açılan yeteneği silmez. Aynı oyuna devam edildiğinde kayıt geri yüklenir. Yeni oyunda beş kilit kapanır. Sandığı kimin açtığı sahipliği değiştirmez.

## 2. Silahların rolleri

| Silah | Tutuş | Başlangıçta açık | Mühürlü sandıktan açılan | Takımdaki rol |
|---|---|---|---|---|
| İki elli kılıç | Çift | Geniş kesiş | Alevlendirme | Kalabalığa yüksek hasar |
| Balta | Tek | Çapraz kesiş | Fırlatma ve saplanma | Orta menzilde tek hedef |
| Balyoz | Çift | Ağır darbe | Yere vurma | Kalabalığı dağıtma |
| Orak | Tek | Seri kısa kesiş | Kan Hasadı | Yakında risk alarak iyileşme |
| Mezar kazığı | Tek | İleri saplama | Mühürleme | Kazı sırasında alan savunması |

G ile normal bırakma ve E ile yerden alma hiçbir zaman kilitlenmez. Kilitli baltayı bırakmak fırlatma hasarı vermez. Şiddetli savurma, alan etkisi, can çalma ve diğer özel etkiler ancak ilgili yetenek açıldığında kullanılabilir.

### İlk denge tablosu

| Silah | Normal hasar | Normal stamina | Hazırlık / temas / toparlanma | Özel kullanım | Bekleme |
|---|---:|---:|---|---|---|
| Kılıç | 65 | 22 | 0,32 / 0,18 / 0,48 sn | 15 sn alev, vuruş başına 95 hasar | 35 sn |
| Balta | 40 | 12 | 0,20 / 0,12 / 0,32 sn | 20 stamina, gövde 85, kafa 150 | E ile geri çağırma |
| Balyoz | 85 | 30 | 0,48 / 0,14 / 0,68 sn | 45 stamina, merkezde 120 hasar | 18 sn |
| Orak | 25 | 7 | 0,12 / 0,10 / 0,20 sn | 8 sn boyunca %25 can çalma | 30 sn |
| Kazık | 35 | 10 | 0,17 / 0,10 / 0,28 sn | 25 stamina, 12 sn alan | 40 sn |

Süreler tam hızdaki ilk animasyon hedefleridir. Kılıç ve orak etkinleştirme sırasında ek stamina tüketmez, her vuruş normal bedelini öder. Bekleme süresi etkinleştirme anında başlar. Etkiyi iptal etmek veya silah değiştirmek süreyi sıfırlamaz.

## 3. Model ve animasyon üretimi

### Ortak teslim standardı

- [ ] Blender'da metre ölçeğinde, oyunun düşük poligonlu karakterleriyle uyumlu beş ayrı siluet üret. İlk geçişte basit hacimlerle tutuş ve erişimi doğrula. Ayrıntı ve kaplamayı bundan sonra bitir.
- [ ] Her silah için kaynak model, FBX, malzeme, Unity prefabı, elde ve yerde kullanılacak sade çarpışma hacimleri, küçük envanter görseli ve kilit simgesi hazırla.
- [ ] Sağ el tutuşu, destek eli, avuç yönü, darbe başlangıcı ve darbe ucu için ayrı referans noktaları koy. Özel efekt bağlantılarını ayrı tut. Model ölçeğini animasyon sırasında değiştirme.
- [ ] Her silaha alma, hazır bekleme, yürüme, koşma, çömelme, normal saldırı, ıskalama, sert yüzeyden sekme ve bırakma geçişleri hazırla. Uygun alt gövde animasyonlarını mevcut hareket sisteminden kullan.
- [ ] Tutuşu her silah için ayrı ayarla. Parmaklar sapı sarmalı, bilekler doğal kalmalı. Çift elde destek eli sap üzerinde kaymamalı. Sol el doluyken tek elli saldırı eldeki eşyadan geçmemeli.
- [ ] Birinci şahıs ve diğer oyuncunun gördüğü karakter aynı temas anını paylaşmalı. Kamerayı doğrudan kafa kemiğine bağlama. Aşağı bakarken, çömelirken ve duvar dibinde gövde, kafa içi ve kesilen kolları kontrol et.
- [ ] Her silah için hazırlık, temas başlangıcı, temas sonu, özel etki ve kontrolün geri verildiği anı animasyon üzerinde işaretle. Hasar kararını sunucu verir. Animasyon işaretleri ses, iz ve efektleri zamanlar.

### 3.1 İki elli kılıç — Alevlendirme

**Model** Yaklaşık 1,45 m uzunluk, iki avuçluk deri kabza, ağır balçak, oluklu çelik namlu. Alev için oluk boyunca ayrı bir maske ve uçta kıvılcım noktası. Kilitliyken sade çelik, açıldığında kabzada köz işareti, etkinleşince yanan namlu.

**Animasyon** Sağ omuzdan çapraz kesiş ve ters yönde dönüşlü ikinci kesiş. Önce kalça ve omuz yüklenir, ağırlık öne geçer, uç gövdeyi takip eder. Özel kullanımda oyuncu kılıcı önüne çeker. Ateş kabzadan uca yürür ve silah tekrar hazır poza gelir.

**Mekanik** Geniş yay birden fazla hedefe değebilir. Alevliyken 95 doğrudan hasar ve 3 saniye boyunca saniyede 5 yanma hasarı uygula. Aynı kaynaktan gelen yeni isabet yanmayı yeniler, katlamaz. Alev küçük bir çevre ışığı verir. Silah bırakılırsa alev söner.

**His testi** Aynı düşmana normal ve alevli vuruşu karşılaştır. 100 canlı örnek hedef normalde iki vuruş, alevliyken tek vuruş ve ilk yanma darbesiyle düşmeli. İsabette kısa yerel animasyon duraklaması, tok metal sesi, kıvılcım ve hafif kamera tepkisi kullan. Iskada yalnızca savrulma sesi duyulmalı. Ağ simülasyonunu durdurma.

### 3.2 Balta — Fırlatma

**Model** Yaklaşık 65 cm ahşap sap, asimetrik demir başlık, belirgin kesici ağız. Tutuş, ağırlık merkezi ve saplanma noktası ayrı olmalı. Dönen görsel model ile uçuşu hesaplayan fizik kökünü ayır.

**Animasyon** Yakın kesiş, omuz gerisine çekme, nişanda bekleme, fırlatma, boş elin devam hareketi, iptal ve sağ eli açıp kaldırma, uçan baltayı yakalama ve hazır poza dönme. Balta elden tam bırakma karesinde ayrılmalı. İkinci bir balta oluşmamalı.

**Mekanik** Kilitliyken sol tuşa basınca kes. Açıldıktan sonra 0,25 sn dolmadan bırakınca kes, 0,25 sn ve üzerinde bırakınca fırlat. Normal kesiş ve fırlatma aynı 0,20 sn omuza çekişle başlar. Erken bırakılırsa kesiş geçen süre korunarak devam eder. Basılı tutulursa balta omuzda bekler. Sağ tık hazırlığı iptal eder. Germe süresi atış hızını değiştirmez. Çıkış hızı 25 m/sn, aşağı ivme 4,5 m/sn² ile başla. Yatay atışta düşüş yaklaşık olarak 5 m'de 9 cm, 10 m'de 36 cm, 20 m'de 1,44 m olur. Böylece kısa mesafede hafif kavis korunur. Nişan yardımı düşüşü otomatik düzeltmez.

- [ ] Sunucu elden çıkış noktasını ve nişan yönünü doğrulasın. Her fizik adımında önceki konumdan yeni konuma kadar hacim taraması yap. Elde engel varsa duvar arkasından atış çıkmasın.
- [ ] Ahşap ve toprağa ağız yönünde sapla. Düşmanda temas noktasını izle. Hedef yok olursa baltayı zemine bırak. Metal ve sert taştan düşük enerjiyle sektir. İlk hasardan sonra yeniden hasar verme.
- [ ] E ile aynı ağ nesnesi geri alınsın. İki oyuncu aynı anda alırsa yalnızca ilki başarılı olsun. Erişilemez alana düşerse son geçerli zemin noktasına taşı. Fırlatan kişi E ile uzaktan çağırabilir. Sağ el 0,18 sn içinde kalkar. Balta mesafeye göre 0,32–1,40 sn içinde dönerek avuca gelir ve 0,22 sn içinde hazır poza geçer. Dönüş hasar vermez. G ile bırakılan veya başka oyuncunun aldığı balta çağrılamaz.
- [ ] Fırlatma kilitliyken G ile bırakmayı, uçuş sırasında oyuncunun ayrılmasını, hareketli hedefi ve düşük kare hızında ince duvarı test et.

### 3.3 Balyoz — Yere vurma

**Model** Yaklaşık 90 cm sap, iki yüzü aşınmış büyük çelik başlık. Sapta iki el için belirgin kavrama bölgeleri ve başlığın altında zemin temas noktası.

**Animasyon** Yana yüklenme, ağır omuz darbesi, baş üstüne kaldırma, dizleri bükerek zemine indirme ve ağırlığı geri toplama. Zeminin eğimine göre son pozu düzelt. Başlık zeminden geçmemeli.

**Mekanik** Özel darbe 3,5 m yarıçapta merkezden dışa azalan hasar, savurma ve en fazla 2 sn sersemletme üretir. Duvarın arkasını etkilemez. Yüzey sesi ve toz temas anında çıkar. Çıkardığı gürültü ileride düşmanları çekebilir. Kırılabilir nesneler yalnızca işaretli engellerle sınırlı tutulur.

**Kabul** Havada, zeminsiz bir kenarda veya yetersiz stamina ile alan darbesi başlamaz. Çoklu çarpışma hacmine sahip bir hedef tek darbe alır.

### 3.4 Orak — Kan Hasadı

**Model** Yaklaşık 42 cm uzunluk, kısa sarılı sap, içbükey kesici yüz. Kavisin iç tarafına ince bir efekt maskesi ekle.

**Animasyon** Dıştan içe çekiş, kısa ters kesiş ve bileği zorlamayan dinlenme pozu. Etkinleşirken ağız boyunca koyu kırmızı bir iz belirir. İsabette kabzaya doğru kısa bir ışık hareketi oynar.

**Mekanik** İlk sürümde kanama, seri vuruş hızlanması ve can çalma yalnızca Kan Hasadı etkinken çalışır. Kanama 3 sn boyunca saniyede 4 hasar verir. Her ardışık isabet saldırı hızını %5 artırır, üst sınır %20. Iskalama veya 1,5 sn ara seriyi keser. Can çalma yalnızca düşmanın gerçekten kaybettiği doğrudan can üzerinden hesaplanır.

**Kabul** Fazladan hasar, kanama, çevre nesnesi ve takım arkadaşı iyileştirme sağlamaz. Can üst sınırı aşılmaz. Oyuncu sağlık sistemi hazır değilse önce test hedefi ve geçici can göstergesiyle doğrula.

### 3.5 Mezar kazığı — Mühürleme

**Model** Yaklaşık 55 cm sivri kazık, metal uç, oyma işaretler ve üstte kavrama halkası. Zemine girecek bölümü işaretle. Alan halkası zeminin eğimine uymalı.

**Animasyon** İleri sapla ve geri çek. Özel kullanımda diz kır, kazığı zemine bastır, eli açarak bırak. Etki bitince halkadan tutarak geri al. Ani kamera eğimi kullanma.

**Mekanik** Geçerli zemin üzerinde 4 m yarıçaplı alanı 12 sn koru. İçerideki doğaüstü düşmanları %65 yavaşlat. Ekip etkilenmez. Birden fazla mühür üst üste gelirse yalnızca en güçlü etki çalışır. Kazık alandayken elde kullanılamaz. Süre dolunca E ile geri alınır.

**Kabul** Araç, su, başka oyuncu veya dik yüzey geçerli yerleştirme sayılmaz. Geçersiz kullanım stamina ve bekleme süresi tüketmez. Alan dışına çıkan düşmanın hızı geri döner.

## 4. Mezar sandıkları ve rastgele ödüller

[Mezar kazısı planındaki](MEZAR_KAZI_PLANI.md) sekiz geçerli darbe ve tabut kapağı etkileşimi korunur. Sabit saat ödülü, eski kazı testinde karşılaştırma amacıyla kalabilir. Sandık sistemi etkin mezarda saat ve sandık birlikte üretilmez. İlk deneme için tamamlanan her mezar bir sandık verir.

### Sandık tablosu

| Kademe | İlk olasılık | Görünüş ve açılış | Tek ödül |
|---|---:|---|---|
| I · Ahşap | %50 | Çatlak tahta, ip, kısa gıcırtı | Sıradan buluntu havuzundan saat, çakmak veya matara |
| II · Demir | %30 | Perçinli kuşak, ağır sürgü | Orta değerli buluntu havuzundan gümüş saat, işli matara veya kitap |
| III · Yaldızlı | %10 | Pirinç köşeler, çift mandal | Değerli buluntu havuzundan altın saat, yüzük veya nadir kitap |
| IV · Mühürlü | %10 | Kabartmalı kapak, beş silah işareti, kırılan mühür | Kilitli yeteneklerden rastgele biri, garanti |

- **İki ayrı çekiliş** Sunucu önce sandık kademesini, açılışta da o kademenin havuzundan tek ödülü seçer. İlk üç havuzda eşit ağırlıkla başla. Aynı kademenin farklı eşya ağırlıkları daha sonra ayarlanabilir.
- **Tekrarsız güçlendirme** Mühürlü sandıkta beş yetenek kilitliyse her biri %20 şansa sahiptir. İkisi açıldıysa kalan üçünün her biri 1/3 olasılıkla seçilir. Oyuncunun elindeki silah seçimi değiştirmez.
- **Silah henüz bulunmadıysa** Yetenek ekip kaydına işlenir. Silah ilk kez alındığında açık gelir. İlk testte beş temel silahı da erişilebilir tut. Ana oyunda temel silahların bulunma sıklığını sandıklarla birlikte ölç.
- **Beş yetenek de açıksa** Rastgele yüksek değerli bir koleksiyon eşyası ver. Yeni bir yetenek açılmış gibi bildirim gösterme. Tekrar ödülleriyle sonsuz hasar artışı verme.
- **Oran kararı** Mühürlü sandık için başlangıç oranı %10. Bağımsız çekilişlerde 10 mezarda en az bir mühürlü sandık görme şansı yaklaşık %65, ilk güçlendirme ortalama 10 mezar, beşini tamamlama 50 mezardır. Oyun testinde açılan mezar sayısını ölçerek oranı yeniden değerlendirebiliriz.

### Sandık modeli ve etkileşimi

- [ ] Tek standart gövde ve hareketli kapak üzerinden dört ayırt edilebilir model hazırla. Tabut iç ölçüsünü kontrol et. Açılan iki kapak ve oyuncunun elleri birbiriyle kesişmemeli.
- [ ] Aynı karede tabut ve sandığın açılmasını önle. Tabut tamamen açıldıktan sonra yeni E basışıyla “Sandığı aç” etkileşimini başlat. Eller doluyken açmaya izin ver. Fiziksel ödülü almak için uygun el gerekir.
- [ ] Mandal, kapak, iç astar ve ödül çıkış noktası ayrı olsun. Açılışta önce kilit çözülür, ardından kapak kalkar. Fiziksel ödül astar üzerinde sabit kalır. Boşalan sandık kapanmaz.
- [ ] Mühürlü sandıkta ışık seçilen silah işaretine ilerler. Kısa ses ve simge tüm ekibe sonucu anlatır. Ekibin kazı veya çatışma kontrollerini kilitleyen tam ekran pencere açma.
- [ ] Nadirliği yalnızca renkle anlatma. Kilit biçimi, siluet, ses ve yazı aynı bilgiyi desteklesin.

### 4.1 Kesin sandık çizimleri

Tüm kademelerde dış ölçü 60 × 40 × 32 cm. Gövde yüksekliği 24 cm, kapak yüksekliği 8 cm. Ön yüz oyuncuya bakar. Kapak arka üst kenardan açılır. Tabutun kullanılabilir iç hacmi bu ölçüye göre doğrulanacak. Dört pafta ön, sağ yan ve üst görünüşleri içerir.

| Kademe | Üretim paftası | Ayırt edici biçim |
|---|---|---|
| I | [Ahşap](Tasarim/Sandiklar/01_Ahsap.svg) | Çatlak tahta, iki ip sargısı, tek mandal |
| II | [Demir](Tasarim/Sandiklar/02_Demir.svg) | İki perçinli kuşak, ağır sürgü |
| III | [Yaldızlı](Tasarim/Sandiklar/03_Yaldizli.svg) | Pirinç köşeler, çift mandal |
| IV | [Mühürlü](Tasarim/Sandiklar/04_Muhurlu.svg) | Koyu gövde, merkez mührü ve beş silah işareti |

Ödül noktası gövde merkezindedir. Süsler dış sınırı aşmaz. Menteşe, kapak, mandallar, astar ve mühür ayrı nesnelerdir. Mühürlü modelin beş işareti kılıç, balta, balyoz, orak ve kazığı temsil eder. Yalnız seçilen işaret yanar.

### 4.2 Açılış animasyonları ve sesleri

Başlangıç kararları aşağıdadır. Açılar kapalı pozdan ölçülür. Kapak arkaya döner ve açık kaldığında sabitlenir. Süreler animasyon klibi hedefleridir.

[Kapak hareketi çizimi](Tasarim/Sandiklar/05_Kapak_Hareketi.svg) ortak menteşe eksenini ve ara pozu gösterir. Yaldızlı ve mühürlü modellerin son açısı 110° olur.

| Kademe | Kilit evresi | Kapak evresi | Son durum |
|---|---|---|---|
| I | 0–0,18 sn mandal kalkar, kısa tahta tıkı | 0,18–0,85 sn, 0→105°, hafif gıcırtı | 0,85 sn açık |
| II | 0–0,42 sn sürgü kayar, metal sürtünmesi ve bitiş tıkı | 0,42–1,25 sn, 0→105°, düşük metal gıcırtısı | 1,25 sn açık |
| III | 0–0,50 sn mandallar sırayla açılır, iki pirinç tık | 0,50–1,35 sn, 0→110°, yumuşak menteşe sesi | 1,35 sn açık |
| IV | 0–0,30 sn mühür parlar, 0,30–0,55 sn çatlar ve söner | 0,55–1,50 sn, 0→110°, derin menteşe sesi | 1,50–1,85 sn seçili işaret parlar, bildirim çıkar |

Kapak hareketinde ilk ve son %15 yumuşatılır. Mandal sesi kendi hareketinin sonunda, kapak sesi hareket başında çalar. Mühür kırılmasında kısa çatlak sesi ve en fazla 12 küçük ışık parçacığı kullanılır. Açılışta kamera sallanmaz. Fiziksel ödül kapak yolu temizlendikten sonra astarda görünür. Mühürlü ödül ekip kaydına işlenir, elde taşınan nesne oluşturmaz. Bildirim 2 sn sürer ve kontrolleri engellemez. Sonradan katılan oyuncuya açık durum aktarılır, açılış sesi tekrar çalınmaz.

## 5. Kontroller ve ortak savaş sistemi

| Girdi | Davranış |
|---|---|
| E | Bağlama göre al, geri çıkar, tabutu veya sandığı aç |
| G | Silahı bırak, hazırlanmış özel kullanımı iptal et |
| Sol tık | Normal saldırı. Fırlatma açıkken baltada kısa tıkla kes, basılı tutup bırakınca fırlat. Hazırlanmış özel kullanım varsa onu onayla |
| Sağ tık | Kılıç ve orakta süreli etkiyi başlat. Balyoz ve kazıkta basılı tutarak hazırla. Baltada gerilmeyi iptal et |
| Sağ tuşu bırak | Henüz onaylanmamış darbe veya yerleştirmeyi iptal et |

İlk sürümde normal ve özel hareketleri ayır. Basılı sol tuşla yüklü normal saldırıyı, temel zamanlamalar oturduktan sonra değerlendir. Silah elde değilken mevcut kazı, araç ve ateşli silah kontrolleri korunur.

- [ ] Her saldırıda hazırlık, etkin temas ve toparlanma sürelerini ayrı yönet. İkinci komut aynı darbeyi iki kere başlatmasın. Iskalama da stamina harcasın. Kilitli özel kullanım hiçbir kaynak tüketmesin.
- [ ] Önceki ve yeni kare arasında silahın tabanı, ortası ve ucunu tara. Düşük kare hızlarında hızlı açısal hareketleri ara adımlara böl. Aynı saldırıda bir hedefin birden fazla kemiğine temas etmek tek isabet sayılır.
- [ ] Taş, metal, toprak, ahşap ve canlı hedef için ayrı ses ve efekt seç. Engel arkasına hasar geçirme. İlk testte dost ateşini kapalı tut.
- [ ] Ölüm, koltuğa geçiş, silah değiştirme, bırakma ve bağlantı kopmasında devam eden animasyon, el hedefleri ve efektler temizlensin. Elden çıkmış baltayı veya yere dikilmiş kazığı silme.
- [ ] Sol el dolu ve iki el gerekli olduğunda mevcut el kurallarını kullan. Yer yoksa anlaşılır bir uyarı ver. Eşyayı otomatik düşürme veya bir elden diğerine aniden taşıma.

### 5.1 Ses ve görsel efekt kararları

Efektler oyun içi animasyon işaretlerinden tetiklenir. İsabet sesi ve yüzey efekti doğrulanmış temasla oynar. Iskalamada temas efekti çıkmaz. Aşağıdaki süreler ilk üretim hedefleridir.

| Silah | Ses | Görsel efekt |
|---|---|---|
| Kılıç | Normalde 3 farklı yumuşak metal savrulma sesi. Alev açılışında 0,4 sn yükselen çıtırtı, aktifken düşük seviyeli ateş döngüsü. Yanma yenilenirken ses tekrar başlamaz. | Normalde kısa, saydam iz 0,10 sn. Alevde namlu boyunca turuncu çekirdek ve seyrek kıvılcım. Temasta 0,25 sn alev püskürmesi, yanmada 3 sn küçük yüzey alevi. Yakında tek sıcak ışık. |
| Balta | Normalde kısa, kuru savrulma. Fırlatma hazırlığında hafif deri sesi, uçuşta mesafeyle azalan hava sesi. Temasta yüzeye göre tek ses. Geri almada kısa çekme sesi. | Normalde 0,08 sn ince iz. Uçuşta en fazla 0,12 sn soluk iz. Ahşapta küçük talaş, toprakta toz, metal ve taşta kısa kıvılcım. Geri almada iz yok. |
| Balyoz | Normalde alçak frekanslı hava sesi ve tok temas. Alan etkisinde 0,6 sn bas ağırlıklı darbe, ardından kısa taş kırıntısı sesi. | Normal temasta küçük toz. Alan etkisinde zemine oturan 3,5 m yarıçaplı toz halkası 0,55 sn boyunca yayılır. En fazla 40 parçacık. Duvarın ötesinde efekt gösterilmez. |
| Orak | Normalde hafif, kısa savrulma. Kan Hasadı açılışında 0,3 sn düşük tonlu çınlama. İyileşmede kısa, yumuşak ses, saniyede en fazla 3 kez. | Normalde 0,06 sn iz. Etkinken ağızda koyu kırmızı parıltı. Doğrulanan iyileşmede kabzaya doğru 0,2 sn ışık akışı. Ekranda kan kaplaması yok. |
| Mezar kazığı | Normalde kısa hava sesi. Mühürlemede kuru zemin tıkı ve 0,5 sn düşük çınlama. Alan bitişinde kısa sönme sesi. | Normalde kalıcı iz yok. Geçerli yerleştirmede zemine oturan 4 m yarıçaplı soluk mühür halkası 0,6 sn içinde belirir. 12 sn boyunca düşük parlaklıkta kalır, son 0,5 sn söner. |

#### Ortak temas efektleri

| Yüzey | Ses | Görsel |
|---|---|---|
| Taş | Kısa sert çat | 6–10 gri kırıntı, 0,3 sn toz |
| Metal | Kısa çınlama | 4–8 sıcak kıvılcım, 0,2 sn |
| Toprak | Boğuk vuruntu | 8–12 toz parçacığı, 0,45 sn |
| Ahşap | Kuru çatırdama | 5–8 küçük talaş, 0,35 sn |
| Canlı hedef | Kısa yumuşak temas | 3–5 koyu kırmızı damla, 0,25 sn |

Her ses için 3 varyasyon hazırlanır. Perde ±%4, ses seviyesi ±2 dB değişir. Dünya sesleri konumsaldır. Yerel oyuncunun savrulması daha yakından duyulur. Aynı temasta tek ses ve tek yüzey efekti üretilir. Yoğun sahnelerde en yakın 8 temas efekti önceliklidir. Uzak oyuncularda 20 m sonrası parçacık sayısı yarıya iner, 35 m sonrası izler kapanır. Işık ve renk değişimleri düşük efekt ayarında kapatılabilir. Alan sınırları çizgi biçimiyle de okunur.

### 5.2 Sandık efektlerinin ayrıntıları

| Olay | Ses | Görsel |
|---|---|---|
| Ahşap açılış | Tek mandal tıkı, 0,5 sn tahta gıcırtısı | Menteşe yakınında 3–5 toz zerresi |
| Demir açılış | 0,4 sn sürgü sürtünmesi, metal tık, 0,7 sn gıcırtı | Sürgüde en fazla 3 kıvılcım |
| Yaldızlı açılış | Sağ ve sol mandaldan iki farklı pirinç tık, kısa çınlama | Mandallarda 0,15 sn yansıma |
| Mühürlü açılış | 0,3 sn yükselen ton, 0,2 sn çatlak, 0,8 sn derin menteşe sesi | Mühürden 12 ışık parçacığı, ardından seçili işarette 0,35 sn ışık |
| Ödül | Kısa iki notalı onay sesi | Fiziksel eşya astarda belirir veya ekip bildirimi çıkar |

Ses ve efektler açılış kimliğiyle bir kez oynatılır. Geç katılan oyuncu yalnızca mevcut durumu görür. Açılış iptal edilirse görsel, sunucunun kayıtlı durumuna döner.

## 6. Unity ve multiplayer uygulaması

| Sorumluluk | Planlanan çözüm |
|---|---|
| Temel silah verisi | `MeleeWeaponDefinition` için ScriptableObject. Sabit kimlik, tutuş, erişim, stamina, hasar, animasyonlar ve yetenek bağlantısı |
| Özel yetenek | Beş ayrı davranış. Ortak doğrulama, etkinleştirme, iptal ve bitiş adımları |
| Elde taşıma | Mevcut `LootItem`, `PickupSystem` ve el pozlarına bağla. Yakın dövüş silahı şarjör veya mermi istememeli |
| Kazı | [DigSite](Assets/_Project/Scripts/Runtime/World/DigSite.cs) ve `SeededRoute` üzerindeki mevcut ilerlemeyi kullan. Birden çok mezar için durumları mezar kimliğine göre ayır |
| Ödül verisi | `ChestLootTable` ile kademe ve havuz ağırlıklarını ayarla. Eksik prefab, sıfır toplam ağırlık ve yinelenen yetenek kimliğini üretim öncesinde yakala |
| Sefer durumu | Sunucuda beş kilit bilgisi, oyuncu ve yetenek başına bekleme bitişi, mezar başına seçilmiş kademe ve sonuç. Paylaşılan ScriptableObject üzerinde oturum durumu tutma |
| Kalıcılık | Mevcut sefer kaydıyla aynı kimliği kullan. Yeni sefer aynı dünya seed'ini kullansa bile eski açılışları taşıma |

### Sunucu kuralları

1. Mezarın sabit kimliğini sefer, döngü, yol bölümü ve mezar sıra numarasından oluştur. Yeniden yüklenen bölgedeki nesnenin geçici Unity kimliğine güvenme.
2. Sunucu kazı tamamlandığında sandık kademesini bir kez belirler. Ödül çekilişi rota üretiminin rastgele sayı dizisini değiştirmemeli.
3. Açma isteğinde mesafe, görüş, tabut durumu ve sandığın daha önce açılıp açılmadığı doğrulanır. İlk geçerli istekte sandık rezerve edilir. İkinci oyuncu aynı sonucu görür.
4. Sonucu bir kez seç, kaydet ve uygula. Ödül oluşturma yarıda kesilirse aynı sonucu yeniden dene. İkinci kez kura çekme. Açan oyuncu ayrılsa bile ödül korunur.
5. Açılan ekip yeteneklerini, sandık durumunu ve aktif dünya nesnelerini sonradan bağlanan oyuncuya aktar. Yalnızca açılış efektini göndermek yeterli değildir.
6. Sunucu özel kullanımda kilit, eldeki silah, sahiplik, stamina, bekleme ve hedefi yeniden kontrol eder. Hasarı, ödülü ve isabeti istemci belirleyemez. Silahı bırakıp almak oyuncunun beklemesini sıfırlamaz.
7. Mevcut ağ değişkenlerinin sırasını ve RPC imzalarını koru. Yeni ağ durumunu ayrı bileşenlerde tut. Seferi yeniden başlatırken ve Domain Reload kapalıyken eski abonelikleri temizle.

## 7. Uygulama sırası ve kabul testleri

### Üretim iş paketleri

Her paket kendi doğrulamasından sonra tamamlanır. İlk geçişte aşağıdaki sırayla ilerle. Mevcut oynanış fazları sonraki entegrasyon için kabul listesi olarak kalır.

| Paket | Çıktı | Tamamlanma ölçütü |
|---|---|---|
| A · Sandık blokları | Dört gövde, hareketli kapak, mandal, menteşe, astar ve ödül noktası | Pafta ölçüleri sağlanır, tabut ve kapaklar kesişmez |
| B · Açılış klipleri | Dört açılış, kapalı ve açık pozlar, ses işaretleri | 4.2 süreleri sağlanır, açık durum korunur |
| C · Sandık efektleri | Dört ses seti, mühür kırılması, beş işaret ve ödül bildirimi | Her kademe renksiz görüntüde de ayırt edilir, efekt bir kez oynar |
| D · Ortak efekt seti | Beş yüzey sesi ve parçacıkları, temas yönlendirmesi, mesafe sınırları | Iskalama temas üretmez, tek temasta tek efekt çıkar |
| E · Silah efektleri | Önce balta, ardından kılıç, balyoz, orak ve kazık için 5.1 setleri | Kilitli ve etkin durumlar ayrılır, efektler süre sonunda temizlenir |
| F · Ağ ve kayıt | Sunucu açılış durumu, tek ödül, ekip bildirimi, geç katılım | İki eşzamanlı istek tek ödül üretir, yeniden bağlanma efekti tekrarlamaz |
| G · Son doğrulama | MeleeTest, düşük efekt ayarı, 30/60/120 FPS ve iki oyunculu test | Derleme başarılı, görsel kesişme ve çift ses yok, test sonuçları kaydedilir |

A–C için önce yerel görsel doğrulama yapılır. D–E ortak efekt tetikleyicileri doğrulandıktan sonra F uygulanır. Her kod değişikliği paketinde Unity derlemesi ve kaynak dosya satır sayıları kontrol edilir. Model ve ses kaynakları ayrı tutulur, Unity referansları korunur.

### Faz 1 — MeleeTest ve ilk silah

**Yerel prototip** MeleeTest sahnesinde Play'e bas. Balta 1,2 m önündeki sehpada belirir. Hafifçe aşağı bak. E ile al, sol tıkla kes, G ile bırak. Fırlatma mühürlü sandık açılana kadar kilitli. Düzen ve balta yalnız editörde çalışır.

**Otomatik kontrol** MeleeTest açıkken Play dışında `Tools → Grave Robbers → MeleeTest → Check Phase 1` seç. Test sahneyi çalıştırıp durdurur. Son başarılı koşuda otomatik kurulum, baltanın kamera kadrajında olması, alma, iki eşzamanlı saldırı isteğinde tek isabet (100 → 60 can) ve bırakma doğrulandı. Alma testi kamerayı baltaya yöneltir, sanal klavyede E tuşuna basar ve hedef seçimiyle girdi işleme yöntemlerini çalıştırır. Saldırı ve bırakma doğrudan çağrılır. Fırlatma kilidi ve el pozu ayrıca oynayarak kontrol edilecek.

- [x] Editörde Play başlayınca otomatik olarak sehpa üzerinde bir balta, ahşap hedef, metal levha, canlı hedef ve 5/10/20 m işaretlerini oluştur.
- [ ] Baltanın modelini, tutuşunu, temel saldırısını ve kilitli durumunu tamamla. Deneme hedefinde can, alınan hasar ve isabet sayısı görülebilsin.
- [ ] Normal saldırı çalışıyor, kilitli fırlatma çalışmıyor, bırakılan balta hasar vermiyor. Test araçları Gameplay dağıtımına girmiyor.

### Faz 2 — İlk uçtan uca ödül

- [x] MeleeTest içinde solda kazılmış mezar ve ahşap sandık, sağda kazılacak mezar ve mühürlü sandık oluştur. Test ödüllerini saat ve Fırlatma olarak sabitle.
- [x] Ahşap sandıktan saati al. Mühürlü sandıktan Fırlatma aç. 5, 10 ve 20 m yatay atışlarda sırasıyla 9, 36 ve 144 cm düşüş ölçüldü. Üçünde de oyuncu yerinden ayrılmadan E ile aynı ağ nesnesini geri çağırır.
- [x] İki oyuncu aynı sandığı açtığında tek saat oluştu. Sunucudaki oyuncunun açtığı Fırlatma ile ikinci oyuncu baltayı attı. Yeni Play oturumunda kilit kapalı başladı.

**Deneme** Sağdaki küreği boş ellerle E ile al. Mühürlü mezara yaklaşık 1,2 m mesafeden aşağı bakıp sol tıkla sekiz geçerli darbe vur. Tabutu E ile aç. Kapak kalkınca içteki sandığa bakıp tekrar E'ye bas. Küreği açık bir alanda G ile bırak. Baltayı al, sol tuşu en az 0,25 sn basılı tut ve fırlatmak için bırak. Baltayı uzaktan çağırmak için boş bir yere bakıp E'ye bas. Metal levha baltayı sektirir.

**Kontroller** Tek oyuncuda Play dışında `Tools → Grave Robbers → MeleeTest → Check Phase 2` seç. İki oyuncuda Multiplayer Play Mode ile Player 2'yi aç, Play'e bas ve iki oyuncu bağlanınca aynı menüde `Check connected pair` seç. Testler oyuncuları otomatik taşır. Kazı ilerlemesini doğrudan uygular. Tek oyuncu testi sanal fareyle kısa tıklamayı, iptali ve basılı tutup bırakmayı dener. Kürek animasyonu ve fareyle nişan alma ayrıca oynanarak kontrol edilecek.

**Kapsam** Kilit MeleeTest oturumuna aittir. Sefer kaydı, rastgele havuzlar, nihai açılış efektleri ve Gameplay bağlantısı ileride uygulanacak.

### Faz 3 — Kılıç ve ortak vuruş hissi

- [ ] Çift el tutuşu, geniş kesiş, alev geçişi, yanma ve sesleri bağla. Yanan silahın yakın çevredeki ışık maliyetini ölç.
- [ ] Tek savurmada iki farklı hedef vurulabilsin. Aynı hedefe iki doğrudan hasar gitmesin. Kılıç açılınca diğer güçlendirmeler kapalı kalsın.

### Faz 4 — Balyoz, orak ve kazık

- [ ] Sırayla alan darbesi, can çalma ve mühürleme davranışlarını tamamla. Her silahı önce kilitli, sonra açık durumda test et.
- [ ] Etki süresi bittiğinde veya oyuncu ayrıldığında hız, can, sersemletme ve alan etkileri doğru temizlensin. Farklı silahların bekleme süreleri birbirini değiştirmesin.

### Faz 5 — Gameplay entegrasyonu ve dengeleme

- [ ] Temel silahları başlangıçtaki raflara veya erişilebilir ganimet noktalarına yerleştir. Yerleşimi mevcut silah ve eşyalara çarpmadan doğrula. Sandık kurallarını [mezar kazısına](MEZAR_KAZI_PLANI.md) bağla.
- [ ] 10.000 otomatik çekilişte kademe dağılımını raporla. İlk üç kademeden sıfır güçlendirme çıkmalı. İlk beş mühürlü sandık beş farklı yetenek vermeli. Altıncı sandık yedek ödülü vermeli.
- [ ] Host ve ayrı istemciyle aynı anda açma, eşya alma, fırlatma sırasında ayrılma, sonradan katılım, bölgeyi terk edip geri dönme ve kayıt yüklemeyi dene. Ardından dört oyuncuyla tekrarla.
- [ ] 30, 60 ve 120 FPS'de aynı saldırının isabet sayısını ve balta düşüşünü karşılaştır. 100 ms gecikmede çift ödül, çift hasar ve kaybolan silah olmamalı.
- [ ] Üç ardışık Play oturumunda sıfır açık yetenekle başla. Ana menü, kazı, kamyonet, ateşli silah, çömelme ve stamina davranışlarını tekrar kontrol et.
- [ ] Sefer başına açılan mezar sayısını, ilk yeteneğe kadar geçen süreyi ve her yeteneğin kullanım oranını kaydet. Nihai sandık oranları ile güçlendirme süresini bu sonuçlara göre belirle.

**İlk oynanabilir teslim** Oyuncu kilitli baltayla başlar, mezarı kazar, mühürlü sandığı açar, baltayı hafif kavisle fırlatır ve aynı baltayı geri alır. Bu akış iki oyuncuda doğrulandıktan sonra kalan dört silahın üretimine geçilir.
