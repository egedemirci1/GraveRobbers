# Grave Robbers — Güncel geliştirme yol haritası

## Hedef

2–4 oyuncunun kamyonetle yola çıkıp mezar kazdığı, buluntuları kasaya taşıdığı, yakıt ve risk yöneterek güvenli noktaya ulaştığı tekrar oynanabilir bir ilk sürüm. GDD fiziksel eşya taşıma ve kasa kullanımını esas alıyor. Kişisel çanta veya ek yuvalar şimdilik karara bağlanmadı.

## Şu an neredeyiz?

Depodaki kod ve önceki Unity kontrollerine göre:

| Alan | Durum | Sonraki iş |
|---|---|---|
| Ağ | Oturum, spawn ve sunucu kontrollü eşya temeli var | İki ayrı istemcide ve dört oyuncuda tekrar test |
| Araç | Sürüş, koltuklar, kapılar, oturma/geçiş pozları ve direksiyon teması kodda var | Yük, sürücü değişimi ve uzak oyuncu görünümünü test et |
| Etkileşim | Kapı ve koltuk yakınlık kontrolleri düzeltildi | Farklı açılardan ve gecikmeli bağlantıda regresyon testi |
| Eşya | Alma, bırakma, tutuş ve fizik temeli var | Kasaya yükleme, eşzamanlı alma ve araç hareketinde kararlılık |
| Kazı | Kürek, kazma hareketi ve kamera geri bildirimi var | Kazılabilir mezar, ilerleme, ses ve tek seferlik ödülü bağla |
| Görsel | Camın iç/dış opaklığı eşitlendi, araç animasyonları ilerledi | Birinci ve üçüncü şahısta gerçek oyun görüntüsüyle kontrol |
| Dünya | Mezarlık üretimi sürüyor | Unity'ye ilk oynanabilir düzeni aktar ve ölçüleri doğrula |
| Tur | Tam yakıt, satış, tehdit ve bitiş döngüsü kod taramasında doğrulanmadı | İlk uçtan uca turu kur |

Bu bir kod incelemesi özeti. Kodun bulunması bütün ağ ve görsel senaryoların geçtiği anlamına gelmez.

## Faz 0 — Mevcut temeli sabitle (2–3 gün)

**Senior:** İki istemciyle araç, kapı, koltuk, eşya ve kazı testlerini kaydet. Kritik hataları tekrar adımlarıyla listele. Derleme al.

**Junior:** İlk mezarlık için ölçek, pivot, çarpışma ve aktarım kurallarını sabitle. Bir kapı, duvar ve mezar parçasını Unity'de oyuncu ve araçla ölç.

**Geçiş testi:** İki oyuncu aynı araca biner, sırayla sürer, iner ve bir eşyayı sırayla alıp bırakır. Uzaktan kapı/koltuk etkileşimi olmaz.

## Faz 1 — Tek mezarlıkta tam oyun döngüsü (1–2 hafta)

**Senior:** Kazılabilir mezar durumunu ve ödül üretimini sunucuya bağla. Yakıt tüketimi, satış, yakıt satın alma, hedef ve tur sıfırlamayı ekle. İlk buluntu garantili olsun. Elde tek aktif eşya ve fiziksel kasa ile başla.

**Junior:** Bir oynanabilir mezarlık, park alanı, yürünebilir yollar, 6 aday mezar noktası, satış/istasyon ve bitiş işaretlerini hazırla. Çarpışmaları sade tut.

**Geçiş testi:** İki oyuncu başlangıçtan kazıya, kasaya, satışa, yakıta ve bitişe üç tur üst üste ulaşır. Aynı mezar iki kez ödül vermez.

## Faz 2 — Taşıma ve gerilim (1–2 hafta)

**Senior:** Kasaya yükleme/geri alma sırasında sahiplik ve fizik kurallarını doğrula. Tek bir sese tepki veren tehdit, kaçış ve takım arkadaşını kaldırma akışı ekle. Bağlantı kopması ve araçta kalan eşyaları sınayın.

**Junior:** Görüş hattını değiştiren duvarlar, ikinci kaçış yolu, ses ve ışık işaretleri üret. Kasa ve kazı hareketlerinin iki bakış açısından okunurluğunu kontrol et.

**Geçiş testi:** Ekip bir kez sessiz ilerleyip bir kez tehditten kaçar. Yük araç sürerken kaybolmaz; iki oyuncu aynı eşyayı sahiplenemez.

## Faz 3 — Mezarlık çeşitliliği ve seed (1–2 hafta)

**Junior:** Önce tek temada 3 farklı oynanış düzeni üret. Ardından ikinci ve üçüncü temaya geç. Her düzen için park, giriş, çıkış, mezar, ganimet ve tehdit noktalarını işaretle. Beş veya on kopyayı baştan elle modellemek gerekmiyor.

**Senior:** Sunucu tur seed'ini seçsin ve düzeni, aktif mezarları ve dekoru istemcilere bildirsin. Düzen, ödül ve dekor için ayrı rastgele diziler kullan. Seed ve içerik sürümünü hata kayıtlarına ekle.

**Üretim hedefi:** 3 tema × 3 düzen ile başlayın. Oynanış farkı yaratan düzenleri sonradan tema başına 5'e çıkarın. Seed sayısı model sayısına eşit değildir.

**Geçiş testi:** 20 seed'de aynı düzen tüm istemcilerde görünür. Park, geçiş ve zorunlu ödül erişilebilir kalır.

## Faz 4 — Animasyon, his ve okunurluk (1–2 hafta)

**Senior:** Kapı, oturma, kazı ve eşya bırakma geçişlerini kesilme ve ağ gecikmesi altında iyileştir. Kamera eğrilerini, görüş sınırlarını ve etkileşim geri bildirimini test et.

**Junior:** Eksik geçiş pozlarını ve temas noktalarını hazırla. Eller, ayaklar, kafa, cam ve kamera kesişmelerini kayıt üzerinden kontrol et. Ortam sesleri ve görsel geri bildirim ekle.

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
