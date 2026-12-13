# Puzzle listesi

Her puzzle bir sığınak (Versatil'in kaçtığı yer) açar: altın + 5 büyüme puanı. Koordinatlar Main_Room sahnesinde (x, y, z).

## 1. Çalışma masası (tutorial) — DeskTutorial
- **Yer:** Başlangıç masası, y 18, z -40..-52.
- **Çözüm:**
  1. Kalemden atlayınca önündeki yüklü vagonu (10, 18, -45.5) it. Vagon, kitap ve çarkların güneyinden kıvrılan rayda plakaya (5.5, 18, -48.1) kadar yaklaşık 7 birim kayar. Oyuncu tek başına plakaya basamaz (çok hafif). Plaka kilitlenir, ışık küresi (3.2, 20, -41.7) yanar. Işın -X yönünde yuvanın tam ortasından geçer (z -41.73).
  2. Aynayı (2, 18, -46.6) al, yuvaya (-6.5, 19, -41.7) koy.
  3. E ile bir kez çevir (45°), ışık kristale (-6.5, 20, -52.3) yansır. 225° de çalışır.
- **Sonuç:** Kristal yanar.
  - Dev çekiç (-18, 18, -40) devrilip sapı küçük masaya (y 9.6) iner.
  - Masa nişi (2, 18, -52) açılır.
- **Aşağı iniş:** Küçük masadan yere mantara (-30, 0, -34) atlanır.

## 2. Orta masaya tırmanış — TableClimb + TablePuzzle
- **Yer:** Orta masanın batı tarafı, zemin. z -8..-28.
- **Çözüm:**
  1. Mantara (-6, 0, -25) zıpla, kitap yığınına çık.
  2. Aynayı (-13, 6, -23) al, aşağıdaki yuvaya (-20, 1, -28) koy.
  3. Çevir, yerdeki ışık küresinin (-6, 2, -28) ışığını kristale (-20, 0, -8) gönder.
- **Sonuç:** Kristal yanar.
  - Masanın kenarındaki buharlı kazma (-4, 12, -15) devrilip zemine rampa olur.
  - Rampadan masaya (y 12.4) çık. Ödül nişi (8, 12, 14) açılır.

## 3. Yatak altı — BedPuzzle
- **Yer:** Yatağın altı, z 43..52, x -51..-10.
- **Çözüm:**
  1. Manivelayı (-35, 0, 43) çek. Batı ve doğu kitap kapıları (-38 / -22, z 46) açılır.
  2. Vagonu (-16, 0, 46) koridordaki kıvrımlı rayda batıya (kapılarda düz), plakaya (-51, 0, 46) kadar it. Vagon plakada durmalı; plaka kilitlenmez. Oyuncu tek başına basamaz.
  3. Doğu uçtaki vanayı (-10, 0, 52) basılı tutup çevir.
- **Sonuç:** Vana + plaka birlikte → orta kapı (-30, 0, 49) açılır, niş (-30, 0, 51).
- **İpucu:** Orta kapıda iki lamba var: sağdaki vana, soldaki plaka. Girişte spirit anlatır. Bloktan plakaya yerde çizgi var.

## 4. Kitaplık: sulama — BookshelfPuzzle
- **Yer:** Doğu duvarı, kitaplık, x 41..54.
- **Görsel ipucu:** İkinci raftaki (y 8) niş parlıyor, altında solmuş mantar var. Boru mantardan alt raftaki kitap odasına gidiyor.
- **Çözüm:**
  1. Vagonu (43.3, 0, 2.3) raf dibindeki S kıvrımlı rayda plakaya (43.3, 0, -6) it. Rota kitaplıktan 0.45 birim uzakta, vagonun arkasında itmek için 1 birim boşluk var. Kitap kapı rafın içine gömülür.
  2. Alt rafa (y 1.3) zıpla, kitap odasındaki vanayı (48, 1, -12) basılı tutup çevir.
  3. Musluktan su akar, mantar (43, 0, 13) canlanır.
  4. Mantardan zıpla, havada rafa doğru yönlen. İkinci raftaki nişe (48, 8, 13) çık.

## 5. Fıçılar: fanus — BarrelPuzzle
- **Yer:** Güneydoğu köşe, fıçılar, x 26..41, z -27..-53.
- **Görsel ipucu:** Fıçıya saplanmış, duvara yaslı dev kürek. Manivela cam kavanozun içinde, önünde 3 sönük lamba.
- **Çözüm:**
  1. 3 muhafızı öldür: Guard_Melee_A, Guard_Melee_B, Guard_Ranged. Her ölümde bir lamba yanar.
  2. Üçü yanınca kavanoz kalkar. Manivelayı (29, 0, -38) çek.
  3. Fıçıya saplı kürek (36, 11, -46) odaya doğru devrilir, sapı yere (36, 0, -22) değer.
  4. Küreğin sapından yukarı yürü, fıçının tepesindeki nişe (36, 11, -51) çık.

## Düşmanlar (21)

| Bölge | Düşmanlar |
|---|---|
| Çalışma masası | Enemy_Ranged_Tutorial (tutorial) |
| Küçük masa (köprü inişi) | Area_DeskLanding_Melee |
| Batı zemin | Area_TableClimb_Melee (rampa tırmanışını korur), Area_West_Ranged |
| Masa altı | Enemy_Elite (tek başına arena) |
| Masa üstü | Area_TableTop_Melee_1 / _2, Area_TableTop_Ranged (uzak uçta, zemini görür) |
| Masa–kitaplık yolu | Area_Route_Melee |
| Yatak altı | Area_Bed_Melee_1 (manivela önü), Area_Bed_Melee_2 (vana önü), Area_Bed_Ranged (en dipte) |
| Kitaplık | Area_Shelf_Melee_1 (plaka), Area_Shelf_Melee_2 (mantar), Area_Shelf_Ranged (alt rafta) |
| Fıçılar | Guard_Melee_A, Guard_Melee_B, Guard_Ranged (kavanozu açar) |
| Fıçı rafı (kuzey) | Area_Rack_Melee, Area_Rack_Melee_2, Area_Rack_Ranged |

Checkpoint ve dükkan çevreleri boş (güvenli bölge).

## Puzzle'ları editörde düzenleme
- **Bütün puzzle'ı taşımak:** Hierarchy'de puzzle'ın ana objesini (`Puzzles/DeskTutorial`, `BedPuzzle`, `BookshelfPuzzle`) seç ve onu taşı. Parçaları tek tek sürükleme, aralarındaki hizalama bozulur.
- **Rayı değiştirmek:** Arabayı seçince rotası sahnede camgöbeği çizgiyle görünür, yeşil halka rayın bittiği yer (`..._RailEnd`). Arabayı, `..._Bend` noktalarını ya da `..._RailEnd`'i sürükle. Fareyi bırakınca ray modeli kendiliğinden yeniden kurulur ve araba rayın yönüne döner. Olmazsa arabanın Inspector'ündeki **Rebuild Rail** butonuna bas ya da `Tools > KingdomJam > Rebuild All Rails` menüsünü çalıştır.
- **Ray ayarları (arabanın Inspector'ünde):** `Rail Start Extra` / `Rail End Extra` iki uçtaki düz ray uzunluğu, `Rail Scale` ray boyu, `Rail Floor Offset` rayın arabaya göre yüksekliği.
- **Plaka:** `..._RailEnd`'i taşırsan plakayı da aynı noktaya taşı. Araba rayın sonunda durur, plaka orada değilse basılmaz.
- **Işık puzzle'ı:** Işık kaynağını (`LightOrb`) seçince ışının yolu sahnede sarı çizgiyle görünür. Aynalardan seker, hedefe (kristal) değerse yeşil halka çıkar. Yuvayı ya da kristali taşıdıktan sonra sarı çizgi yeşil halkayla bitene kadar düzelt. Ayna yuvaya oturunca ışını yansıtır, bunu denemek için aynayı geçici olarak yuvanın üstüne koy.
- Masa tutorial'ında `Enemy_Melee_Tutorial_1/2` kuklaların yerinde durur, `aggroRange` 6 (itme puzzle'ı sırasında saldırmasınlar diye).
