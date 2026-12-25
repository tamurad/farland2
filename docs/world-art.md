# ホーム・ワールドマップ・プレイヤーと案内役の作画記録

[ゲーム内の表示と操作](world.md) ・ [使用した画像の保存先](../Assets/Farland/Presentation/Resources/Art/) ・ [操作動画](world.mp4)

組み込みの画像生成ツール `image_gen` を使いました。採用した7枚の保存先と制作時の指示を以下に記録します。アイコン0には既存の主人公の立ち絵を使い、追加の8人は2枚の透過画像をそれぞれ2列2段に分けて読み込みます。[戦闘時の全身と動き](players.md)もこの8人に合わせて描き分けています。

## ホームの背景　[Journey.png](../Assets/Farland/Presentation/Resources/Art/Journey.png)

[Azure.png](../Assets/Farland/Presentation/Resources/Art/Azure.png) の主人公の衣装と、夕暮れの城と谷の風景を参考にした縦長の一枚絵です。

```text
Use case: stylized-concept. Asset type: full-bleed original title-screen key visual for a mobile fantasy role-playing game. Portrait 2:3 composition. A single immaculate hand-painted Japanese fantasy illustration with cinematic atmosphere and crisp, lyrical edges at the main subject.
Input image 1 is the in-game sprite sheet for the lead, character identity, clothing and colors only. Paint this character once in one coherent scene, no grid. Input image 2 is the reference for the valley, distant fortress and mood. 
A lone adult woman knight seen from behind, slightly turned in three-quarter back profile, standing in flowering long grass on a high ridge and looking across the sunlit river valley at the pale castle. Silver high ponytail with sapphire ribbon streaming left in the breeze, bright cool white-silver armor with delicate gold filigree over a navy tunic, royal blue mantle with a single gold border blown back to the left, one hand resting on her sheathed long sword. A very few windblown petals and distant birds. Sun rays through soft apricot clouds touch the mountain peaks and pick out the outline of her hair and armor with gold. Lots of atmospheric depth, the castle on a crag to the center right, winding river catching the last light and distant layered alpine peaks. Magical yet grounded and serene, the hopeful start of a long journey. 
Composition is crucial for overlaying live interface elements later. Upper 28 percent is calm empty deep lapis evening sky with a gentle gradient and only wisps of cloud at the sides. Horizon at 50 percent. Place the knight just left of center, at 38 percent from left, the top of her head at 35 percent from the top, hip at 57 percent, reaching down to the foreground at 73 percent; the sunlit castle on the right at 64 percent from left, 43 percent down. Keep both inside the middle 58 percent of the width for phone crops. Bottom quarter fades naturally to deep blue shadowed grasses, blue wildflowers and dark rocks. Fill frame edge to edge. 
Pure visual only. No type or ornament, no letters, no text, no logo, no watermark, no border, no UI, no second figure, no montage.
```

## ワールドマップの地形　[World.png](../Assets/Farland/Presentation/Resources/Art/World.png)

海岸と地形だけを使います。街、街道、国章、現在地と地名はゲームで重ねて描きます。

```text
Use case: stylized-concept. Asset type: polished, FULL BLEED SQUARE painted world map terrain for an original high-fantasy Japanese tactical RPG. Pure environment only, printed art without a UI. A beautiful irregular island continent viewed directly from above, with a touch of orthographic tilt to read the cliffs, in the manner of a hand-painted color fantasy atlas. No horizon. One continuous geography, filling the image. Clear large shapes, finely painted forests, luminous jade rivers with delicate white rapids, rugged slate mountains, dappled grassy valleys, deep sapphire seas grading to turquoise, white surf, tiny outlying islets. Crisp, lush high-definition 2.5D gouache and watercolor, warm gilded light from upper left, atmospheric lavender shadow, elegant and inviting with miniature painterly details. Avoid excess texture, leave broad natural clearings for later markers.
Geography in the square (x from left, y from top). North-west at x23%, y16% is a vivid alpine lake beside a snowy cirque and a fir forest. North-east at x65%, y16% is a sunlit pale high mesa amidst spires above thin wisps of cloud. The center is a fertile sunlit green basin of grain fields around x48%, y44%, split by a thin winding river. Rocky grassy wind-swept cliffs in the east near x81%, y37%. A protected bay indents the west coast at x16%, y45% beside a broad river delta. The south-west near x27%, y74% is a dense ancient emerald woodland with hints of amethyst glades. The south around x55%, y84% is an ochre sandy desert with an oasis. South-east near x79%, y65% is a broken range of dark volcanic peaks with warm orange seams by a rust-colored valley. The central grasslands, highlands, forest and desert must all connect by land. Water should mainly be in the narrow outer margins, with the island sprawling across 90 percent of the square. Seamless transitions. 
The map MUST be purely natural terrain, no towns or buildings drawn in, no human figures, no place markers, no flags, no trails, no roads, no routes, no lettering, no text, no shields, no border, no compass rose or parchment frame.
```

