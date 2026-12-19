# Grave Robbers — Büyük harita ve seed yol haritası

**İlk karar:** Haritayı birbirine bağlı bölgelerden kuracağız. Ekip bir yol ayrımında hangi mezarlığa gideceğini, ne kadar yakıt harcayacağını ve hangi istasyona döneceğini seçebilecek. Aynı turda bütün yolları gezmek gerekmeyecek.

Bu belge bir geliştirme planıdır. Aşağıdaki mesafeler ve süreler ilk oyun testlerinde ayarlanacak tasarım hedefleridir. Genel fazlar için [ana yol haritasına](YOL_HARITASI.md) bakın.

## 1. Ölçek ve oyun süresi

| Ölçü | İlk oynanabilir bölge | Büyük harita hedefi |
|---|---:|---:|
| Bölge sayısı | 1 | 4–6 |
| Tüm farklı yol parçalarının toplamı | 3–5 km | 25–40 km |
| Bir ekibin olağan turda sürdüğü mesafe | 1,5–2,5 km | 10–16 km |
| Ziyaret edilebilir mezarlık | 2 | 8–12 |
| Güvenli durak | 1 | 4–6 |
| Oyun süresi | 15–25 dk | 90–150 dk |

İlk varsayım, uzun bir turun birkaç oturumda sürdürülebilmesi. Süre kalıcı ilerlemenin tamamını tanımlamıyor. İlk 20 dakikada oyuncu en az bir yol seçimi, kazı, yükleme ve satış görmeli.

**Örnek 120 dakikalık tur.** Ortalama 36 km/sa hızla 12 km sürüş 20 dakika eder. Beş mezarlığa 12'şer dakika, dört güvenli durağa 5'er dakika ve keşif, kaçış, kurtarmaya toplam 20 dakika ayırınca 120 dakika çıkar. Uzunluğu önce duraklardaki kararlar ve olaylarla ayarlayacağız. Testte oyuncuların boş yolda geçirdiği süreyi ayrıca ölçeceğiz.

## 2. Bugünkü prototipten geçiş

### Unity biyom prototipi

- `Prototype > Seeded Route` üzerinde `Fixed Seed` sıfırken sunucu yeni bir seed seçer. Editör önizlemesi bu durumda 7319 kullanır. `Preview Region` sıfırdan başlar. Bileşenin menüsünden **Preview route** ile seçilen bölgeyi oluştur, **Clear route preview** ile kaldır.
- Her bölge 4 × 540 m uzunluğunda. Beş bölge bir döngü oluşturur. 10,8 km yolun ileri eksendeki uzunluğudur. Virajlar, yol ayrımları ve geri dönüşler sürüş mesafesini değiştirir.
- [Orman](Assets/_Project/Data/Biomes/Forest.asset), [kırsal](Assets/_Project/Data/Biomes/Farmland.asset) ve [dağ](Assets/_Project/Data/Biomes/Highlands.asset) ayarları ayrı varlıklardır. Aynı biyom tekrar geldiğinde bölüm numarası yol ve dekoru değiştirir. İlerleyen döngülerde virajlar en fazla %20 sertleşir.
- Sürücü her bölgenin sonunda istasyon hizasında durup **F** ile ücretsiz yakıt alabilir. Son istasyonda **Y** yeni döngüyü açar, **N** tuşuna üç saniye içinde iki kez basmak ekibi menüye döndürür.
- **F** ve **Y**, sunucunun yerel ayarlarında seed ve sıradaki bölgeyi saklar. `Resume From Last Station` açıkken `Fixed Seed` sıfırsa veya kayıtla eşleşirse sonraki oturum o bölgeden başlar. Bu rota kaydı envanter, araç konumu, para, yakıt veya ganimet durumunu saklamaz.
- Yükleme 540 m uzunluğundaki yol parçalarıyla başlar. Araç, oyuncular ve sunucudaki bırakılmış eşyalar ilgili parçaları etkin tutar. Çok sayıda dağınık eşya için uyuyan nesneleri kayda alma ve performans ölçümü hâlâ gereklidir.

### Seed kontrolü

Prototype sahnesini açık tutup Play Mode dışında **Grave Robbers → Map Validator** penceresini aç. Başlangıç seed'ini, adedi ve döngüyü seçip **Validate** düğmesine bas. Tek bir seed için adedi 1 yap. Her seed için beş bölge taranır. Tarama sırasında biyom ve yakıt ayarlarını sabit tut.

