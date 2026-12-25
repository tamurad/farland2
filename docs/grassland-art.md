# そよ風の草原の画像素材

[戦闘画面と魔物の一覧](grassland.md) ・ [保存先の Art フォルダ](../Assets/Farland/Presentation/Resources/Art/)

背景1枚、魔物のシート6枚と槌の原画を組み込みの画像生成ツール（image_gen）で作成しました。背景は不透明、魔物は透過PNGです。以下に使用したプロンプトを記載します。

## [Grassland.png](../Assets/Farland/Presentation/Resources/Art/Grassland.png)

[FieldStage.cs](../Assets/Farland/Presentation/FieldStage.cs) で草原の横長の原画から戦闘ごとに異なる場所を切り出します。出撃先のサムネイルにも同じ原画を使用します。

```text
Use case: stylized-concept. Asset type: a single ultra wide seamless-looking environment illustration for an original HD-2D pixel art fantasy JRPG video game. This is the exploration and battle field just outside sunny rural Haarlen, a peaceful spring meadow for the first adventure. Render a WIDE panoramic landscape 2:1, high fidelity hand painted pixel art with remarkably beautiful layers of depth, clearly delineated clusters of visible tiny pixels and detailed dappled lighting, traditional Japanese fantasy RPG aesthetic. Environment ONLY without characters or UI.
Camera: a side-on view across slightly elevated rolling ground, like the backdrop for side-view battles. Across the TOP 30 percent is a brilliant soft azure sky with billowing sunlit cream clouds, blue mountains, birds like distant pinpricks and atmospheric haze. Small distant landmarks along the skyline: a windmill with sails on a hill on the LEFT, the tiny red-roofed timber town with a tall church steeple in the DISTANCE, and a tiny ancient stone arch bridge almost hidden between trees to the RIGHT. Warm sun from upper left. At 33–45% height from top there is a row of soft green hedges, scattered trees, low stone walls, weathered fence posts along wheat fields; these landmarks are well behind the playable area. Vistas, environmental storytelling, abundant delicate blue white yellow wildflowers.
ESSENTIAL: Center/lower 45–78% height is a wide, gently sunlit, level, unobstructed grassy clearing with a broad light ochre well-travelled dirt path running almost horizontally from LEFT EDGE to RIGHT EDGE, mottled soft sun over grass, small stones. Leave it open for adding small game characters later. Bottom 20% closest foreground can have gorgeous rich dark grass blades, daisies, rocks, deep blue tree shadows for depth. The open changing ground path must stretch across the whole frame horizontally with no blockers. The player can pan to any horizontal position. Lush natural midtones of leaf green, teal shadows, honey gold, blue distance, luminous nostalgic refined summer afternoon. No living characters, people, player, creatures, animals, signs, flags, letters, labels, nameplate, interface, borders, vignettes, maps, grid or watermarks. No extreme fisheye, no isometric view, no vertical path into distance, no obvious tiling.
```

## 魔物のシート

各シートのプロンプトは、以下の共通部分に、そのシート用の上下2行を続けたものです。左から通常待機、別の待機姿勢、攻撃、被弾の順です。[MonsterArt.cs](../Assets/Farland/Presentation/Combat/MonsterArt.cs) で各コマの実際の輪郭に合わせて切り出し範囲を指定しています。

```text
Use case: stylized-concept. Asset type: high quality fantasy RPG pixel sprite animation ATLAS. Draw a wide transparent PNG, aspect ratio exactly 2:1. Layout is a precise invisible grid with FOUR equal square columns and TWO equal rows. Draw EXACTLY 8 sprites, one centered in each square, with a large transparent gap around each one on all sides. Centers x=12.5%,37.5%,62.5%,87.5%, centers y=25%,75%. No clipping. No ground, no shadow, no scenery, no floor, no borders, no labels or text, no effects outside the body. Real alpha transparency between all the characters. Entire silhouettes, feet, wings, ears, tails stay inside their own cell; characters never touch.
Style: beautiful original HD-2D fantasy JRPG monster pixel art. Crisp intentional chunky pixel clusters, dark blue-brown outline 1 virtual pixel, gorgeous colored highlights from upper left and violet shadow ramps. Readable bold silhouettes like a polished pixel painting, approximately 96 virtual pixels per creature. Charm with a little fierceness. A bright meadow in spring is the context but DO NOT draw any background. Side view, small amount of 3/4, ALL FACING THE LEFT SIDE OF THE IMAGE. These are two species. Each row shows four hand-drawn animation poses of THE SAME individual, same scale, design, colors, number of legs, consistent proportions and markings across each row. Each pose is a complete individual drawing. The four columns in order are: resting ready stance, alternate idle/anticipation pose, dynamic forward attack to the LEFT, and an eyes-closed flinch knocked back after being hit.
```

