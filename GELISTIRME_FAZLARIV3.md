# GraveRobbers · Geliştirme fazları V3

**Faz 1 · 1B, 2B ve 3A uygulandı, oyun testi bekliyor · 0/10 faz tamamlandı.**

| Faz | Kapsam | Öncelik | Önkoşul | İlerleme |
|---|---|---|---|---|
| 1 | Kamyonda kontrol kaybı | Kritik | — | 1B, 2B ve 3A oyun testi bekliyor |
| 2 | Araç teması ve çarpışma | Kritik | 1 | Başlamadı |
| 3 | Arazi, hareket ve karakter görünümü | Yüksek | 2 | Başlamadı |
| 4 | Eşya ve yük yönetimi | Yüksek | 1–3 | Başlamadı |
| 5 | Tutuş, kamera ve koltuk geçişleri | Yüksek | 1, 3, 4 | Başlamadı |
| 6 | Silah ve şarjör | Yüksek | 5 | Başlamadı |
| 7 | Harita ve gece yön bulma | Yüksek | 3, 5 | Başlamadı |
| 8 | Ses ve saldırı efektleri | Orta | 2–7 | Başlamadı |
| 9 | Modeller, hava ve araç ayarları | Orta | 2, 7, 8 | Başlamadı |
| 10 | Regresyon ve teslim | Yüksek | 1–9 | Başlamadı |

## Kapsam ve kanıtlar

C:\GraveRobbers çalışma ağacı, main → origin/main, HEAD `963602f`. Unity 6000.4.2f1 ve Netcode for GameObjects 2.5.1. İnceleme statiktir. Aşağıdaki belirtiler oyuncu bildirimidir. Teknik öneriler çalışma zamanında doğrulanacak hipotezlerdir. Dosya adları `Assets/_Project/Scripts/Runtime/{Interaction,Player,World}` altındadır. Aynı önekli partial dosyalar birlikte değerlendirilir.

**İzleme** — R01–R61 ilk TXT'deki boş olmayan satırların sırasıdır. R62 sonradan bildirilen atmosfer sesidir. R16 ve R38 aynı sorunun iki gözlemidir. Birden çok boyutu olan maddeler ilgili fazlarda tekrarlanır. H = hata, E = eksik, Ö = karar bekleyen öneri, K = korunacak davranış. “Test” maddeleri planlanmıştır.

**V2 ile ilişki** — V3 oyuncu raporunu kapsar. V2'nin kayıt, final, oturum ve çoğalma kontrolleri açık kalır. Özellikle 5H'deki port ve doğma sorunlarını ilk çok oyunculu denemede ayır. 5B/5D silah hareketi ve nişan, 5E arayüz, 5F ses tercihleri, 5I ışık karşılaştırması, Faz 6 çıkış ölçütleri korunur. V3'ün bitmesi tek başına sürüm onayı vermez.

## Karar bekleyen konular

- **R08** — AGENTS.md ve V2 5E/35a oyun sırasında ekran nişangâhını kaldırıyor. Varsayılan fiziksel gez ve arpacık. Ekran nişangâhı ancak tasarım kuralı ayrıca değiştirilirse ayrı iş olur.
- **R21, R25, R27, R47** — G ile el seçimi, E/G birleştirme, haritayı yakından inceleme ve kasada döndürme için önce mevcut akışı göster. Hangi davranışın değişeceğini ayrı ayrı onaylat.
- **R44, R46, R49, R56** — Yerdeki eşyaları itme, kamyonu yaya itme, boş araçta motorun açık kalması ve çarpışmada sekme miktarı fizik ve yakıt dengesini etkiler. Karara kadar mevcut kuralları koru.
- **R26, R37, R41** — Yakıt dökme hareketindeki küçük aksaklık, kılıçla koşu ve hasarda kırmızıya dönen zombi şimdilik korunacak. Bunlar için değişiklik commit'i planlama.
- Diğer Ö maddelerinde de görsel veya davranışsal tercihleri uygulamadan önce örnek üzerinden onaylat. Genel geliştirme onayı tek başına açık tasarım kararlarını çözmez.

## Faz 1 — Kamyonda kontrol kaybı

**Kritik** · Önkoşul yok
**Amaç** — Devrilme ve sürücü değişiminde oyuncunun kontrolünü geri alabilmesi.

### Mevcut sorunlar ve yapılacak işlemler