- [RouteGraph](Assets/_Project/Scripts/Runtime/World/RouteGraph.cs) yolun her iki kolunda metre aralıklarıyla genişliği, eğimi, yatay viraj yarıçapını, bölüm birleşimlerini ve durak girişlerini denetler. Alt sınırlar 6 m genişlik ve 20 m yarıçap, üst sınır %12 eğimdir.
- Her bölgedeki dört bölümden en az birinde ayrım vardır. Her ayrım duraklardan önce birleşir. İlk üretim başarısızsa üç yeni varyasyon ve ardından düşük eğimli bir yedek denenir. Yakıt yetmezse bölgenin tamamı yedek düzende tekrar ölçülür.
- En uzun kolların toplamına iki mezarlık ve istasyon manevraları için 72 m eklenir. Yakıtın %20'si ayrıldıktan sonra başlangıç için 32 m, önceki istasyondan geliş için 60 m düşülür. Daha düşük bütçe tüm bölgelere uygulanır. Böylece kayıt sonrası başlangıç yakıtı da hesaba katılır.
- **Blocked** doğrulamayı geçemeyen seed sayısıdır. **Retried sections** yeniden üretilen bölüm sayısıdır ve yedekleri de içerir. Oyun sırasında istemci, plan özeti sunucuyla uyuşmazsa yeni bölümleri yüklemeyi durdurup konsola hata yazar.
- Bu kontrol sürüş fiziğini, yeni prefab çarpışmalarını ve çok oyunculu oturumu sınamaz. Üretici değiştiği için önceki sürümdeki bir seed yeni sürümde farklı yol verebilir.

### Önceki prototip ve geçiş hedefi

- [RouteLayout.cs](Assets/_Project/Scripts/Runtime/World/RouteLayout.cs) her 540 metrelik parçanın yolunu ve eğimini belirler. Uygun parçalarda mezarlık 370, istasyon 480. metrededir. Mevcut yol ayrımları yeniden birleşir.
- [SeededRoute.cs](Assets/_Project/Scripts/Runtime/World/SeededRoute.cs) sunucunun seçtiği seed'i paylaşıyor. Sabit seed ile tekrar üretme ve editör önizlemesini koru.
- [RouteBuilder.cs](Assets/_Project/Scripts/Runtime/World/RouteBuilder.cs) bir seferde tek bir yol parçasını kurar. [RouteMesh.cs](Assets/_Project/Scripts/Runtime/World/RouteMesh.cs) ile üretilen zemin, yol ve dekor için yükleme maliyetini ölç. Hedef bütçe aşılırsa aşağıdaki hücre düzenine geç.
- Mevcut sürüş, kasa, kapı, yakıt ve etkileşim sistemlerini ilk bölgeye bağla. Mezarlık ve istasyon şu anda geçici geometri. Satış, kazı ödülü ve kayıt sistemleri ayrı işler.

## 3. Seed hangi kararları değiştirecek?

Önce dünyayı tepeden gösteren basit bir bağlantı planı üret. Bir **düğüm** garaj, kavşak, mezarlık, köprü veya istasyon olabilir. Bir **bağlantı** iki düğüm arasındaki yolun uzunluğunu, eğimini, riskini ve hangi araçların geçebileceğini taşır. Fiziksel yolu ancak plan doğrulandıktan sonra üret.

1. Sunucu tur seed'ini ve üretici sürümünü seçer. Başlangıç, güvenli duraklar ve çıkış arasında garantili bir ana rota kurar.
2. Her bölgeye en az iki farklı hedef, bir geri dönüş bağlantısı ve isteğe bağlı yan yollar ekler. Kavşak sayısı, bağlantı biçimi ve durakların sırası seed'e göre değişir. Çıkmazların sonunda keşif ödülü veya dönüş alanı olur.
3. Her yolun eğrisini ve arazi yüksekliğini hesaplar. Aynı seviyede kesişen yollar ortak kavşak olur. Köprü yoksa üst üste binen yolları yeniden üretir.
4. Yol uzunluklarını eğri üzerinden ölçer. En kısa geçilebilir güzergâhı ve yakıt güvenliğini denetler. Zorunlu hedefi erişilmez yapan planı reddeder. En fazla 12 denemeden sonra önceden doğrulanmış düzene döner.
5. Yollar, dekor, ganimet ve olaylar için ayrı rastgele sayı dizileri kullanır. Kimlikleri tur, bölge ve düğüm numarasından türetir. Yeni bir ağaç eklemek yol ağını veya mezar ödülünü değiştirmez.
6. İstemcilere sürüm, seed, kabul edilen planın düğümleri ve bağlantıları gönderilir. İstemciler plan özetini karşılaştırır. Uyuşmazlıkta sunucunun planı kullanılır. Uyumlu olmayan içerik sürümleriyle tur başlatılmaz.

