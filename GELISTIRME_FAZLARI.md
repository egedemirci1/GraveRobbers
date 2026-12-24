# Grave Robbers — Geliştirme fazları

Bu plan oyunun ilk görevinden finale kadar yapılacak işleri izler. Teknik kontroller ve bilinen hatalar [geliştirme listesinde](GELISTIRME_ONCELIKLERI.md) yer alır.

## Faz 1 — Görev sistemi

- [x] Görev ilerlemesini sunucuda yönet ve tüm ekiple paylaş.
- [x] Ana görev ve isteğe bağlı yan görev için ayrı hedefler tanımla.
- [x] Görev değiştiğinde kısa, arka plansız metin göster. Menüdeki VT323 yazı tipini kullan.
- [x] M basılıyken rotayı, oyuncuyu ve hedefi göster.
- [x] Tamamlanan görevleri istasyon kaydına bağla.
- [ ] İki oyuncuyla, sonradan katılımla ve kayıt yükleyerek doğrula.

### İlk görev — Kayıp saat

Son Durak'tan kürekle yola çık. İlk mezarlıkta işaretli mezarı kaz, tabutu ve ahşap sandığı aç. İçinden çıkan kararmış saati ekipten biri aldığında görev tamamlanır. Aynı türde başka bir saat sayılmaz.

**Yan görev — Gümüş İz**

Demir sandığın bulunduğu mezarı kaz ve gümüş saati al. Ekip iki görevi istediği sırayla tamamlayabilir. İstasyon kaydı tamamlananları saklar. V2 kaydında yarım kazılar devam edilen bölgenin ilk mezarlığında kayıtlı vuruş sayısından sürer.

## Faz 2 — Hikâye ve atmosfer