- [ ] R17 H • 2B seçildi. 65° üzeri devrilmede üç saniye durunca otomatik doğrulma. Elle kurtarma yok. Gerçek sürüş ve çok oyunculu test bekliyor.
- [ ] R16/R38 H • **1B seçildi.** Elde ve sırtta taşınırken Rigidbody çarpışmaları kapanır, serbest bırakılınca açılır. Sırttaki yükle binişte kamyon devriliyor. Temas çiftlerini kaydet. Kabin ve taşınan eşya arasında itme olmadığını doğrula. Bırakma, ölüm ve bağlantı kopuşunda geri yükle.
- [ ] R55 H • 3A uygulandı. Mevcut giriş sisteminde odak kaybı, duraklatma, komut kesilmesi ve sürücü değişiminde eski komut temizleniyor. Gerçek sürüşte A/D tuşunu bırak, Alt+Tab sırasında bırak ve sürücü değiştir. Ters tuşa gerek kalmadan ön tekerler merkeze dönmeli. Gaz kesildiğinde araç ataletle ilerleyebilir.

**Teknik yaklaşım ve etkilenen dosyalar** — PickupSystem.Seats.cs:164–247 çıkışta seat.ExitFeet kullanıyor. PlayerController.Seating.cs içindeki MoveAxes değeri PickupSystem.Driving.cs tarafından güncel eylemden okunuyor. PickupVehicle.Input.cs yenilenmeyen komutu sıfırlıyor. PickupVehicle.Network.cs sürücüden gelen pozu uygular. LootItem.cs:215–246 kinematik durumu değiştiriyor.

**Riskler** — İstemcinin şasi içinden çıkması, çift otorite veya yere bırakılan yükte kapalı çarpışma.

**Test senaryosu** — Host ve misafir sırayla sürsün. Boş sırt ve farklı boylarda yükle 10 biniş, iki yana ve tavana devrilme, hareket tuşu basılıyken odak kaybı ve sürücü kopuşunu dene.

**Tamamlanma ölçütü** — Yük kaynaklı devrilme yok. Tuş bırakılınca komut sıfır. Geçerli çıkışta iki ekranda koltuk boş ve yürüyüş geri geliyor. Kurtarılamayan durum fazı açık tutar.

**Planlanan Git commit'leri** (öneriler koşullu)

- R17 · `fix(vehicle): recover stationary overturned trucks on clear ground`
- R16/R38 · `fix(loot): disable rigidbody collisions while carried`
- R55 · `fix(driving): clear stale input on focus loss and driver changes`

## Faz 2 — Araç teması ve çarpışma

**Kritik** · Önkoşul 1
**Amaç** — Zombi temasının aracı fırlatmasını önlemek ve çarpışmaları tutarlı kılmak.

### Mevcut sorunlar ve yapılacak işlemler

- [ ] R52 H • Araca yürüyen zombiler kamyonu fırlatabiliyor. Gövde örtüşmesini ve poz düzeltmelerini izle. Zombi hareketini şasi sınırında durdur ve çift tepkiyi önle.
- [ ] R51 H • Ölümcül çarpma savrulma ve ragdoll üretiyor. Hayatta kalan zombi ışınlanmadan aracın altında yerde kalıyor, araç uzaklaşınca ayağa kalkıyor. Play Mode doğrulaması bekliyor.
- [ ] R56 H/Ö • B uygulandı. Sabit engellere 5 m/s üstü dik darbelerde belirgin geri sekme, merkez dışı darbelerde dönme. Sekme hızı en çok 7,5 m/s. Unity Play Mode ve iki istemcili doğrulama bekliyor. Darbe sesi Faz 8 kapsamında.

**Teknik yaklaşım ve etkilenen dosyalar** — PickupVehicle.cs:226–300 tekerlek ve durma mantığı, PickupVehicle.Network.cs:35 nokta hızı, CemeteryZombie.cs:329+ arazi adımı. Sürücü simülasyonunu koru.

**Riskler** — Ağ gecikmesinde tekrarlanan kuvvet, zombi yığılması ve yük saçılması.

**Test senaryosu** — Park hâlinde ve hareketli araçta tek zombi ve grup, önden ve yandan temas, düşük ve yüksek hızda duvar çarpışması. Sürücüyü değiştir.

**Tamamlanma ölçütü** — Bekleyen kamyon yerden kesilmiyor. Hareketli temas iki ekranda aynı yönde tek tepki üretiyor. Duvar geçilmiyor.

**Planlanan Git commit'leri** (öneriler koşullu)

- R52 · `fix(vehicle): prevent zombie overlap launches`
- R51 · `fix(zombies): respond to moving truck contacts`
- R56 · `fix(vehicle): tune obstacle collision response`

## Faz 3 — Arazi, hareket ve karakter görünümü

**Yüksek** · Önkoşul 2
**Amaç** — Eğimlerde kontrol ve takip sürekliliğini sağlamak.

### Mevcut sorunlar ve yapılacak işlemler

