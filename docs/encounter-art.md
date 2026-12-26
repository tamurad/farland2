# 特殊遭遇の背景素材

[背景ファイル](../Assets/Farland/Presentation/Resources/Art/Encounter/)は組み込みの画像生成ツールで作成した。各シートの並びは左上、右上、左下、右下の順。画像は Unity で読み込んだまま使い、[場所と画像の対応表](../Assets/Farland/Presentation/EncounterScenery.cs)で表示領域を指定する。遭遇確率、進行条件、敵の能力、報酬はサーバーの設定に従う。

- 登場画面は場所ごとの全景を表示する。幻の遭遇を探索録から見返す場面でも同じ全景を使う。
- 戦闘中は足元から描かれた専用の背景を使う。修行者の塔は青い旗が目印の屋内の修練場。床面と奥の景色は[戦闘シェーダー](../Assets/Farland/Presentation/Resources/Grassland.shader)でカメラに合わせて描く。
- 特殊な場所の番人がミミックや霊鹿の姿をしていても、その場所の背景を優先する。通常のフィールドに現れた場合は草原・坑道それぞれの絵を使う。

## 使用した生成プロンプト

### [Grove.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Grove.png)　全景

神秘の森 ／ 修行者の塔 ／ 精霊の泉 ／ 妖精の円舞

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — A misty moss-covered emerald primeval forest. Two colossal gnarled trees form a natural arch above a secret winding stream, saffron rays pierce from upper left, sunlit moss, suspended mint fireflies.
TOP RIGHT — A spire-like old stone training tower with spiral exterior steps, blue banners catching the wind on a white rocky pillar, against a vast turquoise sky and white clouds over mountains. Center the tower silhouette and its bright summit.
BOTTOM LEFT — An intensely luminous turquoise spirit spring in a jade grotto, tiny waterfalls, a cove of pale flowers, floating pearl lights surrounding an islet. Top of the spring centered in the image.
BOTTOM RIGHT — Pink-violet twilight glade where a ring of tiny dancing lights spirals up in a graceful helix above a circle of flowers, fairy lanterns and iridescent pollen.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Treasures.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Treasures.png)　全景

黄金の宮殿 ／ 亡国の隠し蔵 ／ 宝物庫 ／ 女神像の間

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — Dazzling gilded palace of many slender sunlit domes, monumental stairs and aquamarine waterfalls, above morning clouds.
TOP RIGHT — Hidden treasury of a lost kingdom, a massive circular stone doorway ajar, roots and moss on crumbling carved masonry, warm amber light spilling from ancient gold inside.
BOTTOM LEFT — Opulent jewel vault. The central plinth holds an ornate golden open treasure chest spilling gems and warm light on cascading piles of coins, tall pillars fading into deep blue shadow behind.
BOTTOM RIGHT — A soaring robed winged goddess carved entirely from glowing ivory stone at the center of a ruined cathedral sanctuary, cool shafts of light through cobalt stained glass, white petals, serene.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Paths.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Paths.png)　全景

古戦場跡 ／ 隕石の丘 ／ 霧の渓谷 ／ 英霊の陣

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — A silent autumn battlefield. Broken swords and ragged crimson banners planted among ancient pale stone ruins beneath a low stormy orange sunset. No bodies.
TOP RIGHT — An intense blue shooting star slanting down above a round grassy hill at twilight, a glowing indigo meteorite surrounded by levitating shards in a small impact crater at the hilltop.
BOTTOM LEFT — A narrow arched natural stone bridge half lost in bright silver fog, above a vast ravine of layered blue-green spires and misty pines, a point of warm light visible far across.
BOTTOM RIGHT — A hillside encampment of ancient heroes at blue hour, royal blue and silver medieval tents, golden standard, violet spirit flames, distant snow peaks.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Stars.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Stars.png)　全景

星降る湖 ／ 満月の夜空 ／ 星降る夜空 ／ 十六夜の滝

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — Silent deep sapphire mountain lake, a sprinkling of bright shooting stars above the alps perfectly reflected in a still lake framed by silver reeds. Stars in water. No moon.
TOP RIGHT — A huge luminous warm golden full moon framed by swirling mist and soft violet clouds above a dark pine ridge. A few tiny stars, a very clear moon as focal point.
BOTTOM LEFT — A magnificent electric blue and magenta galaxy arch stretching over a jagged mountain horizon, long falling white stars, greenish blue aurora across a vast deep midnight sky. No moon.
BOTTOM RIGHT — A dramatic wide veil of luminous silver waterfall pouring into a deep indigo ravine under a nearly full pale moon. Pearlescent spray glitters with lavender and turquoise moonlight.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Heights.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Heights.png)　全景

