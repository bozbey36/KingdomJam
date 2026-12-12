# Animasyonlar

Kaynak: Quaternius Universal Animation Library 1 + 2, Standard (bedava), CC0.
- https://quaternius.itch.io/universal-animation-library
- https://quaternius.itch.io/universal-animation-library-2
- Klipleri izlemek için: https://quaternius.com/animviewer.html

Projede: `Assets/_Project/ThirdParty/Quaternius/` (UAL1_Standard.fbx, UAL2_Standard.fbx, Mannequin_F.fbx).
Import: Humanoid, Bake Axis Conversion açık, `_Loop` ile biten klipler döngülü. Root motion'sız sürüm (hareketi PlayerMotor yapıyor).
İki paket aynı iskelet; her humanoid karaktere retarget edilebilir.

## İhtiyaç → klip

| İhtiyaç | Klip | Durum |
|---|---|---|
| Bekleme | Idle_Loop, Sword_Idle | Var |
| Yürüme / spiritli koşu (6 m/s) | Walk_Loop, Jog_Fwd_Loop | Var |
| Spiritsiz koşu (9 m/s) | Sprint_Loop | Var |
| Zıplama | Jump_Start, Jump_Loop, Jump_Land | Var |
| Çift zıplama / duvar zıplama | NinjaJump_Start, NinjaJump_Idle_Loop, NinjaJump_Land | Var (uyarlama) |
| Kenara tırmanma | ClimbUp_1m | Var |
| Dash / perfect dodge | Roll, Sword_Dash | Var |
| Hafif combo (3 vuruş) | Sword_Regular_A, _A_Rec, _B, _B_Rec, _C | Var, birebir |
| Ağır saldırı | Sword_Attack; Sword_Heavy_Combo'dan kesilebilir | Kısmen |
| Havada 2 saldırı | Sword_Regular_A / B (havada oynatılır) | Uyarlama |
| Slam | Sword_Heavy_Combo son vuruşu + NinjaJump_Land | Uyarlama |
| İtme / Çekme skilli | Spell_Simple_Enter, Spell_Simple_Shoot, Spell_Simple_Exit | Uyarlama |
| Yükseltme cast'i | OverhandThrow / Spell_Simple_Shoot | Uyarlama |
| Kasırga dönüşü | — | Yok: gövde kodla döndürülecek ya da elle yapılacak |
| Hiddet başlangıcı | Spell_Simple_Enter | Uyarlama |
| Kalkan kırılması / bağ kopması | Idle_Shield_Break | Var |
| Hasar alma | Hit_Chest, Hit_Head, Hit_Knockback | Var |
| Ölüm | Death01 | Var |
| Etkileşim (vana, sandık, dükkan) | Interact, Chest_Open, PickUp_Table | Var |
| Blok itme (puzzle) | Push_Loop | Var |
| Düşman yakın dövüşçü: bekleme, yürüme, saldırı | Zombie_Idle_Loop, Zombie_Walk_Fwd_Loop, Zombie_Scratch | Var |
| Düşman menzilli: atış | Spell_Simple_Shoot, OverhandThrow | Var |
| Düşman havaya kalkma / havada asılı | Hit_Knockback (kısmen) | Eksik: elle yapılacak |
| Düşman slam sonrası kalkma | LayToIdle | Var |

## Eksik kalanlar (elle ya da başka paket)
- Kasırga dönüşü (gövde)
- Düşmanın havada asılı kalma pozu
- Özel slam ve Yükseltme cast'i (şimdilik uyarlama)

## Kurulum (manken, 2026-12-12)
- Menü: **KingdomJam/Animation/Build Controllers + Rig Mannequins** (`Assets/_Project/Editor/AnimationSetup.cs`). Açık sahnedeki Player'a ve iki düşman prefab'ına Quaternius mankenini takar, controller'ları `Assets/_Project/Animations/` altında kurar. Tekrar çalıştırılabilir; controller'lar yerinde yenilenir, sahne bağlantıları kopmaz.
- Controller'da geçiş oku yok. `PlayerAnimator` / `EnemyAnimator` durumları isimle cross-fade eder. Zamanlamayı oyun kodu belirler; klip, saldırının süresine sığacak şekilde hızlandırılır (`PlaySpeed` parametresi).
- Oyuncu durumları: Move (Idle/Walk/Jog/Sprint, hıza göre blend), Jump, Air, AirJump, Land, Roll, Light1-4, Heavy, Air1, Air2, Slam, Hit, Death, Cast. Saldırı → klip eşleşmesi `PlayerAnimator.StateClip` içinde.
- Düşman durumları: Move, Attack, Hit, HitHeavy, Air, GetUp. Yakın dövüşçü zombi setini, menzilli büyü setini kullanır.
- Kılıç (WeaponPivot) sağ ele bağlı; eski kod tabanlı kılıç savurma kapalı (`PlayerCombat.DriveWeaponPose`).
- Gerçek model gelince: modeli Humanoid import et, `AnimationSetup` içindeki `Ual1` yerine o modeli ver ve menüyü yeniden çalıştır.
- Klip import: tüm kliplerde Root Transform Rotation / Y / XZ "Bake Into Pose" açık (root motion kullanılmıyor; kapalıyken kalça sabitlenip ayak kayıyordu).
- Yürüme/koşma klipleri oyun hızlarına göre hızlandırılıyor (`AnimationSetup.NaturalSpeed`): oyuncu jog 6 m/s'de 1.7x, sprint 9 m/s'de 1.9x. Ayak kayması görürsen bu tabloyu ayarla, menüyü yeniden çalıştır.
- Bilinen sınırlar: Light3 klibi (Sword_Regular_C) uzun, 3 kat hıza sığmayıp kesiliyor. Menzilli düşman geri kaçarken ileri yürüme klibi oynar. Düşman ölümü animasyonsuz; eski "şişip sönme" duruyor.

## Oyuncu modeli: Robida aeronaut (2026-12-12)
- Kaynak: `robida-aeronaut.zip` (Sketchfab, lisans kontrol edilmedi). Rigsiz ve pozlu geldi. Ayakta duran figür (Fireman.009) Blender'da script ile rig'lendi.
- Dosyalar: `Assets/_Project/ThirdParty/RobidaAeronaut/Aeronaut_Rigged.fbx` + `M_Aeronaut.mat`. Blender kaynağı ve scriptler `ArtSource/RobidaAeronaut/` (Assets dışında).
- Rig: 19 kemik (Unity Humanoid isimleri), ağırlıklar kemiğe olan mesafeye göre (heat weights bu köşeli mesh'te başarısız oldu). Kol vertex'leri sadece kendi kol zincirinden ağırlık alır, komşularının çoğu koldaysa gövdeden kola geçer, dirsek ve bilek iki tur yumuşatılır (önkol göğsün önünden geçtiği için manşet vertex'leri Chest'e yapışıp zıplarken kolu yırtıyordu). Kollar ve bacaklar düzeltilip T-poz rest pose yapıldı. Boy 1.97 m.
- Yeniden üretmek için: `ArtSource/RobidaAeronaut/joints.py` eklem yerlerini düzelt, `rig.py`'yi Blender'da çalıştır (komut satırı başta yazılı argümanlarla), FBX'i değiştir, menüyü yeniden çalıştır.
- Bilinen kusurlar: sol dirseğin iç kıvrımı kol tam açılınca hafif gerilir (mesh bükük dirsekle modellenmiş). Parmak, ayak parmağı kemiği yok. Düşmanlar hâlâ manken.