- [ ] R60/R61 H • A uygulandı. Hareket ve yerçekimi tek adımda işleniyor. Yürünebilir inişlerde zemin izleniyor ve kısa temas kaybında zıplama kabul ediliyor. Unity Play Mode doğrulaması bekliyor.
- [ ] R45 H • Yürüyüş ve koşu animasyonu gerçekleşen yatay mesafeye bağlandı. Oyuncu duvara dayanıp durduğunda animasyon durur, duvar boyunca ilerlediğinde devam eder. Play Mode ve uzak oyuncu görünümü doğrulanacak.
- [ ] R46 Ö • Oyuncular ve zombiler park etmiş kamyona yürüyerek itebiliyor. Sunucu yakınlığı, yönü, zemini ve engeli kontrol ediyor. Play Mode doğrulaması bekliyor.
- [ ] R59 H • Zombiler hedef adımın zeminini önce ölçüyor. Çarpışma taraması adımın iniş veya çıkış yönünü izliyor. Takip yolu kapanınca zombi kısa süre aynı taraftan dolaşmayı deniyor. Oyun içi eğim ve engel kontrolü bekliyor.
- [ ] R30 H • Yürüyüş yatay hızı izliyor. Saldırı ve ilk hasar tepkisinde adımlar yumuşakça duruyor. Saldırı animasyonunun vuruş anı sunucu zamanıyla hizalandı. Play Mode doğrulaması bekliyor.
- [ ] R29 H • Uzaktaki oyuncunun bacakları görünmüyor. Ağdaki avatarın mesh sınırlarını, kemiklerini ve katmanlarını incele. Yerel baş gizlemeyi yalnız sahibin kamerasında tut.

**Teknik yaklaşım ve etkilenen dosyalar** — PlayerController.Movement.cs:171–213 iki Move çağrısı ve grounded kontrolü içeriyor. PlayerWalkAnimation.Rig.cs, FirstPersonView.cs:77, PlayerController.Visuals.cs, CemeteryZombie.cs:329–340, ZombieBody.cs ve ZombieSkin.cs. Üretilen arazide hazır NavMesh varsayma.

**Riskler** — Ek zıplama, dik yüzeye tırmanma, fazla fizik sorgusu ve birinci şahısta kafa görünmesi.

**Test senaryosu** — İki rota tohumunda düz, çıkış, iniş, çapraz geçiş, dik duvar ve mezar taşı arkasında takip dene. İkinci oyuncu ayakta, çömelirken ve araca binerken izlesin.

**Tamamlanma ölçütü** — Yürünebilir eğimde tek basış tek sıçrama verir. Duvara yürüyüş durur. Ulaşılabilir hedefe takip sürer. Uzaktaki avatar baştan ayağa görünür.

**Planlanan Git commit'leri** (öneriler koşullu)

- R60/R61 · `fix(movement): stabilize slope traversal and jumps`
- R45/R46 · `fix(player): stop blocked walk cycles`
- R59 · `fix(ai): recover pursuit on generated slopes`
- R30 · `fix(zombies): align body motion with attack states`
- R29 · `fix(avatar): restore full remote body`

## Faz 4 — Eşya ve yük yönetimi

**Yüksek** · Önkoşul 1–3
**Amaç** — Bırakma işlemlerini kayıpsız yapmak ve yük durumunu anlaşılır kılmak.

### Mevcut sorunlar ve yapılacak işlemler

- [ ] R28 E • Sırttaki eşya göstergesi oyuncu isteğiyle ertelendi.
- [ ] R21/R27 Ö • A uygulandı. G yere ve kasaya bırakır. Uzun G ile el seçimi devam eder. Kasa hedefi geçersizse eşya elde kalır. Tek ve çift elle Play Mode doğrulaması bekliyor.
- [ ] R44 Ö • Karakterin önündeki kapsül taraması yürüyüş yönünde serbest eşya bulduğunda sunucu hafif itiş uyguluyor. Sprint veya bekleme gerekmiyor. Play Mode ve iki istemci doğrulaması bekliyor.
- [ ] R47 Ö • B uygulandı. Kasa önizlemesi oyuncunun yönünü izler. Yerleşebilen eşya yeşil, engellenen eşya kırmızı görünür. G ile sunucu aynı konumu ve yönü yeniden doğrular. Play Mode doğrulaması bekliyor.
- [ ] R53 E • A uygulandı. Yük 0,45 saniye kasa dışında kalınca yalnız sürücü kısa metal takırtısı ve düşme sesi duyar. Elle alınan eşya ve kısa sekmeler uyarı vermez. Ses ve iki istemci testi bekliyor.

**Teknik yaklaşım ve etkilenen dosyalar** — DropPicker.cs, PickupSystem.HandInput.cs, PickupSystem.Items.cs, LootItem.cs, CargoBed.cs, CargoReach.cs. PickupSystem.Cargo.cs:81,118–151 yerel dönüş ve ClearBedDrop sağlıyor. Yeni yön aktarımı gerekirse mevcut RPC imzasını bozmadan ayrı tasarla.

