# Grave Robbers — Yakın dövüş silahları ve mezar sandıkları

**Durum** Tasarım ve üretim planı. Uygulamaya [MeleeTest](Assets/_Project/Scenes/MeleeTest.unity) sahnesinde başlanacak. Kontrol kutuları ilgili test geçtikten sonra işaretlenecek.

**Ana kural** Beş silahın da normal saldırısı ilk kullanımdan itibaren çalışır. Beş özel yetenek de başlangıçta kilitlidir. Mezarlardan çıkan sandıklar rastgele ödül verir. Yalnızca en yüksek kademedeki sandık yakın dövüş güçlendirmesi verir. Açılabilecek yetenek kaldığı sürece bu ödül garantidir.

Silah adları, sayılar, sandık oranları, ödülün kime ait olduğu ve ne kadar süre korunduğu ilk oyun testi için öneridir. Denge ayarlarını kod değiştirmeden düzenleyebilmeliyiz.

## 1. Oyuncu ne yaşayacak?

1. Oyuncu baltayı aldığında yakın dövüşte hemen kullanabilir. Sağ tuş ipucunda küçük bir kilit ve “Fırlatma · Mühürlü sandıktan açılır” görünür.
2. Ekip mezarı kazar, tabutun kapağını açar ve içerideki sandığı görür. Sandığın biçimi ve kilidi nadirliğini belli eder. İçindeki ödül henüz görünmez.
3. Oyuncu yaklaşır ve E ile sandığı açar. Normal sandıktan tek bir rastgele ganimet çıkar. Mühürlü sandığın mührü kırılır ve ekip için rastgele bir silah yeteneği açılır.
4. Örneğin “Balta · Fırlatma açıldı” bildirimi kısa süre görünür. Baltanın sapındaki işaret belirir. Oyuncu artık sağ tuşla nişan alıp sol tuşla baltayı fırlatabilir.
5. Balta ağaca saplanır. Oyuncu yanına gidip E ile aynı baltayı geri alır. Silahı başka biri alsa da ekibin açtığı yetenek çalışır.

**İlk sürüm önerisi** Ödül, mevcut sefer boyunca bütün ekibin ilgili silah türüne uygulanır. Böylece sandığı açan ve silahı taşıyan kişi farklı olabilir. Başka bir silaha geçmek veya ölmek açılan yeteneği silmez. Aynı sefere devam edilirse kayıt geri yüklenir. Yeni seferde beş kilit de kapanır. Profil genelinde kalıcı güçlendirme ayrı bir tasarım kararıdır.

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
| Balta | 40 | 12 | 0,20 / 0,12 / 0,32 sn | 20 stamina, gövde 85, kafa 150 | Fiziksel geri alma |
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

**Animasyon** Yakın kesiş, omuz gerisine çekme, nişanda bekleme, fırlatma, boş elin devam hareketi, iptal ve saplandığı yerden çekip çıkarma. Balta elden tam bırakma karesinde ayrılmalı. İkinci bir balta oluşmamalı.

**Mekanik** Sağ tuşu basılı tutarak hazırla, sol tuşla at, sağ tuşu bırakarak iptal et. Çıkış hızı 25 m/sn, aşağı ivme 4,5 m/sn² ile başla. Yatay atışta düşüş yaklaşık olarak 5 m'de 9 cm, 10 m'de 36 cm, 20 m'de 1,44 m olur. Böylece kısa mesafede hafif kavis korunur. Nişan yardımı düşüşü otomatik düzeltmez.

- [ ] Sunucu elden çıkış noktasını ve nişan yönünü doğrulasın. Her fizik adımında önceki konumdan yeni konuma kadar hacim taraması yap. Elde engel varsa duvar arkasından atış çıkmasın.
- [ ] Ahşap ve toprağa ağız yönünde sapla. Düşmanda temas noktasını izle. Hedef yok olursa baltayı zemine bırak. Metal ve sert taştan düşük enerjiyle sektir. İlk hasardan sonra yeniden hasar verme.
- [ ] E ile aynı ağ nesnesi geri alınsın. İki oyuncu aynı anda alırsa yalnızca ilki başarılı olsun. Erişilemez alana düşerse son geçerli zemin noktasına taşı. Otomatik olarak ele dönmesin.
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
| I · Ahşap | %55 | Çatlak tahta, ip, kısa gıcırtı | Sıradan buluntu havuzundan saat, çakmak veya matara |
| II · Demir | %30 | Perçinli kuşak, ağır sürgü | Orta değerli buluntu havuzundan gümüş saat, işli matara veya kitap |
| III · Yaldızlı | %10 | Pirinç köşeler, çift mandal | Değerli buluntu havuzundan altın saat, yüzük veya nadir kitap |
| IV · Mühürlü | %5 | Kabartmalı kapak, beş silah işareti, kırılan mühür | Kilitli yeteneklerden rastgele biri, garanti |