### Örnek bölge

```mermaid
flowchart LR
    G[Garaj] ---|400 m| K{Orman kavşağı}
    K ---|500 m| A[Şapel mezarlığı]
    K ---|700 m| B[Maden mezarlığı]
    A ---|450 m köprü| B
    A ---|800 m| S[İstasyon]
    B ---|950 m| S
    B ---|350 m| Y[İsteğe bağlı kulübe]
    S ---|500 m| C[Sonraki bölge]
```

Bu örnekte yol ağı 4,65 km. Garajdan şapel üzerinden istasyona 1,7 km, iki mezarlığı da ziyaret ederek 2,3 km sürülür. Köprü kapansa bile iki mezarlığa da ulaşılabilir. Başka bir seed'de istasyon kavşaktan önce gelebilir veya iki mezarlık ayrı döngülere bağlanabilir.

## 4. Yakıt ve geri dönüş güvencesi

[Prototype sahnesindeki](Assets/_Project/Scenes/Prototype.unity) ayarlar 60 L depo, 30 L başlangıç ve litre başına 100 m. Tam depo 6 km, başlangıç 3 km, 20 L bidon 2 km ek menzil sağlar.

- İlk garantili ikmal noktası en fazla 2,4 km uzaklıkta olsun. Sonraki güvenli duraklara tam depoyla gidilen zorunlu etaplar 4,8 km'yi geçmesin. Böylece doğrudan rotada en az %20 pay kalır.
- Hesaba zorunlu mezarlık sapmalarını, dönüş yolunu ve kapalı köprüleri kat. İstasyondaki yakıtın satın alınabilir olduğunu da doğrula. İlk garantili ödül bir sonraki zorunlu etabın eksik yakıtını karşılamalı.
- İstasyonda ilk aşamada ücretsiz sınırlı kurtarma yakıtı sağla. Daha sonra araçsız erişilebilen tek kullanımlık yedek bidon veya çekici seçeneği ekle. Aynı kurtarma ödülü yeniden bağlanarak çoğaltılamaz.
- Tabelalarda hedef adı ve yol mesafesi göster. Yol ayrımında oyuncu kısa ama tehlikeli rotayla daha pahalı, güvenli rotanın farkını görebilsin.

## 5. Büyük dünyayı parça parça yükleme

Başlangıç denemesi için 256 × 256 m hücreler kullan. Yol ve kavşakların ortak sınır noktalarını bir kez hesapla. Hücreler aynı nokta ve normalleri kullansın. Lastiklerin takılacağı basamaklar ve çift çarpışma yüzeyleri oluşmasın.

- İstemci oyuncunun çevresindeki 3 × 3 hücreyi ayrıntılı yükler. Uzak araziyi düşük ayrıntıyla gösterir. Gidiş yönünde bir sonraki sırayı önceden hazırlar. 34 m/s hızda 256 m yaklaşık 7,5 saniye kazandırır.
- Sunucu tüm oyuncular, kamyonet ve hareketli fizik nesneleri için gerekli hücrelerin birleşimini tutar. Ekip ayrılınca bir oyuncunun uzaklaşması diğerinin altındaki zemini kaldırmaz.
- Zemin ve çarpışmalar önce, dekor sonra yüklenir. Hücre hazır değilse araç boşluğa girmeden güvenli biçimde durur. Sınırda gidip gelmek sürekli yükleme yaratmasın diye boşaltmayı geciktir.
- Kasadaki eşyalar araçla birlikte kalır. Yerde duran eşyaların kimliği, konumu ve durumu saklanır. Hareketli eşya durulana veya başka hücreye devredilene kadar bulunduğu hücre boşaltılmaz.
- İlk performans hedefi 60 FPS için 16,7 ms kare süresi ve üretim için kare başına en fazla 2 ms ana iş parçacığı bütçesi. Hedef donanım belirlendiğinde Unity Profiler ile doğrula. Uzun mesafede fizik hassasiyetini ölç, gerekirse bölge yerel koordinatlarına geç.

