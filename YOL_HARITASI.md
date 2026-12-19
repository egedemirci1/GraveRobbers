# Grave Robbers — Güncel geliştirme yol haritası

**İlk iş** iki oyuncuyla aynı seed üzerinde kamyoneti ilk istasyona kadar sürmek ve yük, yakıt, bölge geçişi sorunlarını kaydetmek. **İlk yeni özellik** geçici mezarlardan birini kazılabilir yapmak. Blender modelleri gelmeden bu iki işe başlanabilir.

[Uygulama kontrol listesi](GELISTIRME_ONCELIKLERI.md) · [Büyük harita ve seed planı](BUYUK_HARITA_PLANI.md) · [Oyun tasarımı](grave_robbers_gdd.md)

## Hedef

2–4 oyuncunun kamyonetle yola çıkıp mezar kazdığı, buluntuları kasaya taşıdığı, yakıt ve risk yöneterek güvenli noktaya ulaştığı tekrar oynanabilir bir ilk sürüm. GDD fiziksel eşya taşıma ve kasa kullanımını esas alıyor. Kişisel çanta veya ek yuvalar şimdilik karara bağlanmadı.

## Şu an neredeyiz?

`87bfd9e` sürümünde Unity derlemesi ve editör önizlemeleri mevcut. Aşağıdaki oyun içi kontroller henüz tamamlanmadı.

| Alan | Durum | Sonraki iş |
|---|---|---|
| Ağ | Oturum, spawn ve sunucu kontrollü eşya temeli var | İki ayrı istemcide ve dört oyuncuda tekrar test |
| Araç | Sürüş, koltuklar, kapılar, oturma/geçiş pozları ve direksiyon teması kodda var | Yük, sürücü değişimi ve uzak oyuncu görünümünü test et |
| Etkileşim | Kapı ve koltuk yakınlık kontrolleri düzeltildi | Farklı açılardan ve gecikmeli bağlantıda regresyon testi |
| Eşya | Alma, bırakma, tutuş ve fizik temeli var | Kasaya yükleme, eşzamanlı alma ve araç hareketinde kararlılık |
| Kazı | Kürek, kazma hareketi ve kamera geri bildirimi var | Kazılabilir mezar, ilerleme, ses ve tek seferlik ödülü bağla |
| Görsel | Camın iç/dış opaklığı eşitlendi, araç animasyonları ilerledi | Birinci ve üçüncü şahısta gerçek oyun görüntüsüyle kontrol |
| Yakıt | 60 L depo, 30 L başlangıç, 20 L bidon, mesafeye bağlı tüketim, analog gösterge, ikaz ve motor kesilmesi | Kısmi dolumu, boş depoyu, sürücü devrini ve iki ekrandaki değerleri doğrula |
| Dünya | Orman, kırsal ve dağ biyomları. Beş bölge × 2,16 km. Yol parçaları ihtiyaca göre yükleniyor | Kavşak, geri dönüş, hücre sınırı ve oyuncular ayrıldığında yükleme kontrolü |
| Tur | İstasyonda ücretsiz ikmal, son durakta devam veya bitiş, seed ve bölge kaydı | Kazı, satış, ücretli ikmal ve eşya kalıcılığını bağla |
| Arayüz | Bağlamsal tuş ipuçları, dolum çubuğu ve kısa uyarılar | Gündüz, gece ve farklı çözünürlüklerde okunurluğu kontrol et |

**Ölçek ayrımı.** Mevcut 10,8 km, bir döngünün ileri eksendeki uzunluğu. Alternatif yollar dahil 25–40 km yol ağı ve 90–150 dakikalık oyun süresi ileriye dönük tasarım hedefleri. İlk tam tur ölçümlerine göre yeniden değerlendirilecek.

## Faz 0 — Mevcut temeli sabitle (2–3 gün)

**Senior:** İki istemciyle araç, kapı, koltuk, eşya ve kazı testlerini kaydet. Kritik hataları tekrar adımlarıyla listele. Derleme al.

**Junior:** İlk mezarlık için ölçek, pivot, çarpışma ve aktarım kurallarını sabitle. Bir kapı, duvar ve mezar parçasını Unity'de oyuncu ve araçla ölç.

**Geçiş testi.** Sabit seed 7319 ile iki oyuncu aynı araca biner, sırayla sürer, kasadan eşya alır ve ilk istasyona ulaşır. İki ekranda yol ve yakıt tutarlıdır. Uzaktan kapı veya koltuk etkileşimi olmaz. Geri dönüşte yük kaybolmaz.

## Faz 1 — Tek mezarlıkta tam oyun döngüsü (1–2 hafta)

**Unity ve ağ.** Mezar kimliğini seed, bölüm ve mezar sırasından türet. Sunucu geçerli kürek darbelerini saysın, ilerlemeyi ekibe göstersin ve tamamlanınca tek fiziksel ödül üretsin. İlk buluntu garantili olsun. Satışta ekip parasını güncelle. Ücretsiz ikmali, ekip ilk satışla bir sonraki istasyona ulaşabilecek duruma gelince ücretli hale getir. Yakıtsız kalan ekip için kurtarma seçeneği bırak.

