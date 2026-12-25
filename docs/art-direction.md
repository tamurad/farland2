# 戦闘用イラストの生成記録

組み込みの画像生成ツール（image_gen）で作成。保存先は `Assets/Farland/Presentation/Resources/Art/`。キャラクター、顔、待機ポーズは背景透過 PNG。遠景と石畳は不透明 PNG。

`Azure` と `Crimson` は左上から構え、低い構え、振り上げ、疾走、突き、振り抜き、被弾、回避、膝をついた状態の順。原画は両者とも右向きで、敵だけを描画時に反転する。`Breeze` は上段が味方、下段が敵の待機動作。`Portraits` は左が味方、右が敵。いずれもソース画像をそのまま利用し、描画時に必要な領域を選択する。

画像の差し替え時はキャラクター定義（`Azure.asset`、`Crimson.asset`）の Frames で切り出し座標と足元の基準点を確認する。実画像は戦闘用が 1254 × 1254、待機用と顔が 1774 × 887。プロンプトの指定解像度とは異なる場合がある。

## 生成プロンプト

### [Azure.png](../Assets/Farland/Presentation/Resources/Art/Azure.png)

参照画像はなし。

```text
Use case: stylized-concept. Final production battle sprite atlas for an original tactical fantasy RPG. Transparent background PNG, square 1536 x 1536. Exactly NINE separate complete full-body drawings of the SAME character in a perfectly aligned THREE column by THREE row invisible regular grid, each confined with padding within its own square tile. Each pose independent, never touching, no frames, lettering, labels, symbols outside the character, shadows on the ground, FX, background or decoration. All boots, hair, cloak and blade tips visible inside their tiles, including on edges. All facing RIGHT, mostly side profile with a slight 3/4 front turn to show the face. A beautiful strong adult female sword knight with flowing silver-white hair, high ponytail tied with a bright blue ribbon, determined turquoise eyes and uncovered face. Fitted polished silver and gold engraved plate armor, rounded ivory pauldrons, blue sapphire brooch, cobalt royal-blue split riding coat and flowing blue half cape with gold trim, navy trousers, silver tall armored boots. Holds one straight gleaming silver arming sword with a golden hilt. Very high quality Japanese anime tactical RPG game graphics, hand inked clean line art, graceful dynamic anatomy six heads tall, vibrant cel shading with rich occlusion shadows and glints of golden rimlight, high contrast shape language, polished like deluxe hand-drawn animation. NOT chibi, not pixel art, not 3D render. Keep consistent proportions and costume in every drawing, same scale heads. Each of the following 9 poses is a distinct keyframe, 3 drawings per row.
Row 1: (1) Standing in a strong battle-ready guard, legs apart, sword held diagonally forward and up towards right, cape rippling left. (2) same guard breathing slightly lower, cape lifted, blade lowered a bit. (3) winding up, bending knees and lifting sword up behind head to strike.
Row 2: (4) explosive short sprint leaning toward right sword back, ponytail trailing. (5) ATTACK deep lunge RIGHT one knee bent, arm and sword fully extended horizontally to right, cape streaming left. (6) Follow through slash, blade pointing diagonally DOWN right, forward bent.
Row 3: (7) taking damage, flinching and arching backward toward left with pained expression. (8) dodge by hopping backwards facing right, boots lifted and cloak flying. (9) defeated exhausted, kneeling on one knee with head bowed, braced on sword touching ground. 
Strict regular 3x3. No background, real alpha. Do not draw a ground line.
```

### [Crimson.png](../Assets/Farland/Presentation/Resources/Art/Crimson.png)

参照画像はAzure.png。

