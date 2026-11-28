# Cannon DeepSea — Sanat Rehberi

Bu dosya oyunun görsel kurallarıdır. Yeni bir çizim, efekt ya da arayüz parçası eklemeden önce buraya bak; kurala uymayan parça sahnede yabancı durur.

## Üslup (tek cümle)

Temiz konturlu, iki tonlu gölgeli **anime** çizimler; arka planda ve efektlerde küçük bir **Van Gogh girdabı** dokunuşu. Piksel görünüm yok, bulanıklık yok.

## Üç temel kural

1. **Kontur:** Her nesnenin dışında koyu mor-lacivert kontur (`#1A142E`). Kalınlık çizim ölçeğinde yaklaşık 0.035 birim.
2. **Işık sol üstten gelir** (yön ≈ −0.55, 0.83). Gölge tarafı tek bir keskin bantla koyulaşır (yumuşak geçiş yok); ışık tarafına ince, sıcak bir kenar ışığı (`#FFFADB`) düşer.
3. **Takım rengi yalnız küçük işaretlerde:** bayrak, flama, fener, mücevher. Gövdeler doğal malzeme renginde kalır. Takım rengi kodla verilir (`TeamTint`), çizim beyaz üretilir.

## Palet (`Assets/Data/Art/Palet.asset`)

| Ad | Renk | Kullanım |
|---|---|---|
| outline | `#1A142E` | Tüm konturlar |
| shadowTint | `#B2A8DB` | Gölge bandının çarpanı |
| rim | `#FFFADB` | Kenar ışığı |
| teamLeft | `#59C7FF` | Sol takım (oyuncu) |
| teamRight | `#FF736B` | Sağ takım (rakip) |
| woodDark / wood / woodLight | `#6B453D` / `#A36B4C` / `#D19E70` | Batık kale gövdesi |
| brassDark / brass | `#C28033` / `#FAC752` | Lomboz, namlu, perçin |
| metalDark / metal / metalLight | `#385470` / `#5C8FA3` / `#8AC2CC` | Kule, kubbe tabanı |
| coral / coralLight | `#F07080` / `#FFADA3` | Mercan süsleri |
| shell / shellLight / nacre | `#9475B2` / `#B899D6` / `#F0DBF5` | İstiridye kabuğu, sedef |
| pearl | `#FFF7EB` | İnci |
| seaweed / seaweedLight | `#479975` / `#75CC8F` | Yosun |
| stone / stoneLight | `#80809E` / `#ADADCC` | Taş, kaide |
| glassDark | `#1F3357` | Cam ve delik içleri |
| glowCyan / glowWarm | `#9EF2FF` / `#FFDB80` | Kubbe çekirdeği, ışıklar, parıltılar |

Yeni renk gerekirse önce bu tabloya ve palet varlığına eklenir; çizim kodunda rastgele renk yazılmaz.

## Ölçü ve pivot

- **128 piksel = 1 birim.** Tüm çizimler bu yoğunlukta üretilir.
- Yapılar **alt orta** pivotludur (zemine oturur). Dönen ya da nabız atan parçalar (inci, fener, pervane, kubbe çekirdeği) **merkez** pivotludur. Menteşeli parçalar menteşeden döner (üst kabuk, namlu).
- Parça yerleri tek yerde tutulur: `ArtLayout` (`Assets/Scripts/Editor/Art/BuildingArt.cs`). Prefab ile çizim aynı sayıları kullanır.

## Çizim üretimi

Çizimler elle değil, kodla üretilir; aynı kural her parçaya aynı uygulanır.

- Menü: **Cannon DeepSea → Çizimler → Tüm Çizimleri Üret** → `Assets/Sprites/Art/` altına PNG yazar.
- Menü: **Cannon DeepSea → Çizimler → Yapı Simgelerini Üret** → prefabların parçalarından inşa çarkı simgesi ve inşa önizlemesi (`Assets/Sprites/Art/Simgeler/`).
- Menü: **Cannon DeepSea → Çizimler → Siluet ve Önizleme Sayfası Üret** → `Docs/Siluetler.png` ve `Docs/Cizimler.png`.
- Araçlar: `ArtKit` (şekil fonksiyonları + kontur/gölge/kenar ışığı), `BuildingArt` (her yapının çizimi).
- Denizaltı parçaları **beyaz** çizilir, renkleri kostümden gelir (`SubmarineSkin` → `SubmarineSkinView`).

## Efektler: su altı kuralı

