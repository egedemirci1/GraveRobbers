# Grave Robbers — Sıradaki geliştirme işleri

Bu liste [ana yol haritasındaki](YOL_HARITASI.md) ilk iki fazı ayrıntılandırır. İşaretli maddeler kodda mevcut. Oyun içi doğrulamalar ayrı satırlarda takip edilir.

## 1 · İki oyuncuyla ilk istasyon

- [ ] Prototype sahnesinde Fixed Seed değerini 7319 yap. Host ve misafir aynı bölgeleri ve yol ayrımlarını görmeli.
- [ ] İlk 540 m sınırını iki yönde geç. Bir oyuncu ilk bölgede beklerken diğeri ilerlesin. Geri dönüşte zemin ve eşyalar yerinde kalmalı.
- [ ] İlk istasyonda durup F ile ikmal yap. Her iki ekranda depo 60 L olmalı.
- [ ] Son istasyonda Y ile devamı, ayrı bir turda N tuşuna iki kez basarak menüye dönüşü doğrula.
- [ ] Resume From Last Station ile yeniden başlat. Seed ve sıradaki bölge korunmalı. Envanter henüz kayıt kapsamında değil.

## 2 · Fiziksel eşya ve kasa

- [x] Yerden alma ve E ile ayakta kürek bırakma animasyonlarını ekle.
- [ ] Mevcut fiziksel bırakma ve alma işlemlerini kasada kürek, bidon ve ganimetle dene.
- [ ] El, eşya ve hedef konumunu animasyon boyunca eşleştir.
- [ ] Yükün sürüş sırasında kasada kalmasını iki oyuncuyla test et.
- [ ] İki oyuncu aynı anda E tuşuna bastığında eşyanın tek oyuncuda kaldığını doğrula.

İlk örnek kürek ve bir buluntu olsun. GDD fiziksel taşımayı esas alıyor. Kişisel envanter veya çanta ihtiyacını oyun testinden sonra değerlendirin.

## 3 · Yakıt

- [x] Depo miktarını sunucuda yönet ve sürüş mesafesine göre tüket.
- [x] Bidon, kapak, doldurma animasyonu ve dolum çubuğunu bağla.
- [x] Analog gösterge, düşük yakıt lambası, ses ve motor kesilmesini ekle.
- [ ] İleri ve geri toplam 100 m sürüşte yaklaşık 1 L tüketim, parkta sıfır tüketim bekle. Sürücü değişiminde miktarı karşılaştır.eş
- [ ] 55 L depoya 20 L bidondan doldur. Depoda 60 L, bidonda 15 L kalmalı.
- [ ] 12 L ve 6 L uyarılarını kontrol et. 0 L'de ileri ve geri çekiş kesilmeli, fren ve direksiyon çalışmalı.
- [ ] Yakıt bitince motor davranışını ve kurtarma seçeneğini test et.

## 4 · Mezar ve ganimet

[Mezar kazı planı ve iki oyunculu kabul testleri](MEZAR_KAZI_PLANI.md)

- [ ] Mezar için kazılabilir durum ve ilerleme ekle.
- [ ] Mevcut kazma animasyonunu ilerlemeye bağla.
- [ ] Kazı sesini ve yaratık tepkisini bağla.
- [ ] Tamamlanan kazıda fiziksel ganimeti yalnız bir kez üret.
- [ ] Ganimeti kasaya taşıyarak iki oyuncuyla test et.

## 5 · Tam oyun döngüsü

- [ ] Mezarlığa git, kaz, ganimeti yükle.
- [ ] İstasyonda sat ve yakıt al.
- [ ] Sonraki durağa ilerle ve bitişi doğrula.
- [ ] Yeni oyun, döngüye devam ve kayıt açma işlemlerini ayrı doğrula. Yalnızca yeni oyunda ilerlemeyi sıfırla.

## İş bölümü

| Sen | Kuzenin |
|---|---|
| Eşya ve kasa etkileşimleri | Mezarlık modelleri ve düzenleri |
| Yakıt ve ağ senkronizasyonu | Bidon, depo kapağı ve istasyon modelleri |
| Animasyon ve kamera entegrasyonu | Blender pozları ve görsel kontrol |

## Hata kaydı

Her hata için commit, seed, bölge, oyuncu sayısı, host veya misafir, tekrar adımları, beklenen sonuç ve gözlenen sonucu yaz. İlerlemeyi durduran sorunları ilk sıraya al.