## 8街の絵柄　[Landmarks.png](../Assets/Farland/Presentation/Resources/Art/Landmarks.png)

透過画像を4列2段に分けて使います。絵柄の番号は左上から右へ0〜7です。

```text
Use case: stylized-concept. Asset type: transparent game sprite sheet. Make one LANDSCAPE PNG 2:1 on fully transparent background containing exactly EIGHT SEPARATE SMALL MEDIEVAL TOWN MINIATURES for an original painted Japanese fantasy world map in a strict FOUR COLUMN by TWO ROW grid, each town centered in its own equal square cell, same scale, isometric high overhead 3/4 view from the front. Center x positions 12.5%,37.5%,62.5%,87.5%, row centers at y 25% and 75%. Every drawing must stay inside the middle 78% of its own cell. Large transparent unpainted margins and gutters. No grid lines and no backdrop. Distinct beautiful silhouettes, readable at 80px. Painterly hand inked gouache style, bright rimlit colors, dark indigo definition along edges and main roofs, warm sun from upper left. Each little settlement made of one prominent landmark and three clustered small buildings on a very small oval of ground with a few conifers or palms, self-contained like a detailed miniature, no plinths. 
Top row from left to right:
1 pastoral stone cottages with orange roofs and prominent white windmill amid golden grain
2 a black and red iron foundry built of volcanic stone with two glowing furnaces
3 blue-roofed harbor town with a tall white lighthouse and one small sailboat at a dock
4 a fortified wind-swept green keep with tall emerald pennant and two slim spires
Bottom row from left to right:
5 enormous enchanted purple canopy tree above dark forest village
6 a snowy alpine lakeside hamlet of icy blue towers and snow-covered pine trees
7 a brilliant white citadel with domes, golden roofs and towering sun spire
8 compact ochre sandstone desert market with red awnings, ivory dome and two palm trees.
NO scenery behind, NO rectangle around individual drawings, NO labels, NO characters, NO words, NO letterforms, NO badges, NO numeric labels, NO white sticker outline, no extra sprites. Each miniature isolated to use as an in-game location icon.
```

## 三国の国章　[Crests.png](../Assets/Farland/Presentation/Resources/Art/Crests.png)

左からグレンザ、リュネリア、セフィルの順で使う透過画像です。

```text
Use case: stylized-concept. Asset type: carefully painted UI insignia for an original high fantasy Japanese tactical RPG. One horizontal WIDE transparent PNG sprite atlas, 3:1 aspect, containing EXACTLY THREE separate distinct miniature heraldic shield emblems lined up in one single row, equally large, centered at x16.67%,50%,83.33%, y50%. Each ornament is entirely inside its own cell with air around. Matching silhouette, beautifully engraved antique gilded gold edges on a gently pointed medieval kite shield with metallic enamel surface and a small diamond jewel at the crown, absolutely front-on. Very legible high-contrast simple graphic motifs, all sharp and bold, easily identifiable at 48px. 
Left: on crimson red enamel a bright gold stylized upward swept flame with three tongues.
Center: on sapphire blue enamel a silver pearlescent curling ocean wave around a single water droplet.
Right: on deep emerald green enamel an elegant stylized golden feathered wing sweeping upwards and right like a gust of wind.
Keep colors separated, perfectly centered symbols, unified gold filigree. A subtly shaded, finely hand-painted, premium metallic finish. Complete shields with the tips and ornaments fully visible. Background must be transparent, no backdrop, no extra badges, no characters, no letters or words, no numbers, no caption or logo.
```

