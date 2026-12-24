# Faz 3 — Ekonomi ve ganimet

## Ganimet değerleri

Satış değerleri ortak ekip bütçesine yazılacak oyun içi para birimidir. İlk denge geçişinde mevcut `Heirloom` prefab değerleri korunur; tüccar ve alışveriş akışı bu temel fiyatları kullanır.

| Eşya | Nadirlik | Satış değeri |
| --- | --- | ---: |
| Emaye çakmak | Sıradan | 17 |
| Deri matara | Sıradan | 28 |
| Eski cep saati | Sıradan | 22 |
| Dua kitabı | Değerli | 75 |
| Gümüş cep saati | Değerli | 85 |
| Gümüş matara | Değerli | 90 |
| Altın çakmak | Nadir | 165 |
| Altın alyans | Nadir | 190 |
| Yaldızlı dua kitabı | Nadir | 210 |
| Altın cep saati | Nadir | 245 |

Nadirlik sırası `Sıradan → Değerli → Nadir → Çok nadir → Efsanevi` olarak tanımlıdır. İlk üç basamakta içerik vardır; üst iki basamak, yeni ganimet eklenene kadar kullanılmaz. Bandaj, yakıt ve ekipman satılabilir yadigâr değildir.

## Uygulama sırası

1. [x] Ganimet değerlerini ve nadirliklerini belirle.
2. [x] İstasyonlara ortak bütçeyi gösteren satış tezgâhı ekle.
3. [x] Yadigâr satışını sunucu yetkili, ortak bütçeye bağlı yap.
4. [x] Yakıt, mühimmat ve sağlık malzemesi satın almayı ekle.
5. [x] Motor gücü ve yakıt deposu geliştirmelerini ekle.

## Henüz kararlaştırılmayan denge noktaları

- İkmal fiyatları ilk denge değerleridir; oyun içi kazanma ve harcama temposuna göre güncellenebilir.
- Bölge ilerlemesi yeni nadirlikleri açtığında eşya havuzu ve düşme oranları güncellenecek.
- Alışveriş ekranındaki fiyatların ve bütçenin iki istemcide aynı göründüğü kontrol edilecek.

## Mevcut akış

İstasyondaki satış defterine bakıp E'ye basınca elde taşınan yadigâr satılır. Sunucu oyuncunun tezgâhın yanında olduğunu, yadigârı gerçekten taşıdığını ve gönderilen eşyanın tuttuğu eşya olduğunu doğrular. Satış bedeli rota üzerindeki ağ değişkenli ortak kasaya eklenir ve eşya ekipten kaldırılır. Tezgâh bakışındayken kasa tutarı iki istemcide de gösterilir.

Tezgâha bakarken 1 ile yakıt bidonu, 2 ile eldeki silaha bir şarjörlük yedek mermi, 3 ile bandaj alınır. 4 ile motor yükseltmesi, 5 ile depo yükseltmesi alınır. İlk fiyatlar yakıt için 80, bandaj için 55; mermi bedeli şarjör kapasitesine göre en az 20 ve kapasitenin yüzde 80'idir. Motor yükseltmesi 400, depo yükseltmesi 250'dir. Satın alınan bidon ve bandaj tezgâh yanına ağ üzerinden çıkar; mühimmat yalnızca eldeki silaha eklenir. Yedek mermi üst sınırı altı şarjördür. İki yükseltme de iki seviyelidir; motor seviyesi torku yüzde 18 ve hız sınırını yüzde 12 artırır, depo seviyesi kapasiteye 20 litre ekler.
