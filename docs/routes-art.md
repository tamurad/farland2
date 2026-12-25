# ルセナ・ソルヴァン・サフラの作画記録

[広場と住民の比較](towns.md) ・ [既存の街の生成記録](markets-art.md) ・ [使用画像](../Assets/Farland/Presentation/Resources/Art/)

組み込みの `image_gen` で制作しました。昼の全景を基に朝・夕方・夜を作り、店と宿の位置を固定しています。人物の会話用立ち絵と9コマの仕草は透過PNGです。各素材で使用した参照画像と指示文を記します。

## 雪灯の街　ルセナ

[街データ](../Assets/Farland/Presentation/Resources/Towns/Lusena.asset) ・ [BGM GlacialFerry](../Assets/Farland/Presentation/Resources/GlacialFerry.wav)

### LusenaTown

[LusenaTown.png](../Assets/Farland/Presentation/Resources/Art/LusenaTown.png)　不透明　参照画像 [HaarlenTown.png](../Assets/Farland/Presentation/Resources/Art/HaarlenTown.png)

```text
Use case: stylized-concept. Asset: an original playable background for an HD-2D roleplaying game, portrait 4:5 full bleed. The input is a visual style and playable layout reference. Repaint as a completely different place. Keep the same elevated, pulled-back camera, fine hand-painted architectural details, luminous graded distances, subtly pixel-textured edges and polished light. Design a northern winter village on the shore of a glassy cobalt glacial lake below snow crystals and spiky white mountains. Deeply stacked snowy slate-blue gables, low grey stone, dark stained timber, elaborate Nordic woodcarving, silver icicle trim, snow-laden firs and red rowan berries. A large wooden waterwheel rising to the left of a thin waterfall, a red wooden ferry moored at the shore, and a snow bridge. Bright, crisp, sunny winter midday, warm window lights in clear cold air. The lower half is a ploughed grey cobble village plaza with scattered snow along the outer edges; the central feature is a small blue ice carving of a lake bird on a low round stone pedestal. Frame the bottom corners with snowy firs. Keep tiny distant roofs and sky in the upper quarter, a weapons storefront with a gold crossed swords pictogram directly over its door on the LEFT (26% from left, 40% from top) and an inn with a tankard pictogram on the RIGHT (75% from left, 40% from top). A path recedes between them. Put a small landmark in the middle at y=50%. The lower half is a broad level unoccupied town plaza with generous unbroken paving at y=55–78% for animated characters and only narrow props on its edges. Make each distinct architectural material legible. No lettering, numbers, people, human figures, creatures, logos, text, UI, frame or watermark. No modern objects.
```

### LusenaTownMorning

[LusenaTownMorning.png](../Assets/Farland/Presentation/Resources/Art/LusenaTownMorning.png)　不透明　参照画像 [LusenaTown.png](../Assets/Farland/Presentation/Resources/Art/LusenaTown.png)

```text
Use case: lighting-weather. Relight this exact HD-2D portrait RPG background as a second time-of-day state. It is early dawn, just as the first rays of low, soft rose-gold sunlight skim the tallest roofs from the right edge. Blushing pink, peach and lavender clouds, pale blue distance, airy thin mist between hills, luminous rim light and long violet-blue shadows. The square is still mostly in cool luminous shade, a few windows remain lit. Change illumination, atmosphere, shadows, lamps and sky only. Every roof, shop, hanging sign, arch, path, ornament and landmark must stay unchanged and pixel-registered to this image. Match the fine hand-painted textures, unobstructed paved plaza, 4:5 framing, viewpoint and style exactly. No crops, text, UI, people, animals or new buildings.
```

### LusenaTownEvening

[LusenaTownEvening.png](../Assets/Farland/Presentation/Resources/Art/LusenaTownEvening.png)　不透明　参照画像 [LusenaTown.png](../Assets/Farland/Presentation/Resources/Art/LusenaTown.png)