Her şey suyun içinde olur; efekt havadaki gibi davranmaz.

- **Yok:** alev, kıvılcım yağmuru, yukarı tüten duman, yerçekimiyle hızla düşen parçalar.
- **Var:** kabarcık (saçılır, yavaşlar, sonra yükselir), bulanık su (kum/çamur bulutu; dağılır, asılı kalır, yavaşça çöker), biyolüminesans zerreler (soğuk mavi-beyaz), şok halkası, kavitasyon (büyüyüp çöken tek büyük kabarcık), soğuk su ışığı.
- **Su direnci:** fırlayan her parçacıkta hız sınırı/sönümleme açık (Limit Velocity), böylece hızla yavaşlar.
- **Sıcaklık ancak kaynağında:** Volkanik Baca'daki sıcak ışık ve koyu mineral bulutu (kara baca) tek istisna; o da yükselir ve suda dağılır.

## Siluet testi

Her yapı simsiyah boyandığında bile tanınmalı (`Docs/Siluetler.png`): kale = gemi gövdesi + direk, çiftlik = yassı kabuk, kule = uzun gövde + namlu, kubbe = kaide üstünde küre, şamandıra = kaide üstünde yüzen top, sandık = alçak kutu ve kemerli kapak, baca = sivri kaya kulesi, denizaltı = oval + kule + pervane. İki yapı aynı siluete düşüyorsa biri değişir.

## Çizim sırası (sorting order)

| Sıra | Ne |
|---|---|
| −100 | Su arka planı |
| −60 / −55 | Uzak kabarcıklar / deniz karı |
| 0 | Zemin |
| 4 | Etki alanı, direk ve bayrak, kubbe parlaması |
| 5–9 | Yapı gövdeleri ve parçaları |
| 9–14 | Denizaltı parçaları |
| 16 | Yakın kabarcıklar (çok seyrek) |
| 20–22 | Patlama ve parıltı efektleri |
| 26 | Üretim yazısı (`+4`) |
| 30–32 | Can çubukları |

## Hareket (animasyon) kuralları

Hiçbir yapı tamamen durmaz; ama hareket küçük ve yavaş olur, oyunun okunmasını bozmaz.

| Bileşen | Nerede | Not |
|---|---|---|
| `IdleSway` | Yosun, bayrak, flama | Açı 3–8°, periyot 1.6–2.6 sn; her yosun farklı periyotta |
| `IdlePulse` | Kale ışıkları, fener, kubbe çekirdeği ve parlaması | Fener keskin yanıp söner (keskinlik 4) |
| `IdleOrbit` | Kubbenin çevresindeki kabarcıklar | Arkadan geçerken küçülür ve arkaya çizilir |
| `PropellerSpin` | Denizaltı pervanesi | Hızla birlikte hızlanır |
| `ProductionFeedback` | Kale ve çiftlik | Parıltı + yükselip sönen `+N` |
| `LauncherFeedback` | Kule | Namlu geri tepmesi, ağız kabarcığı ve parlaması |
| `HitFlash` | Bütün yapılar | Vurulunca kısa beyaz parlama |
| `Upgradable` | Yükseltilebilen yapılar | Seviye yıldızları, kabarcıklı parıltı, kısa büyüme |
| `Buoy` | Şamandıra | Zincir taşa bağlanır; kopan inci zincir boyunca akan ışık olur |
| `TreasureChest` | Hazine Sandığı | Kapak nefes alır gibi aralanır, içinden sıcak ışık sızar |
| `ThermalVent` | Volkanik Baca | Uyarıda çatlaklar yanıp söner, menzil halkası belirir; püskürmede kara bulut, kabarcık ve şok halkası |

Ortam: `Ortam Kabarcıkları` (sahnede) — arazinin arkasında yavaş yükselen kabarcıklar ve aşağı süzülen deniz karı; önde yalnız birkaç sönük kabarcık.

## Yeni yapı eklerken kontrol listesi

1. Paletten renk seç, `BuildingArt` içinde çiz, `ArtLayout`'a parça yerlerini yaz.
2. Takım rengi alacak parçayı beyaz çiz, prefabdaki `TeamTint` listesine ekle.
3. En az bir boşta hareketi olsun (`IdleSway` / `IdlePulse`).
4. `HitFlash.visuals` içine görsel kökünü ekle; can çubuğunu ekleme.
5. Siluet sayfasını yeniden üret ve diğerleriyle karışmadığına bak.
