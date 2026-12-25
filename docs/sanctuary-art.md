# 暁鐘の神殿の背景と魔物

[出撃条件と報酬](sanctuary.md) ・ [戦闘画面](sanctuary/SolarDragon.png) ・ [図鑑](sanctuary/book.png)

組み込みの画像生成ツールで背景を1枚、通常敵の透過PNGを5枚、討伐対象の透過PNGを1枚作成した。通常のシートは横4列、上下に別の2種を配置している。各行の左から待機、予備動作、攻撃、被弾。獅子は2列で上段から同じ順を使う。切り出し位置と大きさは [MonsterArt.cs](../Assets/Farland/Presentation/Combat/MonsterArt.cs) で指定する。

## 神殿の大鐘

[DawnTemple.png](../Assets/Farland/Presentation/Resources/Art/DawnTemple.png) を [DawnTemple.asset](../Assets/Farland/Presentation/Resources/Fields/DawnTemple.asset) に設定した。画像の上から77%の高さをキャラクターの足元に合わせ、石床を戦闘用の床に投影する。戦闘中の曲はソルヴェインの街で使う [SolarMeridian](../Assets/Farland/Presentation/Resources/SolarMeridian.wav)。

```text
Use case: stylized-concept. Single wide 2:1 landscape panorama. A spectacular original HD-2D pixel art side-view JRPG battle backdrop for the Hall of the Dawn Bell, an ancient mountain sanctuary at sunrise. Interior of an enormous open-sided Romanesque fantasy temple above the clouds. Sumptuous high-end handcrafted game art built of crisp, clearly visible fine pixel clusters, delicate stepped color ramps, glorious early-morning atmosphere. Stage elevation straight on for a side-on duel. The main subject hangs EXACTLY midway across the image in the upper third: one huge ornate antique dark bronze bell edged in glinting gold, with a sunburst motif and clapper, suspended by massive paired chains beneath a tall carved stone arch. Sunrise rays and luminous peach-white clouds behind it. To each side, a row of recessed ivory columns with old gold capitals, long deep crimson and gold split banners, a few hanging vines and small clusters of votive candles, backlit by the morning. A distant jagged blue mountain range and clouds visible through the arched openings. Muted turquoise-blue and purple stone shadows, luminous warm amber light, red accents, rich depth and grandeur. Keep the bell, arch tops, railing, elevations, stairs and pillars all in the upper half. No people, no monsters, no decorations on the floor.
CRITICAL composition: the whole band from 52% to 79% DOWN from the top is a broad dry flat EMPTY horizontal floor of warm pale-gold limestone paving slabs extending left edge to right edge, moderately illuminated, long shadows and sparse thin gold inlay lines on level flagstones running horizontally, absolutely nothing sticking up in this band. The feet of two fighters added later will stand at 63% from the top. NO steps, water, pedestals, obstacles, pits, columns, doors, rails, candles or rubble in this clear open band. No vertical or receding aisle. Very bottom 20% darker cool shadowed foreground with broken stones and sparse glowing candle clusters at extreme lower corners. No characters, figures, writing, logo, UI, borders or frame. This image is the complete environment. Do not include sprites or silhouettes.
```

## 通常10種

5枚に共通の指示に、シート別の指示を続けて生成した。

```text
Use case: stylized-concept. Asset type: polished original HD-2D fantasy JRPG pixel sprite animation ATLAS. A wide PNG on an absolutely transparent canvas, aspect ratio exactly 2:1. Precise invisible grid with FOUR equal square columns and TWO equal rows, EXACTLY EIGHT separate sprites, one centered in each square, each drawn at 78 percent of its own cell size with a large transparent gap all around. Centers x=12.5%,37.5%,62.5%,87.5% and centers y=25%,75%. No part of any figure goes off the canvas or into another cell. Keep generous blank padding at edges and in the middle gutters. Real alpha transparency between the characters. NO shadow, background, scenery, floor, borders, labels, lettering, text, UI or effects outside the body. Entire silhouettes, feet, weapons, wings, ears and tails visible in their own cell. Characters never touch.
Style: exquisite hand-pixeled fantasy RPG boss art with crisp intentional chunky pixel clusters, single dark blue-brown outline, gorgeous strong colored highlights from upper left and violet shadow ramps, high contrast readable silhouettes. Approximately 96 virtual pixels per creature. A mysterious mountain bell sanctuary at dawn is the setting, DO NOT draw it. Side view, hint of 3/4, EVERY sprite FACING THE LEFT SIDE OF THE IMAGE. Two species. Each row shows four hand-drawn animation frames of THE SAME individual, identical colors, design, same scale and number of limbs across all four columns. The four columns in order: a resting ready stance, alternate idle anticipation, dynamic forward attack to the LEFT, and eyes-closed flinching recoiling backwards after being hit.
```