- [x] Ekibin mezarları neden soyduğunu ve zombilerin nasıl ortaya çıktığını yaz. [Hikâye omurgası](FAZ2_HIKAYE_VE_ATMOSFER.md#hikâye-omurgası)
- [x] Telsizden ekibe ulaşan gizemli karakteri oluştur. [Nöbetçi 6](FAZ2_HIKAYE_VE_ATMOSFER.md#telsiz-karakteri)
- [x] İlk görev için anlara bağlı telsiz diyaloglarını yaz. [Görev diyalogları](FAZ2_HIKAYE_VE_ATMOSFER.md#ilk-görev-diyalogları)
- [x] İlk mezarlık için mektup ve ipuçlarını yaz. [Mezarlık notları](FAZ2_HIKAYE_VE_ATMOSFER.md#mezarlık-notları-ve-ipuçları)
- [x] İlk görevde telsiz altyazılarını görev aşamalarına bağla.
- [x] Okunabilir notları Unity’de ilk görev mezarlığına yerleştir.
- [x] Saat görevlerinin ilerlemesine göre istasyon lambasını ve sonraki mezarlık ışıklarını değiştir. [Aşama planı](FAZ2_HIKAYE_VE_ATMOSFER.md#hikâye-ilerledikçe-dünya-değişiklikleri)
- [ ] Telsiz ve çevre tepkilerinin iki oyuncuda aynı aşamada göründüğünü doğrula.

## Faz 3 — Ekonomi ve ticaret

- [x] Ganimet değerlerini ve nadirliklerini belirle. [Ekonomi temeli](FAZ3_EKONOMI.md#ganimet-değerleri)
- [x] İstasyonlara ortak bütçeyi gösteren satış tezgâhı ekle.
- [x] Yadigâr satışını sunucu yetkili, ortak bütçeye bağlı yap.
- [x] Yakıt, mühimmat ve sağlık malzemesi satın almayı ekle. [İlk fiyatlar](FAZ3_EKONOMI.md#mevcut-akış)
- [x] Motor gücü ve yakıt deposu geliştirmelerini ekle. [İlk geliştirmeler](FAZ3_EKONOMI.md#mevcut-akış)

## Faz 4 — Düşman çeşitliliği

- [x] Normal zombiler uzaktayken rastgele devriye gezsin; ses ya da oyuncu gördüklerinde son noktayı arasın.
- [x] Koşucu zombi ekle. Yol karşılaşmalarında aralıklı çıkar; daha hızlı yaklaşır, daha kısa toparlanır ve farklı bir siluet taşır.
- [x] İri ve dayanıklı bir düşman ekle. Daha büyük çarpışma alanı, 200 sağlık, yavaş hareket ve güçlü saldırı kullanır.
- [x] Oyuncuyu takip eden özel yaratığı ekle. Seyrek çıkan Takipçi daha uzaktan görür, iz kaybolunca uzun süre peşinden gelir ve daha dayanıklıdır.
- [x] Gece mevcut zombi türlerinin görüşünü %45, hızını ve hasarını %25 artır; gözlerine amber parıltı ekle.
- [x] Geceye özel Gece Avcısı ekle; 135 sağlık, uzun görüş ve hızlı takip, gündüz kaybolma.
- [x] Bölge başına zombilerin görüşünü, hızını ve hasarını %8 artır; dayanıklılığı her bölgede %4 artırıp %25’te sınırla.
- [x] Kazı darbeleri, ateş etme, zombiyle çarpışan yakın dövüş ve çalışan araç sesleri zombileri menzile göre çeksin.

## Faz 5 — Hayatta kalma

- [x] Antiseptik sürme animasyonu, sunucu doğrulaması ve şişe tüketimini ekle; mevcut sağlık sisteminde 15 sağlık geri kazandırsın.
- [x] Dikiş kitiyle yarayı dikme el animasyonunu, sunucu doğrulamasını ve malzeme tüketimini ekle; mevcut sağlık sisteminde 30 sağlık geri kazandırsın.
- [x] Enjektör kullanma animasyonunu, sunucu doğrulamasını ve tüketimini ekle; mevcut sağlık sisteminde 50 sağlık geri kazandırsın.
- [x] Ağrı kesiciyi ağza götürme animasyonunu ve sunucu doğrulamalı tüketimi ekle; 22 saniye boyunca zombi hasarını %35 azalt.
- [x] Bandajla iyileşmeyi ekle.
- [x] Ekran kenarlarında kanama efekti göster.
- [x] Yaralanma türlerini, tetikleyicilerini ve tedavi etkilerini tanımla. [Yaralanma tasarımı](FAZ5_YARALANMA_SISTEMI.md)
- [x] Başlangıç rafına ek olarak her mezarlık bölümünde ağda tekil, rotaya göre dönüşümlü sağlık malzemesi oluştur.

## Faz 6 — Tam oyun döngüsü

- [x] Açılışta Rauf’un iş çağrısını göster; ardından Nöbetçi 6’nın ilk mezarlık hedefini telsizden ver.
- [x] Mezarlık hedefi, sunucu yetkili kazı ve ganimeti E ile kamyon kasasına yerleştirme akışı mevcut.
- [x] İstasyon terminalinde ganimeti sat, ortak bütçeyle ikmal yap; sürücü durup yakıt alır ve son durakta Y ile sonraki bölgeye geçer.
- [x] Hayatta bir ekip arkadaşı varsa ölen oyuncu 5 saniyede başlangıç noktasında canlanır. Tek başına ölüm veya tüm ekibin düşmesi turu bitirir. Yenilgi menüsünde ev sahibi kayıtlı istasyondan devam edebilir veya yeni tur başlatabilir. Misafir yeniden katılabilir.
- [x] Final için Kayıp Saat zorunlu. İki görev saati de kasada veya araca en fazla 6 m uzaklıktaki ekip üyelerinin elindeyse Sessizlik, aksi hâlde Gece Hattı gösterilir.

## Faz 7 — Son rötuşlar ve optimizasyon

- [x] Yakın dövüş eşyaları H ile kılıfa alınırken ve çekilirken bel yanından geçen ayrı, yumuşak bir el animasyonu kullanır.
- [x] Sürücü ve yolcu biniş/iniş, kapı koluna uzanma, direksiyonu tutma ve kontak anahtarını çevirme animasyonlarını bağla.
- [x] İki eldeki eşya X ile değişirken kolları ve nesneleri gövdenin farklı yollarından sırayla geçir.
- [x] Zombi türlerinin ayrı siluetlerini koru; varyanta göre adım temposu, tek taraflı ayak sürüme ve boşta sallanma ver.
- [ ] Ses ve atmosfer ayarlarını dengele.
- [ ] Çok oyunculu senkronizasyonu doğrula.
- [ ] Performansı ölç, darboğazları gider ve kalan hataları düzelt.