湖底の神殿 ／ 飛竜の滝 ／ 天空の闘技場 ／ 黄金竜の寝床

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — An entirely submerged classical marble temple under a vast blue lake. Sunbeams cut through shoals of silvery fish, turquoise caustics across submerged stairs and columns, half buried in sand.
TOP RIGHT — Enormous cascading waterfalls between precipitous emerald mountain peaks in bright sunlight. A pair of tiny soaring wyverns painted against the mist to convey scale.
BOTTOM LEFT — An elegant circular ruined coliseum of white marble floating above a dawn cloud sea, ring of crumbling pillars and pennants, long sunbeams, blue sky.
BOTTOM RIGHT — Sleeping colossal coiled golden dragon with folded wings nestled on luminous coins inside a vast amber cavern. A ray of light catches the majestic head and scales, sharp dark rocks frame the hoard.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Beyond.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Beyond.png)　全景

輝石の廃都 ／ 深紅の魔境 ／ 月下の砂漠都市 ／ 未知の場所の予備枠

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — An entire forgotten capital of ruined spires buried in rose sand dunes, enormous glowing cyan and violet gemstone crystals erupting through half-buried rooftops at bronze dusk.
TOP RIGHT — A sinister jagged crimson volcanic rift in a dark wasteland, enormous dark spires leaning over a central spear of scarlet light and rivers of lava, smoky black clouds and ember sparks.
BOTTOM LEFT — Gorgeous walled desert city under a large ivory crescent moon. Many domes and slender towers with thousands of tiny warm window lights across indigo dunes, stars and deep turquoise sky.
BOTTOM RIGHT — Portal to the realm of myth. Floating ancient circular stone arch on a path through midnight clouds. A dazzling crystalline stargate opening onto a sea of stars, restrained subtle rainbow prismatic refractions like opal, silver and royal purple.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Mirrors.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Mirrors.png)　全景

逆さの森 ／ もう一人の自分 ／ 十箱の守護王 ／ 時の止まった戦場

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — An enchanted forest upside down, huge moss-covered trees hanging from rocky islands suspended overhead, enormous roots reaching down toward mist below. A small flock of birds flies downward. Unmistakably inverted gravity.
TOP RIGHT — A monumental upright round silver mirror floating over a still black lake, reflecting a star-filled blue and purple sky. A shining sword is planted vertically in front of the perfect circle, cinematic light from each side.
BOTTOM LEFT — The throne of the treasure chest king. A magnificently ornate, grinning iron-bound wooden treasure chest crowned with gold, two glowing ruby eyes under its lid, on an exaggerated pyramid of smaller treasure chests, brass glints in a treasure cave.
BOTTOM RIGHT — Time frozen on a dark blue battlefield at night. A knight's beautiful upright longsword in extreme focus, surrounded by suspended glistening drops of rain and frozen scarlet maple leaves in midair, ghostly blue shafts.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Wanderers.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Wanderers.png)　全景

白い草原 ／ 迷子の幼竜 ／ 空飛ぶ鯨 ／ 真夜中の行商

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — A vast white windswept grassland, clumps of pale silver grass all the way to hazy mountains in pure warm white monochrome, a single trail of footprints leads into blinding mist.
TOP RIGHT — A tiny jade-green lost baby dragon with two short wings on a grassy mountain ledge gazing toward a distant tall mountain with its mother's shadow high in the clouds. Warm sunset, touching scene.
BOTTOM LEFT — A huge luminous blue whale with starlight markings sailing gracefully horizontally through billowing clouds in a peach, violet and turquoise dawn sky. Clear recognizable side view of the whole whale flying.
BOTTOM RIGHT — A travelling merchant's charming wooden wagon with a striped warm canopy, many magical hanging colorful lanterns and tiny sparkling wares, at midnight in an indigo pine forest, an open window aglow.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Legends.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Legends.png)　全景

前作の勇者 ／ 敵たちの宴 ／ 星拾いの少女 ／ 巨人の足跡

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — Sanctuary of the First Hero above an endless churning sea of clouds. The epic, instantly recognizable centerpiece is a single impossibly colossal ornate blade pointing straight down into a wide circular gilded altar. Its winged crossguard and blazing sapphire crystal in front of a tremendous eclipsed scarlet sun and concentric exploding solar corona; giant ruptured gold halo rings, hovering monoliths, torn vermilion banners, sunset godrays, deep cobalt and brilliant gold. Low camera looking up from the dark obsidian floor at the legendary sword, dramatic monumental scale. No bridge, valley, road, or figures.
TOP RIGHT — A festival bonfire with tiny round whimsical forest spirits dancing around it, sparks flying toward a canopy of bright lanterns and stars in a clearing at night, joyful, amber.
BOTTOM LEFT — A silver woven basket filled with glowing five-pointed falling stars resting beside an enchanted lake. A trail of tiny golden lights in the cobalt blue meadow. The basket is the clear central subject; no people.
BOTTOM RIGHT — A gigantic unmistakably foot-shaped crater with five distinct rounded toe marks cuts through a mountainous meadow and a pine forest, seen at a dramatic high angle, low sunlight casts deep shadows, tiny trees for scale.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Dreams.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Dreams.png)　全景