```text
Use case: stylized-concept. Create the rival's new atlas for this original game. Use the attached sprite sheet solely as an art direction and pose-layout reference for matching the game. Replace the female knight with a very different adult male warrior in every single pose. His identity: a tall athletic, handsome and intimidating noble duelist in his thirties. Dark raven-black hair swept back with some loose bangs over his strong face, short beard stubble, piercing amber eyes and a scar on his cheek. Exposed face. Sharp dark charcoal gunmetal plate armor with beautiful intricate brass edges, large gold and black pauldrons, dark red scarf at the neck, rich vermilion crimson flowing cape with a gold geometric hem, black leather boots with bronze greaves, black pants. He wields a single broad steel longsword with a chunky golden guard. Dramatic warm edge light, detailed high-end hand-inked anime tactical JRPG character art. Consistent proportions and costume throughout. No blue or white hair, no horns or helmet. Exactly nine full body sprites, in the SAME 3x3 layout, each facing RIGHT (we mirror later in code). Use a perfect square canvas. Transparent PNG alpha, no ground, text, labels, square outlines, FX, or background at all. Clean hard edges. Crucial: each figure completely separate, its own clear margin, do not clip anything. Maintain clear space between tips of swords and the next sprite. All figures facing right.
Row 1: 1 Strong standing guard, sword angled upward to right. 2 lowered guard cape lifting toward left. 3 Wind up sword lifted over head.
Row 2: 4 Leaning forward, sprinting to right. 5 Full attack, thrusting sword directly in front horizontally towards RIGHT, in deep lunge. 6 Follow through with sword pointed diagonally down right.
Row 3: 7 Taking a blow and recoiling backward. 8 Evasive backward hop. 9 Defeated, kneeling with head bowed, braced on sword stuck into the ground. 
No cropping, no writing. Polished professional painted cel animation frames.
```

### [Haarlen.png](../Assets/Farland/Presentation/Resources/Art/Haarlen.png)

参照画像はなし。

```text
Use case: stylized-concept. High-end Japanese fantasy tactical RPG environment, exquisite hand-painted anime background art plate for a 2.5D game. Square, full bleed with no borders. The view from high up looking across a magnificent European mountain kingdom at the very end of golden hour. Rich luminous scene with very atmospheric aerial perspective. A fantastic intricate slender, many-spired white stone citadel with pointed dark slate blue roofs and warm lit windows rising on a steep rocky cliff in the LEFT third, its highest spire about 30% from the top, tiny flags. An arched viaduct winds around the base toward a storybook town with clustered roofs and warm window lights far below, pine-covered slopes and distant lavender and dusty peach blue mountain silhouettes recede along both sides of a valley. The sun is a small bright disk low in a sweeping luminous gap between clouds just right of center at 53 percent down the picture, casting molten golden light over the valley river and the edges of the clouds, warm rim light and rays, a few distant birds. Enveloping glowing coral rose and apricot clouds on the horizon softening upwards to deep midnight indigo and warm purple at the high sky; rich cool shaded mountains on right side. Lower third filled with distant misty violet blue valley and treetops and tiny rooftops far beneath. Majestic, nostalgic, painterly brushwork, cohesive visual hierarchy, highly detailed but soft depth. NO foreground, no ground plane to stand on, no foreground railing, no close objects or figures, no UI, no letters or text, no frame, no labels or logos. It is scenery only.
```

### [Ashlar.png](../Assets/Farland/Presentation/Resources/Art/Ashlar.png)

参照画像はなし。

```text
Use case: stylized-concept. Create a square SEAMLESS TILEABLE diffuse texture for the surface of a fantasy JRPG stone bridge in Unity. Perfect straight-down orthographic top down material albedo, no perspective whatsoever. A richly hand painted pattern of large individual medieval cut stone pavers: about 10 horizontal staggered rows of slightly irregular wide rectangular ashlar flagstones, a mix of 5 to 7 stones per row in different lengths, long horizontal grout lines. Beautifully painted like a Japanese anime background artist. Slightly weathered chiseled edges and chipped corners, fine small cracks and a little dark moss between a few stones. Beveled bright upper lips with narrow warm highlights, subtle occlusion along grouting, the stone faces have quiet broad brushstrokes and mineral variation. Inky deep muted bluish violet-grey and warm dusty lavender midtones with hints of amber ochre. Moderately dark, subtle contrast between stones, thin slightly darker blue seams. Neutral even exposure across the entire image, absolutely no cast shadows, no vignette, no gradient, no sunny patches, no scene elements, no trim, no grass, no symbols, no words, no borders. Fill the canvas to all edges with the repeating paving texture, tile horizontally and vertically.
```

