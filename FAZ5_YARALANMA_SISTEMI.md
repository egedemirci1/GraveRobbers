# Faz 5 — Yaralanma türleri ve etkileri

Bu belge, mezarlıkta zombilerden alınan hasarın geçici etkilerini tanımlar. Can puanı 100 üzerinden kalır; yaralanmalar can kaybına ek olarak oyuncunun hareketini veya dayanıklılığını etkiler. Ağırlaşan etkiler sunucuda hesaplanır ve ekipteki tüm oyunculara aynı şekilde uygulanır.

## Yaralanmalar

| Yaralanma | Tetikleyici | Etki | Süre / bitiş | Uygun malzeme |
| --- | --- | --- | --- | --- |
| Kanama | Normal zombi saldırısında %25; İri zombi saldırısında kesin | Her 2 saniyede 2 can kaybı | 10 saniye; yeniden isabet süreyi baştan başlatır | Bandaj kanamayı durdurur. Dikiş kiti kanamayı durdurur ve yarayı kapatır. |
| Kirli yara | Zombi saldırısında %20; Takipçi saldırısında %40 | Tedavi edilmezse 30 saniye sonra 10 can kaybı ve 20 saniye boyunca dayanıklılık yenilenmesi %25 yavaşlar | Antiseptik uygulanana veya ilk belirti geçene kadar | Antiseptik kirli yarayı temizler. |
| Ezilme | İri zombi vuruşu | 12 saniye boyunca yürüme hızı %15, dayanıklılık yenilenmesi %20 azalır | Süre bitince; yeni ezilme süreyi yeniler | Ağrı kesici aktifken ezilme etkisinin süresi yarıya iner. |
| Kırık | İri zombi vuruşunda %25 | 20 saniye boyunca yürüme hızı %25 azalır ve koşu kapanır | Süre bitince | Bu ilk sürümde doğrudan tedavisi yok; sonraki hayatta kalma güncellemesinde atel eklenmeli. |

Oyuncuda aynı anda bir kanama, bir kirli yara ve bir ezilme/kırık etkisi bulunabilir. Aynı türden tekrar vuruş yeni kopya oluşturmaz; tanımlanan yenileme kuralını uygular. Kırık, ezilme etkisinin hareket cezasını bastırır.

## Malzemelerin rolü

- **Bandaj:** 40 can verir ve varsa kanamayı durdurur.
- **Antiseptik:** 15 can verir ve kirli yarayı temizler.
- **Dikiş kiti:** 30 can verir ve kanamayı durdurur.
- **Enjektör:** 50 can verir; kısa süre içinde hızlı iyileştirme sağlar.
- **Ağrı kesici:** 22 saniye boyunca alınan zombi hasarını %35 azaltır; bu mevcut prototipte uygulanmıştır.

Malzemeler yalnızca sunucunun onayladığı kullanım tamamlandığında tüketilir. Kullanım sürerken eşya bırakılırsa, oyuncu ölürse veya oyuncu koltuğa oturursa işlem iptal edilir ve eşya harcanmaz.

## Uygulama sırası

1. Kanama ve kirli yarayı ekle; ekranda okunur durum işareti göster.
2. İri zombi için ezilme ve kırık olasılıklarını ekle; yürüme, koşu ve dayanıklılık hesaplarına bağla.
3. Tedavilerin ilgili yarayı kaldırmasını ve ölüm/yeniden doğma durumlarını temizlemesini doğrula.
4. İki oyunculu oyunda aynı yaranın ve kalan sürenin eşleştiğini kontrol et.
