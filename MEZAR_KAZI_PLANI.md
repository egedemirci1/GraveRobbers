# Grave Robbers — Mezar kazısı ve ilk ganimet

**İlk oynanabilir hedef** iki oyuncunun aynı mezarı kazması, tabutu açması ve içinden çıkan tek buluntuyu kamyonetin kasasına yükleyip ilk istasyona ulaştırması. Başarı ölçütü, iki ekranda da aynı ilerlemenin ve tek bir ganimetin görülmesi.

Bu belge uygulama planıdır. Kutular testler geçtikçe işaretlenir. [Ana yol haritası](YOL_HARITASI.md) ve [öncelik listesi](GELISTIRME_ONCELIKLERI.md) ile birlikte takip edilir.

## 1. Oyuncunun yaşayacağı akış

1. Oyuncu mezar taşındaki işareti ve kabarık toprağı görür. Küreği yoksa yaklaşınca “Kürek gerekli” yazısı çıkar.
2. Kürekle uygun mesafeye gelip toprağa bakınca “Kaz” ve ortak ilerleme görünür. Sol tık bir darbe başlatır. İlerleme, kürek toprağı sıyırırken artar.
3. Her darbede toprak azalır, kenarda küçük bir yığın büyür. İkinci oyuncu karşı taraftan katılabilir. Biri ayrılırsa diğeri kaldığı yerden devam eder.
4. Ahşap göründüğünde ses değişir. Toprak tamamen kalkınca kürek darbeleri durur ve “E · Tabutu aç” belirir. İlk sürümde küreği tutan oyuncu da açabilir.
5. Kapak menteşeden kalkar. Oyuncu ganimeti almak için gerekirse G ile küreği bırakır, E ile buluntuyu alır ve kamyonetin kasasına taşır. Açılmış tabut boş kalır.

### İlk deneme ayarları

| Ayar | Başlangıç değeri | Testte bakılacak nokta |
|---|---|---|
| Darbe süresi | Mevcut 0,92 sn | Görüntü, ses ve ilerleme aynı vuruşa ait olmalı |
| İlerleme anı | Hareketin %54’ü, yaklaşık 0,50 sn | Kürek sıyırmayı bitirip toprağı kaldırmaya başlıyor |
| Tam kazı | 8 geçerli darbe | Kesintisiz tek kişi yaklaşık 7,4 sn, iki kişi idealde 3,7 sn |
| Erişim | En yakın kazı noktasına en fazla 1,5 m | Görselde kürek ucu gerçekten zemine değmeli |
| Kapak | 0,9 sn içinde yaklaşık 105° | Oyuncuya veya mezar taşına girmemeli |
| İlk ödül | 1 garantili eski saat | Mevcut taşıma ve kasa etkileşimleriyle alınabilmeli |

0,92 sn mevcut süredir. Diğer değerler ayarlanabilir önerilerdir. İlk testte özellikle iki oyuncuyla kazının fazla kısa sürüp sürmediğini ölç.

## 2. Uygulama sırası

### A — Tek mezarı oynanabilir yap

- [ ] [RouteBuilder.Landmarks](Assets/_Project/Scripts/Runtime/World/RouteBuilder.cs) içindeki altı geçici mezardan ilkini seç. Taş ve çevre düzeni kalsın. Sabit çakıl kutusu yerine bağımsız bir toprak modeli, kazı alanı, kapak menteşesi ve ganimet noktası ekle.
- [ ] Her mezarı dünya tohumu, rota bölümü ve sabit mezar sırasıyla tanımla. Özel mezarlık modeli atanmışsa aynı sıralı yerleşim noktalarını kullan. Aynı konumda iki mezar üretme.
- [ ] [Hedef seçimi](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Targeting.cs) içinde mezar taşıyla kazılabilir toprağı ayır. Mezar dışında mevcut serbest kürek hareketi çalışsın, mezara ilerleme yazmasın.
- [ ] [Kazı isteğinin](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Items.cs) mevcut RPC imzasını koru. Sunucu darbe başında hedefi sabitlesin. Temas anında sahiplik, kürek, erişim, görüş hattı ve hedef durumunu tekrar kontrol etsin. İptal edilen darbe başka mezara aktarılmasın.

**Çıkış testi** tek oyuncu sekiz vuruşla kapağa ulaşır. Uzaklaşmak, araya duvar girmesi, küreği bırakmak veya bağlantının kesilmesi fazladan ilerleme üretmez.

### B — Ortak ilerlemeyi güvenilir yap

- [ ] Mezar durumunu sunucuda, geçici sahne modelinden ayrı sakla. Durum sırası gömülü → kazılıyor → kapak hazır → açılıyor → açık → boş. Her darbe oyuncu ve darbe başlangıç zamanı ile yalnızca bir kez sayılsın.
- [ ] İki oyuncunun eşzamanlı geçerli darbelerini kabul et. Kalan bir darbe varsa ilerleme sekizde dursun. Son darbeyi işleyen kod kapağı yalnız bir kez hazır hale getirsin.
- [ ] İlerleme, açılış başlangıç zamanı ve ödül durumunu istemcilere aktar. Bölge yeniden oluşturulunca veya oyuncu geç katılınca önce güncel durumu uygula. Açılmış mezarda ödülü yeniden üretme.
- [ ] [HUD](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Hud.cs) yalnızca hedeflenen mezarın sayacını göstersin. Aynı ekran alanında kazı, kapak ve eşya alma komutlarından tekini sun.