### 残照の亡霊と暁の衛兵

[MonstersVigil.png](../Assets/Farland/Presentation/Resources/Art/MonstersVigil.png)

```text
TOP ROW: A melancholy sunset wraith monster wearing an ornate brass filigree crescent crown with a hollow black shadow face and two tiny bright golden eyes. Two long sleeves and a flowing tattered wine-red to amethyst robe, lower half tapers into curls of coral flame instead of legs. Tiny gold censer clasp at chest. Hovers with hands low, hovers higher with one hand raised, swoops to left with spectral fingers outstretched, recoils with eyes shut and sleeves crossed.
BOTTOM ROW: A sturdy armored sanctuary sentry, no visible face except teal glowing eyes in the dark slit of his gold-crested closed ivory helmet. Tall curved red plume, red scarf, ivory white and gold segmented plate armor over deep navy and heavy golden boots. Holds a large white octagonal shield with a gold sun motif and a short steel sword. Guards at rest, raises shield, rushes toward left thrusting the sword, recoils with shield protecting face.
```

### 蒼刃の聖騎士と首なしの槍騎兵

[MonstersOath.png](../Assets/Farland/Presentation/Resources/Art/MonstersOath.png)

```text
TOP ROW: A haunted spectral knight in ornate midnight-teal silver edged plate with a broken crown fused to the helmet, a single bright blue light in the visor and short tattered icy mint spectral cape. A thick bright frosty cyan broadsword wielded with both gauntlets. Stands sword low, prepares raising blade, slashes toward left leaning forward, buckles back gripping sword.
BOTTOM ROW: A fearsome HEADLESS horseman, a very compact armored dark gray horse with four hooves, flowing red mane, black plum plate barding, red eyes and gold bridle, bearing a rider in blackened purple plate whose helmet and head are completely absent, just an eerie small tuft of green foxfire in the hollow open neck. Tattered magenta cape, short black lance. Tense at rest, horse raising a front foot, charge galloping to the left lance aiming forward, horse rearing back in pain.
```

### 鈴羽グリフォンと蝕の祭司

[MonstersChoir.png](../Assets/Farland/Presentation/Resources/Art/MonstersChoir.png)

```text
TOP ROW: An elegant and fierce heraldic golden griffin, a white feathered eagle head, angry dark eyes, hooked orange beak, ochre lion body, dark tufted tail curling upward, two folded bronze wings with crimson feather tips, gold neck ring hung with a single small church bell. Stands tall on four legs, crouches with wings up, pounces to left with extended golden front talons, recoils with eyes closed and wings low.
BOTTOM ROW: A sinister dark temple high priest. A tall purple and antique gold mitre conceals a shadow face except for a pair of shining magenta eyes. Heavy black-violet priestly robes with embroidered gold hem and crimson sash, carries an ornate short crozier with a dark amethyst sun disc head. Standing at rest, holding the crozier high, bends forward casting at the left with staff outstretched, recoils bent backward around the staff.
```

### 劫火の魔人と青銅冠の巨像

[MonstersRelic.png](../Assets/Farland/Presentation/Resources/Art/MonstersRelic.png)