```text
Use case: lighting-weather. Relight this exact HD-2D portrait RPG background as a second time-of-day state. End of day at fiery orange sunset. Show coral and crimson clouds striped across the glowing amber horizon, a rose-magenta sky, honey rim lighting on rooftops, deep mauve shadows stretching into the square. Window lights and shop lanterns have just come on in small amber pools. The sunset should feel vivid and clearly distinct from dawn. Change illumination, atmosphere, shadows, lamps and sky only. Every roof, shop, hanging sign, arch, path, ornament and landmark must stay unchanged and pixel-registered to this image. Match the fine hand-painted textures, unobstructed paved plaza, 4:5 framing, viewpoint and style exactly. No crops, text, UI, people, animals or new buildings.
```

### LusenaTownNight

[LusenaTownNight.png](../Assets/Farland/Presentation/Resources/Art/LusenaTownNight.png)　不透明　参照画像 [LusenaTown.png](../Assets/Farland/Presentation/Resources/Art/LusenaTown.png)

```text
Use case: lighting-weather. Relight this exact HD-2D portrait RPG background as a second time-of-day state. Deep, peaceful starlit midnight with an inky sapphire sky and tiny crisp stars above. Clear blue moonlight picking out silhouettes, rich indigo shadows, scattered warm lit windows with mellow amber and gilded halos from old lamps softly reflected in the stones. Dark yet legible for playing in. No daylight, no sun, no sunset. Change illumination, atmosphere, shadows, lamps and sky only. Every roof, shop, hanging sign, arch, path, ornament and landmark must stay unchanged and pixel-registered to this image. Match the fine hand-painted textures, unobstructed paved plaza, 4:5 framing, viewpoint and style exactly. No crops, text, UI, people, animals or new buildings.
```

### Noela

[Noela.png](../Assets/Farland/Presentation/Resources/Art/Noela.png)　透過　参照画像 [Nerea.png](../Assets/Farland/Presentation/Resources/Art/Nerea.png)

```text
Use case: stylized-concept. Asset: one square portrait cutout for the shop and dialogue window of a Japanese fantasy tactical role-playing game. The provided portrait is a brushwork and proportion guide ONLY. Paint a different person with an original silhouette, face, expression, clothing and pose. Noela is a strong confident 32-year-old northern woman, with snow-freckled cheeks, grey-green eyes and thick ginger hair in a single side braid, pale cream short sheepskin collar on an ice-blue quilted work coat, silver clasp, a practical brown leather belt and charcoal fingerless gloves. Her lips form a conspiratorial smile. She shows a small translucent ice sculpture of a swan cupped gently in one hand. Adult believable anatomy and face, modest eyes and natural nose, midway between a painted historical storybook and mature manga. Supple narrow hand-inked warm brown outlines of varied width, restrained layers of watercolor and matte gouache, confident locks of hair, elegant readable folds in cloth. Waist-up centered, top of head visible with very little empty space above, face in the upper third of the square, complete shoulders, lower torso cut by bottom edge. Isolated clean silhouette with genuinely transparent background. No text, scenery, frame, extra figures or shadow, no photorealism, no glossy 3D.
```

### NoelaIdle

[NoelaIdle.png](../Assets/Farland/Presentation/Resources/Art/NoelaIdle.png)　透過　参照画像 [Noela.png](../Assets/Farland/Presentation/Resources/Art/Noela.png)、[NereaIdle.png](../Assets/Farland/Presentation/Resources/Art/NereaIdle.png)

```text
Use case: game sprites. Return a single square production sprite sheet on a genuinely transparent background: 3 equal columns by 3 equal rows of NINE complete separate full-body sprites. First reference is the exact costume, face, hair, colors and prop for the sole character to depict. Second reference is strictly the FORMAT of the pixel art, grid, scale and idle animation poses; replace that person completely with the character in the first reference. A refined mature Japanese HD pixel-art fantasy RPG villager, about four to five heads tall; detailed boots, face and costume. In all nine poses the character is standing in snow boots, facing three quarters towards the RIGHT and holding a small pale ice-blue swan carving. Layout, read left to right top to bottom: row 1 (1) natural neutral stance with prop at waist, (2) looking down at prop, (3) raises prop a little for a closer look. Row 2 (4) prop in one hand, the other empty hand comes up to chest, (5) raises open empty hand and smiles, (6) waves gently with that empty raised hand. Row 3 (7) both hands on the prop in front, (8) smiling and starting to nod, (9) courteous slight bow from shoulders. Same stance, orientation, head size, scale and exact foot positions in EVERY cell. Full figure from top of head to soles with padding on top and bottom, generous transparent separation. Do not overlap cells. No letters, numbers, grid lines, shadows, backgrounds, ground, extra people, effects or borders.
```

