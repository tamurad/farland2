# 蒼晶の坑道と酒場の画像素材

[攻略と出現する魔物](mine.md) ・ [草原の原画](grassland-art.md) ・ [案内役と国王](world-art.md#三国の国王)

組み込みの画像生成ツールで作成した背景2枚と透過PNGの魔物6枚です。画像の読込先は [FieldStage.cs](../Assets/Farland/Presentation/FieldStage.cs)、[MonsterArt.cs](../Assets/Farland/Presentation/Combat/MonsterArt.cs)、[TownTavern.cs](../Assets/Farland/Presentation/TownTavern.cs) です。

## 蒼晶の坑道　[CrystalMine.png](../Assets/Farland/Presentation/Resources/Art/CrystalMine.png)

[<img src="../Assets/Farland/Presentation/Resources/Art/CrystalMine.png" alt="蒼い水晶と坑道" width="640">](../Assets/Farland/Presentation/Resources/Art/CrystalMine.png)

```text
Use case: stylized-concept. A single magnificent environment panorama for the battle backdrop in an original HD-2D Japanese fantasy RPG. Very wide landscape 2:1 aspect ratio. A luminous sapphire mine deep underground with an ancient subterranean lake and ruined workings, see far into the distance. Hand-crafted premium 16-bit pixel art with refined, visibly pixelated clusters, delicate atmospheric perspective, gold bloom and reflected light. Side elevation, like a layered theater set for a side-view duel. NO players, humans, animals, monsters, weapons, lettering, text, speech bubbles, UI, frames, map or logo. 
In the TOP half: midnight indigo vaulted cavern, tapering stalactites high above, dim turquoise subterranean waterfalls descending into a jewel-blue lagoon, a deep chasm spanned by a high weathered timber trestle with an abandoned cart silhouetted at far left, tiny pairs of amber miners' lanterns. Large recognizable clusters of glowing faceted cyan and sapphire crystals project from slate rock strata on left and right. At the center, a distant monumental ribbed stone arch and a profusion of drifting blue starlike flecks, with silvery light filtering from a fissure overhead. Rich layers of depth. Varied landmarks at all horizontal positions. Warm pools of amber, teal rimlighting, violet occlusion. The lake and all architecture stop by 50 percent from top.
CRITICAL composition: the entire center-lower band y=53% to 76% from top is a flat, bright, open and dry strip of level warm-grey flagstone ground, an old smooth stone causeway going horizontally all the way from the LEFT edge to the RIGHT edge. Broad and almost empty, moderately illuminated with softly mottled cyan light and flecks of golden light. Characters will be placed later with feet at y=63% at any horizontal location. Do not place any lanterns, water, obstacles, tracks, cliffs, gems or beams in this horizontal strip. No vertical or receding path. The BOTTOM 22% drops away into dark foreground rocks, tiny glints of ore, small blue cut gemstones and a few luminous fungi, an old rail and two warm lanterns near the edges, framing the lighter path. A captivating place, adventurous and mysterious yet clearly legible. No tiling, no vignetting, no photograph.
```

## 酒場　[HuntTavern.png](../Assets/Farland/Presentation/Resources/Art/HuntTavern.png)

[<img src="../Assets/Farland/Presentation/Resources/Art/HuntTavern.png" alt="討伐依頼を受けられる酒場" width="580">](../Assets/Farland/Presentation/Resources/Art/HuntTavern.png)

```text
Use case: stylized-concept. Beautiful original pixel art interior scene for an HD-2D Japanese fantasy RPG, wide banner with 2:1 aspect ratio. Deep evening in an idyllic medieval adventurers' tavern. Painterly crisp intentional fine pixel clusters similar to high-budget JRPG background art. No visible text, logos, letters, symbols, people, animals, UI, lettering, or characters at all. The setting is the cosy headquarters where one takes monster hunting quests. Amber candlelight, deep warm walnut and honey woodwork, small brass and copper details, wall fitted with rows of glinting glass bottles of green and azure, crossed steel swords above the hearth on the far left, a large cork mission board with a few little yellowed parchment pages with wax seals pinned to it on the far right, no writing. A silver tankard with golden froth on polished wooden bar in the foreground by the far right, brass lantern on the far left. An arched stone window in the center opens onto an indigo sky with a cluster of distant city lights and blue snowy peaks. Warm lamplight from above, cold rim from outside. Dramatic lighting with atmospheric depth, fantasy colors, quiet, welcoming and nostalgic. All key details around the horizontal midline. This is the finished scene, not an object on a background.
```

## 通常の魔物

1枚につき上下2種、各4姿勢です。全5枚の生成時に共通した指示と、各シートに追記した内容を掲載します。

```text
Use case: stylized-concept. Asset type: high quality fantasy RPG pixel sprite animation ATLAS. Draw a wide transparent PNG, aspect ratio exactly 2:1. Layout is a precise invisible grid with FOUR equal square columns and TWO equal rows. Draw EXACTLY 8 sprites, one centered in each square, with a large transparent gap around each one on all sides. Centers x=12.5%,37.5%,62.5%,87.5%, centers y=25%,75%. No clipping. No ground, no shadow, no scenery, no floor, no borders, no labels or text, no effects outside the body. Real alpha transparency between all the characters. Entire silhouettes, feet, wings, ears, tails stay inside their own cell; characters never touch.
Style: beautiful original HD-2D fantasy JRPG monster pixel art. Crisp intentional chunky pixel clusters, dark blue-brown outline 1 virtual pixel, gorgeous colored highlights from upper left and violet shadow ramps. Readable bold silhouettes like a polished pixel painting, approximately 96 virtual pixels per creature. Charm with a little fierceness. An underground blue crystal mine adventure is the context but DO NOT draw any background. Side view, small amount of 3/4, ALL FACING THE LEFT SIDE OF THE IMAGE. These are two species. Each row shows four hand-drawn animation poses of THE SAME individual, same scale, design, colors, number of legs, consistent proportions and markings across each row. Each pose is a complete individual drawing. The four columns in order are: resting ready stance, alternate idle/anticipation pose, dynamic forward attack to the LEFT, and an eyes-closed flinch knocked back after being hit.
```

### 灯羽蛾と黄鉄ヤドカリ　[MonstersVein.png](../Assets/Farland/Presentation/Resources/Art/MonstersVein.png)

```text
TOP ROW: A broad winged LANTERN MOTH monster with soft fluffy midnight purple collar, dark plum body, a glowing warm orange teardrop lantern abdomen, twin thin upward antennae, large beautiful red and orange wings with yellow crescent markings and charcoal tips, luminous pearl eyes. Faces and dives to the left. Wings high, wings low, wings swept back in swooping attack, wings crumpled with eyes pinched shut.
BOTTOM ROW: A squat tough hermit crab monster, chunky vermilion pincers and small copper crab legs, menacing pale blue eyes, its large heavy spiral shell is an angular iron-grey boulder studded with shiny metallic golden pyrite cubes. Waiting both pincers down, coiled with one claw raised, lunging left with pincer held open, and recoiling tucked up and eyes closed. All views facing left.
```

### 坑道ゴブリンと雷爪の山猫　[MonstersFlint.png](../Assets/Farland/Presentation/Resources/Art/MonstersFlint.png)

```text
TOP ROW: a short fierce moss-green goblin ore miner, pointed ears, tiny tusks, mustard scarf, scuffed miner helmet with glowing small candle on top, brown leather overalls and sturdy dark boots, wielding one iron pickaxe in both hands. Faces left. Idle with pickaxe down, bent knees pickaxe raised slightly ready, swinging pickaxe forcefully down towards the left, and recoiling backwards eyes shut while holding the pickaxe.
BOTTOM ROW: an agile thunder lynx fantasy beast, four paws, tawny golden fur, black lightning-stripe markings, pale cream chest, long black tufts on its pointed ears, crackling electric blue spiky fur ruff at the neck and a short tufted tail. Clear luminous blue eyes. Standing ready, crouching before pounce, pouncing with claws extended to the left, flinching back on its haunches eyes closed.
```

### 灯籠の亡霊と影縫い蛇　[MonstersGloom.png](../Assets/Farland/Presentation/Resources/Art/MonstersGloom.png)

```text
TOP ROW: an eerie floating blue-flame wraith in a tattered midnight indigo hooded robe, a black empty face with two luminous cyan eyes and two little skeletal hands carrying a small ornate bronze lantern filled with mint-green ghostly fire. NO legs, robe trails off into small curls of blue fire. Hovering ready, raise lantern, thrust lantern and hand left to cast a spell, and flinch backwards eyes closed. No external effects.
BOTTOM ROW: a thick coiled crystal cobra, violet scales with a pale lilac belly, a broad flared hood with paired pink diamond-shaped patterns and small black horns, acid green glowing eyes, long ivory fangs. Only one head. S-neck ready, rearing with its hood spread wide, snapping and lunging toward the left mouth wide, recoiling eyes shut mouth closed with neck bent back.
```

### 溶岩サソリと氷晶の巨兵　[MonstersFrost.png](../Assets/Farland/Presentation/Resources/Art/MonstersFrost.png)

```text
TOP ROW: obsidian black volcanic rock scorpion, sturdy jagged carapace with red-orange glowing lava fissures, two large chunky obsidian pincers, six little legs and one curved tail ending in a red hot ruby stinger. Angry amber eyes, faces left. Idle tail up, tail wound back with pincers apart, thrust stinger forwards to the left above head, and flinch on its back.
BOTTOM ROW: a bulky hulking golem with two legs and two enormous faceted fists formed of glowing icy turquoise crystals and indigo-blue rocks, small square head between two shoulders, slit-like yellow eyes, chunky white frost-tipped crystal spikes clustered on back. Stands in a low hunched posture facing left. Balled fists down, twisting back raising one fist high, huge icy fist punching towards the left, leaning back flinching with head tucked into the shoulders.
```

### 黒鉄の番人と晶角竜　[MonstersCrown.png](../Assets/Farland/Presentation/Resources/Art/MonstersCrown.png)

```text
TOP ROW: an intimidating stout living suit of blackened iron guardian armor, broad pauldrons trimmed in pale warm gold, a closed ridged great helm with one glowing red eye slit, deep crimson tattered short cloak and one large brutal brass-edged iron battleaxe wielded with both hands. A stocky heavy foot soldier. Waiting with axe held low, raising axe over the shoulder, swinging axe down forcefully to the left, stumbling backward grip still on axe.
BOTTOM ROW: a stout majestic quadruped subterranean dragon with deep purple scales, golden eyes, two prominent long faceted pink-purple amethyst crystal horns and a crown of hot-purple crystal spikes sweeping along its back and tail, thick pale plated belly, powerful legs, NO wings. Facing LEFT. Guards its lair, head down ready to charge, lunging head first to the left with roaring wide open mouth showing fangs, recoiling hurt eyes shut and tail up. Keep all horns and tail within each cell.
```

## 黒角獣　[MonstersBlackhorn.png](../Assets/Farland/Presentation/Resources/Art/MonstersBlackhorn.png)

[<img src="../Assets/Farland/Presentation/Resources/Art/MonstersBlackhorn.png" alt="黒角獣の4姿勢" width="400">](../Assets/Farland/Presentation/Resources/Art/MonstersBlackhorn.png)

```text
Use case: stylized-concept. Asset type: high quality fantasy RPG pixel sprite animation ATLAS. Draw a SQUARE transparent PNG, aspect ratio exactly 1:1. Layout is a precise invisible grid with TWO equal square columns and TWO equal rows. Draw EXACTLY FOUR sprites on this sheet, one centered in each quadrant, with large transparent padding around each on all sides. Centers x=25%,75% and y=25%,75%. No clipping. No ground, no shadow, no scenery, no floor, no borders, no labels or text, no effects outside the body. Real alpha transparency between all the characters. Entire silhouettes, feet, horns, ears, tails stay inside their own cell; individual sprites never touch.
Style: beautiful original HD-2D fantasy JRPG monster pixel art. Crisp intentional chunky pixel clusters, dark blue-brown outline 1 virtual pixel, gorgeous colored highlights from upper left and violet shadow ramps. Readable bold silhouettes like a polished pixel painting, approximately 100 virtual pixels per creature. Side view, small amount of 3/4, ALL FACING THE LEFT SIDE OF THE IMAGE. The same individual in every pose. Same scale, same number of legs, consistent design and markings.
The boss is a fearsome massive four-legged armored dark charcoal quadruped beast, a deep onyx black lion with a full flame-red mane, TWO enormous sharp black obsidian forward-curving horns with brass cuffs sweeping out towards the LEFT, slitted blazing amber eyes, snarling fanged feline face, big leonine claws, thick strong paws with intricate golden armlets, short tail with bright scarlet tuft and some scraps of broken chains. Amber rim light and blue highlights cut through the dark scales of his back. Epic, savage, incredibly powerful. Entire creature from head to tail.
FOUR unique poses. Top left: idle proud stance ready to fight, facing LEFT. Top right: knees low crouching coiled in anticipation with horns leveled, body bunched, facing LEFT. Bottom left: violent attacking lunge through the air to the LEFT, horns first, mouth wide open to roar, forelegs outstretched to left claws visible, back legs extended behind him. Bottom right: knocked back when hurt, eyes closed head thrown up roaring, rocking back on the hind legs. Keep tail, mane, and all limbs in frame.
```