二つの月 ／ 眠れる神竜 ／ 滅びた未来の街 ／ 星の海

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — Two clearly separate luminous full moons, one large golden, one smaller pale blue, hanging high above the jagged indigo silhouettes of mountains, dreamy translucent clouds below them.
TOP RIGHT — A gigantic ancient ivory dragon asleep with closed eyes, its curved horns and folded feathered wings covered in tiny white blossoms, curled around a ruined altar. Soft sea-green shafts of light.
BOTTOM LEFT — An abandoned medieval village with rose-covered crumbling stone houses, a single broken marble fountain still running among wildflowers at soft pink dawn, melancholy, serene.
BOTTOM RIGHT — The standing point of a traveller on a black glass shore above a spiral galaxy. A magnificent luminous whirlpool of thousands of stars swirls in a still sea, blue violet rainbow celestial horizon.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Origins.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Origins.png)　全景

最初の冒険者 ／ 世界樹の根元 ／ 夜明けの織り手 ／ 星の還る場所

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — An untouched wide rolling grass plain strewn with white wildflowers in honey sunlight. A winding path leads over a hill toward hazy distant mountains in spring. Sweeping clouds.
TOP RIGHT — Close to the base of an impossibly vast ancient world tree towering through mist. Huge buttress roots each have a little glowing arched doorway in their folds fading into the distance in golden green light.
BOTTOM LEFT — A fantastical celestial loom of gold between two stone spires weaving radiant threads of golden, rose and violet light into a brilliant dawning sky, delicate shining strands arcing across the landscape.
BOTTOM RIGHT — The return of the stars: countless tiny stars falling in magnificent curved trajectories to converge into a single point of light above a still black reflecting pool. Opalescent glimmer against a near-black violet starry void, emotional and serene.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Apparitions.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Apparitions.png)　戦闘

草原のミミック ／ 草原の星冠の霊鹿 ／ 坑道のミミック ／ 坑道の星冠の霊鹿

```text
Use case: stylized-concept.
Create a SINGLE production game environment texture atlas for a hand-painted 2D-HD Japanese fantasy RPG on mobile. Square image, preferably 2048x2048. Strict 2 by 2 grid, FOUR full-bleed SQUARE illustrations of equal area, straight cuts exactly at the 50% width and 50% height axis. Touching edges, no dividers, no gutters, no text, no letters, no UI, no icons or labels, no frames.
The four individual paintings, in order, are
TOP LEFT — An enchanted medieval grassland suddenly transformed into a fallen treasury at golden hour. A broken royal carriage laden with gems, deep green hills and a glowing sunburst above, mounds of sparkling real gold coins and red silk framing the sides. Cleared flat sunlit ground at center bottom. No chests and no creatures.
TOP RIGHT — A windswept grassland under a vast sapphire Milky Way at dead of night, very prominent huge radiant eight-point star with a delicate celestial halo in the center of the night sky, star trails, a low distant blue forest, luminous blue wildflowers and fireflies by a clear path. No deer or creatures.
BOTTOM LEFT — Inside a vast hidden mine vault with colossal pillars, ore carts of gold and overflowing heaps of gold coins at each side of a dark central earthen floor, red gemstones, rivulets of molten gold far back lighting up the glittering gold cavern. Clear dark foreground floor. No chests and no creatures.
BOTTOM RIGHT — A subterranean cathedral of giant translucent indigo amethyst and turquoise crystal spires rising from a dark cavern lake beneath a ceiling full of tiny sparkling embedded stars, moonbeam through the top, luminous blue reflections, dark flat stone floor beside the lake. No deer and no creatures.
Breathtaking, atmospheric high fantasy landscape matte painting with a refined hand-drawn Japanese animation background aesthetic. Luminous rich jewel colors, deep shadows, atmospheric perspective, dramatic lighting, tiny sparkling particles, intricate painterly textured brushwork with crisp silhouettes, depth in the foreground and vast distant layers. Each quadrant must have its own large distinct iconic central landmark centered horizontally in the upper middle, a darker foreground in the lower third for the in-game overlay to be added later. No people, no collage tearing, no empty edges, no flat graphic backgrounds or photography. Perfectly aligned 2 by 2 atlas only.
```

### [Woodland.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Woodland.png)　戦闘

神秘の森 ／ 精霊の泉 ／ 霧の渓谷 ／ 逆さの森