## プレイヤーアイコン 1〜4　[FacesDawn.png](../Assets/Farland/Presentation/Resources/Art/FacesDawn.png)

[Portraits.png](../Assets/Farland/Presentation/Resources/Art/Portraits.png) を作画と構図の参考にして、新しい4人を描きました。

```text
Use case: stylized-concept. Asset type: a single transparent square PNG portrait atlas for four playable adult adventurers in an original Japanese fantasy tactical RPG. Image 1 is a project reference for the drawing style and shoulder crop only. Create FOUR entirely new adult people, all different from the two in the reference. 
Layout extremely important: a perfect 2 by 2 square grid, one separate square portrait centered within EACH quadrant. The four equally sized visible busts are at centers (25%,25%),(75%,25%),(25%,75%),(75%,75%). Maintain a narrow gap of pure transparency along the horizontal and vertical center axes. The complete hair silhouette of each person and the visible shoulders must fit in that person's quadrant. Heads are large, crowns near the top and armored shoulders reaching down to the very bottom of the cell, same silhouette scale as the left example. Head and shoulders only, no hands, no weapons. Eyes near 42% down their cell. Each looks toward the RIGHT, same angle as the silver haired woman in the reference, attractive expressive three-quarter view with both eyes visible.
Art direction: match the existing portraits' polished semi-realistic Japanese fantasy illustration. Painterly sculpted shading, sophisticated fine dark contours, vivid irises, individual flowing hair strands, small glints in engraved metals, elegant fabrics, sharp silhouettes. Dignified, memorable faces with distinct backgrounds and professions. These are fully clothed adult heroes with practically covered chests.
Top left: a handsome adult male royal swordsman of about 26 with windswept short midnight-blue hair, cobalt blue eyes, a crisp navy high collar and silver steel shoulder guards trimmed in gold. A calm leader.
Top right: a young adult woman warrior about 24 with vibrant red hair in a thick braided knot, amber eyes, freckles, ruby-red cloak, burnished brass plate gorget and a mischievous smile.
Bottom left: a sun-browned male ranger about 30, short honey-brown wavy hair, lively hazel eyes, dark green hood down around his shoulders and worked leather shoulder armor with a brass oak leaf clasp. 
Bottom right: an adult woman sorcerer about 28 with long straight black hair with a violet sheen, amethyst eyes, a gold star circlet and a high-necked dark purple robe with intricate gold celestial embroidery.
Background must be pure transparent alpha throughout. No background panels, no shadows behind people, no halos, no borders, no crossing between cells, no text or numbers, no labels, no logos, no extra people. One square canvas, 2 rows of 2.
```

## プレイヤーアイコン 5〜8　[FacesDusk.png](../Assets/Farland/Presentation/Resources/Art/FacesDusk.png)

同じ [Portraits.png](../Assets/Farland/Presentation/Resources/Art/Portraits.png) を参考にした別の4人です。