**Riskler** — Kopyalanan ganimet, uzaktan bırakma, eşya titreşimi ve yanlış uyarı.

**Test senaryosu** — İki oyuncu son boş alana farklı yönlerde eşya bıraksın. Dolu kasa, hareketli kasa, kasıtlı alma, virajda düşme ve yeniden bağlanmayı dene.

**Tamamlanma ölçütü** — Her eşyanın tek sahibi ve tek konumu var. Geçersiz yerleşim reddediliyor. Yük kaybı bir kez fark ediliyor.

**Planlanan Git commit'leri** (öneriler koşullu)

- R28 · `feat(carry): identify back slot contents`
- R21/R27 · `refactor(input): unify approved drop bindings`
- R44 · `feat(loot): allow controlled ground interaction`
- R47 · `feat(cargo): preview and rotate bed placement`
- R53 · `feat(cargo): signal accidental load loss`

## Faz 5 — Tutuş, kamera ve koltuk geçişleri

**Yüksek** · Önkoşul 1, 3, 4
**Amaç** — Ellerin eşyayla hizasını ve işlem sırasında görüşü korumak.

### Mevcut sorunlar ve yapılacak işlemler

- [ ] R14 H • Kamera alma sırasında kavrama noktasına, bırakırken eşyanın yerleşim noktasına yatay ve dikey yöneliyor. Dönüş sınırları, iptal ve yakın hedef için sekiz hesap kontrolü geçti. Unity sahnesinde kadraj ve gövde kontrolü bekliyor.
- [ ] R15 H • Kamera bandajın sarıldığı ön kol noktasını yumuşakça takip ediyor. İşlem sonunda serbest bakışa dönüş korunuyor. Unity kadraj kontrolü bekliyor.
- [ ] R20 H • Antiseptik sağ veya sol elde dik ve tek elle tutuluyor. Kullanımda diğer kol devreye giriyor. Tek ve çift eşya ile Unity tutuş kontrolü bekliyor.
- [ ] R06 H • Sis bombasının hazır tutuşu gövdeye göre 12,5 cm merkeze alındı. Beş bakış yönünde konum kontrolü geçti. Unity kadraj ve el hizası testi bekliyor.
- [ ] R04 H • Küreği kaldırırken bilek sapın dışından bir yay izliyor. Altı açıda 126 konum hesabı geçti. Unity el ve sap hizası kontrolü bekliyor.
- [ ] R48 H • Biniş hızlandırıldı. Kapı eğrisi, yaklaşma ve oturma ortak sunucu zamanlamasını kullanıyor. Sekiz açık ve kapalı kapı zamanlaması doğrulandı. Unity kamera ve çok oyunculu poz testi bekliyor.
- [ ] R57 E • Sürücü fareyle başını iki tarafa da 178 dereceye kadar çevirebiliyor. Kamera sürücü koltuğunda kalıyor. Açı sınırı doğrulandı. Kabin içi kadraj ve sürüş testi bekliyor.
- [ ] R26 K • Yakıt doldurma hareketini değiştirmeden önce ve sonra karşılaştır.

**Teknik yaklaşım ve etkilenen dosyalar** — GroundPickupPose.cs, PickupSystem.HandPose.cs, CarryGrip.cs, GrenadePose.cs, PickupSystem.Bandage.cs, FuelPourPose.cs, BoardingApproach.cs, SeatedPose.cs, PlayerController.Camera.cs ve PlayerController.Seating.cs.

**Riskler** — Kamera kilidi, iki elin çakışması, erken koltuk devri.

**Test senaryosu** — Sağ ve sol el, farklı görüş açıları, eğilme, işlem ortasında iptal, kapı yanı engel ve geri bakarken araçtan inmeyi dene.

**Tamamlanma ölçütü** — El hedefe oturuyor, kol ve eşya görünür, iptalde bakış serbest. Biniş iki ekranda aynı koltukta bitiyor.

**Planlanan Git commit'leri** (öneriler koşullu)

- R14 · `fix(camera): preserve pickup framing`
- R15 · `fix(bandage): frame treated arm`
- R20 · `fix(grip): align antiseptic handling`
- R06 · `fix(grenade): center smoke grip`
- R04 · `fix(shovel): align wrist with shaft`
- R48 · `fix(seats): smooth boarding transitions`
- R57 · `feat(camera): allow rearward driver view`

## Faz 6 — Silah ve şarjör

**Yüksek** · Önkoşul 5
**Amaç** — Fiziksel nişan hattını ve mühimmat işleminin görsel sürekliliğini sağlamak.

### Mevcut sorunlar ve yapılacak işlemler