```text
Use case: stylized-concept. Single production battle background texture sheet for a hand-painted HD-2D Japanese fantasy adventure RPG. A WIDE landscape image in aspect ratio 3:2. A perfectly straight 2 by 2 grid. Four DIFFERENT full bleed, equally sized WIDE illustrations precisely edge to edge. Vertical and horizontal center cuts exactly at 50%, no borders, frames, text, logos, seams, UI, or gutters.
All four paintings are side-view playable battle stages composed from near floor level, medium-wide lens, facing forward. STRICT staging for EACH scene: all distant landscape, architecture, props and scenery MUST fit in the UPPER 54 PERCENT. The LOWER 46 PERCENT absolutely MUST be a single open, flat, solid, horizontal ground plane for two warriors to stand on, spanning the entire illustration left edge to right edge, clearly visible in perspective extending all the way to the bottom. They will be added later at x=25% and x=75%, feet at y=72%. Nothing in front of them, no missing floor, no paths to a horizon, cliffs, people, fighters or game icons. Every place must be fully playable.
TOP LEFT — Inside an emerald ancient forest, gigantic moss-clad tree roots framing golden sunbeams and tiny waterfalls deep in the central distance. Floor: a wide uninterrupted flat ochre earth forest clearing fringed with patches of short vivid moss, leaf litter and sun spots, no water underfoot.
TOP RIGHT — At a glowing aquamarine spirit well deep in a forest cavern, a tiny shining waterfall spills into a crystal turquoise pool in the far distance, natural vine arches and fireflies. Floor: a wide unbroken dry shelf of weathered green flat bedrock with tiny scattered white petals, lit from the pool behind.
BOTTOM LEFT — Broad rocky ledge overlooking a mountain gorge, layers of sheer dark stone pinnacles and slender ancient pines half lost in silver-blue fog. Floor: broad flat warm slate rock with long hairline cracks and sparse soft hill grasses at the edges. No bridge.
BOTTOM RIGHT — Impossible inverted forest, heavy gnarled roots and hanging flowering pink cherry trees growing DOWN from the sky, bright cloud sea and distant floating islands behind. Floor: right side up, wide flat continuous carpet of fresh dark moss speckled with glowing pink flower petals.
Polished breathtaking, richly textured hand-painted Japanese animation background art, beautiful saturated jewel colors and dramatic lighting, atmospheric depth, intricate yet crisply readable distant landmarks, cinematic. Keep contrast soft on the clear, richly textured floors. All four grounds are distinct. Four landscape battlefields in a 2x2 grid only.
```

### [Celestial.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Celestial.png)　戦闘

星降る湖 ／ 満月の夜空 ／ 星降る夜空 ／ 十六夜の滝

```text
Use case: stylized-concept. Single production battle background texture sheet for a hand-painted HD-2D Japanese fantasy adventure RPG. A WIDE landscape image in aspect ratio 3:2. A perfectly straight 2 by 2 grid. Four DIFFERENT full bleed, equally sized WIDE illustrations precisely edge to edge. Vertical and horizontal center cuts exactly at 50%, no borders, frames, text, logos, seams, UI, or gutters.
All four paintings are side-view playable battle stages composed from near floor level, medium-wide lens, facing forward. STRICT staging for EACH scene: all distant landscape, architecture, props and scenery MUST fit in the UPPER 54 PERCENT. The LOWER 46 PERCENT absolutely MUST be a single open, flat, solid, horizontal ground plane for two warriors to stand on, spanning the entire illustration left edge to right edge, clearly visible in perspective extending all the way to the bottom. They will be added later at x=25% and x=75%, feet at y=72%. Nothing in front of them, no missing floor, no paths to a horizon, cliffs, people, fighters or game icons. Every place must be fully playable.
TOP LEFT — Shore of a still sapphire mountain lake with shooting golden stars over snowy peaks reflected in its water. Floor: a level bank of flat bluish gray bedrock, sparse fine golden flecks and starlight reflections, no water in foreground.
TOP RIGHT — A huge luminous warm full moon low and centered over a highland lake between deep purple clouds. Floor: a broad, level windswept violet short grass and pale silver seedheads along edges bathed in pale gold moonlight, a few soft fireflies.
BOTTOM LEFT — A magnificent bright blue, rose nebula and countless long, falling stars above dark indigo mountains, glittering lake in distance. Floor: elevated, perfectly level night-blue celestial observatory terrace, inlaid faint star chart in fine gold lines across navy stone, gentle light.
BOTTOM RIGHT — A wide silk veil waterfall pours over high cliffs in the silver moonlight with a delicate faint rainbow arch and a pale waning moon. Floor: wide uninterrupted pearl-gray wet marble slabs with shallow puddles and bobbing blue reflections, finely carved lotus petal motif.
Polished breathtaking, richly textured hand-painted Japanese animation background art, beautiful saturated jewel colors and dramatic lighting, atmospheric depth, intricate yet crisply readable distant landmarks, cinematic. Keep contrast soft on the clear, richly textured floors. All four grounds are distinct. Four landscape battlefields in a 2x2 grid only.
```

### [Treasury.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Treasury.png)　戦闘