```text
Use case: stylized-concept. Asset type: a single transparent square PNG portrait atlas for four playable adult adventurers in an original Japanese fantasy tactical RPG. Image 1 is a project reference for the drawing style and shoulder crop only. Create FOUR entirely new adult people, all different from the two in the reference. 
Layout extremely important: a perfect 2 by 2 square grid, one separate square portrait centered within EACH quadrant. The four equally sized visible busts are at centers (25%,25%),(75%,25%),(25%,75%),(75%,75%). Maintain a narrow gap of pure transparency along the horizontal and vertical center axes. The complete hair silhouette of each person and the visible shoulders must fit in that person's quadrant. Heads are large, crowns near the top and armored shoulders reaching down to the very bottom of the cell, same silhouette scale as the left example. Head and shoulders only, no hands, no weapons. Eyes near 42% down their cell. Each looks toward the RIGHT, same angle as the silver haired woman in the reference, attractive expressive three-quarter view with both eyes visible.
Art direction: match the existing portraits' polished semi-realistic Japanese fantasy illustration. Painterly sculpted shading, sophisticated fine dark contours, vivid irises, individual flowing hair strands, small glints in engraved metals, elegant fabrics, sharp silhouettes. Dignified, memorable faces with distinct backgrounds and professions. These are fully clothed adult heroes with practically covered chests.
Top left: a dignified mature silver-haired male veteran about 46, a short neatly trimmed beard, dark gray eyes, a gold ear cuff, white fur mantle over ornate teal plate armor.
Top right: a proud dark brown skinned adult woman about 29 with a beautiful rounded halo of tightly curled black hair tied up with turquoise beads, bright sea-green eyes, a gold diadem and deep teal embroidered high-collared robes. 
Bottom left: a lithe adult male wanderer of about 25, shaggy pearl white hair, warm olive skin, small pointed ears, lively emerald green eyes and a red scarf over a dark charcoal leather doublet with a small feather brooch. 
Bottom right: a serene, light-skinned female paladin about 27 with short flaxen-blonde bobbed hair swept back behind her ear, sapphire-blue eyes, a tiny golden laurel ornament, and pearl white plate armor with a golden sun clasp over a burgundy cloak.
Background must be pure transparent alpha throughout. No background panels, no shadows behind people, no halos, no borders, no crossing between cells, no text or numbers, no labels, no logos, no extra people. One square canvas, 2 rows of 2.
```

## 三国の国王

任命状では所属国に合わせて、[三国の国王の肖像](../Assets/Farland/Presentation/Resources/Art/Kings.png)から1人を表示します。左から火の国[グレンザ](tutorial/letter.png)、水の国[リュネリア](tutorial/letter-Water.png)、風の国[セフィル](tutorial/letter-Wind.png)です。王冠と外套を[各国の紋章](../Assets/Farland/Presentation/Resources/Art/Crests.png)に合わせて描き分けました。本人の属性やプレイヤーアイコンを変えても所属国で決まります。

[<img src="../Assets/Farland/Presentation/Resources/Art/Kings.png" alt="炎、波、翼の王冠を戴く三国の王" width="640">](../Assets/Farland/Presentation/Resources/Art/Kings.png)

## 剣士の手引きの案内役

[RecruitAdvisor.png](../Assets/Farland/Presentation/Resources/Art/RecruitAdvisor.png)

[<img src="../Assets/Farland/Presentation/Resources/Art/RecruitAdvisor.png" alt="新米剣士を案内する女性の4つの表情" width="260">](../Assets/Farland/Presentation/Resources/Art/RecruitAdvisor.png)

新米剣士を迎える先輩役として、栗色の三つ編みと翼の髪飾り、青緑の外套と金の留め具を身につけた女性を描きました。小さなアイコンでも目元と口元の変化が分かるよう、顔の位置と向きは4枚ともそろえています。

| 透過画像上の位置 | 表情 | ゲーム内での表示 |
| --- | --- | --- |
| 左上 | 笑顔で歓迎する | [草原の出会い](tutorial/route.png)、[星冠の霊鹿を発見](tutorial/stag.png) |
| 右上 | 心配そうに呼びかける | [若葉竜に注意](tutorial/drake.png)、[逃走の再挑戦](tutorial/retreat.png) |
| 左下 | 目を閉じて喜ぶ | [レベルアップ](tutorial/level.png)、[初めての強打](tutorial/used.png) |
| 右下 | 落ち着いて助言する | [武具店](tutorial/shop.png)、[強打の習得方法](tutorial/book.png) |

[RecruitGuide.cs](../Assets/Farland/Presentation/RecruitGuide.cs) が場面に応じて上下左右の4区画から表情を選びます。プレイヤーが選べる9種類の顔と街の住民はそれぞれ別の画像を使います。
