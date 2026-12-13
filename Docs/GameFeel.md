# Game Feel Listesi

Oyunun iyi hissettirmesi için eklenecek öğeler. Her sistem yazılırken bu liste açılır, ilgili maddeler o sistemle birlikte eklenir. `[x]` = oyunda, `[ ]` = sistemi gelince eklenecek.

Temel ilke: oyuncunun niyetine saygı. Kamera ve kontroller oyuncunun istediğini anında yapmalı; efektler sonucu güçlendirmeli, kontrolü geciktirmemeli.

## Kamera

- [x] Mouse input'unda ivmelenme / yumuşatma yok (AccelTime 0). Gecikme sünger hissi verir.
- [x] Yatay pozisyon damping'i 0, dikey 0.3: kamera karakteri sıkı takip eder, zıplamada yumuşak kalır.
- [x] Bakış (RotationComposer) damping'i 0: karakter ekranda kaymaz.
- [x] FOV 60 (40 dar ve boğucuydu).
- [x] Hıza bağlı FOV: hızlanınca görüş açılır (spiritsiz koşu, dash). `CameraFeel.cs`.
- [x] Engel önleme oyuncuyu yok sayar; engele girerken anında, çıkarken yumuşak.
- [x] Impulse Listener kamerada hazır (sarsıntı altyapısı).
- [x] Vuruşta kamera sarsıntısı, saldırıya göre ölçekli (Impulse Source Player üstünde, Bump 0.18 sn).
- [ ] Sarsıntıyı diğer olaylara da ekle: kalkan kırılması güçlü, yüksekten iniş hafif. Seyrek kullan.
- [x] Lock-on (`LockOn.cs`): kamera oyuncunun arkasına, hedefe bakacak şekilde yumuşakça döner; bakış noktası hedefe %40 kayar, ikisi aynı karede.
- [x] Hedef değiştirme: mouse / sağ stick yana savurma, 0.25 sn bekleme ile.
- [x] Hedef ölünce otomatik sıradakine geçiş; kimse kalmazsa kilit bırakılır.
- [x] Hedef yokken lock tuşu kamerayı oyuncunun arkasına toplar.
- [x] Hedef işareti: dönen, zıplayan elmas; kilitlenince "pop" büyüme.
- [x] Lock-on'da kamera biraz yakın (5.5 -> 5.0), serbestken geniş.
- [x] Omuz üstü lock kamerası (Souls/Sekiro tarzı): kamera oyuncu-hedef çizgisinden 14° yana kayar, oyuncu hedefi kapatmaz. Taraf, kilitlenme anında kameranın zaten olduğu taraf; hedef değişince korunur.
- [x] Çerçeveleme: kamera oyuncu + hedefin tamamı ekran yüksekliğinin %70'ine sığacak kadar geri çekilir (büyük düşmanlar için otomatik uzaklaşma). Yakın dövüşte biraz yukarıdan (18°), uzakta 12°.
- [x] Lock kamerası yay (SmoothDamp) ile takip eder: yaw 0.1 sn, pitch 0.2 sn, mesafe 0.3 sn gecikme. Hafif yumuşak ama sıkı; daha fazlası vertigo yaptı (2026-12-11 playtest).
- [x] Hedef değiştirmede odak eski hedeften yenisine 0.2 sn yumuşak (ease in-out) kayar; ölen hedeften sonrakine geçişte de.
- [x] El kamerası titreşimi (Perlin noise): serbestken 0.06, lock'ta 0.18 (daha yüksek değerler baş döndürdü).
- [x] FOV vuruşları (`CameraFeel.Kick`): dash +2.5, light -0.5, finisher -1.2, heavy -1.8, perfect dodge -4.5. Hız FOV en fazla +7. FOV ile kamera mesafesi aynı anda çok değişirse dolly-zoom (vertigo) etkisi oluşur, ikisini küçük tut.
- [x] Yana koşarken kamera 0.8°'ye kadar ters yöne yatar (dutch tilt).
- [x] Düşmanlar `Enemy` layer'ında; kamera engel kaçınma (Deoccluder) sadece level geometrisine (Default) çarpar, düşmanlar kamerayı öne çekmez. Engel 0.12 sn'den kısa sürerse tepki vermez (ince direkte zıplama yok).
- [x] Hedef değişiminde odak oyuncunun etrafında açısal kayar (dünya uzayında düz çizgi değil); oyuncunun içinden geçip kamerayı ters çevirmez.
- [x] Düşmanın dibindeyken kamera donmaz; yaw gecikmesi 0.1 sn'den 0.2 sn'ye yumuşar.
- [ ] Kameraya çok yakın düşmanı yarı saydam yap (kamera düşmanın içine girerse).
- [ ] Omuz tarafında duvar varsa otomatik diğer omza geç.
- [ ] Hedef ekranın kenarına çok yaklaşırsa (hızlı yana kaçış) kamerayı hızlandır.
- [ ] Lock-on kilitlenme / değiştirme sesi.
- [ ] Duvar arkasındaki hedefe kilitlenmeyi engelle (şu an görüş kontrolü yok).
- [ ] Gamepad için hafif stick ivmelenmesi ve hareket ederken yatay recentering (mouse'ta kapalı).
- [x] Mouse ve gamepad için ayrı hassasiyet, Y ters çevirme (`CameraFeel`, play modda canlı ayarlanır). Mouse 1.2 = 10 piksel başına 1.2°.
- [ ] Ayarlar menüsünde hassasiyet ve Y ters çevirme (UI gelince `CameraFeel`'e bağla).

## Hareket
- [x] Dönüş yumuşak: kalan açının bir kısmı kadar döner (turnSharpness 10), en fazla 540°/sn. Ani yön değişiminde snap yok, dönüşün sonu yavaşlayarak oturur.

- [x] Coyote time: kenardan düştükten 0.12 sn sonra hâlâ zıplanabilir.
- [x] Jump buffer: yere değmeden 0.12 sn önce basılan zıplama sayılır.
- [x] Değişken zıplama: tuşu erken bırakınca yükselme yarıya iner.
- [x] Düşerken 1.6x yerçekimi: zıplama yayı daha tok.
- [x] Wall jump (spiritsiz): aynı yöne bakan duvardan yere değmeden tekrar zıplanamaz; karşı duvara geçmek gerekir. Engellenince hava zıplaması varsa o kullanılır.
- [ ] Zıplamanın tepesinde kısa süreli düşük yerçekimi (apex hang), özellikle spiritsiz platform bölümleri için.
- [ ] İnişte toz partikülü ve küçük squash; yüksekten inişte hafif kamera sarsıntısı.
- [ ] Dash'te hız çizgileri / trail ve kısa FOV vuruşu.
- [ ] Koşarken karakterin harekete doğru hafif eğilmesi.
- [x] Ayak sesleri hıza göre: her 1.6 m bir adım, koşuda daha yüksek, 4 varyasyon + rastgele perde (placeholder sentez, `Sfx`).
- [x] Zıplama / hava zıplaması (daha ince) / iniş / dash sesleri (placeholder).

## Combat
- [x] Saldırıda otomatik yönelme: lock-on yokken 2.5 m içindeki en yakın düşmana her açıdan dönülür (daha uzakta 70° koni). Dönüş anlık değil, hazırlık ve vuruş boyunca yumuşak (attackTurnSharpness 25). Hazırlıkta hedef hareket ederse takip edilir. Vuruş alanı dönüş yönüne sabit, dönüş bitmeden ıskalamaz.
- [x] Saldırı temposu: yeni vuruş ancak öncekinin recovery'sinin %65'i oynadıktan sonra başlar (`recoveryLock`); önceden recovery'nin ilk karesinde zincirlenip spam'de ~5 vuruş/sn çıkıyordu. Hafif vuruş 0.1/0.08/0.26 sn, finisher 0.16/0.1/0.4, temel hız x0.85 (`baseAttackSpeed`): ~2.4 vuruş/sn. Frenzy 2.35x.
- [x] Vuruş sesi (`impact`, 3 varyasyon + `impact_heavy`): keskin tık + pitch düşen gövde gümlemesi + metal ezilme + kısa metal çınlaması. Kombo ilerledikçe pitch +%6, finisher ağır versiyon. Eski hit sesi altta %35 katman.
- [x] Düşman hit flash artık emission ile parlar (toon dokulu robotlarda _BaseColor beyazı görünmüyordu).
- [x] Hitstop kombo boyunca artar: 0.065 / 0.07 / 0.12 sn; sarsıntı 0.3 / 0.35 / 0.6.
- [x] Oyuncu hasar sesi kısık ve hafif pes (%35 ses).

- [x] Hitstop: light 50 ms, finisher 90 ms, heavy 120 ms (`HitStop.cs`).
- [x] Vurulan düşmanda beyaz hit flash, squash ve knockback (`HitReaction`, `TrainingDummy`).
- [x] Temas noktasında kıvılcım (`HitFX`).
- [ ] Yüzeye / düşman tipine göre farklı vuruş efekti.
- [x] Saldırılarda windup / active / recovery fazları; geçici kılıç bu fazlarla sallanır, trail sadece active'de.
- [x] Animasyonlar saldırı fazlarına oturtuldu: klip, saldırının windup+recovery süresine sığacak hızda oynar. Hit-stop Animator'ı da dondurur.
- [ ] Her saldırıda vuruş karesini klipteki darbe anına tam hizala (şimdilik tüm klip esnetiliyor).
- [ ] Kasırga için gövde dönme klibi (şimdilik sadece kılıç dönüyor).
- [x] Combo input buffer 0.35 sn; recovery içinde sonraki vuruşa geçiş.
- [x] Dash ile saldırı iptali; dash sırasında hasar almama (i-frame).
- [x] Saldırıda hedefe lunge, vuruş mesafesinde durur.
- [x] Soft lock: saldırı, basılan yöndeki (70° içinde) en yakın düşmana döner.
- [x] Her savuruşta whoosh (ağır saldırı/slam daha derin); vuruşta tok "thwack", ağır vuruşta daha derin (placeholder).
- [x] Hasar sesi: kalkan vurulunca camsı "ping" + hafif darbe, can gidince tok darbe + ağır vuruş. Ses seviyesi 0.35 → 0.8 (placeholder).
- [x] Perfect dodge (`PlayerFeedback`): vuruştan ≤0.2 sn önce dash -> 0.7 sn slow-mo (0.25x, yumuşak çıkış), dash iadesi, +15 enerji, beyaz flash, kıvılcım, hafif sarsıntı. O vuruş artık isabet etmez.
- [ ] Perfect dodge sesi; slow-mo süresince karşı saldırıya bonus hasar.
- [x] Düşman saldırı telegraph'ı (`EnemyMeleeAttack`): windup başında turuncu parlama, vuruşa doğru artan ışıma, geriye eğilme, sonra ileri atılma. Windup'ın son %30'unda hedef takibi durur (son anda yana kaçış işe yarar).
- [x] Heavy saldırı düşmanın windup'ını böler.
- [x] Hasar alınca: 90 ms donma, hasara göre sarsıntı (güç 1.0), gövde 0.16 sn parlar (emission ile, dokulu modelde de görünür; turkuaz = kalkan, kırmızı = can). FOV darbesi (`hurtKick`, can hasarında 1.4 kat), gamepad titreşimi 0.15 sn. Ekran kenarı kalkan hasarında turkuaz, can hasarında kırmızı yanıp söner, kısa renk kayması. Kalkan hasarında da karakter kısa sarsılır (Hit animasyonu 1.8 hızda), can hasarında tam sarsılır.
- [x] Bağ kopması: 0.8 sn slow-mo (0.2x) ve güçlü sarsıntı.
- [ ] Hasar sayıları yerine vuruş sesi ve titreşimle okunabilirlik (gerekirse küçük sayılar).
- [ ] Gamepad titreşimi: vuruş, hasar alma, kalkan kırılması.

## Air combo

- [x] Yükseltme (F / LT): spirit düşmanın altına dalar, düşman 4 m'ye "ease-out" ile fırlar (önce hızlı, tepede yavaşlar). Kıvılcım yukarı, 60 ms donma, FOV +2.
- [x] Peşinden fırlama otomatik: Yükseltme düşmanla birlikte oyuncuyu da gövde hizasına fırlatır, yatayda ona doğru çeker; FOV +1.5. (İlk sürümde 0.4 sn içinde Space gerekiyordu; tutturması zordu.)
- [x] Havada her vuruş düşmanı hafifçe zıplatır, ikisini de 0.4 sn asılı tutar. Oyuncu havada aniden durmaz, frenleyerek süzülür.
- [x] 2 farklı hava savuruşu dönüşümlü (sağdan sola, soldan sağa); 3 vuruştan sonra 4. vuruş ya da heavy = slam.
- [x] Slam: yukarıdan aşağı savuruş, düşman 30 m/s ile yere çakılır, çarpınca 3 m alan hasarı ve dışa savurma. Oyuncu iniş: 80 ms donma, aşağı yönlü sarsıntı, FOV -2.5.
- [x] Havadayken kamera yavaşça biraz geri çekilir (FOV +4, yumuşak; vertigo yapmasın diye yavaş).
- [x] Düşman havadayken saldıramaz, hareket etmez; ağır düşmanlar (Airborne.canLaunch kapalı) sadece sendeler.
- [ ] Slam inişinde toz halkası ve zemin çatlağı decal.
- [ ] Hava savuruşları için ayrı ses, slam için derin "gümm".
- [ ] Combo sayacı (hit sayısı) ekranda.

## Parry
- [x] Kendi saldırını parry ile iptal: kılıç savururken sağ tık savuruşu anında keser ve parry'ye geçer. Tamponlanmış sol tık basışları silinir ve 0.3 sn yeni saldırı başlamaz (parry pozu bozulmasın). Düşman parry kuralları değişmedi.

- [x] Karşı saldırı: başarılı parry sonrası 1.1 sn içinde vurulan ilk yerdeki saldırı 3x hızlı hazırlanır, 2.5x hasar verir, ağır vuruş sayılır (sendeletir, knockback 8), 0.16 sn hitstop ve güçlü kamera vuruşu. Pencere açıkken kılıç izi turuncu yanar.
- [x] Sağ tık (gamepad B): 0.22 sn parry penceresi, 0.45 sn bekleme. Saldırı animasyonu sırasında basılamaz. Sağ tıktaki heavy attack kaldırıldı (heavy yalnız gamepad RT'de).
- [x] Başarılı parry: oyuncu saldırana döner, 0.12 sn donma + 0.45 sn yavaş çekim, kamera tepmesi, +12 enerji. Düşman 0.9-1.2 sn sersemler (geri esner + HitHeavy), kombosu kesilir.
- [x] Örümcek mermisi parry'lenince 1.4x hızla atana geri döner, düşmana 2x hasar + ağır vuruş.
- [x] Animasyon: basınca Sword_Block (hızlı), başarıda kısa Sword_Regular_B karşı savuruş. Kılıç parry'de açılır.
- [x] Efekt unscaled time ile oynar (hitstop ve yavaş çekimde de anlık), tamamı ~0.45 sn. Efekt (`Prefabs/FX_Parry`, Particle System): beyaz-sıcak flaş + nokta ışık, çift pirinç şok halkası, 45 gerilmiş kıvılcım, 8 dönen pirinç/bakır dişli (yerçekimiyle düşer), 12 yükselen buhar bulutu. Dokular kodla üretildi (`Art/FX`).
- [x] Ses (`Sfx/parry.wav`, sentez, 0.55 sn): metal-metal çarpma. Keskin 4 ms tık, 1.1-8.4 kHz parlak çınlama hızlı söner, 22 ms sonra ikinci kısa vuruş (bıçak sekmesi), kısa sürtünme, hafif alt gövde.
- [x] Parry anı ipucu, parry penceresiyle birebir hizalı (`PlayerParry.window`, 0.22 sn): pencere açıldığı an saldıran elde altın-beyaz dört kollu yıldız ışıltısı patlar (pencere boyunca büyüyüp söner, kameraya doğru itilir, gövdeye gömülmez), tiz metalik "ting" sesi (`parry_cue`, tüm düşmanlarda aynı) ve gövde emission ile parlak sarı-beyaz yanar. Hazırlıkta gövde hafif turuncu emission ile kızarır. Işıltıyı gördüğün / duyduğun an sağ tık = parry.
- [ ] Parry ıskalanınca ceza (şu an sadece 0.45 sn bekleme).
- [ ] Gerçek ses kaydıyla değiştir.

## Düşmanlar

- [x] Çoklu saldırı: yakın dövüşçü robot hızlı vuruş / ikili kombo / ağır vuruş (uzun hazırlık, büyük öne eğilme). Elit jab→kol savuruşu kombo / tek kol savuruşu / tepeden ezme (1.1 sn hazırlık, 40 hasar) / omuz hücumu (Shield_Dash, 4 m atılma, yol boyunca vurur) / sıçrayarak geniş savuruş (Sword_Regular_C, 1.5 m yarıçap). Projede tekme klibi yok (Mixamo ile eklenebilir). Örümcek tek atış / 3lü yelpaze / 3lü seri. Aynı saldırı art arda gelmez.
- [x] Temiz saldırı zamanlaması: klibin vuruş karesi (el en öndeyken) hasar anına oturtuldu; hazırlık kısmı yavaş, vuruş sonrası normal hızda oynar. Elitte kod eğilmesi kapalı (animasyon temiz). Hafif vuruşlar saldırı animasyonunu kesmez.
- [x] Araya giren düşman vuruşu keser: saldıran ile oyuncu arasında başka bir canlı düşman varsa yakın dövüş vuruşu geçmez.
- [x] Hazırlık geri çekilir ve bekler: saldırı önce vuruşun ters yönüne çekilir (windback karesi kliplerden ölçüldü), pozda bir an durur, son 0.14 sn hızla vurur. Parry için net okunur.
- [x] Robot sesleri (`EnemySfx`): adımlar (yürürken mesafeyle), hazırlıkta yükselen servo vınlaması, vuruş anında metal savuruş, hasar alınca 75 ms bitcrush bip (seri vuruşta bile 50 ms aralıkla). Elitin kendi ses seti var (`elite_*`): 58 Hz gümleyen ağır adım + metal tıngırtı, tok kısa hasar homurtusu, alçak dizel kalkış vınlaması, ağır hava yaran savuruş. örümcek tiz ve sık adımlı. 4 m sonrası sessizleşir, 14 m de duyulmaz.
- [x] Fark etme anı: düşman oyuncuyu görünce küçük bir zıplama yapar ("!" anı).
- [x] Saldırı slotu: aynı anda en fazla 2 yakın dövüşçü saldırır; diğerleri oyuncunun etrafında döner (adil, okunabilir kalabalık).
- [x] Beklerken çevreleme: yakın dövüşçü ~3 m'de, menzilli ~8 m'de oyuncunun etrafında yürür, ara sıra yön değiştirir.
- [x] Menzilli düşman oyuncu 5 m'ye girerse geri kaçar.
- [x] Vurulunca sersemleme: light 0.25 sn, heavy 0.6 sn; light vuruş başlamış saldırıyı durdurmaz (commit), heavy böler.
- [x] Knockback NavMesh üzerinde kalır (düşman uçurumdan/duvardan geçmez).
- [x] Mermi: turuncu iz, düz gider, hedefi önceden tahmin etmez (yana kaçış işe yarar), dash'te içinden geçer, perfect dodge'a dahil.
- [x] Ölüm: 100 ms donma, FOV -1.5, büyük kıvılcım, şişip sönerek kaybolma.
- [x] Düşmanın önünde koyu vizör: nereye baktığı (saldırı yönü) okunur.
- [x] Düşman ölünce kısa "puf" sesi (placeholder).
- [ ] Düşman ölünce ruh parçacığı spirite akarak enerji verir.
- [ ] Düşmanlar saldırırken birbirini itmesin / sıraya girsin (şu an NavMesh avoidance yeterli mi playtest).

## Spirit ve kalkan

- [x] Enerji artık vuruşla değil kendi kendine dolar: 4/sn (100 ~25 sn). Shop "Energy Crystal" dolum hızını %25 artırır. Perfect dodge (+15) ve parry (+12) bonusu duruyor.
- [x] Kalkan dolumu yavaşladı: savaştan 4 sn sonra 6/sn (eskiden 3 sn sonra 15/sn).
- [x] Kalkan azaldıkça spirit söner, yaklaşır, titrer.
- [x] Spirit oyuncuyu okur (`SpiritCompanion.Desired`): boştayken sağ omuzda süzülür, 4 sn sakinlikte etrafında tembel tur atar; koşarken arkadan takip eder (hızlandıkça geride, hafif zikzak); dash'te öne fırlar; savaşta (saldırı / lock-on) sol omuzda düşmana bakar ve her savuruşta öne atılır; kalkana darbe gelince sırtın arkasına sinip saklanır.
- [x] Spirit uçuş yönünde uzar, durunca toparlanır (squash & stretch); yaylı takip (SmoothDamp) ile dönüşlerde savrulur.
- [ ] Spirit tepkileri: düşman öldürünce sevinç spirali, yakındaki XP küresi / gold / sığınağa merakla bakıp geri dönmesi.
- [x] Skill'leri spirit yapar ve görünür: itmede spirit parlar, çekmede düşmana atılıp geri döner (`SpiritCompanion.Perform/Flare`).
- [x] Yetersiz enerji / cooldown: spirit "hayır" der gibi titrer (`Deny`), enerji harcanmaz.
- [x] İtme (`SpiritSkills`): 0.12 sn şarj (spirit parlar, FOV -1 "nefes alma"), sonra halka şok dalgası 5 m'ye yayılır, güçlü sarsıntı, FOV +3.5, isabette 70 ms donma, merkezde daha güçlü itiş. Düşman windup'ını böler.
- [x] Çekme: spirit hedefe atılır, oyuncudan hedefe ışın, düşman oyuncunun 1.6 m önüne savrulur (hemen vurulabilir), 50 ms donma, FOV -1.5.
- [x] Skill tuşu buffer'lı (0.3 sn) ve saldırının recovery'sini kesebilir; combo'ya bağlanır.
- [x] Barrage (Kasırga yerine, aynı slot): 0.15 sn şarj, sonra 2.2 sn otomatik seri yumruk (0.07 sn arayla ~14/sn), tıklama gerekmez. Ellerde alev aurası + turuncu nokta ışık, her yumrukta önde alev "yumruk hayaleti" fırlar (gatling/ora-ora hissi). Sol/sağ Punch_Jab/Punch_Cross dönüşümlü, kılıç katlanır. İsabette kısa tiz impact, boşa savurma sesi. Sonda ağır bitirici yumruk (20 hasar, knockback 9, 0.14 sn donma). Yürüyebilir (%35 hız), lock-on hedefine döner. Dash, parry veya tuşa tekrar basınca iptal; cooldown bitince başlar. Upgrade Inferno: +1 sn, bitirici x2.
- [x] Hiddet: başlarken keskin "nefes" (FOV -1.5), 50 ms donma, kıvılcım patlaması, spirit parlar. 4 sn boyunca saldırı x2 hızlı, kılıç izi turuncu yanar, vuruş donmaları yarıya iner (hızlı savuruşlar takılmasın diye).
- [x] Hiddet sırasında hafif vuruşlar rastgele 6 animasyondan seçilir (3 kombo + Sword_Dash, Sword_Attack, Melee_Hook), aynısı üst üste gelmez.
- [x] HUD: aktif skill'in kutusu (barrage / hiddet) bitene kadar turuncu atar. Skill adı yazısı kaldırıldı (sade HUD).
- [ ] Hiddet bitince kısa "soğuma" (iz söner, küçük nefes verme).
- [ ] Barrage için alev döngü sesi, hiddette kalp atışı.
- [ ] Skill sesleri (şarj, patlama, çekme).
- [ ] Ultimate (stretch): spirit hızla dönerek alan hasarı.
- [ ] Kalkan hasarında ekran kenarında turkuaz parlama.
- [x] Bağ kopması: slow-motion ve güçlü sarsıntı (Combat bölümüne bak).
- [ ] Bağ kopması: spiritin çığlığı, kamera spiritin kaçtığı yöne kısa pan.
- [x] Spiritsiz moda geçiş (post-process, `MoodFX.cs`): renk ~1 sn içinde solar ve soğur, kontrast biraz artar, kenarlar kararır. Kopma anında kromatik sapma, karanlık vignette vuruşu ve kısa parlama.
- [x] Bağ geri gelince renkler sıcak bir parlamayla geri akar.
- [x] Bağ karakterin üstünde okunur (`BondVisuals`): spiritliyken gövdede turkuaz akan aura (fresnel kabuk, `BondAura.shader`) ve yükselen ruh kıvılcımları (spirite uzanan ip denendi, kaldırıldı). Aura ve kıvılcımlar kalkanla birlikte zayıflar, kalkan %30 altında cızırdar.
- [x] Spiritsiz karakterin renkleri grileşip soğur; aura ve kıvılcımlar kaybolur. Kopuşta aura parlayıp kıvılcımlar dışa saçılır; bağ gelince aura parlak geri döner.
- [ ] Bağ sesleri: kopma çatırtısı, yenilenme akoru, spiritliyken çok hafif uğultu.
- [x] Spirit portresi (`SpiritDialogue`, sağ altta skillerin üstünde): yüz kalkanı gösterir. %66 üstü sakin, %33 üstü endişeli (kaşlar iç uçtan kalkık), altında korkmuş (iri gözler, "o" ağız, titreme), spiritsiz gri, gözler kapalı, küçülmüş. Nefes alır gibi salınır, ara sıra göz kırpar.
- [x] Replik kutusu: bağ kopunca / yenilenince sağdan kayarak gelir (hafif taşmayla), yazı harf harf yazılır (noktalamada durur), her 2-3 harfte "blip" sesi ve portrenin ağzı açılıp kapanır; satır bitince bir süre durup geri kayar. Zaman ölçeğinden bağımsız (slow-mo'da da akar). Replikler Inspector'dan (`SpiritDialogue` objesi; ilk kırılmada `bondBreakLines`, 2. kırılmadan itibaren `repeatBreakLines` da karışır), `SpiritDialogue.Say()` ile her yerden konuşturulabilir.
- [ ] Gerçek portre çizimleri (4 ifade) ve replik kutusu çerçevesi (Ahmet). Spiritin adı Versatil (replik kutusu, giriş repliği, takımyıldızı başlığı). Oyun metinleri İngilizce.
- [x] Açılış sinematiği (`IntroCinematic`): siyahtan açılır, siyah bantlar, karakter spiritsiz (gri dünya) kısa koşup durur; kendi Cinemachine kamerası (el kamerası titremesi, her vuruşta yumuşak geçen ayrı çekim: önden alçak açıyla koşu, spirit gelişinde ikisini birden kadraja alma, dönüşte yan alçak açı, bağdan önce yakın plan; sonunda oyun kamerasına 2 sn blend); spirit uzaktan izle uçup gelir, konuşur, karakterin etrafında hızlanarak yükselen spiral çizer, bağ kurulur (aura parlaması, renkler geri akar, kıvılcım, FOV vuruşu, yükselen akor "bond"), kamera arkaya döner, bantlar çekilir. 4 replik Inspector'dan. Space / Enter / Esc (gamepad A / Start) ile atlanır.
- [ ] Sinematik: karakterin etrafına bakınma animasyonu, spirit gelişinde müzik vurgusu.
- [x] Sinematik açılışı: karakter arenaya doğru yürür (arkadan çekim, dev oda görünür) ve konuşur ("Damn it! I made myself small by mistake..."), en yakın düşmanı omuz üstü çekimde görür ("...Uh-oh."), dönüp doğma noktasına kaçar, spirit sahnesi oynar, bağdan sonra karakter arenaya döner. Düşman AI'ları sinematik boyunca kapalı.
- [x] Sinematik atlama: tek basış atlamaz. Space'e (gamepad A) basınca sağ altta "Hold SPACE to skip" belirir, altındaki ince çizgi 1 sn basılı tutunca dolar ve sinematik biter. Bırakınca çizgi geri boşalır, yazı 2.5 sn sonra söner.
- [x] Sinematik dar başlangıca uyar: yürüyüş mesafesi doğma noktasının önündeki boş zemine göre kısalır (kenar ve objelerden `edgeMargin` kadar uzak durur). "Uh-oh" çekimi sadece aynı kattaki ve görüş hattındaki düşmanı gösterir, yoksa atlanır. Çekim kamerası objelerin içine girmez, karakterle arasında bir şey varsa öne çekilir.
- [x] Sinematik açıları: karakter geri koşamayacak kadar dar yerde bile spirit sahnesinden önce kameraya döner. Böylece iki karakterin yüzü görünür, sırtları değil. Versatil uçarak gelirken yana kavis çizer, hızlıyken yatarak döner, yavaşken yüzü karaktere bakar. Gelince bir tur döner, bağdan sonra iki tur. Konuşurken her harfte zıplar, beklerken 8 çizerek süzülür ("I'm bored" anında daha hareketli).
- [x] Portre penceresi konuşana göre değişir: karakter konuşurken sağ alttaki pencere kart gibi döner ve karakterin 3D portresi gelir (turuncu çerçeve, idle animasyonu, konuşurken başı sallanır). Versatil konuşunca kart geri döner.
- [x] Konuşma çerçeveleri Ahmet'in çiziminden (`Art/UI/Dialogue`): konuşan kişiye göre portre çerçevesi, konuşma kutusu ve koyu arka plan birlikte değişir (Versatil mavi, karakter altın). Çerçevelerin içi yarı saydam cam, 3D portre camın altında. Kutunun ucundaki çıkıntı portreyi gösterir, kutu portrenin genişliğine göre hizalanır. Pencere skill kutularının üstünde durur. Versatil kaçınca çerçevesi grileşir.
- [x] Kalkan/can barı çarkın altından başlar: çerçeve iki katman. Alt katman koyu yuvalar, barlar onun üstünde, üst katman (`HealthBarOverlay_Top`, yuvaları kesilmiş çerçeve) barların üstünde. Çark barı örter ama arada boşluk kalmaz.
- [x] Bütün yazılarda 2 px siyah outline (`UiKit.AddOutline`), açık arka planda da okunur.
- [x] Skill slotu 2 (Q / LB, R / RB), oyun iki slot boş başlar. Ahmet'in altın çerçevesi (`HUD_SkillFrame`), tuş harfi çerçevenin içinde ortalı. Boş slotta sadece çerçeve ve soluk harf görünür. Level: ilk 30 XP, sonra x1.35 (eskiden 100, x1.4); masadaki ilk kavga (35 XP) ilk leveli verir. Boş slot varken kartlar sadece yeni skill sunar, ilk iki level iki skill getirir. Tutorial'daki skill ipucu buna göre değişti.
- [x] Sinematik kapanışı: bağdan sonra kamera 1.6 sn karakterin yüzünde kalır (`holdOnHero`), sonra 2.2 sn boyunca (`settleTime`) karakterin etrafından kavis çizerek oyun kamerasının açısına, uzaklığına ve FOV'una kayar. El kamerası titremesi bu sırada söner. Kontrol geçişinde kamera zıplamaz.
- [x] Replik kutusu konuşmacı destekler (`SpiritDialogue.SayAs`): karakter replikleri sıcak turuncu çerçeve, daha kalın blip, portre ağzı oynamaz.
- [ ] Level gelince: yürüyüş mesafesi, düşman çekimi ve kaçış rotası leveldaki düzene göre revize.
- [x] Spiritsiz ve can %30 altındayken vignette kırmızı kalp atışı gibi atar (iki vuruş, bir dinlenme; can azaldıkça hızlanır). Candan hasar alınca kenarlar kırmızı yanar.
- [ ] Spirite yaklaşınca melodinin sesinin artması.
- [ ] Bağ yenilenince ışık patlaması, renklerin geri gelmesi, tatmin edici ses.
- [x] Perfect dodge kalkanı da biraz doldurur (+8), GDD'deki kurala uygun.
- [x] Spiritsizken ekranın üstünde spirite pusula: yönü gösteren nabız atan elmas ve mesafe (m).
- [x] Spirit modeli (`SM_SpiritV3`, ~0.7 m): rig yok, tüm animasyon kodla (`SpiritBody`). Uçarken hafif süzülme ve sallanma, yürürken zıplama.
- [x] Savaş dışında spirit yere iner ve oyuncunun yanında zıplayarak yürür: her zıplamada sırayla sağ ve sol omzunu ileri atar (gövde döner), yere değince ezilir, havada uzar. Savaş, kilitlenme, dash veya darbe gelince havalanıp omuza geçer. Oyuncu zıplarsa 0.6 sn bekler, hemen havalanmaz.
- [x] Dururken yüzü yarı kameraya, yarı oyuncunun baktığı yöne döner, ifadesi görünsün. Gözler 2-5 sn'de bir kırpar.
- [x] HUD'da sağ altta 3D spirit portresi: oyundaki modelin aynısı, nefes alır, etrafa bakar, göz kırpar. Kalkan darbesinde sarsılıp zıplar, kalkan azalınca titrer, bağ kopunca yukarı kaçıp kaybolur, bağ geri gelince sevinçle zıplar.
- [x] 2D çizilmiş portre kalktı: konuşma kutusunun yanındaki çerçevede artık 3D spirit modeli var. Konuşurken her blipte hafifçe zıplar.
- [x] Yürüme titremesi düştü: adım uzunluğu 0.9, en fazla 2.6 zıplama/sn, omuz dönüşü 13°, yatma 5°.
- [x] Trail artık söner: uçuş bitince 0.5 sn'de kısalıp kaybolur. Spirit sığınağa kaçınca 3 sn görünür kalır (oyuncu yönü görsün), sonra söner.

## Ölüm, checkpoint, bitiş

- [x] Ölüm: 0.9 sn slow-mo (0.25), "Düştün" yazısı, siyaha kararma, kısa bekleme, checkpoint'te doğup aydınlanma. Ani kesme yok.
- [x] Ölünce kontroller kapanır; doğunca hız sıfırdan başlar (eski momentum taşınmaz).
- [x] Checkpoint mangalı: geçince alev patlaması, kıvılcım ve "Checkpoint" yazısı; aktif olan titrek yanar, diğerleri sönük.
- [x] Bağ yenilenince o nokta da doğma yeri olur ("Bağ yenilendi" yazısı).
- [x] Bitiş: tüm sığınaklar açılınca slow-mo ve büyük yazı; Enter / Start yeniden başlatır.
- [x] Win condition: büyüme puanla. Spirit bağlıyken öldürülen düşman 1 puan (elit 3), çözülen her puzzle (sığınak) 5 puan, puzzle spiritsiz de sayılır. 12 / 28 / 44 puanda 1.2x, 1.4x, 2.2x (pusular eklenince 10 / 22 / 34'ten yükseldi). Oyunda 23 kill + 25 puzzle = 48 puan, pusularla yaklaşık +22, hepsini yapmak gerekmez. İlk büyüme kısa bir cutscene (aşağıda), ikinci büyümeden 4 sn sonra karakter bir replik söyler. Her büyümede slow-mo, kamera tekmesi, spirit parlaması, "bond" sesi ve spirit repliği; ölçek 1.2 sn'de yumuşakça artar, ayaklar zemine gömülmez. Son adımda final sahnesi (Anlatım bölümünde).
- [x] Menzilli düşman artık mekanik örümcek (Spider orange paketi, 3x). Paketin yürüme animasyonu olmadığı için hareket kodla: yürürken seken adımlar ve yalpalama, atış hazırlığında gövde geriye kalkıp titrer, atışta geri teper (SpiderMotion).
- [ ] Örümcek için gerçek yürüme / atış animasyonu (paket animasyonu sadece yerinde dönüyor).
- [x] Yakın dövüşçü artık pirinç renkli kurmalı oyuncak robot (FreeLowPolyRobot, kendi idle/yürüme/koşu/saldırı/darbe animasyonları). Elit düşman bronz tonlu büyük insansı robot (Robot1, humanoid; kendi yürüme ve kol saldırısı, darbe animasyonları Quaternius kütüphanesinden).
- [x] Kılıç katlanır: kapalı başlar; ilk saldırıda veya lock-on'da 0.5 sn'de açılır (bıçak uzar, dişliler döner), 4 sn saldırı ve kilit yoksa kapanır. Giriş sinematiğinde bağ kurulduğu anda açılır.
- [ ] Kılıç açılma / kapanma sesi (mekanik tık + kayma).
- [x] Elit düşman (Enemy_Elite): 1.9x boy (oyuncunun ~1.6 katı; vuruş menzili 2.4-3 m, yarıçap 1-1.5 m), koyu bronz metalik gövde, turuncu iç ışık. 200 can, 32 hasar, daha yavaş ama uzun menzilli vuruş. Hafif vuruşlarla sendelemez, ağır vuruşla kısa sendeler; havaya kaldırılamaz, knockback'in %30'unu alır. 25-40 gold, 40 XP, büyüme için 3 kill sayılır.
- [x] Elit parry'lenince yere düşer ve ayağa kalkar: Hit_Knockback ile 0.35 sn'de yere iner, kalan sürede LayToIdle ile kalkar (toplam 1.7 sn sersemleme, `parryKnockdown`). Yerdeyken hafif vuruşlar animasyonu bozmaz. Ağır vuruşta yere düşmez, sadece göğüsten sarsılır (`heavyKnockdown` kapalı); eskiden yere düşüp anında ayakta beliriyordu.
- [x] Büyüyünce oranlar korunur: koşu, ivme, zıplama, yerçekimi, dash, duvar itişi, saldırı menzili, soft-lock, kamera mesafesi ve spirit'in yörüngesi ölçekle birlikte büyür.
- [ ] Düşmanların bölgeye göre büyümesi (level ve ölçekler oturunca). Spirit skill menzilleri ve etkileşim mesafeleri henüz ölçeklenmiyor.
- [ ] Büyüme anı için özel ses ve partikül (şimdilik bond sesi).
- [ ] Ölüm ve checkpoint sesleri; bitişte müzik vurgusu.
- [x] Ölünce ekran griye döner (post-process), yeniden doğunca renk geri gelir.

## Puzzle ve etkileşim

- [x] Etkileşimli objeler pirinç sarısı; yakınken ekranda ipucu ("Basılı tut: E", "Çevir: E").
- [ ] Yaklaşınca etkileşimli objede hafif parlama / outline.
- [x] Basınç plakası yaylı çöker (aşağı taşar, geri oturur) ve yanar; plaka "tık" sesi eksik.
- [x] Kapı: ağır açılış (yavaş başlar, hızlanır), kapanışta çarpma; durunca kamera sarsıntısı.
- [x] Zamanlı kapı: süre bitmeye 2 sn kala turuncu yanıp söner, gittikçe hızlanır.
- [x] İtilebilir blok: ağırlık hissi (0.18 sn yaslanmadan kımıldamaz), sadece eksen boyunca kayar, bırakınca hemen durur.
- [x] Vana: basılı tutunca direnerek döner, her çeyrekte "tık" büyümesi, bırakınca yavaşça geri sarar, bitince kilitlenip parlar.
- [x] Ayna: E ile 45° döner, hafif taşarak oturur. Işın titreşir (enerji gibi), oyuncu ışını keserse hedef şarjı düşer.
- [x] Işık hedefi: 0.6 sn ışık alınca şarj olur, kilitlenince parlama patlaması.
- [x] Taşınan ayna: yerde duran ayna parıldar (yaklaştıkça daha sık parlama), "Pick up: E". Taşırken başın önünde süzülür. Boş soketler turkuaz halka ile nabız atar, ayna taşınırken hızlanır, en yakın soket en parlak ve üstünde ayna hayaleti görünür. Bırakınca hafif taşarak oturur + tık sesi + halka parlaması. Sokette: dokun = 45° çevir, basılı tut = geri al. Soket yoksa yere bırakır.
- [x] Zıplatma mantarı (`JumpMushroom`): saksıda, 1.45 m (yerden zıplayıp üstüne çıkılır). Üstüne inince ~7 m fırlatır (büyüyünce de aynı yükseklik), şapka yaylanıp ezilir, tok ses + kamera tepmesi. Yanından geçmek fırlatmaz.
- [x] Solmuş mantar (`power` girişi): gri ve sarkık, zıplatmaz. Güç gelince rengi geri akar, yaylanıp kalkar, kıvılcım + ses.
- [x] Devrilen menteşe (`PuzzleHinge`): önce titrer, sonra yerçekimi gibi hızlanarak düşer, yere çarpınca ağır ses + kamera sarsıntısı + küçük sekme, spirit replik söyler.
- [x] Sığınak çözülünce: ışık patlaması, kıvılcım, kamera sarsıntısı.
- [ ] Puzzle sesleri: plaka tık, kapı gürültüsü, vana cırcırı, çözüm melodisi.

## Gold

- [x] Ölen düşman altınlarını patlama gibi saçar (en fazla 8 coin): her coin yay çizerek fırlar, dönerek uçar, yere 2-3 kez sekip oturur.
- [x] 0.35 sn bekler (patlama okunsun), sonra oyuncu 4 m içindeyse yavaş başlayıp hızlanarak oyuncuya "zıplar" (çekiliyor hissi).
- [x] Yerde bekleyen coin yavaşça döner ve hafifçe sallanır (toplanacak şey olduğu belli olsun).
- [x] HUD: sayaç hedef değere hızla sayarak yükselir, her toplamada ikon ve sayı büyüyüp parlar. Gold sadece toplayınca (2.5 sn) ve dükkan önündeyken görünür.
- [x] Ölüm: "Düştün -N gold" yazısı, sayaç kırmızı yanıp sıfıra erir.
- [x] Sığınak çözülünce 50 gold'luk büyük patlama (12 coin).
- [x] Dükkan açılınca zaman tamamen durur, arka plan kararır. Ürünler yukarıdan aşağı liste: solda nadirlik şeridi, ad, altında kısa açıklama; sağda nadirlik, fiyat, "Sende x/y". Satırlar sırayla sağdan kayarak hafif taşmayla gelir.
- [x] Seçili satır sağa çıkar, çerçevesi nadirlik renginde yanar (sıradan beyaz, nadir mavi, efsanevi turuncu). W/S, oklar, fare üstüne gelme ile seçilir; tık ile alınır.
- [x] Satın alma: satır beyaz parlar ve büyüyüp oturur, gold yazısı zıplar, satır "Satıldı" olur.
- [x] Para yetmezse: satır titrer, fiyat kırmızı yanar. Yetecek fiyat altın, yetmeyen soluk görünür.
- [x] Reroll: en alttaki "Rafı yenile" satırı ya da R. Satırlar sırayla dikeyde kapanıp açılarak yeni ürünü gösterir; parası yoksa yenile satırı titrer, maliyeti kırmızı yanar.
- [x] Kapanış: hızlı solma ve hafif küçülme, oyun kaldığı yerden devam eder.
- [ ] Dükkan sesleri: açılış çanı, seçim tık, satın alma kasa sesi, red "bıı".
- [ ] Satın alınan ürünün ikonu HUD'da küçük bir sıra olarak görünsün.
- [x] Coin toplama sesi: art arda (0.4 sn içinde) toplanınca perdesi yükselen "tink" dizisi (placeholder).
- [ ] Coin'de parıltı (sparkle) VFX ve iz.

## Spirit XP ve seviye

- [x] Ölen düşmandan parlak XP küreleri fışkırır, yavaşlar, sonra hızlanarak spirite emilir; her küre spiriti kısa parlatır.
- [x] HUD: can+kalkan çubuğunun altında ince XP çizgisi, level yazısı yok; level atlayınca çizgi parlar. Spiritsizken gri (XP kazanılmaz).
- [x] Seviye atlama: ağır çekim (0.6 sn), kamera geri çekilir, spirit büyük parlar, "Seviye N!" banner'ı; seviye yazısı zıplayıp beyaz parlar.
- [x] Seviye ekranı sakin anı bekler: dükkan açıkken ya da ölüyken açılmaz.
- [x] Ruh takımyıldızı: koyu gece ekranı, arkada titreşen yıldız tozu, ortada ruhun turkuaz çekirdeği. Bu run'da yakılan yıldızlar altın yolla haritada kalır; ekran açılınca yıldız yıldız sırayla yanar. Restart = boş gökyüzü.
- [x] Her seviye yolun ucundan yeni dallar büyür (çizgi uzar, yıldız taşmayla patlar). Dallar ruhtan dışarı bakar, yol spiral gibi büyür, üst üste binmez. Harita sığacak şekilde yumuşakça uzaklaşıp kayar. Renk = tür: yeni skill turkuaz, güçlendirme turuncu, spirit mor.
- [x] Seçili yıldız büyür, halesi nabız gibi atar; alttaki panelde tür, ad, açıklama. A/D, W/S, fare üstüne gelme ile seçilir; E/Space/tık ile yakılır.
- [x] Yakınca yıldız beyaz parlar, halka genişler, kıvılcım saçılır, dalı altına döner, diğer dallar söner; oyun dönünce banner'da adı.
- [x] Slot dolu ve yeni skill seçildiyse Q/R/F kutuları çıkar; değişecek skill kırmızı görünür, Esc ile yıldızlara geri dönülür.
- [ ] Seviye atlama sesi (yükselen akor), küre emilme sesi (pitch artan tık dizisi).
- [ ] XP küresi için gerçek VFX: iz ve spirite çarpınca küçük patlama.
- [ ] Yıldız ikonları ve takımyıldızı arka planı (Ahmet).
- [ ] Takımyıldızı sesleri: dal büyüme tınısı, yakma çanı.

## UI

- [x] Barlar (geçici HUD, `PlayerHUD`): düşüşte anında iner + beyaz flash, arkasında 0.4 sn bekleyip eriyen "hasar izi". Combo'da her vuruş beklemeyi sıfırlar, tek parça okunur.
- [x] Sade HUD: kalkan ve can tek çubuk (kalkan canın üstünde katman, önce mavi erir, sonra kırmızı). Enerji çubuğu kaldırıldı; enerjisi yetmeyen skill ikonu sönük. Çubuklar hep tam opak (doluyken soluklaşma kaldırıldı).
- [x] Ahmet'in HUD çerçevesi (pirinç dişli + iki slot): üst ince slot enerji (mor), alt slot kalkan (turkuaz). Can, kalkanın altında kırmızı katman (kalkan sprite'ının kırmızıya boyanmış kopyası, Ahmet'in çizimi değil). Beyaz Bc sprite'ları hasar izi olarak kullanılıyor. XP ince çizgi çerçevenin altında. Can/kalkan dolgusu çarkın altından başlar, çark üst katmanda (iki katmanlı çerçeve).
- [ ] Ahmet'ten gerçek can dolgusu (şimdilik kırmızıya boyanmış kalkan).
- [x] Düşük can (<%30) barı nabız gibi atar.
- [x] Skill kutuları: cooldown'da karanlık katman yukarıdan küçülür; hazır olunca kutu büyüyüp parlar. Enerji yetmiyorsa tuş harfi soluk.
- [x] Spiritsiz: kalkan ve enerji barı gri, skill kutuları kapalı.
- [ ] Skill cooldown bitince ses.
- [ ] Menü butonlarında hover ölçek ve ses.

## Görsel stil

- [x] Toon shader (`KingdomJam/Toon`): 2 bantlı ışık, gölge tarafı mor-gri ton, küçük sıcak specular, ince pirinç rim. Oyuncu, kılıç ve tüm düşmanlarda. Materyaller `Art/Materials/Toon/` içinde (T_ önekli kopyalar, orijinaller duruyor).
- [x] Kontur (inverted hull): koyu kahve, mesafeyle hafif kalınlaşır, kılıçta yarı kalınlık.
- [x] Elit konturu yalnız dış siluet: gövde stencil 2 yazar, ayrı `ToonSilhouette` materyali (2. materyal slotu) sadece siluetin dışına çizer. Detaylı zırhın iç çizgileri konturlanmaz. Elitte ışık bantları da yumuşatıldı, specular kapalı.
- [x] Elit fark etme tepkisi: zıplama yerine 0.35 sn çömelir, göz ışığı 3.5 katına parlar, ağır doğrulur (düşük perdeli darbe sesi + hafif kamera tepmesi), toplam ~1.15 sn bekler sonra saldırıya geçer. Diğer düşmanlar küçük zıplamayı koruyor.
- [x] Düşman ölümü: 0.08 sn şişme, sonra 0.7 sn turuncu kenarlı dissolve (köz gibi yanarak erir). Eskiden küçülerek kayboluyordu.
- [x] Post-process (`Settings/PP_Steampunk`, sahnede `PostProcess` objesi): bloom (emission parlar), nötr tonemap, sıcak renk filtresi, gölgede soğuk / ışıkta pirinç split toning, kahve vinyet.
- [ ] Level propları (Efe) hâlâ Lit; istenirse toon'a çevrilebilir.
- [ ] Spirit Lit kaldı (parlak top), toon'a gerek görmedim.
- [ ] Sert kenarlı (flat shaded) meshlerde konturda küçük boşluklar olabilir; gerekirse smooth normal bake.

## Kaynaklar

- [Making a game feel juicy with simple effects (itch.io)](https://itch.io/blog/1059831/making-a-game-feel-juicy-with-simple-effects)
- [Godot 4 screen shake and hit stop (DEV)](https://dev.to/saltmire/godot-4-screen-shake-and-hit-stop-in-one-script-11eh)
- [Practical juicing for game devs](https://medium.com/@dvdfu/practical-juicing-for-game-devs-efe9b06c246b)
- [Six ingredients for a dynamic third person camera (Unreal)](https://www.unrealengine.com/tech-blog/six-ingredients-for-a-dynamic-third-person-camera)
- [Third person camera view in games: common problems (Game Developer)](https://www.gamedeveloper.com/design/third-person-camera-view-in-games-a-record-of-the-most-common-problems-in-modern-games-solutions-taken-from-new-and-retro-games)
- [Jump to it: coyote time and jump buffer (Unicopia devlog)](https://squeakypig.itch.io/unicopia/devlog/706637/jump-to-it)
- [How to make a platformer feel good](https://cyborgape78.github.io/Articles/How%20to%20make%20a%20platformer%20feel%20good.html)

## Menüler ve ayarlar
- [x] Ana menü (`Scenes/MainMenu`, build index 0): ortada yandan görünüm manivela. Sağa çek: Play açılır, sola çek: Settings açılır, altta Quit hep açık. Bırakınca 35 derece üstündeyse o tarafa kilitlenir, değilse ortaya yaylanır. Çekerken tık sesleri, uca varınca "land" sesi. Dişliler manivelayla birlikte döner. Lever art (LeverBase, LevelBas-Sheet) kullanılıyor.
- [x] Pause menü (`PauseMenu`, oyun sahnelerinde kendiliğinden oluşur): Esc veya gamepad Start. Zaman durur, oyuncu kontrolleri kapanır, efekt sesleri duraklar (müzik devam eder). Resume / Settings / Restart / Main Menu / Quit. Esc veya B geri / devam.
- [x] Shop veya level-up kapatılırken basılan Esc pause'u açmaz (aynı kare koruması).
- [x] Ayarlar (`GameSettings`, PlayerPrefs ile kalıcı): Master, Music, Effects ses seviyesi; kamera hassasiyeti (x0.2-x3); kamerayı ters çevir (Y); tam ekran.
- [x] Menü kontrolü: W/S veya ok tuşları / d-pad seçer, A/D değeri değiştirir, E/Space/Enter (A) basar. Fare ile üzerine gelip tıklama; slider'ı tutup sürükleme. Her değişimde kısa blip sesi (değere göre tizleşir).
- [x] Pixel art UI: `Art/UI/Menu/Resources/Menu/` içindeki sprite'lar (Slider bar + tutamak, lever, üretilmiş Button / ButtonSelected / SliderFill). Palet: FFF1B0, E8C46A, 9C6B2E, 141826, 252A3B. Görseli değiştirmek için aynı isimle PNG'nin üstüne yaz.
- [x] Ana menüde 3D dişliler: kod ile üretilen dişli mesh'leri, 480x270 render texture ile pikselli çizilir. Birbirine geçen dişliler doğru oranla döner, manivela çekilince hızlanır.
- [x] Pixel font (Kenney, CC0): yazılar Kenney Mini Square, başlıklar Kenney Blocks. `Art/Fonts/Resources/Fonts/`. HUD dahil tüm kod UI'ı.
- [x] Slider dolgusu açık mavi (C8EEFF, 7CC6EA, 3F8AB8): altın çerçeve ve lacivert zeminle kontrast.
- [x] Manivela mouse'u takip eder (±55 derece). 35 dereceyi geçince o taraftaki buton aktifleşir, tıklayınca açılır. Hareket ederken basılı kol sprite'ı (LeverHandleAlt), dururken serbest kol. A/D ile kol kaydırılır, E/Enter açar.
- [x] Müzik hazır: `MusicPlayer` bileşeni (ana menüde ve Blockout_Workshop'ta "Music" objesi). Klip atanınca döngüde çalar, Music ayarına uyar.
- [x] Gerçek müzik klipleri (Efe): menü ve keşif M8 Fantasy Orchestral, savaş M10 Battle Theme A, dükkan M5 Bossa Nova.
- [ ] Menü açılış/kapanış animasyonu.

## Ana level (Main_Room)
- [x] Efe'nin oda modeli (`Art/Level/Room.fbx`) 20x ölçekle: oda 112 x 57 m, masa üstü ~12 m, kitaplık ~46 m. Karakter 2 m, yani gerçek ölçekte ~10 cm.
- [x] `Scenes/Main_Room`: blockout sahnesinin kopyası, blockout geometrisi (Level) kapalı. Ana menü Play bu sahneyi açar.
- [x] Parke zemin düz box collider (tahta arası oluklar karakteri ve NavMesh'i bölmesin). Diğer parçalar mesh collider. Tavanlar gölge düşürmez, oda içi güneşle aydınlanır.
- [x] NavMesh oda için yeniden bake edildi, zemin tek parça.
- [x] Atlas materyalleri: `M_Room_Atlas` (opak) ve `M_Room_Atlas_Transparent` (şişeler, mercek), URP Lit. Albedo + metallic/smoothness maskesi (R metal, A pürüzsüzlük) + emission. Dokular 128 px, point filtre, mip yok (renk hücreleri birbirine karışmasın). FBX materyalleri bunlara remap edildi.
- [ ] Oda içi ışık (mum ışıkları, sıcak ambiyans).
- [ ] Puzzle, sığınak ve rota yerleşimi (blockout'takiler kapalı). Yatak altı ve masa üstü bitti, diğerleri sırada.

### Yatak altı (BedPuzzle)
- [x] Dağınık yol: kitap yığınları, devrik şişeler, kalemler, keseler. Yolun iki yanı dolu, ortası boş, göz yolu okur. Yere saçılmış bozuk paralar ve iki yana sırayla dizilmiş mumlar (sıcak nokta ışık) oyuncuyu içeri çeker.
- [x] Duvarlar dik duran dev kitaplar (~4.5 m, yatak altı 5.1 m): üstünden atlanmaz, arasından geçilmez. 3 renk tonu (`M_Room_Atlas_Red/Blue/Green`) tekrar hissini kırar.
- [x] Puzzle zinciri: doğudaki vana + kitap bloğunu batı plakasına itmek = nook kapısı. Levye iki kanat kapısını ters bağlar, biri açıkken öbürü kapalı. Oyuncu bloğu doğudan hub'a çıkarır, levyeyi çeker, bloğu batıya sürer.
- [x] Kapı lambaları: her girdi için bir lamba, girdi aktifken turuncu yanar. Neyin eksik olduğu kapıya bakınca okunur.
- [x] Levye: kalem kolu, yavaş başlayıp hızlanan savuruş, sonunda tok vuruş + kamera tepmesi + uç lambası parlar. Kol açık kapının tarafını gösterir.
- [x] Kapı: hareket başlarken ses, durunca ağır vuruş. Kapı aralığında oyuncu veya blok varsa kapanmaz (ezmez, kilitlemez).
- [x] Soft-lock yok: blok rayda, sadece başlangıç–plaka çizgisinde kayar (iki yöne de itilir). Doğuda alçak kalem stoperi var (oyuncu atlar). Levye collider'ı koridora taşmıyor, blok takılmaz.
- [x] Ödül: nook açılınca altın + XP patlaması ve ışık parlaması (`SanctuaryLock` artık sığınaksız da ödül verir).
- [x] Nook bir sığınak: bağ kopunca spirit buraya, büyük bir iksir şişesinin üstüne kaçar. Şişeden turkuaz zerreler yükselir. Puzzle'ın asıl amacı spirit'i geri almak, altın ve XP ek ödül.
- [x] Eşyalar birbirinin içine girmez: her eşya yerleştirilirken fiziksel çakışma testi yapılır, çakışan atılır.

### Çalışma masası tutorial (DeskTutorial)
- [x] Oyun çalışma masasının üstünde başlar (spawn ve Checkpoint_1 masada, y 18). Masa kenarında görünmez duvar; kenara gelince spirit "That's a long way down" der.
- [x] Adım adım öğretim (`TutorialStep`): bölgeye girince spirit konuşur, ekranın üstünde tuş ipucu çıkar (klavye + gamepad). Tuşa basınca ya da adımın hedefi olunca (plaka basıldı, kristal yandı) kutu altın rengine döner, "tık" sesi, sonra söner. Sinematik bitmeden hiçbiri çalışmaz.
- [x] Masa dar ve uzun bir koridor, doğudan batıya doğal sıra: hareket, yatık kalemden zıpla, kavanozu plakaya it (ışık küresi uyanır), ışığı takip et + dash, iki yakın dövüş düşmanıyla saldırı/heavy/lock-on, menzilli düşmanla parry + spirit-kalkan, skiller, aynayı al, ışığın geçtiği boş standa koy, çevir, kristal yanar.
- [x] Puzzle zinciri: plaka küreye güç verir (lamba yavaşça yanar). Ayna yokken ışın dev kaleme çarpar (işaret), ayna ilk dokunuşta ışını nişteki kristale kırar.
- [x] Kristal yanınca dev kalem devrilir, küçük masaya köprü olur. Küçük masanın önünde zıplatma mantarı: üstüne atla, seni tutar, yere in.
- [x] Yönlendirme: masa sade (para, mum, fazla kukla yok). Işın hep sıradaki hedefi gösterir, sönük kristal mavi nabız atar, dikilen dev kalem uzaktan görünen işaret.

### Orta masaya tırmanış (TableClimb)
- [x] Masanın batısında yerde: ışık küresi, tek stand, kristal. Tek ayna kitap yığınının tepesinde; yanındaki saksı mantarla zıplayıp alınır.
- [x] Stand 1 dokunuşla çözülür, yanlış açıda ışın duvara gider.
- [x] Kristal yanınca masadaki dev kalem devrilip rampa olur, ucu yere değer (~28° eğim). Yerden masaya yürünür.
- [x] Masa üstünde ödül sığınağı: kristal yanınca altın + XP patlaması, bağ kopunca spirit buraya da kaçabilir.

### Etkileşim seçimi
- [x] E en uygun objeyi seçer: collider'ın en yakın noktasına mesafe x bakış açısı (kamera ya da karakter yönü). Seçili obje küçük farklarla değişmez, titreme yok. Ayna taşınırken E her zaman aynaya gider.

### Ahmet propları
- [x] Ayna, ayna standı, zıplatma mantarı, itilebilir saksı, basınç plakası prefab oldu (`Prefabs/Puzzles`). Plaka masaya gömülü, saksı üstüne kayar.
- [x] Atlas: `T_AtlasAhmet_B` renk, `T_AtlasAhmet_A` metal/pürüzsüzlük maskesi. `M_AtlasAhmet` ve kavanoz camı için `M_AtlasAhmet_Transparent`, FBX materyalleri bunlara remap edildi.
- [x] Zıplatma mantarı saksıda (`P_JumpMushroom`, ~2.5 m). Tutorialda itilen obje kitap bloğu (kavanoz kapalı), saksı ile karışmaz.

### Puzzle'ı gösterme (PuzzleReveal)
- [x] Puzzle bölgesine ilk girişte kısa kamera turu: her adımın objesi tek tek gösterilir (güç, stand, kristal, ödül). Her çekimde spirit ne yapılacağını tek cümleyle söyler. Oyuncu bu sırada durur, Space ile geçilir.
- [x] Kristal yanınca kamera devrilen kalemi gösterir, oyuncu sonucu kaçırmaz.

### Kuklalar
- [x] Knockback yiyen kukla duvardan, kitaptan, masa kenarındaki görünmez duvardan geçmez; çarptığı yüzey boyunca kayar.

### Kitaplık: sulama (BookshelfPuzzle)
- [x] Versatil'in nişi ikinci rafta (8 m), turkuaz parlıyor, yerden görünür. Altında gri, solmuş bir mantar saksısı. Rafın içinden geçen pirinç boru mantarın üstündeki musluğa iner: boru oyuncuya vanaya giden yolu çizer.
- [x] Vana alt rafta, kitaplardan bir odanın içinde; önündeki kitap kapı kapalı, üstünde sönük lamba. Rafın dibindeki kavanozu plakaya itince lamba yanar, kitap rafın içine gömülür.
- [x] Vanayı çevirince musluktan su akar, mantar canlanır. Mantardan ikinci rafa zıplanır; altın nişte bekler.
- [x] Soft-lock yok: kavanoz sadece raf boyunca kayar, iki ucunda alçak durdurucu var (oyuncu atlar, kavanoz geçemez), plaka kilitlenir.
- [x] Muhafızlar: yerde 2 robot, alt rafta örümcek.

### Fıçılar: fanus (BarrelPuzzle)
- [x] Fıçıların önünde dev dik kalem uzaktan görünen işaret. Manivela kapaklı dev cam kavanozun içinde; önünde 3 sönük lamba. Her muhafız ölünce bir lamba yanar, üçü yanınca kavanoz yukarı kalkar.
- [x] Manivela çekilince kalem devrilip fıçının tepesine rampa olur (~33°). Versatil'in nişi fıçının üstünde.

### Masa nişi
- [x] Çalışma masasındaki kristalin yanındaki oyuk da bir sığınak: tutorial'da bağ koparsa Versatil oraya kaçar, kristal yanınca açılır.

### Küçüklük replikleri
- [x] Karakter yeni bir bölgeye ilk girişte küçüklüğünden yakınır (tırmanış, yatak altı, kitaplık, fıçılar; masa, zemin, masa altı ve raf replikleri replik azaltmada silindi). Her biri bir kez, iki büyümeden sonra susar. Başka replik konuşurken bekler.

### Checkpoint (iğne)
- [x] Checkpoint artık yere saplanmış dev toplu iğne (Ahmet), başında sıcak ışık. 6 tane: masa, zemin, masa üstü, yatak önü, kitaplık, fıçılar.

### Hareket düzeltmesi
- [x] Yokuş aşağı inerken (devrilen kalemler) karakter zeminden kopmaz: yerdeyken aşağı küre taraması ile zemine yapışır. Eskiden her karede düşme durumuna geçiyordu.

### Anlatım
- [x] Puzzle çözümü söylenmez: tutorial'daki çözüm cümleleri ve kamera turundaki replikler kaldırıldı, kamera turları sessiz. Tuş ipuçları kaldı.

### Dükkan (RapciFare)
- [x] Dükkanlar artık gerçek tezgah (SM_RapciFare_Tezgah) ve arkasında rapçi fare. Fare RapciFare.blend'den statik mesh olarak export edildi: sigara pozu bake'lendi, rig yok, 1738 üçgen. Blend'deki texture'lar başka bilgisayarda kaldığı için malzemeler düz renk (Blender viewport renkleri). Gerçek texture'lar gelirse değiştirilir.
- [x] Sigara dumanı: korun ucundan particle system ile ince, kıvrılarak yükselen duman (noise ile kıvrım, boyu büyürken solar), 1.5 sn'de bir küçük püf.
- [ ] Farenin nefes idle animasyonu yok (rig yok).

### Fıçı rafı
- [x] Raftaki 6 fıçı ve dişliler gerçek dişli oranlarıyla sürekli dönüyor (BarrelRackSpin). Görsel yeni model, çarpışma odanın eski mesh'inden (aynı şekil), NavMesh değişmedi.

### Ayna
- [x] Ayna modeli yuvarlak mercek (Prop_MirrorLens). Işığı yansıtan collider aynı kaldı, puzzle'lar etkilenmedi. Yerdeyken parlama camda.

### Vana
- [x] Vana modeli (vana.fbx): bakır direk, kırmızı çark. Çark kendi ekseninde döner, kilitlenince dibindeki pirinç dişli altın gibi parlar.

### Checkpoint
- [x] İğneler %40 küçültüldü (yaklaşık 3.2 m), alev başında.

### Düşen kalemler (fizik doğru)
- [x] Kalemler artık yüksek bir yüzeyin kenarında dik durur ve o kenarı menteşe yaparak devrilir. Durma açısı ölçülerek bulundu: bir ucu üst yüzeyde, sivri ucu alt yüzeye değer. Gömülme yok, havada kalma yok.
- [x] Kalemin collider'ı gerçek şekli (convex mesh). Sivri uca görünmez düz rampa eklendi, yerden yürüyerek çıkılır (en dik 45°).
- [x] Fıçı kalemi artık fıçının tepesinde duruyor, manivela ile odaya doğru devriliyor. Kalınlığı %70 (fıçının tepesine sığsın diye). Masa ve köprü kalemleri biraz uzatıldı (uç eğimi yürünebilir olsun).

### Kamera turu dönüşü
- [x] Puzzle kamera turu bitince kontrol hemen geri gelir: dönüş blend'i 0.35 sn (eskiden 2 sn + 0.6 sn kilit).

### Düşman dağılımı
- [x] Supraland mantığı: her bölgede küçük grup, menzilliler yüksek noktada (masa üstü, alt raf), elit tek başına arenada, rampaların dibinde bekçi, checkpoint ve dükkan çevresi boş. Liste: Docs/Puzzles.md.

### Kalem ayarı (elle)
- [x] PuzzleHinge Inspector'ında "Show Fallen / Save Fallen Pose / Cancel" butonları. Show Fallen'a basınca kalem düşmüş haline geçer, Scene view'da W (taşı) / E (döndür) ile ayarlanır, Save ile kaydedilir. Düşmüş hal artık pozisyon da tutar (openPosition).

### Yokuş aşağı animasyon
- [x] Animasyon "yerde mi" kararını artık sadece CharacterController'a bırakmıyor: ayağın 0.6 m altında yürünebilir zemin varsa yürüme animasyonu oynar. Kalem gibi yuvarlak / eğimli yüzeylerde düşme animasyonuna takılma bitti.
- [x] Kalemlerin üst sırtında görünmez düz yürüme şeridi var, yuvarlak gövdeden yana kayma azaldı.

### Tutorial ipucu
- [x] Ekranın üstündeki büyük kutu yerine altta küçük, yarı saydam şerit (19 pt, yazı kadar geniş, solda ince renkli çizgi).

### Spirit pusulası
- [x] İşaret ekranda spirit'in gerçek konumunda duruyor; ekran dışındaysa kenara yapışıp ok ucuyla yönü gösteriyor.
- [x] Mesafe odanın gerçek ölçüsünde (1 birim ≈ 6 cm, `cmPerUnit`): 100 cm altı "cm", üstü "m". 20 cm'den yüksek/alçaksa "above"/"below".

### Merak çengelleri
- [x] Kristaller çözülene kadar kalp atışı gibi nabızla parlıyor, ışığı uzaktan görünüyor.
- [x] Yerdeki ayna 2 sn'de bir yıldız parıltısı veriyor.
- [x] `PuzzleLure`: kapalı nişten sızan nabızlı ışık + yaklaştıkça artan ses (Shimmer / Drip / Knock); çözülünce söner.
- [x] `HintLine`: girişten kapıya giden soluk çizgi, giriş çözülünce altın rengine yanıyor.
- [x] `PuzzleHinge.idleSway`: düşmeyi bekleyen kalem hafifçe sallanıyor.

### Fıçı rafı
- [x] `RackAmbience`: yaklaştıkça yükselen ve açılan dişli sesi (uzakta boğuk, yakında net), üstteki makineden düzenli buhar püfü + tıslama.

### Aletler (kalem yerine)
- [x] Çekiç (çalışma masası), buharlı kazma (orta masa), kürek (fıçı). Yürüme yüzeyi aletin gerçek üst profilini izliyor, kafa çıkıntısından önce yumuşak yokuş var.
- [x] Kürek ağzı fıçıya saplı, sapı duvara yaslı duruyor; devrilirken fıçıdan sıyrılıp odaya düşüyor.
- [x] Puzzle kapılarının yanmamış lambaları kırmızı titriyor.

### Müzik geçişleri
- [x] `MusicPlayer` sahneler arası kalıcı (DontDestroyOnLoad): menüden oyuna geçince müzik kesilmez, yeni sahnenin klibine yumuşak geçer.
- [x] Geçişler equal-power crossfade: keşif ↔ dükkan 3 sn, savaşa giriş 1.5 sn. Geçiş yarıda değişirse çalan parça kesilmez, kaldığı sesten söner.
- [x] Savaş müziği: bir düşman seni fark edince (`EnemyBrain.Engaged`) başlar, son düşman ölünce / vazgeçince 5 sn bekleyip keşife döner.
- [x] Keşif ve dükkan parçası söndüğü yerden devam eder (baştan başlamaz). Savaş her seferinde baştan.
- [x] Döngü dikişi yok: parça bitmeden 2.5 sn önce aynı parça baştan, üst üste binerek başlar (mp3 sonundaki boşluk duyulmaz).
- [x] `MusicZone`: dükkan tezgahlarında 11 birim yarıçap (+4 çıkış payı, sınırda gidip gelmez). Savaş dükkanı ezer.

### Puzzle modelleri (Ahmet)
- [x] Işık küresi (Prop_LightOrb): pirinç halkalı cam küre, iç çekirdek eski M_LightOrb ile parlıyor, cam yarı saydam. Eski direk/küre görünmez, collider'lar aynı.
- [x] Kristal hedef (Prop_CrystalTarget): yarı saydam kabuk içinde çekirdek; nabız/şarj parlaması çekirdekte. Işın collider'ı eski küre, puzzle zorluğu değişmedi.
- [x] Versatil nişi (Prop_VersatilNiche): 5 nişte de kavanoz küçük bir dolabın içinde. Puzzle çözülünce kapı hafif taşarak açılır (`NicheDoor`), tık sesi. Fıçı nişi küreğe değmesin diye 1.4 birim duvara kaydı.
- [x] Yatak altı manivelası da fıçıdaki gibi Prop_Lever (kitap+kalem yer tutucu kapalı). Kol koddan dönüyor, FBX'teki animasyon sabit poz.
- [x] S3 (eski blockout, kapalı): ışık küresi ve kristal hedef Ahmet'in modelleriyle. Ayna hâlâ yer tutucu.

### İtme
- [x] Oyuncu bloğa yaslanınca Push animasyonu (UAL Push_Loop) oynar, bırakınca yürüyüşe döner.
- [x] Push pozunda eller gövdenin 0.73 önüne uzanıyor, kapsül 0.48. Model itme boyunca 0.28 geri kayar (yumuşak), eller kitabın yüzüne değer, içine girmez.
- [x] Blok kayarken arkasında toz çıkar. Sürtünme sesi (pes `step`) 0.3 sn arayla çalar. Ray sonuna gelince tok `impact_heavy`.
- [x] Raylı itme (`Pushable.railEnd` + `bends`): üç itme puzzle'ı da Ahmet'in raylarında. Blok kavisli yolu izler (Catmull-Rom), viraja göre döner. Raylar `RailBuilder` ile Prop_Rail mesh'i yola bükülerek üretilir (Generated/ klasörü), uçlarda Prop_RailStop. Yolu bir şey kapatırsa (kapalı kapı, düşman) blok durur. Rayda Rigidbody kinematic ve eksen kilitsiz (kilit kalırsa kavisli yolda vagon raydan çıkıyordu).
- [x] İtilen her şey artık yüklü maden vagonu (Prop_MineCart, rayla aynı ölçekte). Tekerler yuvarlandıkça döner, yük sallanır.
- [x] Ray hissi: vagon ivmelenerek kalkar, bırakınca yarım saniye süzülür. Her ray ekleminde tık sesi ve küçük zıplama var. Hızla orantılı sallanır. Tampona çarpınca tok ses, kamera sarsıntısı, toz patlaması ve geri sekme.
- [x] Vagon işareti: oyuncu 5 m içindeyken ve vagon durmuşken üstünde altın "PUSH" yazısı ve aşağı bakan elmas zıplar (HUD üstünde, outline'lı). İtince 1.5 sn kaybolur, vagon rayın sonuna varınca hiç çıkmaz (`Pushable.hintRange`).
- [x] Puzzle işaretleri (vagonla aynı stil, ortak `PlayerHUD.ShowHint`, aynı anda birden fazla): vana "TURN" (tam dönüp kilitlenene kadar), kol "PULL", ayna "TURN" / "PICK UP", basınç plakası "STEP ON" / ağır plaka "CART HERE" (basılı değilken). Oyuncu 5 m içindeyken (boyla ölçeklenir) görünür. Etkileşimli olanlar ilk kullanımdan sonra kaybolur, kilitli kol (şartı sağlanmamış) işaret göstermez. Işık hedefinde yok.
- [x] `PressurePlate.heavyOnly`: oyuncu çok hafif. Basınca spirit "bloğu getir" der (15 sn'de bir). Tutorial ve yatak altı plakaları böyle.
- [x] Tutorial: kalemden atlayınca blok tam önünde. Yerde ipucu çizgileri var: bloktan plakaya, plakadan küreye.

### Rampa collider'ları
- [x] Orta masa kazması: kafa yere, sap masaya yaslı. Masa kenarında 5 kitaplık basamak var. Yürüme yüzeyi mesh'e ışın atılarak ölçüldü, 38°'den dik eğim yok.
- [x] Fıçı küreği: sap ucundaki T tutamağa tam oturan tek kutu. Eski taşan eğik parçalar silindi.
- [x] Yatak altı lambaları kapı yüzüne ve duvar dikmelerine gömüldü, artık havada değil. Ödül coin'leri niş tabanında.
- [x] Yokuş iniş: zemin 0.15 sn kaybolsa ya da 1.2 birim altında zemin varsa animasyon "Air"a geçmez. Zemine yapıştırma, zemin kaybından sonraki 0.1 sn de çalışır ve 0.3 birim daha uzağa bakar (rampa eklemlerinde kopmaz).
- [x] Rampa inişinde yürüme animasyonu: zemine yapıştırma hareketi animasyon hızını sıfırlamaz. Hız, yürüme hareketinin kendisinden okunur (`PlayerMotor.Velocity`). Eskiden kalem, çekiç ve kazma rampalarından inerken karakter idle pozunda kayıyordu.

### Kitaplık suyu
- [x] Vana açılınca musluktan su akar (`WaterStream`): 0.4 sn'de musluktan aşağı uzar. İki katman var: iç akış ve soluk dış kılıf. Akış dokusu (`T_WaterStreaks`) aşağı kayar, genişlik hafif titrer.
- [x] Damlalar akış boyunca iner. Su mantar şapkasına değince sıçrama, halka dalga ve ince buhar başlar, kısa bir şıp sesi çalar.
- [ ] Sürekli su sesi (loop) yok, Sfx'te uygun klip yok.

## Anlatım ve replikler
- [x] Replik kuyruğu: bir replik bitince 2.5 sn sessizlik (`lineGap`), konuşurken gelen replik kesmez, sıraya girer (en fazla 3, 30 sn'de bayatlar).
- [x] Savaşta replik yok: bir düşman oyuncuya kilitliyken (`EnemyBrain.Engaged > 0`) gelen replikler savaş bitince söylenir. Sinematik ve tutorial replikleri istisna (araya girer).
- [x] Replikler daha uzun kalır: 3.2 sn + harf başı 0.045 sn (eskiden 1.8 + 0.03).
- [x] Replik azaltma: bölge girişi karakter repliklerinden 4'ü, tutorial'da zıplama ve lock-on replikleri silindi (ipucu yazıları duruyor). Bağ kopma / geri gelme replikleri sadece ilk iki seferde.
- [x] Alchemist'in günlük sayfaları (`StoryNote`, 4 adet: masa, kitaplık, yatak altı, fıçılar): havada dönen, sıcak ışıklı kağıt. E ile okunur, metin karakterin portresiyle diyalog kutusunda çıkar. Okununca ışığı söner, yavaş döner. Hikaye sırası: büyüme iksiri, kavanozdaki ruh, iksir ters çıktı (küçülme + renk solması), "ruhu bul, bağ gerçek boyunu hatırlar".
- [x] İlk büyüme cutscene'i: savaş ve pusu tamamen bitince siyah bantlar gelir, kamera karakterin önüne geçer. Versatil bağın gücünü anlatır, karakter büyür (kamera geri çekilir), karakter şaşırır, Versatil "doğru yoldasın, savaş ve kilitleri aç" der. Sonra kamera oyun açısına kayar. Space / A basılı tutunca atlanır. Bu sırada level kartları bekler.
- [x] Günlük sayfası Ahmet'in modeli (`Prop_JournalPage`, Toon materyalleri: kağıt, koyu kağıt, mürekkep; kağıtlar hafif emission).
- [ ] Günlük sayfası okuma sesi (şimdilik bond sesi).

## Pusu
- [x] Pusu bölgeleri (`Ambush`, 5 tane, `Ambushes` altında): masadan inişte zemin, masa altı, yatak-raf arası, raf-kitaplık arası, fıçılar yolu. Puzzle'lardan ve mevcut düşman gruplarından uzak açık alanlar (navmesh ile otomatik seçildi).
- [x] Tetiklenince: "Ambush!" yazısı, elit şarj sesi, kamera tekmesi, kısa slow-mo. 4-5 düşman oyuncunun etrafında 5.5 m çemberde, 0.18 sn arayla tek tek belirir: kıvılcım + yerden fırlayıp hafif taşarak oturur. Her biri aynı katta ve oyuncuyu görebilen yerde doğar.
- [x] Dalga karışık: her pusuda 1-2 menzilli, en az 1 yakın dövüş, %10 ihtimalle 1 elit (ilk pusuda elit yok), sıra karıştırılır.
- [x] Ritim: her bölge bir kez. Bir pusudan sonra 75 sn başka pusu yok (`globalCooldown`). Sadece spirit bağlıyken, savaş yokken ve sinematik dışında tetiklenir. Pusuda ölürsen kalan pusu düşmanları silinir, bölge yeniden kurulur.
- [x] Final sahnesi (son büyüme): savaş bitince bantlar gelir, kamera alçaktan (yere yakın, yukarı bakan) karakterin etrafında saniyede 28° döner. Versatil konuşur, karakter 2.2x'e büyür, ekran renk patlaması + kıvılcım + FOV tekmesi. Karakter teşekkür eder, Versatil "kavanoza geri dönmem" der (kamera ona bakar). Sonra kamera yükselip odayı tepeden gösterir, ekran hafif kararır ve jenerik yavaşça belirir: "Whole again!", Code: Bozhan, Levels, Props & Music: Efe, UI & Puzzle Props: Ahmet, Enter: restart. Space / A ile konuşmalar atlanır. Final boyunca düşmanlar donuk, hasar yok.

## Son dokunuşlar
- [x] Skill ikonları (Ahmet): Push dalga halkası, Pull ok + şeytan, Lift yükselen yumruk, Barrage yumruk yağmuru, Frenzy kılıç + şimşek. Slotta skill varken çerçevenin içinde ikon; enerji yetmezse gri. Tuş adı kutunun üstünde ve atanmış tuşu gösterir (kontroller sekmesinden değişince HUD da değişir).
- [x] Vanalar önce 1/3 boyuta indi, sonra 1.6 kat büyüdü (~2.5 m). Kitaplık vanası: dikey boru vananın tepesinden başlar, yatay boru da onun üstünden; oda duvarı kitapları kitaplığın gömülü kitaplarına girmesin diye arka uçları x 49.55 e kısaltıldı. Yatak vanası yatak çerçevesine girmesin diye 0.3 m kaydırıldı.
- [x] Işık puzzle'ı çözülünce (aynı puzzle'daki kristal yanınca) aynalar kilitlenir: dönmez, alınmaz, işaret göstermez.
- [x] Ayna taşırken boş yuvaların üstünde "PUT HERE" işareti (25 m'ye kadar).
- [x] Puzzle tanıtım sinematikleri kısaldı: çekim başı 2.2 sn yerine 1.3 sn bekleme, geçiş 1.1 yerine 0.75 sn.
- [x] Dükkanlar 1.5 kat büyük, ücra köşelerde: Shop_1 batı duvarı ile varil yığını arasındaki köşede (-51, -39), Shop_2 doğu duvarı ile kitaplık arasındaki nişte (49.3, 21). Sırtı duvara, yüzü odaya dönük; düşmanlardan 13 m+, pusu ve puzzle alanlarından 20 m+ uzak.
- [x] Level haritası çerçeveli panelde (1180x560, koyu zemin, turkuaz çerçeve, taşan kısım kesilir). Ölçek 0.8'in altına inmez; sığmazsa yeni dallara odaklanır. Sağ tık sürükle / sağ analog ile harita içinde gezilir.
- [x] Ayarlar > Controls: ileri / geri / sol / sağ, zıplama, dash, saldırı, parry, etkileşim, lock-on, skill 1-2 klavye-fare tuşları değiştirilebilir (satıra bas, yeni tuşa bas; Esc iptal). Reset to Defaults. Atamalar PlayerPrefs'e kaydedilir, oyun açılışında yüklenir.
- [x] Büyüme boyları 1.2 / 1.4 / 2.2 yerine 1.5 / 1.8 / 4.5.
- [x] Final sinematiği (yeniden yazıldı): ekran kararır, siyah boş bir sahnede sadece karakter ve ruh görünür (ayrı kamera, sadece onların katmanını çizer, düz siyah arka plan, sıcak ışık). Dünya ve kamera taşınmaz; oyuncu olduğu yerde, çarpışma ve hareket kapalı. Kamera sabit, final boyunu baştan sığdıracak kadar uzakta: karakter küçük başlar, 3 aşamada (her biri 0.5 sn büyüme + bond sesi + ruh parlaması, arada 0.8 sn duraklama) 4.5 kata çıkar ve kadrajı doldurur. Ruh karakterin önünde sağa sola, yukarı aşağı sekiz çizerek uçar. Replikler sırayla döner, ardından jenerik. Eski oda içi final çekimi (orbit, ışınlama, FinalSpot) kaldırıldı.
- [x] Kombat odaklı ilerleme: büyüme eşikleri 12/28/44 yerine 8/18/30. Kill 1 puan (elit 3), puzzle ödülü 5 yerine 3 puan. Sahnede ~25 kill puanı + 5 pusu (~23) = ~48 puan, final için 30 yeter: puzzle çözmeden sadece dövüşle bitirilebilir. 8 puzzle ödülünün toplamı 24 puan; puzzle çözen daha erken büyür. Pusu genel bekleme süresi 75 yerine 45 sn.
- [x] Level-up ekranı arka planı (Ahmet): pirinç çerçeveli koyu yıldız panosu, yıldız haritası panelinin zemini (1000x562, 16:9). Eski turkuaz çerçeve kalktı, panel açılışta yumuşak belirir.

## Puzzle + dövüş ritmi
- [x] Klavyede heavy saldırı yoktu (sadece gamepad sağ tetik). F tuşuna bağlandı (F boştaydı), Ayarlar > Controls'a "Heavy Attack" eklendi.
- [x] Pusu tüyoları: her pusu düşmanlar çıkınca bir mekanik öğretir. Ekranda 4 sn banner (tuş adı atamaya göre), ruh da bir replik söyler (savaşta bile).
  - Ambush_1 (masadan iniş): LOCK ON. Ambush_2 (masa altı): DASH. Ambush_3 (yatak-raf): PARRY. Ambush_4 (raf): HEAVY ATTACK.
  - Ambush_5 (fıçılar): her zaman 1 elit çıkar; banner "ELITE: parry its charge or dash away".
- [x] Puzzle çözülünce pusu: masa üstü kristal puzzle'ı (TableReward) açılınca ödül saçılır, 2.2 sn sonra ruh "Uh oh... opening that woke them up!" der, masa üstündeki açık alanda (2, 12.6, 8) pusu patlar, banner "SKILLS: use your spirit's tricks (Q)". Bu pusu bölgeye girmekle tetiklenmez.
- [x] Muhafızla kilitli puzzle: yatak altı nişi (NookReward) vana + plaka çözülse de yatak bölgesinin 3 düşmanı (Bed_Melee_1, Bed_Melee_2, Bed_Ranged) ölmeden açılmaz. Nişe 16 m yaklaşınca üstünde "DEFEAT THE GUARDS: 3" sayacı, 10 m'de ruh "Those guards keep the nook sealed. Beat them first!" der. Son muhafız ölünce yakındaysan "Seal broken!" banner'ı ve bond sesi.
- [x] Çok dalgalı pusular: dalga bitince 1.2 sn ara, "Wave 2 / 3" banner'ı + ses + kamera vuruşu, sonraki dalga bir düşman fazla. Son dalga bitince "Ambush cleared!" + bond sesi. Tüyo/replik sadece ilk dalgada. Garanti elit son dalgada çıkar. Oyuncu ölürse dalgalar durur, kalan düşmanlar silinir, pusu yeniden kurulur.
  - Dalga sayıları: Ambush_1 ve _2: 1, Ambush_3 ve _4: 2, Ambush_5 (fıçılar): 3, masa üstü puzzle pususu: 2.
- [x] Kazanma süresi uzadı: büyüme eşikleri 8/18/30 yerine 10/24/42. Dövüşten ~82 puan (sahne ~25 + pusular ~57), puzzle'lardan 24; final yine sadece dövüşle, düşmanların yarısı kadarıyla ulaşılabilir.
- [x] Ana masa (TablePuzzle) kenarındaki görünmez duvar (TableBarrier) kapatıldı; masadan atlanabilir. Tutorial masasının duvarı (DeskTutorial/Barrier) duruyor.
- [x] Ruh yanında değilken (sanctuary'de beklerken) pusu çıkmaz: bölge pusuları, puzzle sonrası pusu, sonraki dalgalar ve "woke them up" repliği ruh geri gelene kadar bekler.
- [x] Checkpoint glow: sadece iğnenin kırmızı topu parlar. Alınmamışken kırmızı-turuncu, yavaş nabız; alınınca turkuaz, daha parlak, patlama anında flaş. Alev ışığı da aynı renge döner ve renk kalıcı (başka checkpoint alınsa da turkuaz kalır).
- [x] Pusu sürerken (düşmanlar çıkarken, dalga arası dahil, hepsi ölene kadar) levye, vana ve ayna kullanılamaz; E yerine "Clear the ambush first!" yazar. Elde tutulan ayna bırakılabilir. Basınç plakaları ve itilen bloklar kilitlenmez.
- [x] Revize alet modellerinin yürüme collider'ları düzeltildi: tutorial çekici (DeskTutorial) 24 parça yeni mesh'e göre yeniden yerleşti, sap ucunda 2.4 m taşan parça kalktı. Steam pick (masa rampası) baş ucundaki parça 0.75 m kısaldı. Kürek zaten uyuyordu.
- [x] Ruhsuz hız çizgileri: ruh yokken koşarken gövdenin etrafından arkaya akan ince, soluk beyaz çizgiler (stretched particle, 0.2 sn ömür). Hız arttıkça yoğunlaşır, ruh dönünce söner, oyuncu büyüdükçe ölçeklenir.
- [x] Büyüme boyutları küçüldü: 1.5/1.8 yerine 1.125/1.3 (final 4.5 aynı). Yatağın yan rayının alt kenarı 2.83 m; 1.35 boyunda karakter 3 cm takılıyordu, 1.3 ile her iki boyda yatak altına girilebiliyor.
- [x] Ruh kaçarken muhafızla kilitli puzzle'lara (şu an NookReward) gitmez; ruhsuz dövüşülemediği için en yakın öldürme şartı olmayan sanctuary seçilir. Muhafızlar ölünce o puzzle tekrar aday olur.