黄金の宮殿 ／ 亡国の隠し蔵 ／ 宝物庫 ／ 十箱の守護王

```text
Use case: stylized-concept. Single production battle background texture sheet for a hand-painted HD-2D Japanese fantasy adventure RPG. A WIDE landscape image in aspect ratio 3:2. A perfectly straight 2 by 2 grid. Four DIFFERENT full bleed, equally sized WIDE illustrations precisely edge to edge. Vertical and horizontal center cuts exactly at 50%, no borders, frames, text, logos, seams, UI, or gutters.
All four paintings are side-view playable battle stages composed from near floor level, medium-wide lens, facing forward. STRICT staging for EACH scene: all distant landscape, architecture, props and scenery MUST fit in the UPPER 54 PERCENT. The LOWER 46 PERCENT absolutely MUST be a single open, flat, solid, horizontal ground plane for two warriors to stand on, spanning the entire illustration left edge to right edge, clearly visible in perspective extending all the way to the bottom. They will be added later at x=25% and x=75%, feet at y=72%. Nothing in front of them, no missing floor, no paths to a horizon, cliffs, people, fighters or game icons. Every place must be fully playable.
TOP LEFT — Inside the golden palace's majestic throne room with golden arches, ornate gilded columns, soaring windows, lavish turquoise banners framing a sunlit gilded throne far in the center. Floor: polished ivory marble with an elegant gold mosaic ring crossing the room.
TOP RIGHT — Inside a ruined kingdom's secret underground treasury. A rust-covered enormous circular sealed vault door in mossy masonry, buried gold coins at sides, warm lanterns and bronze. Floor: wide unbroken ancient worn sepia cobblestones scattered with a few small coins.
BOTTOM LEFT — Inside a luxurious royal jewel vault, torchlit crimson drapery and ornate golden pillars framing a single bright ruby as large as a person on a remote pedestal, piles of gold along the back wall. Floor: rich wine-red velvet carpet with fine embroidered gold edging over black flagstone tiles.
BOTTOM RIGHT — Throne room of a treasure monster king inside a cave, gigantic bejeweled golden crown and a tattered purple cape on a pedestal lit by sunbeams, closed ornate treasure chests resting on mountains of glittering coins along the sides. Floor: flat dark polished stone with gold crown patterns and a few loose silver coins.
Polished breathtaking, richly textured hand-painted Japanese animation background art, beautiful saturated jewel colors and dramatic lighting, atmospheric depth, intricate yet crisply readable distant landmarks, cinematic. Keep contrast soft on the clear, richly textured floors. All four grounds are distinct. Four landscape battlefields in a 2x2 grid only.
```

### [Frontier.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Frontier.png)　戦闘

古戦場跡 ／ 隕石の丘 ／ 英霊の陣 ／ 時の止まった戦場

```text
Use case: stylized-concept. Single production battle background texture sheet for a hand-painted HD-2D Japanese fantasy adventure RPG. A WIDE landscape image in aspect ratio 3:2. A perfectly straight 2 by 2 grid. Four DIFFERENT full bleed, equally sized WIDE illustrations precisely edge to edge. Vertical and horizontal center cuts exactly at 50%, no borders, frames, text, logos, seams, UI, or gutters.
All four paintings are side-view playable battle stages composed from near floor level, medium-wide lens, facing forward. STRICT staging for EACH scene: all distant landscape, architecture, props and scenery MUST fit in the UPPER 54 PERCENT. The LOWER 46 PERCENT absolutely MUST be a single open, flat, solid, horizontal ground plane for two warriors to stand on, spanning the entire illustration left edge to right edge, clearly visible in perspective extending all the way to the bottom. They will be added later at x=25% and x=75%, feet at y=72%. Nothing in front of them, no missing floor, no paths to a horizon, cliffs, people, fighters or game icons. Every place must be fully playable.
TOP LEFT — Silent ruined battlefield in autumn sunset, massive ruined arch with red battle flags, broken swords planted in the far distance only. Floor: wide level hard-packed dark brown fighting ground, sporadic russet leaves and fine gravel, red side light.
TOP RIGHT — Meteor hill at blue hour, a brilliant falling blue shooting star in a starry violet sky, a glowing cluster of lavender meteor crystals in a crater behind the fighting area. Floor: level short grassy meadow in purple blue light with tiny crystalline specks.
BOTTOM LEFT — An ancient hero encampment at blue hour. Indigo and gold large silken command tent and two guards' torch braziers on the rear ridge, heroic banners and snow-capped mountains. Floor: flat ochre dirt parade ground speckled with tiny rocks, gently lit from sides by braziers.
BOTTOM RIGHT — Time frozen on a battlefield of dark ruins in a rainstorm at night, a single huge upright silver greatsword in the distance reflected in rain puddles, isolated raindrops and red maple leaves suspended in the air. Floor: flat wet cobbles and dark puddles, reflecting the ice blue light.
Polished breathtaking, richly textured hand-painted Japanese animation background art, beautiful saturated jewel colors and dramatic lighting, atmospheric depth, intricate yet crisply readable distant landmarks, cinematic. Keep contrast soft on the clear, richly textured floors. All four grounds are distinct. Four landscape battlefields in a 2x2 grid only.
```