### Vald

[Vald.png](../Assets/Farland/Presentation/Resources/Art/Vald.png)　透過　参照画像 [Berit.png](../Assets/Farland/Presentation/Resources/Art/Berit.png)

```text
Use case: stylized-concept. Asset: one square portrait cutout for the shop and dialogue window of a Japanese fantasy tactical role-playing game. The provided portrait is a brushwork and proportion guide ONLY. Paint a different person with an original silhouette, face, expression, clothing and pose. Vald is a lean fjord ferryman in his early fifties, strong dark eyebrows, receding cropped iron-grey hair with a short neat salt-and-pepper beard, square weathered face and warm thoughtful eyes. A red knitted wool fisherman's cap, thick navy sailor's coat, rope belt, mustard scarf tucked in, wool mittens. He holds one small brass lantern by its handle. Calm and composed, looking slightly to our left. Adult believable anatomy and face, modest eyes and natural nose, midway between a painted historical storybook and mature manga. Supple narrow hand-inked warm brown outlines of varied width, restrained layers of watercolor and matte gouache, confident locks of hair, elegant readable folds in cloth. Waist-up centered, top of head visible with very little empty space above, face in the upper third of the square, complete shoulders, lower torso cut by bottom edge. Isolated clean silhouette with genuinely transparent background. No text, scenery, frame, extra figures or shadow, no photorealism, no glossy 3D.
```

### ValdIdle

[ValdIdle.png](../Assets/Farland/Presentation/Resources/Art/ValdIdle.png)　透過　参照画像 [Vald.png](../Assets/Farland/Presentation/Resources/Art/Vald.png)、[NereaIdle.png](../Assets/Farland/Presentation/Resources/Art/NereaIdle.png)

```text
Use case: game sprites. Return a single square production sprite sheet on a genuinely transparent background: 3 equal columns by 3 equal rows of NINE complete separate full-body sprites. First reference is the exact costume, face, hair, colors and prop for the sole character to depict. Second reference is strictly the FORMAT of the pixel art, grid, scale and idle animation poses; replace that person completely with the character in the first reference. A refined mature Japanese HD pixel-art fantasy RPG villager, about four to five heads tall; detailed boots, face and costume. In all nine poses the character is sitting at rest on a low wooden ferry bollard in high sea boots, facing three quarters towards the LEFT and holding one brass lantern. Layout, read left to right top to bottom: row 1 (1) natural neutral stance with prop at waist, (2) looking down at prop, (3) raises prop a little for a closer look. Row 2 (4) prop in one hand, the other empty hand comes up to chest, (5) raises open empty hand and smiles, (6) waves gently with that empty raised hand. Row 3 (7) both hands on the prop in front, (8) smiling and starting to nod, (9) courteous slight bow from shoulders. Same stance, orientation, head size, scale and exact foot positions in EVERY cell. Full figure from top of head to soles with padding on top and bottom, generous transparent separation. Do not overlap cells. No letters, numbers, grid lines, shadows, backgrounds, ground, extra people, effects or borders.
```

## 日輪の聖都　ソルヴァン

[街データ](../Assets/Farland/Presentation/Resources/Towns/Solvane.asset) ・ [BGM SolarMeridian](../Assets/Farland/Presentation/Resources/SolarMeridian.wav)

### SolvaneTown

[SolvaneTown.png](../Assets/Farland/Presentation/Resources/Art/SolvaneTown.png)　不透明　参照画像 [HaarlenTown.png](../Assets/Farland/Presentation/Resources/Art/HaarlenTown.png)

