# Grave Robbers — Sıradaki geliştirme işleri

Bu liste [ana yol haritasındaki](YOL_HARITASI.md) ilk iki fazı ayrıntılandırır. Kodda bulunan işler işaretlendi. Ağ ve oynanış kabul testleri ayrıca takip edilir.

## 1 · İki oyuncuyla ilk istasyon

- [ ] Gameplay sahnesinde Fixed Seed değerini 7319 yap. Host ve misafir aynı bölgeleri ve yol ayrımlarını görmeli.
- [ ] İlk 540 m sınırını iki yönde geç. Bir oyuncu ilk bölgede beklerken diğeri ilerlesin. Geri dönüşte zemin ve eşyalar yerinde kalmalı.
- [ ] İlk istasyonda durup F ile ikmal yap. Her iki ekranda depo 60 L olmalı.
- [ ] Son istasyonda Y ile devamı, ayrı bir turda N tuşuna iki kez basarak menüye dönüşü doğrula.
- [ ] Resume From Last Station ile yeniden başlat. Seed ve sıradaki bölge korunmalı. Envanter henüz kayıt kapsamında değil.

## 2 · Fiziksel eşya, el değiştirme ve kasa

- [x] Yerden alma ve E ile ayakta kürek bırakma animasyonlarını ekle.
- [x] H ile tek askı yuvasında silah ve yakın dövüş eşyası değişimini ekle.
- [x] X el değişimini ve G ile tek eşya bırakmayı ekle.
- [x] İki eşya tutulurken G basılı tutma seçim panelini ekle.
- [x] Bandajı elde kullanmayı ve iyileştirmeyi ekle.
- [x] Kılıç için kın modeli ekle.
- [ ] Yakın dövüş silahlarını kılıfa takma animasyonu bozuk. Geçişte elde ve eşyanın duruşunu düzelt, tüm melee türlerini kontrol et.
- [ ] İki oyuncuyla H, X ve G komutlarının el ve kılıf durumunu eş zamanlı güncellediğini doğrula.
- [ ] Mevcut fiziksel bırakma ve alma işlemlerini kasada kürek, bidon ve ganimetle dene.
- [ ] Yükün sürüş sırasında kasada kalmasını iki oyuncuyla test et.
- [ ] İki oyuncu aynı anda E tuşuna bastığında eşyanın tek oyuncuda kaldığını doğrula.

İlk örnek kürek ve bir buluntu olsun. GDD fiziksel taşımayı esas alıyor. Kişisel envanter veya çanta ihtiyacını oyun testinden sonra değerlendirin.

## 3 · Yakıt

- [x] Depo miktarını sunucuda yönet ve sürüş mesafesine göre tüket.
- [x] Bidon, kapak, doldurma animasyonu ve dolum çubuğunu bağla.
- [x] Analog gösterge, düşük yakıt lambası, ses ve motor kesilmesini ekle.
- [ ] İleri ve geri toplam 100 m sürüşte yaklaşık 1 L tüketim, parkta sıfır tüketim bekle. Sürücü değişiminde miktarı karşılaştır.
- [ ] 55 L depoya 20 L bidondan doldur. Depoda 60 L, bidonda 15 L kalmalı.
- [ ] 12 L ve 6 L uyarılarını kontrol et. 0 L'de ileri ve geri çekiş kesilmeli, fren ve direksiyon çalışmalı.
- [ ] Yakıt bitince motor davranışını ve kurtarma seçeneğini test et.

## 4 · Mezar, yakın dövüş ve ganimet

- [ ] Mezarda kazılabilir durum ve ilerleme ekle.
- [ ] Mevcut kazma animasyonunu ilerlemeye bağla.
- [ ] Kazı sesini ve yaratık tepkisini bağla.
- [ ] Zombi hasarını, vuruş geri tepkisini, ölüm animasyonunu ve çeşitlerini test et.
- [ ] Yakın dövüş silahlarında hedef isabetini ve zombi hasar tepkisini test et.
- [ ] Tamamlanan kazıda fiziksel ganimeti yalnız bir kez üret.
- [ ] Ganimeti kasaya taşıyarak iki oyuncuyla test et.

## 5 · Tam oyun döngüsü

- [ ] Mezarlığa git, kaz, ganimeti yükle.
- [ ] İstasyonda sat ve yakıt al.
- [ ] Sonraki durağa ilerle ve bitişi doğrula.
- [ ] Yeni oyun, döngüye devam ve kayıt açma işlemlerini ayrı doğrula. Yalnızca yeni oyunda ilerlemeyi sıfırla.

## 6 · Dünya atmosferi

- [ ] Oyun dünyasında sunucu saatine bağlı, tüm oyuncularda eş zamanlı gece-gündüz döngüsü oluştur.
- [ ] Güneş ışığı, gökyüzü, ortam ışığı ve araç farlarını saatle uyumlu ayarla.
- [ ] Yağmur, sis ve açık hava gibi hava durumlarını ekle, sahneler arası geçişlerini doğrula.
- [ ] Havanın görüş mesafesine, yol tutuşuna ve ses ortamına etkisini ekle ve iki oyuncuyla senkronizasyonu test et.

## Hata kaydı

- [ ] Yakın dövüş eşyasını kılıfa takma animasyonu hatalı. Mevcut gözlem kullanıcı bildirimine dayanıyor; tekrar adımları, eşya türü ve beklenen/gözlenen hareket henüz kaydedilmedi.

Her hata için commit, seed, bölge, oyuncu sayısı, host veya misafir, tekrar adımları, beklenen sonuç ve gözlenen sonucu yaz. İlerlemeyi durduran sorunları ilk sıraya al.