### [Sanctums.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Sanctums.png)　戦闘

湖底の神殿 ／ 飛竜の滝 ／ 天空の闘技場 ／ 黄金竜の寝床

```text
Use case: stylized-concept. Single production battle background texture sheet for a hand-painted HD-2D Japanese fantasy adventure RPG. A WIDE landscape image in aspect ratio 3:2. A perfectly straight 2 by 2 grid. Four DIFFERENT full bleed, equally sized WIDE illustrations precisely edge to edge. Vertical and horizontal center cuts exactly at 50%, no borders, frames, text, logos, seams, UI, or gutters.
All four paintings are side-view playable battle stages composed from near floor level, medium-wide lens, facing forward. STRICT staging for EACH scene: all distant landscape, architecture, props and scenery MUST fit in the UPPER 54 PERCENT. The LOWER 46 PERCENT absolutely MUST be a single open, flat, solid, horizontal ground plane for two warriors to stand on, spanning the entire illustration left edge to right edge, clearly visible in perspective extending all the way to the bottom. They will be added later at x=25% and x=75%, feet at y=72%. Nothing in front of them, no missing floor, no paths to a horizon, cliffs, people, fighters or game icons. Every place must be fully playable.
TOP LEFT — Inside a submerged turquoise classical temple, underwater rays and tiny distant shoals of fish, heroic marble columns covered in coral and seaweed, bubbles. Floor: clear wide level patio of ancient blue stone tiles with shimmering caustic light patterns.
TOP RIGHT — A sacred training ground facing a ring of immense waterfalls plunging down steep emerald mountains in bright daylight with tiny ancient winged stone carvings. Floor: an expansive perfectly level wilderness sparring terrace of pale flat blocks with a faint carved feather circle.
BOTTOM LEFT — Standing INSIDE the legendary open air coliseum of white and gold marble high above clouds, clear blue sunny sky and tiered circular stands around the rim in the distance, heroic gold winged statues with dark red pennants. Floor: wide uninterrupted level light sandstone flagstones with a fine gold circular fighting ring.
BOTTOM RIGHT — Inside a huge golden dragon's cavernous lair, left and right mountains of coins and helms and rare jewels, massive horned gold dragon coiled sleeping in the deep background, amber sunbeams. Floor: flat solid black stone with a dusting of glittering gold coins.
Polished breathtaking, richly textured hand-painted Japanese animation background art, beautiful saturated jewel colors and dramatic lighting, atmospheric depth, intricate yet crisply readable distant landmarks, cinematic. Keep contrast soft on the clear, richly textured floors. All four grounds are distinct. Four landscape battlefields in a 2x2 grid only.
```

### [Wastes.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Wastes.png)　戦闘

輝石の廃都 ／ 深紅の魔境 ／ 月下の砂漠都市 ／ 白い草原

```text
Use case: stylized-concept. Single production battle background texture sheet for a hand-painted HD-2D Japanese fantasy adventure RPG. A WIDE landscape image in aspect ratio 3:2. A perfectly straight 2 by 2 grid. Four DIFFERENT full bleed, equally sized WIDE illustrations precisely edge to edge. Vertical and horizontal center cuts exactly at 50%, no borders, frames, text, logos, seams, UI, or gutters.
All four paintings are side-view playable battle stages composed from near floor level, medium-wide lens, facing forward. STRICT staging for EACH scene: all distant landscape, architecture, props and scenery MUST fit in the UPPER 54 PERCENT. The LOWER 46 PERCENT absolutely MUST be a single open, flat, solid, horizontal ground plane for two warriors to stand on, spanning the entire illustration left edge to right edge, clearly visible in perspective extending all the way to the bottom. They will be added later at x=25% and x=75%, feet at y=72%. Nothing in front of them, no missing floor, no paths to a horizon, cliffs, people, fighters or game icons. Every place must be fully playable.
TOP LEFT — A lost capital in a sunlit desert, crumbling spires with glowing turquoise magic stones and far-away huge unlit forge at center with a floating cyan crystal. Floor: large flat worn ancient sandstone tiles partially covered in fine sand.
TOP RIGHT — Dark infernal volcanic rift with brilliant scarlet lava waterfalls plunging down jagged black obsidian spires, stormy crimson fire sky, scattered embers. Floor: a large intact level deep charcoal basalt slab, thin glowing vermilion magma veins sparsely at sides.
BOTTOM LEFT — A rooftop plaza in an opulent desert city under a giant crescent moon with brightly lit blue domes, minarets and golden windows at night, small lamps around the distant rim. Floor: broad level mosaic of dark lapis and sand-colored tiles with a single faint geometric sun disk.
BOTTOM RIGHT — A bleached ghostly monochrome field of white silver grass swaying among fog and ethereal distant peaks, windblown petals, white misty sunlight. Floor: level pearl gray chalky earth, light gray short grass at the sides and delicate impressions of footprints.
Polished breathtaking, richly textured hand-painted Japanese animation background art, beautiful saturated jewel colors and dramatic lighting, atmospheric depth, intricate yet crisply readable distant landmarks, cinematic. Keep contrast soft on the clear, richly textured floors. All four grounds are distinct. Four landscape battlefields in a 2x2 grid only.
```

