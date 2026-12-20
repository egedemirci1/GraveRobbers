# Grave Robbers — Oyuncu mekanikleri ve kod incelemesi

İncelenen sürüm `cb5b27d`. Bu belge [ana yol haritasına](YOL_HARITASI.md) eşlik eden bir öneridir. Kod incelemesi tablosu başlangıç bulgularını gösterir. Sonraki değişiklikler ve testler aşağıda ayrıca izlenir.

## P1 uygulama ve test durumu

| Konu | Prototype sahnesinde doğrulanan | Açık test |
|---|---|---|
| Sürücü devri | İkinci oyuncu direksiyona geçince önceki sürücünün gönderdiği farklı konum reddedildi. Son sürümde sürücü indikten sonra park konumu korundu. | Hareket halinde, gecikme altında sürücü değişimi. Frenlemeye tanınan 4 saniyeyi yüksek hızda ve yokuşta ölç. |
| Geç katılım | Araç 19 m taşınıp park edildikten sonra bağlanan ikinci oyuncunun araç konumu sunucuyla milimetre hassasiyetinde eşleşti. | Yüklü kasa, açık kapı ve sürücü bağlantısının kesilmesiyle tekrarla. |
| Eşya erişimi | Sunucu duvar arkasındaki, alçak çıkıntı altındaki ve şasi altındaki saat için sahiplik vermedi. Açık zeminde erişim geçti. | İstek yoldayken kapının kapanmasını ve iki eşzamanlı isteği dene. |
| Eğilme ve kasa | İki kasa konumunda erişim geçti. Kenarın arkasındaki saati hedefleme ve alma başarılı oldu. | Dört karakterde ve uzak oyuncuda el, baş, kamera ve uzun eşya geçişlerini incele. |

Bu testler tam rota sürüşünü kapsamıyor. Sonraki ortak test seed 7319 ile iki oyuncunun yükü ilk istasyona götürmesi.

## Sıradaki üç faz · Kamera ve taşıma animasyonları

Üç alt fazın kodu uygulandı. Oyun içi görsel doğrulama ve iki oyunculu kabul kontrolleri bekliyor.

### Faz A · Yakıt bidonunu alırken kamera