```text
Use case: stylized-concept. Asset: an original playable background for an HD-2D roleplaying game, portrait 4:5 full bleed. The input is a visual style and playable layout reference. Repaint as a completely different place. Keep the same elevated, pulled-back camera, fine hand-painted architectural details, luminous graded distances, subtly pixel-textured edges and polished light. Create a sun-worshipping hilltop city of white limestone above a sea of soft clouds. The dominant distant landmark on the upper ridge is an intricate huge golden armillary sundial, glistening tilted interlocking brass rings on a monumental stepped stone solar observatory. Layered graceful ivory arches, sunbursts with tiny gold mosaics, navy and saffron fabric pennants, blue domed rooflines, soaring cypress trees, orange groves and white roses, a bright fresh cerulean midday sky. In the center a low marble circular reflecting pool with a bronze sun disk. Calm, regal Mediterranean fantasy, light bouncing off cream mosaic paving stones. No literal writing, no real-world religion. Keep tiny distant roofs and sky in the upper quarter, a weapons storefront with a gold crossed swords pictogram directly over its door on the LEFT (26% from left, 40% from top) and an inn with a tankard pictogram on the RIGHT (75% from left, 40% from top). A path recedes between them. Put a small landmark in the middle at y=50%. The lower half is a broad level unoccupied town plaza with generous unbroken paving at y=55–78% for animated characters and only narrow props on its edges. Make each distinct architectural material legible. No lettering, numbers, people, human figures, creatures, logos, text, UI, frame or watermark. No modern objects.
```

### SolvaneTownMorning

[SolvaneTownMorning.png](../Assets/Farland/Presentation/Resources/Art/SolvaneTownMorning.png)　不透明　参照画像 [SolvaneTown.png](../Assets/Farland/Presentation/Resources/Art/SolvaneTown.png)

```text
Use case: lighting-weather. Relight this exact HD-2D portrait RPG background as a second time-of-day state. It is early dawn, just as the first rays of low, soft rose-gold sunlight skim the tallest roofs from the right edge. Blushing pink, peach and lavender clouds, pale blue distance, airy thin mist between hills, luminous rim light and long violet-blue shadows. The square is still mostly in cool luminous shade, a few windows remain lit. Change illumination, atmosphere, shadows, lamps and sky only. Every roof, shop, hanging sign, arch, path, ornament and landmark must stay unchanged and pixel-registered to this image. Match the fine hand-painted textures, unobstructed paved plaza, 4:5 framing, viewpoint and style exactly. No crops, text, UI, people, animals or new buildings.
```

### SolvaneTownEvening

[SolvaneTownEvening.png](../Assets/Farland/Presentation/Resources/Art/SolvaneTownEvening.png)　不透明　参照画像 [SolvaneTown.png](../Assets/Farland/Presentation/Resources/Art/SolvaneTown.png)

```text
Use case: lighting-weather. Relight this exact HD-2D portrait RPG background as a second time-of-day state. End of day at fiery orange sunset. Show coral and crimson clouds striped across the glowing amber horizon, a rose-magenta sky, honey rim lighting on rooftops, deep mauve shadows stretching into the square. Window lights and shop lanterns have just come on in small amber pools. The sunset should feel vivid and clearly distinct from dawn. Change illumination, atmosphere, shadows, lamps and sky only. Every roof, shop, hanging sign, arch, path, ornament and landmark must stay unchanged and pixel-registered to this image. Match the fine hand-painted textures, unobstructed paved plaza, 4:5 framing, viewpoint and style exactly. No crops, text, UI, people, animals or new buildings.
```

### SolvaneTownNight

[SolvaneTownNight.png](../Assets/Farland/Presentation/Resources/Art/SolvaneTownNight.png)　不透明　参照画像 [SolvaneTown.png](../Assets/Farland/Presentation/Resources/Art/SolvaneTown.png)

```text
Use case: lighting-weather. Relight this exact HD-2D portrait RPG background as a second time-of-day state. Deep, peaceful starlit midnight with an inky sapphire sky and tiny crisp stars above. Clear blue moonlight picking out silhouettes, rich indigo shadows, scattered warm lit windows with mellow amber and gilded halos from old lamps softly reflected in the stones. Dark yet legible for playing in. No daylight, no sun, no sunset. Change illumination, atmosphere, shadows, lamps and sky only. Every roof, shop, hanging sign, arch, path, ornament and landmark must stay unchanged and pixel-registered to this image. Match the fine hand-painted textures, unobstructed paved plaza, 4:5 framing, viewpoint and style exactly. No crops, text, UI, people, animals or new buildings.
```

### Raul

[Raul.png](../Assets/Farland/Presentation/Resources/Art/Raul.png)　透過　参照画像 [Berit.png](../Assets/Farland/Presentation/Resources/Art/Berit.png)