### [Legendary.png](../Assets/Farland/Presentation/Resources/Art/Encounter/Legendary.png)　戦闘

もう一人の自分 ／ 前作の勇者 ／ 巨人の足跡 ／ 眠れる神竜

```text
Use case: stylized-concept. Single production battle background texture sheet for a hand-painted HD-2D Japanese fantasy adventure RPG. A WIDE landscape image in aspect ratio 3:2. A perfectly straight 2 by 2 grid. Four DIFFERENT full bleed, equally sized WIDE illustrations precisely edge to edge. Vertical and horizontal center cuts exactly at 50%, no borders, frames, text, logos, seams, UI, or gutters.
All four paintings are side-view playable battle stages composed from near floor level, medium-wide lens, facing forward. STRICT staging for EACH scene: all distant landscape, architecture, props and scenery MUST fit in the UPPER 54 PERCENT. The LOWER 46 PERCENT absolutely MUST be a single open, flat, solid, horizontal ground plane for two warriors to stand on, spanning the entire illustration left edge to right edge, clearly visible in perspective extending all the way to the bottom. They will be added later at x=25% and x=75%, feet at y=72%. Nothing in front of them, no missing floor, no paths to a horizon, cliffs, people, fighters or game icons. Every place must be fully playable.
TOP LEFT — A gigantic vertical round silver mirror with intricate baroque filigree reflecting a violet galaxy and distant stars, located by a mirrored lake at night. Floor: polished flat dark blue glass-like stone with light rippled silver reflections, tiny silvery flecks.
TOP RIGHT — The First Hero's sanctuary. A colossal upright golden sword with a sapphire winged crossguard piercing the center of a massive red solar eclipse and broken gold halo rings, far away on a shrine above a sea of clouds. No bridge. Floor: uninterrupted flat obsidian dais, polished dark purple stone pavers with fine gold inlaid concentric ring at the center.
BOTTOM LEFT — Standing inside the immense foot-shaped crater of a giant, five enormous rounded depressions on the far cliff, sweeping mountain ridges and tiny alpine trees at golden hour. Floor: continuous level sand-colored flat dry cracked earth, sparse patches of trampled ochre grass.
BOTTOM RIGHT — Hushed alpine sanctuary of a sleeping white dragon, gigantic ivory dragon asleep wrapped around a far-away ruined marble monument under blue moonlight, silver falling leaves. Floor: broad level pale mossy blue stone tiles with subtle gold engravings and a sprinkling of tiny moonlit white flowers.
Polished breathtaking, richly textured hand-painted Japanese animation background art, beautiful saturated jewel colors and dramatic lighting, atmospheric depth, intricate yet crisply readable distant landmarks, cinematic. Keep contrast soft on the clear, richly textured floors. All four grounds are distinct. Four landscape battlefields in a 2x2 grid only.
```

### [TrainingHall.png](../Assets/Farland/Presentation/Resources/Art/Encounter/TrainingHall.png)　修行者の塔の戦闘

```text
Use case: stylized-concept. Create a single premium HD-2D Japanese fantasy RPG BATTLE SCENE background, cinematic and crisp hand painted animation cel environment, landscape 3:2 image. The player is already INSIDE the cylindrical stone training tower. Camera at the low angle of a side-view RPG fight looking straight into the far curved back wall. An enormous warmly lit circular sparring hall. The upper half of the image is unmistakably tower interior: high ancient dressed-stone masonry round walls, curved galleries descending stone steps along the far wall to the sides, narrow tall arched windows with shafts of bright honey daylight filled with dust, royal blue vertical cloth standards bearing simple gold crossed sword motifs, a pair of wooden practice dummies, medieval sword racks and fire braziers lined along the far back wall. A heavy closed arched wooden door set in the center back wall, iron reinforcement, warm lights and small blue accents. All props are STRICTLY in the far half, ABOVE THE HORIZONTAL MIDLINE.
VERY IMPORTANT game art composition: the lower 50 percent of the entire image from side to side is one single uninterrupted level horizontal plane of large worn warm gray stone paving slabs for characters to stand on, clean open flat arena floor lit from above, with fine accurate tile perspective and the subtle inlaid thin concentric gold rings of the dueling circle centered at x=50%, y=72%, shallow ellipse extending across the full width. No obstructions between the camera and the fight. It must look like a solid playable floor extending all the way to both side edges and to the bottom. Shadows in corners, clear lighter even value along the middle of the floor. Rich warm amber, walnut, royal blue, indigo shadows, luminous dramatic atmosphere, epic scale, atmospheric depth with a clean legible composition. No people, player, animals, monsters, figures, exterior scenery or sky, no writing, letters, UI, panels, borders, captions, stairs on the foreground floor, or logo. No collage, a single full bleed painting.
```