- **İki ayrı çekiliş** Sunucu önce sandık kademesini, açılışta da o kademenin havuzundan tek ödülü seçer. İlk üç havuzda eşit ağırlıkla başla. Aynı kademenin farklı eşya ağırlıkları daha sonra ayarlanabilir.
- **Tekrarsız güçlendirme** Mühürlü sandıkta beş yetenek kilitliyse her biri %20 şansa sahiptir. İkisi açıldıysa kalan üçünün her biri 1/3 olasılıkla seçilir. Oyuncunun elindeki silah seçimi değiştirmez.
- **Silah henüz bulunmadıysa** Yetenek ekip kaydına işlenir. Silah ilk kez alındığında açık gelir. İlk testte beş temel silahı da erişilebilir tut. Ana oyunda temel silahların bulunma sıklığını sandıklarla birlikte ölç.
- **Beş yetenek de açıksa** Rastgele yüksek değerli bir koleksiyon eşyası ver. Yeni bir yetenek açılmış gibi bildirim gösterme. Tekrar ödülleriyle sonsuz hasar artışı verme.
- **Denge riski** %5 olasılıkla 10 mezarda en az bir mühürlü sandık görme şansı yaklaşık %40, ortalama ilk güçlendirme 20 mezar, beşini tamamlama 100 mezardır. Önce seferde kaç mezar açıldığını ölç. Seferler kısa sürüyorsa oranı artır veya belirli sayıda başarısız açılıştan sonra garanti dene. Bunlar ilk sürüm için zorunlu değildir.

### Sandık modeli ve etkileşimi

- [ ] Tek standart gövde ve hareketli kapak üzerinden dört ayırt edilebilir model hazırla. Tabut iç ölçüsünü kontrol et. Açılan iki kapak ve oyuncunun elleri birbiriyle kesişmemeli.
- [ ] Aynı karede tabut ve sandığın açılmasını önle. Tabut tamamen açıldıktan sonra yeni E basışıyla “Sandığı aç” etkileşimini başlat. Eller doluyken açmaya izin ver. Fiziksel ödülü almak için uygun el gerekir.
- [ ] Mandal, kapak, iç astar ve ödül çıkış noktası ayrı olsun. Açılışta önce kilit çözülür, ardından kapak kalkar. Fiziksel ödül astar üzerinde sabit kalır. Boşalan sandık kapanmaz.
- [ ] Mühürlü sandıkta ışık seçilen silah işaretine ilerler. Kısa ses ve simge tüm ekibe sonucu anlatır. Ekibin kazı veya çatışma kontrollerini kilitleyen tam ekran pencere açma.
- [ ] Nadirliği yalnızca renkle anlatma. Kilit biçimi, siluet, ses ve yazı aynı bilgiyi desteklesin.

## 5. Kontroller ve ortak savaş sistemi

| Girdi | Davranış |
|---|---|
| E | Bağlama göre al, geri çıkar, tabutu veya sandığı aç |
| G | Silahı bırak, hazırlanmış özel kullanımı iptal et |
| Sol tık | Normal saldırı. Hazırlanmış özel kullanım varsa onu onayla |
| Sağ tık | Kılıç ve orakta süreli etkiyi başlat. Diğer üç silahta basılı tutarak hazırla |
| Sağ tuşu bırak | Henüz onaylanmamış atış, darbe veya yerleştirmeyi iptal et |

İlk sürümde normal ve özel hareketleri ayır. Basılı sol tuşla yüklü normal saldırıyı, temel zamanlamalar oturduktan sonra değerlendir. Silah elde değilken mevcut kazı, araç ve ateşli silah kontrolleri korunur.

- [ ] Her saldırıda hazırlık, etkin temas ve toparlanma sürelerini ayrı yönet. İkinci komut aynı darbeyi iki kere başlatmasın. Iskalama da stamina harcasın. Kilitli özel kullanım hiçbir kaynak tüketmesin.
- [ ] Önceki ve yeni kare arasında silahın tabanı, ortası ve ucunu tara. Düşük kare hızlarında hızlı açısal hareketleri ara adımlara böl. Aynı saldırıda bir hedefin birden fazla kemiğine temas etmek tek isabet sayılır.
- [ ] Taş, metal, toprak, ahşap ve canlı hedef için ayrı ses ve efekt seç. Engel arkasına hasar geçirme. İlk testte dost ateşini kapalı tut.
- [ ] Ölüm, koltuğa geçiş, silah değiştirme, bırakma ve bağlantı kopmasında devam eden animasyon, el hedefleri ve efektler temizlensin. Elden çıkmış baltayı veya yere dikilmiş kazığı silme.
- [ ] Sol el dolu ve iki el gerekli olduğunda mevcut el kurallarını kullan. Yer yoksa anlaşılır bir uyarı ver. Eşyayı otomatik düşürme veya bir elden diğerine aniden taşıma.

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

### Faz 1 — MeleeTest ve ilk silah

- [ ] Sahne varsayılan açıldığında karakter ve zeminle kalsın. Editörde isteğe bağlı test düzeniyle bir balta, ahşap hedef, metal levha, canlı hedef ve 5/10/20 m işaretlerini oluştur.
- [ ] Baltanın modelini, tutuşunu, temel saldırısını ve kilitli durumunu tamamla. Deneme hedefinde can, alınan hasar ve isabet sayısı görülebilsin.
- [ ] Normal saldırı çalışıyor, kilitli fırlatma çalışmıyor, bırakılan balta hasar vermiyor. Test araçları Gameplay dağıtımına girmiyor.

### Faz 2 — İlk uçtan uca ödül

- [ ] Test düzeninde bir mezar ve sandık oluştur. Yalnızca test için sandık kademesi ve ödülünü zorlayabil. Gerçek açma ve kilit doğrulama akışını kullan.
- [ ] Sıradan sandıktan eşya al. Mühürlü sandıktan Fırlatma aç. Baltayı 5, 10 ve 20 metrede ölç, saplandığı yerden geri al ve yeniden fırlat.
- [ ] İki oyuncu aynı sandığı açtığında tek ödül üretilsin. Birinin açtığı yeteneği diğeri kullanabilsin. Yeni sefere geçince tekrar kilitlensin.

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