- [ ] R07/R18 H • Silahlara sonradan eklenen genel gez ve arpacık kaldırıldı. Silahların kendi nişangâhları kullanılıyor. M107 dürbünü alçak bir montajla silah üzerinde kalıyor. Unity görsel doğrulaması bekliyor.
- [ ] R11 H • Benelli ve M107 tetik tutuşunda önce avuç gövdeye oturuyor. İşaret parmağı hedefi için bilek dönüşü ve uzanma miktarı silah bazında sınırlandırıldı. Sekiz sınır hesabı geçti. Unity görsel kontrolü bekliyor.
- [ ] R12/R19 H • Kullanıcı isteğiyle şarjör animasyonu önceki sürümüne geri döndürüldü. Şarjör sesleri ayrı ses fazında.
- [ ] R08 Ö • Ekran nişangâhı talebine karar kaydet. Mevcut kural altında fiziksel hizayı test et.
- [ ] R37 K • Kılıçla koşuyu karşılaştır, animasyonu koru.

**Teknik yaklaşım ve etkilenen dosyalar** — WeaponSight.cs:16+ M107 geometrisini üretiyor. PickupSystem.Sight.cs, WeaponGrip.cs, PickupSystem.HandPose.cs:77–102 ve PickupSystem.Actions.cs:240–256. TickReload içindeki sunucu mühimmat işlemini görsel olaydan ayır.

**Riskler** — Çifte mühimmat, uzak oyuncuda hayalet şarjör, nişan ve isabet sapması.

**Test senaryosu** — Tabanca, uzun silah ve M107 ile yerden alma, koşma, nişan, geri tepme, boş ve yarım şarjör, kesinti ve geç katılımı iki ekranda izle.

**Tamamlanma ölçütü** — Aksesuarlar silaha sabit. Şarjör doğru evrede görünür. Mühimmat yalnız başarılı işlemde bir kez değişir.

**Planlanan Git commit'leri** (öneriler koşullu)

- R07/R18 · `fix(sights): keep weapon attachments aligned`
- R11 · `fix(grip): correct trigger finger pose`
- R12/R19 · `fix(reload): synchronize magazine and hand motion`

## Faz 7 — Harita ve gece yön bulma

**Yüksek** · Önkoşul 3, 5
**Amaç** — Haritadaki konumu ve gece tükenen dayanıklılığı okunur kılmak.

### Mevcut sorunlar ve yapılacak işlemler

- [ ] R22 H • Konum güncel görünmüyor. Taşıyıcı, bölüm başlangıcı ve projeksiyon sonucunu karşılaştır. Sabit SEN etiketi ile hareketli iğnenin ilişkisini doğrula.
- [ ] R23 H • Ön yüz ışığa tepki vermiyor. Kâğıt ve çizim katmanını ayrı incele. Sahne ışığına uyumlu yüzeyde yazı kontrastını koru.
- [ ] R24 H • Harita tutuşu bozuk. Kenar tutma noktalarını kamera ve iki ele hizala.
- [ ] R25 Ö • Yakından inceleme zorlayıcı. Mevcut geçişi basılı tutma veya aç/kapat ile karşılaştır, tercihe göre uygula.
- [ ] R58 E • Gece dayanıklılık bitişi anlaşılmıyor. Tükenme eşiğini koşu ritmi ve Faz 8 nefes sesiyle bildir.

**Teknik yaklaşım ve etkilenen dosyalar** — RouteMapProp.cs:83–84,134–160 taşıyıcı ve MissionMap.Project kullanıyor. RouteLayout.cs, PlayerStamina.cs, LifeHud.cs. İkinci konum sistemi ekleme.

**Riskler** — Haritayı veren kişinin konumunda kalma, hedef simgesinin kayması, sürekli uyarı.

**Test senaryosu** — İki oyuncu haritayı el değiştirsin. Bölüm sınırını iki yönde geç. Gün ışığı, far ve karanlıkta incele. Enerjiyi tüketip geri doldur.

**Tamamlanma ölçütü** — İğne doğru yol ayrımını izler, hedef ayrı görünür. Oyuncu gece koşunun neden durduğunu anlayabilir.

**Planlanan Git commit'leri** (öneriler koşullu)

- R22 · `fix(map): align marker with route coordinates`
- R23 · `fix(map): shade map face consistently`
- R24 · `fix(map): stabilize handheld pose`
- R25 · `feat(map): refine inspection controls`
- R58 · `feat(stamina): signal exhaustion in darkness`

## Faz 8 — Ses ve saldırı efektleri

**Orta** · Önkoşul 2–7
**Amaç** — Yorucu atmosferi azaltmak ve eylemleri ayırt edilebilir kılmak.

### Mevcut sorunlar ve yapılacak işlemler