```text
Use case: stylized-concept. Asset: one square portrait cutout for the shop and dialogue window of a Japanese fantasy tactical role-playing game. The provided portrait is a brushwork and proportion guide ONLY. Paint a different person with an original silhouette, face, expression, clothing and pose. Raul is a scholarly 43-year-old court astronomer, warm deep bronze skin, keen almond eyes, silvery black shoulder-length hair worn back in a low knot, neat dark goatee. A regal ivory embroidered linen coat under a midnight-blue mantle with fine simple golden arc borders. A brass astrolabe with thin engraved circles fits in his right hand. He studies the viewer with a wry, friendly half-smile. Adult believable anatomy and face, modest eyes and natural nose, midway between a painted historical storybook and mature manga. Supple narrow hand-inked warm brown outlines of varied width, restrained layers of watercolor and matte gouache, confident locks of hair, elegant readable folds in cloth. Waist-up centered, top of head visible with very little empty space above, face in the upper third of the square, complete shoulders, lower torso cut by bottom edge. Isolated clean silhouette with genuinely transparent background. No text, scenery, frame, extra figures or shadow, no photorealism, no glossy 3D.
```

### RaulIdle

[RaulIdle.png](../Assets/Farland/Presentation/Resources/Art/RaulIdle.png)　透過　参照画像 [Raul.png](../Assets/Farland/Presentation/Resources/Art/Raul.png)、[NereaIdle.png](../Assets/Farland/Presentation/Resources/Art/NereaIdle.png)

```text
Use case: game sprites. Return a single square production sprite sheet on a genuinely transparent background: 3 equal columns by 3 equal rows of NINE complete separate full-body sprites. First reference is the exact costume, face, hair, colors and prop for the sole character to depict. Second reference is strictly the FORMAT of the pixel art, grid, scale and idle animation poses; replace that person completely with the character in the first reference. A refined mature Japanese HD pixel-art fantasy RPG villager, about four to five heads tall; detailed boots, face and costume. In all nine poses the character is standing in a belted long ivory tunic and dark brown boots, facing three quarters towards the RIGHT and holding a small intricate brass astrolabe. Layout, read left to right top to bottom: row 1 (1) natural neutral stance with prop at waist, (2) looking down at prop, (3) raises prop a little for a closer look. Row 2 (4) prop in one hand, the other empty hand comes up to chest, (5) raises open empty hand and smiles, (6) waves gently with that empty raised hand. Row 3 (7) both hands on the prop in front, (8) smiling and starting to nod, (9) courteous slight bow from shoulders. Same stance, orientation, head size, scale and exact foot positions in EVERY cell. Full figure from top of head to soles with padding on top and bottom, generous transparent separation. Do not overlap cells. No letters, numbers, grid lines, shadows, backgrounds, ground, extra people, effects or borders.
```

### Elna

[Elna.png](../Assets/Farland/Presentation/Resources/Art/Elna.png)　透過　参照画像 [Nerea.png](../Assets/Farland/Presentation/Resources/Art/Nerea.png)

```text
Use case: stylized-concept. Asset: one square portrait cutout for the shop and dialogue window of a Japanese fantasy tactical role-playing game. The provided portrait is a brushwork and proportion guide ONLY. Paint a different person with an original silhouette, face, expression, clothing and pose. Elna, a disciplined woman knight of 29 with an angular jaw and small dark almond eyes, short straight black bob tucked behind one ear, calm direct gaze and restrained smile. A practical high collar, exquisite ivory and pale gold steel half-plate and royal blue under-tunic, one saffron yellow shoulder mantle fastened with a small radiant sun badge. In one articulated steel gauntlet she gently holds a single white lily by its stem. Adult believable anatomy and face, modest eyes and natural nose, midway between a painted historical storybook and mature manga. Supple narrow hand-inked warm brown outlines of varied width, restrained layers of watercolor and matte gouache, confident locks of hair, elegant readable folds in cloth. Waist-up centered, top of head visible with very little empty space above, face in the upper third of the square, complete shoulders, lower torso cut by bottom edge. Isolated clean silhouette with genuinely transparent background. No text, scenery, frame, extra figures or shadow, no photorealism, no glossy 3D.
```

### ElnaIdle