### [TowerFork.png](../Assets/Farland/Presentation/Resources/Art/Encounter/TowerFork.png)　修行者の塔の回廊と分かれ道

```text
Use case: stylized-concept. Create a SQUARE texture atlas for an original hand-painted Japanese HD-2D fantasy RPG. EXACTLY TWO horizontal panoramic images, stacked vertically, a perfectly straight horizontal cut at y=50%. Each row is an edge to edge wide 2:1 painting. NO gap, NO divider, NO border, NO UI, NO people, NO signs, words, text, arrows or icons.
Both rows show THE SAME two-way fork inside an ancient training tower, exact same viewpoint, composition and lighting. Camera at eye level looking straight at two matching open Romanesque arched passageways next to each other on the same wall, front view, composed symmetrically. Centers of arches must be at precisely 25% and 75% of canvas width. Stone piers with bronze filigree, polished warm grey sandstone floor pavers with subtle inlaid golden paths leading toward the two side arches. A single vertical cobalt blue banner with embroidered gold crossed swords hanging from central pier between the arches. Matching wall-mounted braziers of honey-colored fire at each side. Both tall arches fully visible with their bases at 72% down EACH row. No doors, no other exits. Premium detailed brushwork with clear silhouettes, soft bounce light, orange highlights over deep sapphire shadows, floating luminous dust. Moody torchlit interior of a majestic medieval fantasy tower.
TOP PANORAMA: The two arched passages BOTH lead into mysterious, equally deep, dark blue haze. Only flat floor is visible in the darkness of both passages. NO stairs, NO walls blocking them. It is impossible to tell which is the right way.
BOTTOM PANORAMA: EXACT same composition. But mist has parted. Through the LEFT arch at x=25% we now see a magnificent GOLDEN SUNLIT FLIGHT OF MANY STONE STAIRS ASCENDING away, through warm radiant sunlight, unmistakable ascending staircase with many glowing steps to the next level. The RIGHT arch x=75% is completely blocked and bricked up by a SOLID DARK STONE BLOCK WALL and small pile of rubble, dead end. Keep all other architectural details identical to the top panorama. No gutters or extra panels.
```

### [VictoryLoot.png](../Assets/Farland/Presentation/Resources/Art/Encounter/VictoryLoot.png)　報酬の宝箱・金貨・ジュエル

```text
Use case: stylized-concept. Create a square transparent game sprite sheet with a precise 2 by 2 grid for an original premium HD-2D Japanese fantasy adventure RPG. FOUR game reward items, one perfectly centered inside each quadrant. Leave at least 7% clear transparent padding on all sides of each quadrant. ABSOLUTELY no background, no frame, no ground or drop shadows, no stray effects or floating particles, no characters or words, no text or UI. The area outside each isolated object is fully transparent with clean edges. Painted action RPG inventory illustration style with strong clear near-black outlines, strong shapes, precise cel shaded highlights, glowing jewel tones, luxury detailing. Each icon must be legible when scaled down to 100 pixels.
TOP LEFT — Closed ornate medieval adventurer's treasure chest made of dark crimson lacquered wood, heavy gleaming warm yellow gold filigree bindings, ornate large sapphire-blue diamond clasp. Straight-on almost frontal view with very slight top-down perspective, centered at x=25% of canvas. Show entire chest, width 40% of canvas, bottom of feet at 45% down canvas.
TOP RIGHT — EXACTLY the same chest in the same position and size centered at x=75%, identical straight-on view, same front and feet at 45%, but lid fully OPEN upward with white gold glowing treasure heaped inside. No extraneous glow outside chest silhouette. No loose objects around it.
BOTTOM LEFT — A single very large spectacular brilliant CUT RUBY, saturated luminous crimson-pink, multi-faceted striking classic diamond shape with a wide flat crown, angled sides and one point at bottom. Sharp facets ruby red with contrasting white and pink reflective highlights, deep wine reflections at edges, no metal. X=25%, Y=75%.
BOTTOM RIGHT — A single thick brilliant yellow gold coin, with four-pointed compass star embossed at its center, gleaming beveled ridged edges, almost front view, a hint of its thickness. X=75%, Y=75%.
```