- [ ] Bidonu önden ve iki çapraz açıdan al. Eğilme, sapı kavrama ve doğrulma anlarını birinci şahıs kamerasından kaydet. Gövdenin ilk göründüğü kareyi belirle.
- [x] [Kamera takibi](Assets/_Project/Scripts/Runtime/Player/PlayerController.Camera.cs#L76) bidonu alırken ve bırakırken baş ve göğsün eğilme öncesi ve sonrası konumlarını kullanıyor. Gövdenin görünürlük kuralı korunuyor.
- [ ] **Kabul** Dört karakterde de gövde görüşü kapatmaz, eller ve bidon sapı görünür. Kamera doğrulurken sıçramaz. Saat ve kürek alma hareketleri bozulmaz.
- [ ] Silahsız yürüyüşte 0°, 30°, 60° ve 85° aşağı bakışı kaydet. Gövde görünürlüğü geçişinde titreme ve kamera sıçramasını kontrol et.
- [ ] Durma, yürüme, koşma ve dönüş sırasında kol-gövde kesişmesini dört karakterde incele. Yerel ve uzak oyuncu görüntülerini karşılaştır.

### Faz B · Sağ elde tüfek, sol elde küçük eşya

- [x] [El seçimi](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Items.cs#L202) her iki alma sırasında da küçük eşyayı sola, silahı sağa yerleştiriyor. G ile önce sol eldeki eşya bırakılıyor ve sol el silahı tekrar destekliyor.
- [x] [Tutuşta](Assets/_Project/Scripts/Runtime/Interaction/CarryGrip.cs#L192) M4, AK74, Benelli M4 ve M107'nin namlusu tek ve çift elde imlecin hedeflediği noktaya yöneliyor. Tek elle ateşte saçılma ve geri tepme artıyor.
- [ ] **Kabul** Yürürken ve dururken iki oyuncu da aynı elde aynı nesneyi görür. Sol el doluyken M4, AK74, Benelli M4 ve M107 sağ elle ateş edebilir. Sunucu şarjör değiştirmeyi ve araç kapısını açmayı engeller. Saat yere veya kasaya bırakılınca sol el tüfeğe döner. Tabanca ve Uzi tek elle ateş edebilir.

### Faz C · İki küçük eşyayla doğal yürüyüş

- [x] [Yürüyüş seçimi](Assets/_Project/Scripts/Runtime/Player/PlayerWalkAnimation.cs#L257) ortak yük pozunu iki el aynı silah dışı nesneyi tutarken kullanıyor.
- [x] [Avuç ve dirsek hedefleri](Assets/_Project/Scripts/Runtime/Interaction/HeirloomGrip.cs#L28) karşı ayağın adımını izliyor.
- [ ] Saat ve çakmağı iki farklı sırayla alıp yürüyüşü karşılaştır.
- [ ] **Kabul** Durma, yürüme, koşma ve dönüşte kollar paralel kilitlenmez. Eşyalar avuçtan kaymaz, birbirine veya gövdeye girmez. Tek eşya bırakıldığında diğer el sıçramaz. Bidonun çift el tutuşu korunur.

Bu üç fazdan sonra sürekli “yer yok” hatasına ve kalan ana plan işlerine dön.

## Kod incelemesi

P1, sonraki mekanikleri etkileyen tutarlılık sorunlarını gösterir. P2, belirli koşullarda görülebilecek davranışları ve ölçek risklerini gösterir. Her satırdaki son sütun bir kabul testidir.

| Öncelik | Kodda gözlenen durum ve etkisi | Önerilen düzeltme ve kabul testi |
|---|---|---|
| P1 | [Araç senkronizasyonu](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Driving.cs#L79) sürücü kontrolünü yalnız yakıt örneklemesinde yapıyor. Bu kontrolden dönülse bile konum yayınlanıyor. [Eski sürücü](Assets/_Project/Scripts/Runtime/Interaction/PickupVehicle.cs#L275) araç yavaşlayana kadar simülasyonu sürdürebiliyor. Yeni sürücüyle iki konum kaynağı oluşabilir. | Sunucuda tek aktif sürüş yetkisi tanımla. Boşa çıkan aracın frenlemesini ve yetki devrini birlikte ele al. Hareketliyken A sürüşü B’ye devretsin. A’nın gecikmiş konumu B’nin aracını geri çekmemeli. |
| P1 | [Katılım sırasında](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.cs#L116) kapı ve depo durumu gönderiliyor. [Araç konum yayını](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Driving.cs#L66) sürücü ve fizik yetkisi kalmayınca duruyor. Park edilmiş aracın son pozunu yeni oyuncuya gönderen ayrı bir yol bulamadım. | Son kabul edilen konum ve dönüşü sunucuda sakla. A istasyonda park edip insin. B sonradan katıldığında araç, kapılar ve yük A’nın gördüğü konumda olmalı. |
| P1 | [Yerden alma](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Items.cs#L13) sunucuda mesafe ve yükseklik denetliyor. [Hedef seçimi](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Targeting.cs#L26) görüş kontrolünü istemcide yapıyor. İstek ulaşana kadar kapı kapanırsa sunucu hâlâ eşyanın alınmasına izin verebilir. | Sunucu elin ulaşacağı noktaya kadar engel kontrolü yapsın. Kapalı kapı ve duvar arkasından alma reddedilmeli. Açık kasanın kenarından erişilebilir yük alınabilmeli. |
| P1 | [Bırakma kontrolü](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.ShovelDrop.cs#L74) eğilme ve boşluğu denetliyor. [Alma hareketi](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Items.cs#L47) hedefe yaklaşırken aynı alanı denetlemiyor. Çarpışma oyuncuyu durdursa da alma başlamış oluyor. | Uzanma mesafesini ve baş boşluğunu sahiplik değişmeden kontrol et. Alçak çıkıntı altında, aracın dibinde ve duvar köşesinde el, kamera ve gövdeyi iki oyuncuda izle. |
| P1 | Eşya bırakma, yakındaki eşyalar yüzünden sürekli “yer yok” hatası verebiliyor. [Bırakma noktası araması](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.ShovelDrop.cs#L106) yalnız altı yakın konumu deniyor; her konumun eşya hacmi ve yaklaşma boşluğu ayrı ayrı reddedilebiliyor. | Sorunu tekrar adımlarıyla yakala; yakındaki eşya, duvar, oyuncu ve araç engellerini ayrı ayrı kaydet. Uygun alternatif bırakma noktalarını ara ve hiçbir nokta uygun değilse eşyayı elde tutup anlaşılır geri bildirim ver. Dar alan, eşya yığını ve açık zeminde bırakma kabul testlerini tamamla. |
| P2 | [İstasyon arayüzü](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Route.cs#L41) 0,8 m/s altını durmuş sayıyor. [Sunucu](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Route.cs#L77) 1,5 m/s üzerini reddediyor. Hız ölçümleri de farklı. | Ortak eşik ve ölçüm kuralı seç. İleri ve geri düşük hızlarda gösterilen ikmal komutuyla kabul edilen işlem eşleşmeli. |
| P2 | [Koltuk seçimi](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Hud.cs#L74) taşıma uygunluğunu gösteriyor. [Dolu koltuk](Assets/_Project/Scripts/Runtime/Interaction/VehicleSeatRig.cs#L91) sunucuda sessizce reddediliyor. Oyuncu boş görünen bir komuta basabilir. | Doluluk geri bildirimi ekle. İki kişi aynı koltuğu seçtiğinde yalnız biri oturmalı, diğeri anlaşılır bir uyarı görmeli. |
| P2 | [Dünya yükleme](Assets/_Project/Scripts/Runtime/World/SeededRoute.cs#L155) sunucuda elde olmayan her ganimetin bölümünü yüklü tutuyor. Geride kalan eşyalar uzun turda bölüm sayısını artırabilir. | Önce her bölgede eşya bırakarak yüklü bölüm ve bellek sayısını ölç. Gerekirse duran eşyaları kimlik ve konumla sakla. Geri dönüşte kayıp veya kopya olmamalı. |

## On bir fazın değerlendirmesi

Faz numaraları önceki öneriye karşılık gelir. Uygulama sırası bağımlılıklara göre değişir. Her fazın sonunda yerel oyuncu ve misafir görüntüsü karşılaştırılır.

| Faz | Mevcut temel | Eksik iş ve bitiş ölçütü |
|---|---|---|
| 1 · Karakter | Yürüme, koşma, zıplama, stamina ve kamera | Serbest çömelme kapsamını kararlaştır. Alma, bırakma ve dolum sırasında hareket kesintilerini kontrol et. Eylem bitince girişler geri gelmeli. |
| 2 · Fiziksel taşıma | Tek elli eşya bir yuvayı, iki elli yük iki yuvayı kullanıyor. | P1 alma ve bırakma kontrollerini tamamla. Yakındaki eşyalar varken uygun bırakma yeri bul. Gerçekten yer yoksa eşyayı elde tut. İki oyuncu, geç katılım ve bağlantı kesilmesinde iki yuvayı doğrula. Dar alan, yığın ve açık zemin testlerini geç. |
| 3 · Araç ve kasa | Kapı, yolcu, sürücü, kasa yerleşimi, bidon ve depo | Sürücü devri ve geç katılımı düzelt. [Kasaya yükleme](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Cargo.cs#L117) eşyayı doğrudan yerleştiriyor. Elin kasaya uzanmasını ve geri almayı ekle. Ani fren, dönüş ve yokuşta yükü iki ekranda karşılaştır. |
| 4 · Silah | Temel atış var. Tabanca, Uzi ve Faz B’deki tüfeklerde sol el doluyken saçılma ve geri tepme artıyor. R ile doldurma için sol el boş olmalı. | Oyun içinde iki istemciyle doğrula. Tek el cezalarını ölç ve ayarla. El pozları/animasyonları, kılıfta silah görünüşü, cephane ikmali ve hasar sistemini tamamla. M249, M2 ve RPG7 tek elle ateş edememeli. |
| 5 · Envanter | Fiziksel kasa ve oyuncu başına tek aktif nesne | İlk turda küçük eşyalar yüzünden kaç ek sefer yapıldığını kaydet. Cep, çanta veya mevcut kuralları koruma kararı ver. |
| 6 · İki bağımsız el | Sağ/sol ağ yuvaları, tek elli eşya taşıma, sağ el tabancası + sol el eşyası ve iki elli silahı kılıflama kodu eklendi. | İki farklı tek elli nesne, iki eli kaplayan büyük nesne ve silah/ganimet birlikte taşıma durumlarını iki istemcide doğrula. Hangi elin dolu olduğuna göre kapı, atış, bırakma, kasa ve doldurma uygunluğunu tamamla. İki oyuncunun tek ağır yük taşıması ayrı bir tasarım kararı. |
| 7 · Kazı | Kürek hareketi, kamera ve yakın zemin halkası | [Kazı isteği](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Items.cs#L78) zamanlayıcı başlatıyor. Mezar kimliği, erişim, ilerleme, ses ve tek seferlik ödül ekle. İki kişi son darbeyi aynı anda vursa da tek ödül çıkmalı. |
| 8 · Ekonomi | Ganimet satış değeri ve ücretsiz ikmal | Ekip bakiyesi, satış, ücretli ikmal ve kurtarma yakıtı ekle. Tek eşya yalnız bir kez satılabilmeli. |
| 9 · Animasyon | El ve kol pozları, eğilme, araç ve kazı geçişleri | Aşağıdaki görsel kontrolleri her ilgili faza dağıt. Dört karakterde yakın ve uzaktan doğrula. |
| 10 · Çok oyunculu | Sunucu kontrollü eşya sahipliği ve ağ olayları | Her fazda iki oyuncu kullan. Sonra dört oyuncuyla gecikme, geç katılım, kopma ve yeniden bağlanmayı dene. |
| 11 · Kayıt ve dünya | [İstasyon kaydı](Assets/_Project/Scripts/Runtime/World/SeededRoute.Stops.cs#L15) seed ve bölgeyi tutuyor | Yakıt, ekip parası, kasa yükü, silah, kazılmış mezar ve satılmış eşya kimliklerini sakla. Yeniden yüklemede satış ve ödül tekrarlanmamalı. |

## Silah ve envanter için uygulama sırası

A–C tamamlandıktan sonra aşağıdaki sıraya dön. Küçük eşya alımında Faz B’deki sağ elde taşıma kuralı geçerlidir.

1. **Taşıma temelini sağlamlaştır.** Önce Faz 2'deki bırakma hatasını gider: bırakma hedefi bulunamadığında sahiplik korunmalı, yakın engeller arasından uygun konum aranmalı ve hata yalnızca gerçekten yer yoksa gösterilmeli. Sağ/sol yuvalarda alma, bırakma, kasaya yükleme, bağlantı kesilmesi ve iki oyunculu sahiplik davranışını doğrula.
2. **Ekipman sahipliği.** [PickupSystem](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.cs#L27) eldeki eşyayı ve birincil silahı ayrı sahiplikte tutmalı. [GDD 2.5](grave_robbers_gdd.md#L55) için mevcut silah nesnesini çoğaltmadan kılıfa taşı.
3. **Silahın el yetenekleri ve tek elle atış.** Her silah için `tek elle kullanılabilir` ve `iki el zorunlu` verisini tanımla. Tabanca ve Uzi sağ eldeyken sol el boşsa çift elle tutulabilsin; sol elde saat gibi bir eşya varken sağ elle ateş edebilsin. Tek el modunda nişan kararlılığı azalsın, geri tepme artsın ve atış saçılması genişlesin. Bu üç etkiyi silah verisinden ayarlanabilir tut. Faz B’deki tüfekler de aynı atış cezalarını kullansın.
4. **Tutuş geçişleri ve animasyon.** Tek elle ateş sırasında sol el eldeki eşyayı korusun. Sol el boşalınca tabanca/Uzi otomatik çift el tutuşuna geçsin. Doldurma isteğinde sol el doluysa doldurmayı başlatma ve oyuncuya elini boşaltması gerektiğini göster. [CarryHandImporter](Assets/_Project/Scripts/Editor/CarryHandImporter.cs#L58) içindeki ortak parmak kıvrımını sağ/sol el pozlarına ayır.
5. **Tüfek geçişleri.** Faz B uyarınca küçük eşya alınırken tüfek sağ elde kalır. Araç için otomatik kılıflama kararı sonraki işlere bırakıldı.
6. **Atış ve cephane.** [Atış kodu](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Actions.cs#L61) ortak atış aralığı, ışın ve kuvvet kullanıyor. Sunucuda atış aralığı, mermi, isabet ve hasarı yönet. Tek/çift el durumu sunucuya doğrulansın; istemci yalnız nişangâh ve görsel tepkiyi göstersin. Doldurma yarıda kesilince mermi çoğalmamalı.
7. **Depolama kararı.** Aynı rotada önce tek elle silah + diğer elde ganimet, sonra mevcut tek eşya kuralıyla oynayıp sefer sayısını karşılaştır. Cep veya çantayı ancak ihtiyaç sürüyorsa prototiple. Kılıftaki silahın sahipliği bu karardan bağımsız ilerleyebilir.

### Tek elle atış kabul ölçütleri

- [ ] Tabanca sağ elde, sol el boş: çift el tutuşu ve normal isabet.
- [ ] Tabanca sağ elde, sol elde cep saati: ateş mümkün; daha yüksek geri tepme ve daha geniş saçılma ölçülebilir olmalı.
- [ ] Sol el doluyken doldurma reddedilmeli; eşya bırakılınca çift el tutuşuna ve doldurmaya geçilebilmeli.
- [ ] Uzi aynı el kurallarını izlemeli. İki el gerektiren silahlar sol el doluyken ateş etmemeli.
- [ ] İki istemcide atış, geri tepme ve silah pozu tutarlı olmalı.

## Animasyon kontrol listesi

- [ ] Boş el, tek el, iki el ve silahla yürüme, koşma, durma, zıplama ve iniş geçişlerini dene.
- [ ] Küçük eşya tutarken boş elin parmaklarını, bileği ve dirseği kontrol et. Kapıyı iki taraftan açıp kapat.
- [ ] Yerden ve kasadan alma, yere ve kasaya bırakma sırasında nesnenin elden ayrıldığı kareyi izle. İşlem iptal edildiğinde el ve eşya sıçramamalı.
- [ ] Kılıflama, çekme, nişan, ateş ve doldurma sırasında sol elin temasını ve kameranın silahla kesişmesini kontrol et.
- [ ] Kazı, yakıt doldurma ve koltuk geçişlerini gecikme altında kes. Yerel kamera normale dönmeli, uzaktaki oyuncuda takılı poz kalmamalı.

## Aday faz · Özel ekipman, lanet kartları ve ekonomi

Bu bölüm paylaşılan tasarım taslağından alınan önerileri içerir. **Tümü revizyona açıktır.** Kapsam, adlar, etkiler, fiyatlar ve süreler oyun testlerinden sonra değiştirilebilir. İlk liste kesinleşmiş üretim kapsamı değildir.

- [ ] **İçerik seçimi.** Lanetli kürek, fırlatılabilir balta, yanan mezar kılıcı ve şok cihazı fikirlerini tema, üretim maliyeti ve iki el kuralı açısından değerlendir. Öncelikleri küçük bir oynanabilir kesit için belirle.
- [ ] **Kartlar.** Bumerang Mührü ve Mıknatıs Ayak fikirlerini olumlu ve olumsuz kart örnekleri olarak değerlendir. Etki süresi, kullanım sayısı ve ekip üzerindeki sonuçları testlerle belirle.
- [ ] **Takım desteği.** Elle canlandırma ve sınırlı kaynak kullanan destek ekipmanı için süre, risk ve takım iletişimini değerlendir.
- [ ] **Ekonomi.** Tüccar, satış, ikmal ve yükseltme döngüsünü planla. İkinci el satış için %40–50 başlangıç önerisini, eşya kaybını ve kart şarjlarını test et. Yakıt paylaşımı ve başlangıç ekipmanı sahipliği kararlarını mevcut GDD ile karşılaştır.
- [ ] **Sonraki içerik.** Köpük şişesi, kurmalı oyuncak veya kasetçalar, ağır araç ve ek kart fikirlerini ilk oyun testinden sonra değerlendir. Hayalet Kamyonetçi, Çift Kalp ve Ters Geri Tepme geçici adlardır.
- [ ] **Teknik kapsam.** Eşya sahipliği, iki el yuvası, kart etkisinin başlangıcı ve bitişi, satış ve kayıt işlemlerini sunucuda doğrula. Kopma ve yeniden bağlanmada kaynakların çoğalmadığını kontrol et.
- [ ] **Tema geliştirme.** Yeni fikirleri mezarlık, lanet, gece yolculuğu, benzinlik ve korku-komedi temalarından üret. Kültürel köken zorunlu değildir. Oyunun atmosferine uymayan fikirleri ele.

## Önerilen ilk üç teslim

1. **Güvenilir taşıma ve sürüş.** Faz 1–3 için P1 maddeleri; özellikle eşya bırakmanın dar alan, yığın ve açık zemindeki kabul testleri; ve [seed 7319 istasyon testi](GELISTIRME_ONCELIKLERI.md#L5).
2. **Bağımsız el temeli ve tabanca prototipi.** Sağ elde tabanca ve sol elde saatle tek elle atışın çalıştığını, isabet/geri tepme farkını ve sol el doluyken doldurmanın engellendiğini doğrula. M4 ile Faz B’deki taşıma ve çift el tutuşuna dönüşü doğrula. Faz 9 ve 10 kontrolleri bu teslimin içinde.
3. **İlk tam tur.** Faz 7 ve 8 ile kazıdan satışa ulaş. Faz 11 için ilk güvenli kaydı ekle. İlk tur verilerine göre Faz 5 ve 6 kapsamını seç.

Bu sıra [ana plandaki](YOL_HARITASI.md) ilk yeni özellik olan kazıdan önce sınırlı bir silah geçişi prototipi öneriyor. Önce tabancada tek elle atış ve ceza ayarlarını doğrula, sonra Uzi'ye uygula. Tüm silah kataloğu, çanta ve iki kişilik ağır taşıma ilk turun ön koşulu değil.