- [ ] R62 H • Sürekli atmosfer sesi kulak yoruyor. Önce rüzgârı ve yağmuru ayrı susturarak kaynağı bul. Üst üste döngüleri kontrol et. Baskın kanalın seviyesini ve ani yükselişini azalt, genel ses tercihini koru.
- [ ] R09 E • Gerçek atış olayına silah sesi bağla. Boş tetik sesini koru.
- [ ] R12 E • Şarjör çıkarma ve oturma seslerini Faz 6 evrelerine bağla.
- [ ] R10/R13 E • Tüm eşya türlerinde başarılı alma ve yere bırakmaya malzemeye uygun tek ses ekle.
- [ ] R33 E • Bandaj sarma sesini hareketle başlat, iptalde kes.
- [ ] R39/R40 E • Zombi saldırısı ile zombinin isabet almasına ayrı konumsal sesler bağla.
- [ ] R42 E • Dayanıklılık azaldıkça nefesi artır, toparlanmada yumuşat.
- [ ] R43 E • Yürüme ve koşma adımlarını ayak temasına bağla. Havada ve duvarda sustur.
- [ ] R56 E • Darbe şiddetine bağlı çarpışma sesi ekle, sürtünmede tekrarı sınırla.
- [ ] R34 Ö • Orak için üretilmiş saldırı sesini onaylanan örnekle değiştir.
- [ ] R36 Ö • Kılıç atılmasına özgü ses seç. Normal savuruşu koru.
- [ ] R35 Ö • Saldırı efektlerini silah ve isabet türüne göre örnekle. Onaylanan görselleri kısa ömürlü ve tekrar kullanılabilir yap.
- [ ] R41 K • Hasarda kırmızı renk tepkisini koru.

**Teknik yaklaşım ve etkilenen dosyalar** — RouteAtmosphere.cs:106–116 windSound ve rainSound seviyelerini güncelliyor. SickleEffects.cs:60+ klip üretiyor. MeleeSword.cs:113 atılmada AxeCue.Return kullanıyor. ShotEffects.cs, PickupSystem.Actions.cs, PickupSystem.Bandage.cs, CemeteryZombie.cs, PlayerStamina.cs, PickupVehicle.cs ve MainMenuScreen.Settings.cs. Eksik seslerde önce olay, kaynak, dinleyici ve mesafeyi izle. Onaylı, kullanım hakkı belli klipleri kullan.

**Riskler** — Host üzerinde çift ses, aynı anda çok sayıda kaynak, menüye dönünce süren döngü ve görsel yoğunluk.

**Test senaryosu** — Aynı genel ses düzeyinde önce/sonra 10 dakika sakin hava ve yağmur dinle. İki istemcide yakın/uzak eylem, boş tetik, iptal, kalabalık saldırı ve menüye dönüş dene.

**Tamamlanma ölçütü** — Her başarılı olay doğru sayıda duyuluyor. Atmosfer adımları ve saldırıları maskelemiyor. Dinleme değerlendirmesi kaydedilmiş, ses tercihi yeniden açılışta korunmuş.

**Planlanan Git commit'leri** (öneriler koşullu)

- R62 · `fix(audio): soften persistent ambience`
- R09 · `feat(audio): add firearm reports`
- R12 · `feat(audio): time magazine cues`
- R10/R13 · `feat(audio): signal pickups and drops`
- R33 · `feat(audio): add bandage wrap cue`
- R39/R40 · `feat(audio): distinguish zombie attacks and hits`
- R42 · `feat(audio): pace breathing with stamina`
- R43 · `feat(audio): synchronize footsteps`
- R56 · `feat(audio): add vehicle impact cues`
- R34 · `feat(audio): replace sickle swing`
- R36 · `feat(audio): distinguish sword dash`
- R35 · `feat(vfx): refine attack feedback`

## Faz 9 — Modeller, hava ve araç ayarları

**Orta** · Önkoşul 2, 7, 8
**Amaç** — Görsel yüzeylerle fizik sınırlarını eşleştirmek ve gece görüşünü korumak.

### Mevcut sorunlar ve yapılacak işlemler

