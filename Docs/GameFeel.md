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
- [x] Hasar sesi: kalkan vurulunca camsı "ping", can gidince tok darbe (placeholder).
- [x] Perfect dodge (`PlayerFeedback`): vuruştan ≤0.2 sn önce dash -> 0.7 sn slow-mo (0.25x, yumuşak çıkış), dash iadesi, +15 enerji, beyaz flash, kıvılcım, hafif sarsıntı. O vuruş artık isabet etmez.
- [ ] Perfect dodge sesi; slow-mo süresince karşı saldırıya bonus hasar.
- [x] Düşman saldırı telegraph'ı (`EnemyMeleeAttack`): windup başında turuncu parlama, vuruşa doğru artan ışıma, geriye eğilme, sonra ileri atılma. Windup'ın son %30'unda hedef takibi durur (son anda yana kaçış işe yarar).
- [x] Heavy saldırı düşmanın windup'ını böler.
- [x] Hasar alınca: 70 ms donma, hasara göre sarsıntı, gövde flash (turkuaz = kalkan, kırmızı = can).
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

- [x] Karşı saldırı: başarılı parry sonrası 1.1 sn içinde vurulan ilk yerdeki saldırı 3x hızlı hazırlanır, 2.5x hasar verir, ağır vuruş sayılır (sendeletir, knockback 8), 0.16 sn hitstop ve güçlü kamera vuruşu. Pencere açıkken kılıç izi turuncu yanar.
- [x] Paterni kırma: parry'ye basıldığında 0.45 sn içinde vuracak (ve vuruş alanında olduğun) her yakın dövüş saldırısı anında parry'lenir. Kombo zinciri kesilir, düşman sersemler, karşı saldırı penceresi açılır. Zamanlama artık çok daha affedici.
- [x] Sağ tık (gamepad B): 0.22 sn parry penceresi, 0.45 sn bekleme. Saldırı animasyonu sırasında basılamaz. Sağ tıktaki heavy attack kaldırıldı (heavy yalnız gamepad RT'de).
- [x] Başarılı parry: oyuncu saldırana döner, 0.12 sn donma + 0.45 sn yavaş çekim, kamera tepmesi, +12 enerji. Düşman 0.9-1.2 sn sersemler (geri esner + HitHeavy), kombosu kesilir.
- [x] Örümcek mermisi parry'lenince 1.4x hızla atana geri döner, düşmana 2x hasar + ağır vuruş.
- [x] Animasyon: basınca Sword_Block (hızlı), başarıda kısa Sword_Regular_B karşı savuruş. Kılıç parry'de açılır.
- [x] Efekt unscaled time ile oynar (hitstop ve yavaş çekimde de anlık), tamamı ~0.45 sn. Efekt (`Prefabs/FX_Parry`, Particle System): beyaz-sıcak flaş + nokta ışık, çift pirinç şok halkası, 45 gerilmiş kıvılcım, 8 dönen pirinç/bakır dişli (yerçekimiyle düşer), 12 yükselen buhar bulutu. Dokular kodla üretildi (`Art/FX`).
- [x] Ses (`Sfx/parry.wav`, sentez, 0.55 sn): metal-metal çarpma. Keskin 4 ms tık, 1.1-8.4 kHz parlak çınlama hızlı söner, 22 ms sonra ikinci kısa vuruş (bıçak sekmesi), kısa sürtünme, hafif alt gövde.
- [x] Düşman saldırısında parry ipucu: vuruştan 0.2 sn önce gövde açık sarı-beyaz parlar.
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
- [ ] Gerçek portre çizimleri (4 ifade) ve replik kutusu çerçevesi (Ahmet); spiritin adı (şimdilik "Spirit"). Oyun metinleri İngilizce.
- [x] Açılış sinematiği (`IntroCinematic`): siyahtan açılır, siyah bantlar, karakter spiritsiz (gri dünya) kısa koşup durur; kendi Cinemachine kamerası (el kamerası titremesi, her vuruşta yumuşak geçen ayrı çekim: önden alçak açıyla koşu, spirit gelişinde ikisini birden kadraja alma, dönüşte yan alçak açı, bağdan önce yakın plan; sonunda oyun kamerasına 2 sn blend); spirit uzaktan izle uçup gelir, konuşur, karakterin etrafında hızlanarak yükselen spiral çizer, bağ kurulur (aura parlaması, renkler geri akar, kıvılcım, FOV vuruşu, yükselen akor "bond"), kamera arkaya döner, bantlar çekilir. 4 replik Inspector'dan. Space / Enter / Esc (gamepad A / Start) ile atlanır.
- [ ] Sinematik: karakterin etrafına bakınma animasyonu, spirit gelişinde müzik vurgusu.
- [x] Sinematik açılışı: karakter arenaya doğru yürür (arkadan çekim, dev oda görünür) ve konuşur ("Damn it! I made myself small by mistake..."), en yakın düşmanı omuz üstü çekimde görür ("...Uh-oh."), dönüp doğma noktasına kaçar, spirit sahnesi oynar, bağdan sonra karakter arenaya döner. Düşman AI'ları sinematik boyunca kapalı.
- [x] Sinematik atlama: tek basış atlamaz. Space'e (gamepad A) basınca sağ altta "Hold SPACE to skip" belirir, altındaki ince çizgi 1 sn basılı tutunca dolar ve sinematik biter. Bırakınca çizgi geri boşalır, yazı 2.5 sn sonra söner.
- [x] Replik kutusu konuşmacı destekler (`SpiritDialogue.SayAs`): karakter replikleri sıcak turuncu çerçeve, daha kalın blip, portre ağzı oynamaz.
- [ ] Level gelince: yürüyüş mesafesi, düşman çekimi ve kaçış rotası leveldaki düzene göre revize.
- [x] Spiritsiz ve can %30 altındayken vignette kırmızı kalp atışı gibi atar (iki vuruş, bir dinlenme; can azaldıkça hızlanır). Candan hasar alınca kenarlar kırmızı yanar.
- [ ] Spirite yaklaşınca melodinin sesinin artması.
- [ ] Bağ yenilenince ışık patlaması, renklerin geri gelmesi, tatmin edici ses.
- [x] Perfect dodge kalkanı da biraz doldurur (+8), GDD'deki kurala uygun.
- [x] Spiritsizken ekranın üstünde spirite pusula: yönü gösteren nabız atan elmas ve mesafe (m).

## Ölüm, checkpoint, bitiş

- [x] Ölüm: 0.9 sn slow-mo (0.25), "Düştün" yazısı, siyaha kararma, kısa bekleme, checkpoint'te doğup aydınlanma. Ani kesme yok.
- [x] Ölünce kontroller kapanır; doğunca hız sıfırdan başlar (eski momentum taşınmaz).
- [x] Checkpoint mangalı: geçince alev patlaması, kıvılcım ve "Checkpoint" yazısı; aktif olan titrek yanar, diğerleri sönük.
- [x] Bağ yenilenince o nokta da doğma yeri olur ("Bağ yenilendi" yazısı).
- [x] Bitiş: tüm sığınaklar açılınca slow-mo ve büyük yazı; Enter / Start yeniden başlatır.
- [x] Win condition değişti: sığınaklar artık oyunu bitirmez. Spirit bağlıyken öldürülen düşmanlar karakteri büyütür (varsayılan 6 / 14 / 24 kill'de 1.2x, 1.4x, 2.2x). Her büyümede slow-mo, kamera tekmesi, spirit parlaması, "bond" sesi ve spirit repliği; ölçek 1.2 sn'de yumuşakça artar, ayaklar zemine gömülmez. Son adımda tam boy ve "Whole again!" bitiş yazısı.
- [x] Menzilli düşman artık mekanik örümcek (Spider orange paketi, 3x). Paketin yürüme animasyonu olmadığı için hareket kodla: yürürken seken adımlar ve yalpalama, atış hazırlığında gövde geriye kalkıp titrer, atışta geri teper (SpiderMotion).
- [ ] Örümcek için gerçek yürüme / atış animasyonu (paket animasyonu sadece yerinde dönüyor).
- [x] Yakın dövüşçü artık pirinç renkli kurmalı oyuncak robot (FreeLowPolyRobot, kendi idle/yürüme/koşu/saldırı/darbe animasyonları). Elit düşman bronz tonlu büyük insansı robot (Robot1, humanoid; kendi yürüme ve kol saldırısı, darbe animasyonları Quaternius kütüphanesinden).
- [x] Kılıç katlanır: kapalı başlar; ilk saldırıda veya lock-on'da 0.5 sn'de açılır (bıçak uzar, dişliler döner), 4 sn saldırı ve kilit yoksa kapanır. Giriş sinematiğinde bağ kurulduğu anda açılır.
- [ ] Kılıç açılma / kapanma sesi (mekanik tık + kayma).
- [x] Elit düşman (Enemy_Elite): 1.9x boy (oyuncunun ~1.6 katı; vuruş menzili 2.4-3 m, yarıçap 1-1.5 m), koyu bronz metalik gövde, turuncu iç ışık. 200 can, 32 hasar, daha yavaş ama uzun menzilli vuruş. Hafif vuruşlarla sendelemez, ağır vuruşla kısa sendeler; havaya kaldırılamaz, knockback'in %30'unu alır. 25-40 gold, 40 XP, büyüme için 3 kill sayılır.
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
- [x] Sade HUD: kalkan ve can tek çubuk (kalkan canın üstünde katman, önce mavi erir, sonra kırmızı). Enerji çubuğu kaldırıldı; enerjisi yetmeyen skill ikonu sönük. Can ve kalkan doluyken 3 sn sonra çubuk soluklaşır.
- [x] Ahmet'in HUD çerçevesi (pirinç dişli + iki slot): üst ince slot enerji (mor), alt slot kalkan (turkuaz). Can, kalkanın altında kırmızı katman (kalkan sprite'ının kırmızıya boyanmış kopyası, Ahmet'in çizimi değil). Beyaz Bc sprite'ları hasar izi olarak kullanılıyor. XP ince çizgi çerçevenin altında; sakinken çerçeve de soluklaşır.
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