[ElnaIdle.png](../Assets/Farland/Presentation/Resources/Art/ElnaIdle.png)　透過　参照画像 [Elna.png](../Assets/Farland/Presentation/Resources/Art/Elna.png)、[NereaIdle.png](../Assets/Farland/Presentation/Resources/Art/NereaIdle.png)

```text
Use case: game sprites. Return a single square production sprite sheet on a genuinely transparent background: 3 equal columns by 3 equal rows of NINE complete separate full-body sprites. First reference is the exact costume, face, hair, colors and prop for the sole character to depict. Second reference is strictly the FORMAT of the pixel art, grid, scale and idle animation poses; replace that person completely with the character in the first reference. A refined mature Japanese HD pixel-art fantasy RPG villager, about four to five heads tall; detailed boots, face and costume. In all nine poses the character is standing in ivory greaves over steel boots, facing three quarters towards the LEFT and holding one white lily held by its stem. Layout, read left to right top to bottom: row 1 (1) natural neutral stance with prop at waist, (2) looking down at prop, (3) raises prop a little for a closer look. Row 2 (4) prop in one hand, the other empty hand comes up to chest, (5) raises open empty hand and smiles, (6) waves gently with that empty raised hand. Row 3 (7) both hands on the prop in front, (8) smiling and starting to nod, (9) courteous slight bow from shoulders. Same stance, orientation, head size, scale and exact foot positions in EVERY cell. Full figure from top of head to soles with padding on top and bottom, generous transparent separation. Do not overlap cells. No letters, numbers, grid lines, shadows, backgrounds, ground, extra people, effects or borders.
```

## 赤砂の交易街　サフラ

[街データ](../Assets/Farland/Presentation/Resources/Towns/Safra.asset) ・ [BGM RedSand](../Assets/Farland/Presentation/Resources/RedSand.wav)

### SafraTown

[SafraTown.png](../Assets/Farland/Presentation/Resources/Art/SafraTown.png)　不透明　参照画像 [HaarlenTown.png](../Assets/Farland/Presentation/Resources/Art/HaarlenTown.png)

```text
Use case: stylized-concept. Asset: an original playable background for an HD-2D roleplaying game, portrait 4:5 full bleed. The input is a visual style and playable layout reference. Repaint as a completely different place. Keep the same elevated, pulled-back camera, fine hand-painted architectural details, luminous graded distances, subtly pixel-textured edges and polished light. Design a bright prosperous desert oasis caravan city with burnt ochre sandstone arches, red clay stucco market buildings, stepped terracotta roofs, turquoise glazed geometric tiles, a few turquoise domes and deep-red patterned fabric canopies. In the distance slender date palms outline a brilliant oasis fed by an aqueduct spanning red mesas and golden dunes, framed by a monumental split rock spire natural arch. A bright dry cobalt blue sky at mid afternoon. Show a merchants' market with ceramic urns, folded patterned cloth and baskets of dates near the edges. Central feature is a low circular turquoise-tiled public well. Honey sandstone tiles across the empty plaza with sharp sunlight and palm shadows. No real world signs. Keep tiny distant roofs and sky in the upper quarter, a weapons storefront with a gold crossed swords pictogram directly over its door on the LEFT (26% from left, 40% from top) and an inn with a tankard pictogram on the RIGHT (75% from left, 40% from top). A path recedes between them. Put a small landmark in the middle at y=50%. The lower half is a broad level unoccupied town plaza with generous unbroken paving at y=55–78% for animated characters and only narrow props on its edges. Make each distinct architectural material legible. No lettering, numbers, people, human figures, creatures, logos, text, UI, frame or watermark. No modern objects.
```

### SafraTownMorning

[SafraTownMorning.png](../Assets/Farland/Presentation/Resources/Art/SafraTownMorning.png)　不透明　参照画像 [SafraTown.png](../Assets/Farland/Presentation/Resources/Art/SafraTown.png)

```text
Use case: lighting-weather. Relight this exact HD-2D portrait RPG background as a second time-of-day state. It is early dawn, just as the first rays of low, soft rose-gold sunlight skim the tallest roofs from the right edge. Blushing pink, peach and lavender clouds, pale blue distance, airy thin mist between hills, luminous rim light and long violet-blue shadows. The square is still mostly in cool luminous shade, a few windows remain lit. Change illumination, atmosphere, shadows, lamps and sky only. Every roof, shop, hanging sign, arch, path, ornament and landmark must stay unchanged and pixel-registered to this image. Match the fine hand-painted textures, unobstructed paved plaza, 4:5 framing, viewpoint and style exactly. No crops, text, UI, people, animals or new buildings.
```