## 6. Uzun turu kaydetme

Seed başlangıç düzenini tekrar kurar. Oyuncuların yaptıklarını sunucu ayrıca saklar. İlk sürümde güvenli durağa varınca ve satış tamamlanınca kayıt al.

- Tur kimliği, seed, üretici ve kayıt sürümü, kabul edilen plan, aktif bölge ve ekip parası.
- Kamyonetin güvenli park konumu, depo seviyesi, bidonlar, kasa yükü ve eşya kimlikleri.
- Kazılmış mezarlar, üretilmiş veya satılmış ganimetler, açık kısayollar ve tamamlanan olaylar.
- Önce geçici dosyaya yaz, doğrula, ardından önceki kaydı yedekleyerek değiştir. Yeniden yüklemede satış ve ödül işlemleri tekrarlanmasın.
- Geç katılan oyuncuya önce plan ve güncel dünya durumu, ardından yakın hücreler gönderilsin. Zemin hazır olduktan sonra kontrol verilsin.

## 7. Uygulama sırası ve geçiş koşulları

| Sıra | Teslim | Bir sonraki aşamaya geçmek için |
|---|---|---|
| 0 | Seed 7319 ile ilk 2,16 km bölgeyi referans olarak kaydet | İki oyuncu iki kolu da sürer, sürücü değiştirir, yakıt ve kasa durumunu karşılaştırır. |
| 1 | Yol ağı üreticisi ve editörde kuşbakışı plan | 20 sabit seed içinde en az 5 farklı bağlantı düzeni görülür. Aynı seed ve sürüm aynı planı üretir. Tüm zorunlu hedefler erişilebilir. |
| 2 | İlk 3–5 km bölge, kavşaklar, tabela ve dönüş alanları | Kamyonet iki farklı mezarlığa gider, geri döner, kavşak ve yol birleşimlerinde takılmaz. İlk ikmal bütçesi tutar. |
| 3 | Kazı, fiziksel ödül, satış, ikmal ve güvenli kayıt | İki oyuncu üç tur üst üste kazıdan satışa ulaşır. Kaydı açınca yakıt, para ve yük korunur. |
| 4 | Hücre yükleme ve eşya kalıcılığı | Dört oyuncu ayrılıp birleşir. En yüksek hızda sınırlar geçilir. Geç katılımda yol, mezar ve kasa durumları eşleşir. |
| 5 | İki bölge arasında kesintisiz geçiş | İleri ve geri geçişte yük kaybı, çift ödül veya belirgin yükleme takılması görülmez. Performans kaydı alınır. |
| 6 | 4–6 bölge ve uzun tur dengesi | 100 seed üzerinde bağlantı ve yakıt kontrolü, ardından 2 ve 4 kişilik uzun oyun oturumları yapılır. Süre, boş sürüş, yakıtsız kalma ve terk oranına göre ölçek düzeltilir. |

## 8. İlk geliştirme paketi

**Unity:** Mevcut sahneyi koruyarak `RouteGraph`, `RouteGenerator` ve `RouteValidator` sorumluluklarını ayır. Editörde seed girişi, yeniden üretme, kuşbakışı görünüm, rota uzunluğu ve en yakın ikmale kalan menzili göster. İlk teslimde iki mezarlık, bir istasyon, bir yan hedef ve geri dönüş yolu bulunmalı.

**Blender:** İlk mezarlık ve istasyon için metre ölçeğinde giriş, park alanı, yaya yolu ve etkileşim noktalarını işaretle. Yerel +Z yola baksın. Giriş ve dönüş alanlarını kamyonetle ölç. Geçici geometriyi aynı bağlantı noktasında prefab ile değiştir.

**Karar noktası:** İlk bölgeyi iki kişi oynadıktan sonra tur süresini ve ideal durak aralığını seç. Haritanın tamamını bu ölçümden sonra büyüt.