- [ ] R01 H • Yapay zekâ ile yerleştirilen modeller tek yönden görünüyor. Etkilenen varlıkları sahne yolu ile listele, normal ve üçgen yönünü düzelt. Çift yüzü yalnız ince yüzeylerde kullan.
- [ ] R01 H • İçinden geçilen katı modellere basit çarpışma hacimleri ekle. Geçitleri açık tut.
- [ ] R03 H • Antiseptik ve dikiş kiti başta olmak üzere bozuk kaplamalarda UV, materyal ve doku bağlantılarını kontrol et.
- [ ] R05 H • Bidon hortumunun tek yüzlü kesitini kapat veya normallerini düzelt.
- [ ] R02 H • Gece gökyüzü tamamen kararıyor. Gün eğrisi, skybox, ortam ışığı ve pozlamayı ayrı ölç. Gece taban ışığını örnek rotada ayarla.
- [ ] R31 H • Yağmur nesnelerden geçiyor. Çatı ve kabinde örtü testi yap, kapalı bölgede yerel yağış üretimini sınırla.
- [ ] R32 E • Bulut görünmüyor. Mevcut hava yoğunluğuna bağlı hafif bir gökyüzü katmanı dene.
- [ ] R50 Ö • Farlar çalışıyor ancak huzme dağınık. Aynı yolda açı ve düşüş örneklerini karşılaştır.
- [ ] R54 Ö • Mat camlarda pürüzlülük ve geçirgenliği sürücü ve dış kamera açısından değerlendir.
- [ ] R49 Ö • İnince motor kapanıyor. Açık bırakma onaylanırsa kontak durumunu sürücüden ayır. Sahipsiz aracı frenli tut, yakıt ve ses durumunu birlikte doğrula.

**Teknik yaklaşım ve etkilenen dosyalar** — AntisepticBottle.cs, SutureKit.cs, FuelFiller.cs, RouteMesh.cs, RouteAtmosphere.cs:43–87, RouteBuilder.Lighting.cs, LampBudget.cs ve ilgili model varlıkları. PickupSystem.Seats.cs:101,182 motoru sıfırlıyor. PickupEngineAudio.cs ve PickupSystem.Driving.cs ile birlikte ele al. Motor kararı yalnız Faz 1 gerektirir ve ayrı teslim edilir.

**Riskler** — Ek çizim maliyeti, şeffaflık sıralaması, fizik sorgularında artış, sürücüsüz hareket ve gereksiz yakıt tüketimi.

**Test senaryosu** — Orman, istasyon ve mezarlıkta aynı kamera ile gündüz, alacakaranlık ve yağmurlu gece çekimleri al. Modelleri iki yandan ve yürüyerek dene. Kabin, çatı, açık alan ve sürücü değişimini karşılaştır.

**Tamamlanma ölçütü** — Katı yüzey geçilmiyor, geçit açık. Gökyüzü seçiliyor, sığınak kuru. Cam ve far kararı kayıtlı. Önce/sonra kare süreleri karşılaştırılmış.

**Planlanan Git commit'leri** (öneriler koşullu)

- R01 · `fix(models): correct missing back faces`
- R01 · `fix(world): restore solid prop collisions`
- R03 · `fix(materials): restore medical textures`
- R05 · `fix(fuel): repair hose surface`
- R02 · `fix(lighting): preserve night sky visibility`
- R31 · `fix(weather): block rain under cover`
- R32 · `feat(weather): render cloud cover`
- R50 · `fix(lighting): refine headlight falloff`
- R54 · `fix(materials): tune truck glazing`
- R49 · `feat(vehicle): retain ignition across driver exits`

## Faz 10 — Regresyon ve teslim

**Yüksek** · Önkoşul 1–9
**Amaç** — Tekil düzeltmelerin birlikte çalıştığını kanıtlamak.

### Mevcut sorunlar ve yapılacak işlemler

- [ ] T1 • Aşağıdaki matrisi aynı sürümde yürüt. Hataları R kimliği, rota tohumu, rol ve tekrar adımlarıyla kaydet.
- [ ] T2 • Her maddeyi tamamlandı, ertelendi, çözülemedi veya korunuyor olarak sınıflandır. Test dışı kalanları gerekçesiyle ayır. V2’de kalan işleri ayrıca listele.

**Teknik yaklaşım ve etkilenen dosyalar** — SeededRoute.Validation.cs, SessionLaunch.cs, CrewRoom.cs, PickupSystem ve PlayerController akışları. Mevcut test yollarını kullan. Yeni özellik ekleme.

**Riskler** — Editörde çalışan davranışın oyuncu derlemesinde bozulması ve eski V2 sorunlarının yeni hatalarla karışması.

**Test senaryosu** — Temiz başlangıç, kayıt dönüşü, ekip değişimi, ilk satış ve final. V2 Faz 6 ile aşağıdaki listeyi karşılaştır.

**Tamamlanma ölçütü** — 62 kimliğin hepsinde sonuç veya açık gerekçe var. Açık kritik hata varsa sürüm hazır sayılmaz. Commit ve push kayıtları doğrulanmış.

**Planlanan Git commit'leri** (öneriler koşullu)

- T1 · `test(gameplay): document multiplayer regression results`
- T2 · `docs(plan): record V3 outcomes and remaining risks`

## Onay sonrası uygulama ve Git kaydı