```text
TOP ROW: A burly horned infernal beast demon, charcoal skin with scarlet cracks of glowing lava, a blazing orange swept-back mane, two sturdy curved dark garnet ram horns, golden eyes, fanged snout, compact bat wings, two thick legs with cloven hooves and two massive clawed hands with fiery knuckles. Crouched idle, draws a fist back, punches with one huge fiery fist to the left, staggers back grimacing.
BOTTOM ROW: A massive animated pale stone idol of a bearded ancient king, carved geometric ancient limestone with an oxidized turquoise copper crown, sun disc breastplate, short sturdy block legs, massive articulated blocky hands with copper cuffs. Sage moss on shoulder, golden light glows from eyes and cracks. Arms hanging down, lifts one huge fist, strikes far forward toward the left, reels back with cracks aglow.
```

### 霜華の女王と暁光竜

[MonstersZenith.png](../Assets/Farland/Presentation/Resources/Art/MonstersZenith.png)

```text
TOP ROW: A regal adult winter queen sorceress with long pale blue hair swept back, a tall ice crystal crown, stern pale face, elegant fully covered floor-length midnight blue gown, silvery blue fur mantle with spiky ice epaulets, sparkling turquoise crystal ice scepter. No wings. Resting left facing stance, raising hand, casting left with arm and scepter extended and hair flowing back, recoils with eyes closed clutching her scepter.
BOTTOM ROW: A majestic white and warm-gold celestial dragon with four strong paws, ivory scales, golden armored breast and horns, a ruby between two graceful swept-back golden horns, sharp amber eyes, large folded feathered white wings with gold tips, sinuous neck and an upcurved tail. Standing alert, crouching wings up, lunging left with open fanged jaws, recoiling eyes shut curling neck back. No breath effects.
```

## 鎮鐘の獅子

[MonstersBellLion.png](../Assets/Farland/Presentation/Resources/Art/MonstersBellLion.png)

```text
Use case: stylized-concept. Asset type: original polished HD-2D Japanese fantasy RPG giant monster boss sprite sheet. A SQUARE alpha transparent PNG on an invisible two-by-two grid (2 columns and 2 rows) with exactly FOUR drawings of the SAME enormous animal in four poses, all facing the LEFT SIDE of the canvas in side view. Each full creature is centered in one quadrant (at 25%,25%; 75%,25%; 25%,75%; 75%,75%), fills only 85% of its own square with a generous fully transparent margin on all sides. Completely isolated, no touching and absolutely no clipping. Feet and tail tips inside frame. No floor, shadows, ground, labels, text, boxes, lines, backdrop or decorative effects. Real transparency.
Subject is the fearsome Guardian Lion of the Dawn Bell, a powerful mythical mountain sanctuary guardian creature on four huge paws. A massive sun lion of dark indigo blue fur with a great sweeping flame-red mane with gold tips framing its fierce face, white saber fangs, intense eyes of molten yellow, white muzzle, gold vambraces on front legs, a huge bronze temple bell hanging from a thick red braided rope collar around its neck, and a long curving tufted lion tail. A majestic animated guardian beast with a distinct compact silhouette. Crisp and very deliberate hand-placed pixel clusters, dark blue-brown outline, vivid gold highlights from upper left, violet shadows. High-contrast pixel painting of 110 virtual pixels per creature.
The SAME guardian lion in all four poses with exactly the same markings, numbers of legs and proportions. TOP LEFT: standing proud in guard stance, glaring to left. TOP RIGHT: crouching low showing teeth before pounce. BOTTOM LEFT: lunging forward to left with extended front claws and mouth wide open in a roar. BOTTOM RIGHT: recoiling, rocked back on haunches after taking damage with eyes tightly closed. No detached effects. Face left every time.
```

攻撃時の前足と被弾時の尾が端にかかったため、生成したシートを指定して余白を調整した。

```text
Use case: precise-object-edit. Same transparent square sprite atlas and same guardian lion in the exact same four individual poses. Preserve original design, art, colors, proportions, number of paws and pixel detail. Fix the margins. Make every single lion 15 percent SMALLER and center each inside its own quadrant, give all four lions a generous clear transparent margin on ALL four sides (at least 35 pixels on this 1254px image). Restore the few cropped pixels on the front paw of the bottom left leaping pose, and the tip of the tail of the bottom right hurt pose. Fit entire snarling lion and all paws and tails well INSIDE the canvas and its own quadrant. Leave empty transparent area around each on all sides. Nothing touching the edges, no cropped body parts, no background, no shadows, no other changes.
```