### [Portraits.png](../Assets/Farland/Presentation/Resources/Art/Portraits.png)

参照画像はAzure.png、Crimson.png。

```text
Use case: stylized-concept. Original tactical RPG in-game portrait assets of the two adults in the supplied two sprite sheet references, one bust for each character. Create one WIDE landscape transparent PNG, exactly TWO large detailed illustrated bust portraits side by side. LEFT half the young adult silver-white haired female knight with her high ponytail, cobalt blue ribbon, ivory and gold armor and sapphire, turquoise eyes facing INWARD and looking to the RIGHT very determined, fierce and heroic. RIGHT half the mature male rival with windswept dark hair, stubble, scar, amber eyes, dark bronze armor and red scarf looking to the LEFT with his head in 3/4 view, scowling with confidence. Natural realistic anime human proportions. No helmets. Top-tier Japanese anime fantasy strategy game character portraits, sumptuous crisp line art, rich cel shading with subtle painted variation, glints of late golden sunlight on their hair and eyes, elaborate materials, gorgeous and very readable. BUST close-ups, frame at upper chest. Each head should fill its own half. Include the top of each head, some transparent margin above the hair. Both eyes visible on each face. Keep symmetrical scale, faces centered in respective halves, eyes level at same height around 44 percent down. The shoulders, hair and clothing of the two characters must NEVER touch: leave a clean vertical column of TRANSPARENCY at the midpoint separating them so each can be used independently. No other characters. No sword, hands, frames, panels, scenery, backdrop, shadow, color stripes, text or effects whatsoever, only the two bust portraits on genuine transparent alpha.
```

### [Breeze.png](../Assets/Farland/Presentation/Resources/Art/Breeze.png)

参照画像はAzure.png、Crimson.png。

```text
Use case: stylized-concept. Production idle animation loops, hand drawn full-body game sprites. Use the TOP LEFT standing guard poses from the two attached character sheets. Create a WIDE transparent PNG atlas in an EXACT 4-column by 2-row invisible square-cell grid. Exactly eight complete sprites aligned in two horizontal rows, no overlap. Row 1 only the silver-haired blue-caped knight, row 2 only the adult black-haired red-caped knight. Each row shows four consecutive frames of the SAME standing combat-ready pose of the SAME character from the top left of the corresponding reference. ALL face right. Stay extremely faithful to the reference's detailed Japanese anime style, colors, faces, proportions, engraved armor, hair, weapons, and capes. Their grounded boots are planted at IDENTICAL positions inside each cell, feet apart, knees slightly bent, rear foot at 27% width, lead foot at 77%, boot soles at 95% height. Maintain consistent leg, hip, shoulder and head placement in every frame. A clear unobstructed face and silhouette in every image. Both hands hold the single sword at waist height in front, the blade extended diagonally upward toward the upper right. This is a subtle breathing and cloak flutter cycle, not an attack. Animate it as follows across each row, left to right:
1) Standing ready just like top left sprite, sword at 46 degrees above horizontal, long cape curls down to left.
2) Breeze starts to lift cape hem on left, a little wave of fabric and hair behind, sword tilted up at 41 degrees.
3) Cape flies out left billowing and revealing trailing boot, hair lifts in the wind. Shoulders dip slightly. Blade at 36 degrees above horizontal.
4) Lowest point of breathing cycle, knees slightly more bent, cape and hair at fully windblown positions, blade at 31 degrees.
L/R alignment and consistent clothing across all 4 frames of each character are essential. Full body visible in every single tile, nothing cropped, NO text, labels, watermarks, borders, ground shadows, background, grid lines or FX. Clean alpha cutouts. Transparent background.
```