**Çıkış testi** host ve misafir karşılıklı kazarken sayaçlar eşleşir. Bir oyuncu 4/8’de ayrılıp yeniden katıldığında güncel sayıyı görür.

### C — Toprağın kalkmasını ve kapağın açılmasını göster

| Darbe | Görsel ve ses |
|---|---|
| 1–2 | Kürek izleri, küçük toprak parçaları ve tok zemin sesi |
| 3–4 | Orta kısım alçalır, kenarlardaki yığın büyür |
| 5–7 | Kapak parça parça görünür, son darbelerde ahşap sesi karışır |
| 8 | Kalan toprak sıyrılır, parçacıklar durur ve açma komutu belirir |

- [ ] İlk sürümde yerel toprak katmanları kullan. Yol zemininin altına girmeden tabutu tümseğin içine yerleştir. Gerçek derin çukur daha sonraki bir tasarım kararıdır.
- [ ] [Kürek animasyonundaki](Assets/_Project/Scripts/Runtime/Interaction/CarryGrip.cs) temas, sıyırma ve boşaltma anlarını kullan. Parçacıkları kürek ucundan çıkar. Yüzey yüksekliği değişirken kürek havada kalmasın.
- [ ] Kapak açılırken sunucu zamanına göre dönüşü oynat. İki kişi E’ye bassa da tek açılış olsun. Açan kişi ayrıldığında başlamış hareket tamamlansın.
- [ ] Her geçerli darbe için konum ve şiddet içeren bir ses olayı yayınla. Yaratık tepkisini tehdit sistemi hazır olduğunda bağla.

**Çıkış testi** birinci şahıs ve dış kameradan ilk, orta ve son darbeyi kaydet. Baş, kollar veya kürek kapağı kapatmamalı. Açık kapak ganimet seçimini engellememeli.

### D — Tek ödül ve kasaya teslim

- [ ] Sunucu kapak açılınca mevcut ağ kayıtlı saat prefabını tabutun içine yerleştirsin. Ödül üretimini mezar kimliğiyle koru. Üretim başarısız olursa aynı ödül için tekrar dene.
- [ ] Ganimet tabutun alt nesnesi olarak kalmasın. [Mevcut alma ve bırakma](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Items.cs) ve [kasa](Assets/_Project/Scripts/Runtime/Interaction/PickupSystem.Cargo.cs) akışlarını kullan. İki oyuncu aynı anda alırsa tek sahip olsun.
- [ ] Ödül alındıktan sonra geri bırakılması, bölgenin kapanması veya oyuncunun ayrılması yeni ödül oluşturmasın. Tur içindeki durum korunsun. Oyunu kapatıp açınca kalıcılık ayrı kayıt aşamasında ele alınacak.
- [ ] Bir mezar doğrulanınca diğer beş noktayı etkinleştir. İlk başarılı kazının ödülünü garanti et. Sonrakiler için saat, çakmak, matara ve kitap arasından sunucu seçim yapsın. Ödül seçimi yol ve dekor üretimini değiştirmesin.

**Çıkış testi** tek buluntu müşterek kasaya yüklenir, ilk istasyona kadar taşınır ve geri dönüldüğünde aynı mezarda ikinci bir kopya bulunmaz.

## 3. Oyun testi ve sonraki aşama

- [ ] Sabit tohum 7319 ile iki oyuncunun aynı mezarlığı gördüğünü doğrula. İlk istasyon sürüş testini ayrı kaydet.
- [ ] Son darbeyi ve E komutunu aynı anda dene. Bir turda host, diğerinde misafir ganimeti alsın.
- [ ] 150 ms yapay gecikmeyle kazı ortasında ve kapak açılırken bağlantıyı kes. Geri katılımı ve bölgeler arasında gidiş dönüşü dene.
- [ ] Dört karakterde kamera ve el temasını kontrol et. Üç ardışık turda kayıp veya çoğalan ganimet sayısı sıfır olmalı.
- [ ] Tek ve iki kişilik kazı süresi, boşa giden darbeler, ganimeti alma süresi ve kasaya teslim edilen eşya sayısını kaydet.

**Sonraki teslim** kasadaki ganimetin istasyonda satılması, ekip parası, yakıt alımı ve istasyon kaydı. Satılmış eşya ile kazılmış mezar kimlikleri birlikte korunmalı.

**Ardından gelecek riskler** [oyun tasarım belgesindeki](grave_robbers_gdd.md) hızlı ve sessiz kazı seçenekleri, yaratıkların gürültüye yönelmesi ve %50 değerli, %25 mistik, %25 tuzak dağılımı. İlk garantili ödül korunur. İlk tuzak denemesinde kapak açılmadan önce zincir titreşimi duyulur. Açılınca çıkan yüksek ses yakındaki tehdidi mezara çeker. Oyuncular işareti duyunca geri çekilebilir.