### SafraTownEvening

[SafraTownEvening.png](../Assets/Farland/Presentation/Resources/Art/SafraTownEvening.png)　不透明　参照画像 [SafraTown.png](../Assets/Farland/Presentation/Resources/Art/SafraTown.png)

```text
Use case: lighting-weather. Relight this exact HD-2D portrait RPG background as a second time-of-day state. End of day at fiery orange sunset. Show coral and crimson clouds striped across the glowing amber horizon, a rose-magenta sky, honey rim lighting on rooftops, deep mauve shadows stretching into the square. Window lights and shop lanterns have just come on in small amber pools. The sunset should feel vivid and clearly distinct from dawn. Change illumination, atmosphere, shadows, lamps and sky only. Every roof, shop, hanging sign, arch, path, ornament and landmark must stay unchanged and pixel-registered to this image. Match the fine hand-painted textures, unobstructed paved plaza, 4:5 framing, viewpoint and style exactly. No crops, text, UI, people, animals or new buildings.
```

### SafraTownNight

[SafraTownNight.png](../Assets/Farland/Presentation/Resources/Art/SafraTownNight.png)　不透明　参照画像 [SafraTown.png](../Assets/Farland/Presentation/Resources/Art/SafraTown.png)

```text
Use case: lighting-weather. Relight this exact HD-2D portrait RPG background as a second time-of-day state. Deep, peaceful starlit midnight with an inky sapphire sky and tiny crisp stars above. Clear blue moonlight picking out silhouettes, rich indigo shadows, scattered warm lit windows with mellow amber and gilded halos from old lamps softly reflected in the stones. Dark yet legible for playing in. No daylight, no sun, no sunset. Change illumination, atmosphere, shadows, lamps and sky only. Every roof, shop, hanging sign, arch, path, ornament and landmark must stay unchanged and pixel-registered to this image. Match the fine hand-painted textures, unobstructed paved plaza, 4:5 framing, viewpoint and style exactly. No crops, text, UI, people, animals or new buildings.
```

### Sadia

[Sadia.png](../Assets/Farland/Presentation/Resources/Art/Sadia.png)　透過　参照画像 [Nerea.png](../Assets/Farland/Presentation/Resources/Art/Nerea.png)

```text
Use case: stylized-concept. Asset: one square portrait cutout for the shop and dialogue window of a Japanese fantasy tactical role-playing game. The provided portrait is a brushwork and proportion guide ONLY. Paint a different person with an original silhouette, face, expression, clothing and pose. Sadia leads an oasis caravan. A lively powerful 41-year-old woman with rich brown skin, dark curly hair in loose coils emerging from an indigo wrapped turban, bright brown eyes, a strong nose, laugh lines, a generous laughing smile. A modest embroidered fine rust-colored linen robe, gold coin earrings and a peacock teal sash. A single little stoppered turquoise glazed ceramic flask rests in her hand at waist level. Adult believable anatomy and face, modest eyes and natural nose, midway between a painted historical storybook and mature manga. Supple narrow hand-inked warm brown outlines of varied width, restrained layers of watercolor and matte gouache, confident locks of hair, elegant readable folds in cloth. Waist-up centered, top of head visible with very little empty space above, face in the upper third of the square, complete shoulders, lower torso cut by bottom edge. Isolated clean silhouette with genuinely transparent background. No text, scenery, frame, extra figures or shadow, no photorealism, no glossy 3D.
```

### SadiaIdle

[SadiaIdle.png](../Assets/Farland/Presentation/Resources/Art/SadiaIdle.png)　透過　参照画像 [Sadia.png](../Assets/Farland/Presentation/Resources/Art/Sadia.png)、[NereaIdle.png](../Assets/Farland/Presentation/Resources/Art/NereaIdle.png)