### [MonstersDew.png](../Assets/Farland/Presentation/Resources/Art/MonstersDew.png)　スライムとツノウサギ

```text
TOP ROW (4 poses): a low wide lumpy translucent lagoon-blue slime with a little pair of fresh green leaves sticking out of the top right side, two luminous golden oval eyes set deep within a navy blue core, tiny glints, bubbles inside, no mouth. Unique amoeba with puddle-like lobes. Resting, upright stretching, flinging itself left with leaves trailing right, squashed down with squeezed shut eyes.
BOTTOM ROW (4 poses): a little sprightly snow-cream wild jackrabbit with one short curved golden unicorn horn pointing forwards, long tall brown-tipped ears and one amber eye visible in profile. Sitting ready, crouch ears down, bounding left horn extended, flinch with folded ears and closed eyes.
```

### [MonstersGrove.png](../Assets/Farland/Presentation/Resources/Art/MonstersGrove.png)　歩き茸とコウモリ

```text
TOP ROW (4 poses): A little mushroom monster with a domed scarlet mushroom cap with ivory spots, dark walnut face with small bright gold eyes beneath cap, short ochre root arms, pair of stubby feet, little green leaf collar. Upright, cap bowed, charging left cap-first, flinch with cap tipped back.
BOTTOM ROW (4 poses): a small bat with dark midnight indigo fur, violet leathery wings with pink membranes, prominent orange eyes and tiny fangs, no clothes. Hover with wings high, wings down, diving fast to the left mouth open, flinch with wings folding in.
```

### [MonstersPollen.png](../Assets/Farland/Presentation/Resources/Art/MonstersPollen.png)　琥珀バチとコケガメ

```text
TOP ROW (4 poses): Amber-banded giant honeybee with chunky ochre and black striped abdomen, six tiny pointed legs, two antennae, bright angry turquoise faceted eyes, pale iridescent white insect wings. Hover with wings raised, wings down, charge to left with sharp stinger curled forward under the body, flinch with wings held in.
BOTTOM ROW (4 poses): A small stout tortoise with a mossy overgrown slate rock shell, two white daisies on the back, ochre reptile legs and head, large bright green eye. Defiant idle, head slightly tucked, charging left with mouth open, flinch with head mostly withdrawn.
```

### [MonstersBriar.png](../Assets/Farland/Presentation/Resources/Art/MonstersBriar.png)　火ギツネとウリボア

```text
TOP ROW (4 poses): Small four-legged red fox kit, vibrant orange fur, cream breast and ruff, dark paws and ears, a single bushy tail with golden flame at the tip, turquoise eyes, no accessories. Vigilant stance, crouched with tail raised, leaping attack to the left jaws open, flinch eyes closed.
BOTTOM ROW (4 poses): Young russet wild boar with two upward curving ivory tusks, stocky dark brown fur, two ochre stripes on its back, a pink snout and a tall spiky chestnut mane. Idle, head lowered braced, charging forward to the left tusks first, flinch eyes closed.
```

### [MonstersHills.png](../Assets/Farland/Presentation/Resources/Art/MonstersHills.png)　野オオカミと若葉竜

```text
TOP ROW (4 poses): A lean four-legged silver-gray forest wolf with navy mane and white underbelly, black paws, yellow eyes, lupine snout, fangs and pointed ears, one bushy gray tail. Vigilant idle, low growl, pouncing with jaws spread open to left, flinching backward eyes closed.
BOTTOM ROW (4 poses): An adorable yet fierce emerald dragon hatchling. Two tiny golden horns, tiny fern green batlike wings with lime membranes, pale gold belly and a curved emerald tail, expressive amber eyes, sturdy little legs. Resting ready stance, wings raised, leaping left jaws open, flinching with eyes closed and wings folded.
```

## [MonstersOmen.png](../Assets/Farland/Presentation/Resources/Art/MonstersOmen.png)

既存の魔物シートを参照し、組み込みの画像生成ツール（image_gen）で作成した透過PNGです。上段がミミック、下段が星冠の霊鹿です。各段の4コマを [MonsterArt.cs](../Assets/Farland/Presentation/Combat/MonsterArt.cs) で指定しています。

