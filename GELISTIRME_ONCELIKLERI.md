# Grave Robbers — Sıradaki geliştirme işleri

## Faz 1 · Fiziksel eşya ve kasa

- [ ] Yerden alma ve E ile kontrollü bırakma animasyonlarını tamamla.
- [ ] Kamyonet kasasına eşya koyma ve geri alma etkileşimi ekle.
- [ ] El, eşya ve hedef konumunu animasyon boyunca eşleştir.
- [ ] Yükün sürüş sırasında kasada kalmasını iki oyuncuyla test et.
- [ ] Aynı eşyayı iki oyuncu almak istediğinde sunucu tek sahip seçsin.

İlk örnek kürek ve bir buluntu olsun. GDD fiziksel taşımayı esas alıyor. Kişisel envanter veya çanta ihtiyacını oyun testinden sonra değerlendirin.

## Faz 2 · Yakıt

- [ ] Araç kapasitesi ve mevcut yakıtı sunucuda tut.
- [ ] Gerçek sürüş mesafesine göre tüketim hesapla.
- [ ] Alınabilir ve kasaya konabilir yakıt bidonu ekle.
- [ ] Depo kapağı ve bidonla doldurma etkileşimini kur.
- [ ] Doldurma animasyonunu yakıt aktarımıyla eşleştir.
- [ ] Araç göstergesine yakıt seviyesi ve düşük yakıt uyarısı ekle.
- [ ] Yakıt bitince motor davranışını ve kurtarma seçeneğini test et.

## Faz 3 · Mezar ve ganimet

- [ ] Mezar için kazılabilir durum ve ilerleme ekle.
- [ ] Mevcut kazma animasyonunu ilerlemeye bağla.
- [ ] Kazı sesini ve yaratık tepkisini bağla.
- [ ] Tamamlanan kazıda fiziksel ganimeti yalnız bir kez üret.
- [ ] Ganimeti kasaya taşıyarak iki oyuncuyla test et.

## Faz 4 · Tam oyun döngüsü

- [ ] Mezarlığa git, kaz, ganimeti yükle.
- [ ] İstasyonda sat ve yakıt al.
- [ ] Sonraki durağa ilerle ve bitişi doğrula.
- [ ] Yeni turda yakıtı, eşyaları ve mezar durumlarını sıfırla.

## İş bölümü

| Sen | Kuzenin |
|---|---|
| Eşya ve kasa etkileşimleri | Mezarlık modelleri ve düzenleri |
| Yakıt ve ağ senkronizasyonu | Bidon, depo kapağı ve istasyon modelleri |
| Animasyon ve kamera entegrasyonu | Blender pozları ve görsel kontrol |

## İlk iş

Kasaya eşya koyma ve geri alma akışını tamamlayın. Ardından yakıt bidonunu aynı taşıma sistemine bağlayın. Her faz sonunda host ve misafirle aynı akışı deneyin.

Genel plan için [YOL_HARITASI.md](YOL_HARITASI.md) dosyasına bakın.