```text
Use case: game sprites. Return a single square production sprite sheet on a genuinely transparent background: 3 equal columns by 3 equal rows of NINE complete separate full-body sprites. First reference is the exact costume, face, hair, colors and prop for the sole character to depict. Second reference is strictly the FORMAT of the pixel art, grid, scale and idle animation poses; replace that person completely with the character in the first reference. A refined mature Japanese HD pixel-art fantasy RPG villager, about four to five heads tall; detailed boots, face and costume. In all nine poses the character is standing in an ankle-length rust-colored robe with leather boots, facing three quarters towards the RIGHT and holding a small round turquoise ceramic flask. Layout, read left to right top to bottom: row 1 (1) natural neutral stance with prop at waist, (2) looking down at prop, (3) raises prop a little for a closer look. Row 2 (4) prop in one hand, the other empty hand comes up to chest, (5) raises open empty hand and smiles, (6) waves gently with that empty raised hand. Row 3 (7) both hands on the prop in front, (8) smiling and starting to nod, (9) courteous slight bow from shoulders. Same stance, orientation, head size, scale and exact foot positions in EVERY cell. Full figure from top of head to soles with padding on top and bottom, generous transparent separation. Do not overlap cells. No letters, numbers, grid lines, shadows, backgrounds, ground, extra people, effects or borders.
```

### Kaim

[Kaim.png](../Assets/Farland/Presentation/Resources/Art/Kaim.png)　透過　参照画像 [Nerea.png](../Assets/Farland/Presentation/Resources/Art/Nerea.png)

```text
Use case: stylized-concept. Asset: one square portrait cutout for the shop and dialogue window of a Japanese fantasy tactical role-playing game. The provided portrait is a brushwork and proportion guide ONLY. Paint a different person with an original silhouette, face, expression, clothing and pose. Kaim is a young adult man of 26 who dyes and trades cloth, with tawny skin, unruly wavy dark chestnut hair tied loosely, expressive bright hazel eyes and a proud grin. An olive-green scarf, ecru linen shirt with sleeves pushed up, plum-red vest with sun-faded stitching, black broad belt; small traces of blue dye on his fingers. He carries one folded piece of fine crimson cloth embroidered along the edge in cream diamonds. Adult believable anatomy and face, modest eyes and natural nose, midway between a painted historical storybook and mature manga. Supple narrow hand-inked warm brown outlines of varied width, restrained layers of watercolor and matte gouache, confident locks of hair, elegant readable folds in cloth. Waist-up centered, top of head visible with very little empty space above, face in the upper third of the square, complete shoulders, lower torso cut by bottom edge. Isolated clean silhouette with genuinely transparent background. No text, scenery, frame, extra figures or shadow, no photorealism, no glossy 3D.
```

### KaimIdle

[KaimIdle.png](../Assets/Farland/Presentation/Resources/Art/KaimIdle.png)　透過　参照画像 [Kaim.png](../Assets/Farland/Presentation/Resources/Art/Kaim.png)、[NereaIdle.png](../Assets/Farland/Presentation/Resources/Art/NereaIdle.png)

```text
Use case: game sprites. Return a single square production sprite sheet on a genuinely transparent background: 3 equal columns by 3 equal rows of NINE complete separate full-body sprites. First reference is the exact costume, face, hair, colors and prop for the sole character to depict. Second reference is strictly the FORMAT of the pixel art, grid, scale and idle animation poses; replace that person completely with the character in the first reference. A refined mature Japanese HD pixel-art fantasy RPG villager, about four to five heads tall; detailed boots, face and costume. In all nine poses the character is sitting on a low wooden crate in navy trousers and leather boots, facing three quarters towards the LEFT and holding a folded piece of crimson cloth. Layout, read left to right top to bottom: row 1 (1) natural neutral stance with prop at waist, (2) looking down at prop, (3) raises prop a little for a closer look. Row 2 (4) prop in one hand, the other empty hand comes up to chest, (5) raises open empty hand and smiles, (6) waves gently with that empty raised hand. Row 3 (7) both hands on the prop in front, (8) smiling and starting to nod, (9) courteous slight bow from shoulders. Same stance, orientation, head size, scale and exact foot positions in EVERY cell. Full figure from top of head to soles with padding on top and bottom, generous transparent separation. Do not overlap cells. No letters, numbers, grid lines, shadows, backgrounds, ground, extra people, effects or borders.
```