1. Açık onay gelene kadar bekle. Başlangıçta dalı, uzak izleme ilişkisini ve çalışma ağacını tekrar kontrol et. İncelemede değişmiş görünen `ProjectSettings/Packages/com.unity.probuilder/Settings.json` dosyasını koru. Başkasının değişikliklerini geri alma veya kendi commit'ine katma.
2. Önce belirtinin mevcut sürümde tekrarını kaydet. Tekrar edilemeyeni düzelmiş sayma. En küçük değişikliği seç. Refaktörü özellikten ayır. Unity GUID'lerini, serileştirilmiş alanları, RPC imzalarını, NetworkVariable ve yürütme sırasını koru. Elle yazılan dosyalarda hedef 150–300 satır, 400'de sorumluluk incelemesi, üst sınır 499.
3. Her bağımsız değişikliği derle, ilgili senaryoyu çalıştır, satır sayısını ve seçili farkı incele. Yalnız doğrulanan maddeleri [x] yap. Bir satırdaki işler bağımsızsa commit'leri ayrıca böl. Her commit'ten hemen sonra mevcut dal düzeninde ayrı push yap. Toplu veya zorlamalı push yapma. Başarısız push'ta dur, hatayı ve gönderilmeyen hash'i bildir.
4. Her gönderimden sonra kısa hash, açıklama, test sonucu ve uzak dal teyidini ilerleme raporuna işle. Her faz sonunda tabloyu güncelle. Son belge commit'inin kendi hash'ini teslim mesajında bildir. Karar bekleyen işi tamamlanmış sayma.

| Faz / kayıt | Kısa hash | Açıklama | Sürüm ve test sonucu | Push / uzak dal |
|---|---|---|---|---|
| Ek · Doğma | 923e9eb | Yeni turda silah rafları önü | Dört ayrı konum doğrulandı | origin/main doğrulandı |
| 1 · R55 | 8eb6e8c | 3A · Sürüş komutlarını temizle | Unity Edit Mode 14 giriş kontrolü ve direksiyon sıfırlama geçti. Host ve misafir sürüşü bekliyor. | origin/main doğrulandı |
| 1 · R17 | 55e4be5 | Otomatik doğrulma | Unity Edit Mode, hareket ve engel kontrolü, 150 adım geçti | origin/main doğrulandı |
| 1 · R16/R38 | 9932a28 | 1B · Taşınırken fiziksel çarpışmaları kapat | Roslyn derlemesi ve sahte bileşenlerle 80 geçiş geçti. Unity başlatılamadı. Fizik ve çok oyunculu test bekliyor. | origin/main doğrulandı |

## Genel test ve kontrol listesi

- [ ] Unity derlemesi ve bağımsız PC oyuncusu kontrol edildi. Yeni konsol hatası yok.
- [ ] Tek kişi, host + misafir ve dört kişilik ekip denendi. Geç katılma, kopma, tekrar bağlanma ve sürücü değişimi doğrulandı.
- [ ] V2 5H için aynı portta üç oda açma/kapatma turu ve ayrı doğma noktaları kontrol edildi.
- [ ] Yüklü biniş, devrilme, güvenli iniş, odak kaybı, zombi çarpışması ve kaybolan yük iki tarafta izlendi.
- [ ] Eğim, duvar, zıplama, takip, el değiştirme, harita, bandaj, şarjör, gece yorgunluğu ve ses iptalleri denendi.
- [ ] Kayıt açma, eşya sayıları, ilk satış, yenilgi ve iki final kontrol edildi. V2 çıkış şartı için son 10 tam turda ilerleme kilidi aranıp sonuç yazıldı.
- [ ] Aynı donanım ve rota tohumunda gündüz, yağmurlu gece ve yoğun zombi sahnelerinde kare süresi, bellek, GC ve ağ trafiği karşılaştırıldı. Hedef bütçe belirsizse sonuç onay bekliyor olarak işaretlendi.
- [ ] R01–R62 sonuçları, ertelenen kararlar, çözülemeyen sorunlar ve yapılamayan testler ayrı listelendi. Hash ve push kayıtları uzak dalla karşılaştırıldı. Güncel Markdown teslim edildi.

### Kamera ve elde taşıma — oyun içi test bekliyor
- [ ] e85e40d (main'e gönderildi) • Görüş +4°, göz yüksekliği sabit. Yaya 2,5 cm, kabinde 4 cm geri. Aşağı bakarken mesafe azalır.
- [ ] Dönüş gecikmesi kaldırıldı. Tutuş bakışı takip ederken kol erişimi ve gövde mesafesi sınırlandırıldı. Harita kendi pozunu kullanır.
- Derleme ve sayısal konum kontrolleri geçti. Host ve istemcide çömelme, koşu, dik bakış, iki elle taşıma, nişan, şarjör, araca giriş ve arkaya bakışta baş, yaka, eşya ve kabin kesişmelerini kontrol et.