**Junior:** Bir oynanabilir mezarlık, park alanı, yürünebilir yollar, 6 aday mezar noktası, satış/istasyon ve bitiş işaretlerini hazırla. Çarpışmaları sade tut.

**Geçiş testi:** İki oyuncu başlangıçtan kazıya, kasaya, satışa, yakıta ve bitişe üç tur üst üste ulaşır. Aynı mezar iki kez ödül vermez.

## Faz 2 — Taşıma ve gerilim (1–2 hafta)

**Senior:** Kasaya yükleme/geri alma sırasında sahiplik ve fizik kurallarını doğrula. Tek bir sese tepki veren tehdit, kaçış ve takım arkadaşını kaldırma akışı ekle. Bağlantı kopması ve araçta kalan eşyaları sınayın.

**Junior:** Görüş hattını değiştiren duvarlar, ikinci kaçış yolu, ses ve ışık işaretleri üret. Kasa ve kazı hareketlerinin iki bakış açısından okunurluğunu kontrol et.

**Geçiş testi:** Ekip bir kez sessiz ilerleyip bir kez tehditten kaçar. Yük araç sürerken kaybolmaz; iki oyuncu aynı eşyayı sahiplenemez.

## Faz 3 — Yol ağı, mezarlık çeşitliliği ve kalıcılık

**Junior:** Önce tek temada 3 farklı oynanış düzeni üret. Ardından ikinci ve üçüncü temaya geç. Her düzen için park, giriş, çıkış, mezar, ganimet ve tehdit noktalarını işaretle. Beş veya on kopyayı baştan elle modellemek gerekmiyor.

**Unity ve ağ.** Mevcut ortak seed'e farklı bağlantı düzenleri, kısa yollar ve dönüş yolları ekle. Düzen, ödül ve dekor için ayrı rastgele diziler kullan. Harita üretici sürümünü kaydet. İstasyon kaydını ekip parası, depo, bidon, kasa, satılan ganimet ve kazılmış mezarlarla genişlet. Geç katılan oyuncuya güncel dünya durumunu gönder.

**Üretim hedefi:** 3 tema × 3 düzen ile başlayın. Oynanış farkı yaratan düzenleri sonradan tema başına 5'e çıkarın. Seed sayısı model sayısına eşit değildir.

**Geçiş testi.** 20 seed içinde en az beş farklı bağlantı düzeni görülür. Aynı seed için bütün oyuncular aynı yolları görür. Kayıt açıldığında veya bölge yeniden yüklendiğinde ganimet çoğalmaz. Zorunlu duraklara mevcut yakıt bütçesiyle ulaşılır.

## Faz 4 — Animasyon, his ve okunurluk (1–2 hafta)

**Senior:** Kapı, oturma, kazı ve eşya bırakma geçişlerini kesilme ve ağ gecikmesi altında iyileştir. Kamera eğrilerini, görüş sınırlarını ve etkileşim geri bildirimini test et.

**Görsel ve ses.** Eksik geçiş pozlarını ve temas noktalarını hazırla. Eller, ayaklar, kafa, cam ve kamera kesişmelerini kayıt üzerinden kontrol et. Biyom sınırlarında bitki örtüsü, zemin, sis ve ortam sesini kademeli değiştir. Kavşaklara yön ve mesafe tabelaları koy.

**Geçiş testi:** Yerel ve uzak oyuncu görüntülerinde belirgin kesişme, teleport veya kayıp gövde görülmez. Etkileşim mesafesi tutarlıdır.

## Faz 5 — Kapalı oyun testi (1–2 hafta)

**Senior:** 2 ve 4 oyunculu uzak bağlantı, gecikme, kopma, yeniden başlatma ve performans testlerini yap. Steam dağıtım gereksinimlerini erken doğrula.

**Junior:** Dış testte görülen yön bulma, çarpışma, ışık ve performans sorunlarını düzelt. Sonuç ekranı ve kısa başlangıç yönlendirmesini tamamla.

**Geçiş testi:** Yeni ekipler yardım almadan ilk satışı ve bitişi tamamlar. Son 10 turda ilerlemeyi kilitleyen hata olmaz.

## Kapsam kararları

- Önce fiziksel kasa ve tek aktif eşya. Kişisel depolama ihtiyacını testte gözlemleyin. Sürekli geri dönme zorunluluğu eğlenceyi bozuyorsa küçük eşya yuvalarını prototipleyin.
- Büyük hikâye nesneleri için özel taşıma ihtiyaçlarını GDD listesine ekleyin. İki kişilik taşıma ancak ilk tur çalıştıktan sonra değerlendirilsin.
- Bina yağması, sunak, kalıcı yükseltme ve ek temalar ilk tam turu geciktirmesin.
- Faz süreleri tahmindir. İlk fazın test sonuçlarına göre yeniden planlayın.

## Çalışma düzeni

Senior ana sahne, ağ ve oyun sistemlerini yönetir. Junior ayrı deneme sahnesinde Blender üretimi, prefab ve çarpışmaları yönetir. Aynı sahneyi eşzamanlı kaydetmeyin. Haftada bir entegrasyon ve birlikte oyun testi yapın. Hata kaydına sürüm, seed, oyuncu sayısı, tekrar adımı ve beklenen sonucu yazın.