```text
Edit our game's attached original monster sheet. Keep the existing 2:1 wide transparent canvas, EXACT 4 columns by 2 rows layout, left-facing orientation, pixel detail, perspective, cheerful HD-2D JRPG palette, animation logic, outline weight and quality. Replace the wolf row and the green dragon row completely with 2 NEW original creatures detailed below. Exactly 8 full-body sprites on true transparent alpha. 4 equal invisible square cells in each row. Keep ample transparent gutters and padding on every side so whole silhouettes never touch the canvas edge or another cell. In each row use the SAME individual in four coherent, distinct poses, same physical scale, face, markings, details. Gorgeous crisp pixel clusters and intentional colored shadows in indigo, strong dark clean contour, warm highlights from top left, lavish fantasy art. No scenery, words, numbering, floor, cast shadows, lines, borders, grid, detached particles or other objects. All face to the LEFT of the image, slightly 3/4.
TOP ROW 4 poses of a treasure chest MIMIC from the side, gold-edged domed red mahogany chest, four little brassy clawed feet, one brass keyhole shield at center, emerald inset corner studs and sculpted corner plates, cartoonishly menacing. First cell: idle, top lid lifted halfway with glowing amber eyes peering from inside and two rows of big ivory fangs along opening, curved ruby tongue. Second cell: alternate idle, identical chest tightly SHUT just like a beautiful ordinary treasure chest, hide ALL eyes, tongue and teeth under lid. Third: springs and lunges LEFT with lid wide open, hungry fangs and red tongue extending like a whip toward LEFT. Fourth: hurt recoil, chest tipping back to the right on its back feet, lid crooked, eyes squeezed shut, cringing with a few teeth showing.
BOTTOM ROW 4 poses of a tiny elegant celestial STAR STAG spirit, noble white deer with slender lavender shaded legs, sapphire hooves, deep midnight-indigo mane and flowing short plume tail with cyan tips, a small gold four-pointed star on the shoulder and a matching forehead jewel, luminous ice blue branching crystalline antlers with gold tips like a crown, sharp bright turquoise eyes. No wings. First cell: resting alert on all four feet, gazing left. Second: same stag bows head lowering its antlers for a charge, foreleg bent. Third: leaps powerfully to the left, head tipped forward with luminous antlers leading the attack. Fourth: flinching, eyes closed and rearing backward onto hind legs. Keep the full branched antlers inside each square. In both rows, preserve a little clear space above, below, left and right of every silhouette.
```

## [ForgedHammer.png](../Assets/Farland/Presentation/Resources/Art/ForgedHammer.png)

[武具店の装備原画](../Assets/Farland/Presentation/Resources/Art/Equipment.png)を参照し、組み込みの画像生成ツール（image_gen）で作成した透過PNGです。手元を支点に戦闘中の姿勢に合わせて回転させます。

```text
Edit the provided equipment atlas from our original fantasy JRPG. Isolate only the large two-faced blacksmith's HAMMER from the TOP RIGHT square, redraw and refine it for a HD-2D in-battle weapon sprite to be held by our knight. Draw exactly ONE complete war hammer occupying about 92% of height in a square transparent PNG, no other items. IMPORTANT change its orientation for the equipment rig: The very straight handle must be STRICTLY VERTICAL at the horizontal center of the canvas (along X=50% all the way from top to bottom), the whole double-ended head spans HORIZONTALLY across the top like an upright capital T. No tilting or 45 degrees rotation. Shaft in frontal elevation; use a small amount of perspective only on the head, reveal a sliver of top face and the far right striking face.
A BIG, rugged, extremely heavy rectangular forged dark gunmetal iron double-sided sledgehammer with a striking silhouette. The head spans 77% of canvas width and 36% of total height. Powerful, square-ended broad impact plates at left and right with stepped flanges and massive silver bevels, small chips. Deep midnight slate-blue facets with cool silver edges catching light from upper left, angular negative notches below both flanges and strong dark contour lines. Two burnished antiqued bronze reinforcement bands with bright large square rivets. In middle of iron block a heavy dark socket with one bold simple brass four-pointed star forging mark in a diamond (not text). Clearly designed for an artisan, grounded, worn, no magic. Sharply defined and readable at very small 64px sprite scale. Thick dark walnut handle with oxblood brown leather grip and narrow brass collars at the top and base, handle width about 8% of image width. Match the illustrated reference's beautiful hand drawn 32-bit fantasy pixel art with visibly defined clusters and a highly readable value range. Whole silhouette inside canvas, a few pixels of transparent padding all around. True transparent alpha, absolutely no background, glow, shadows outside the object, sparks, text, labels, floor, hand, character, grid or other accessories.
```
