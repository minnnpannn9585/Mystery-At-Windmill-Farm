# 章节回顾的美术来源

当前场景以 [剪纸版图集](Paper/Sources.md) 为主。角色和物件从原设计出发重新绘制，剪纸版使用 34 张 PNG，共 118 个 Sprite。以下保留首版的 15 张生成图、参考顺序、提示词和项目素材路径，便于查对角色原画及声音。录像时间采用秒。视频只在制作时参照，回顾中的图层均可独立修改。

图集在导入设置中切成独立 Sprite，切片名按左上、右上、左下、右下排列。两幅室内背景保留完整的宽画幅。手帐纸页、原有角色、风车、音效使用项目源文件的独立副本。Art/Marks 下的脚印、星光、提示手、纸条和环境形状为本组场景单独绘制的二维图形。

## 首版的生成素材

### Courtyard

输出到 `Assets/ChapterRecaps/Art/Cast/Courtyard.png`

切片为 `Cuihua`、`Quill`、`Mianmian`、`Daisy`。

绘制参考按输入顺序排列。

1. `Assets/Res/Sprites/DialoguePortrait/Hen/守望.png`
2. `Assets/Res/Sprites/DialoguePortrait/Dog/醉倒.png`
3. `ArtSource/ld57_egg_202504.mp4 @ 79 s`

```text
Use case: style-transfer. Edit the provided farm-game character reference art into one production-ready transparent 2-by-2 sprite atlas for four new cast members. This is the same indie 2D point-and-click game. First input is the original mother hen portrait, second the game dog for shape language, third is a game still illustrating the hens. Match their flat, playful, slightly irregular hand-cut silhouettes, matte solid broad shapes, simple oddball expressions, tiny black pinpoint or lopsided eyes with a thin white sclera, short thick legs. Only a few curved darker local-color marks for wings and tufts, NO continuous outline, no gradients, no texture, no lighting, NO ground, no shadows. No sticker borders. Full bodies facing each other, separated by a clear horizontal and vertical gap. Square image, four equally sized quadrants, each contains one completely visible actor with ample transparent padding on all sides. No labels, no other marks.
TOP LEFT – Cuihua, a plump buttery-gold hen (different from the tan mother hen), small red comb, one very conspicuous coral pink five-petal wildflower tucked by the comb, orange wing, coy blushing smile and lowered eyes, turned 3/4 TO THE RIGHT. 
TOP RIGHT – Quill, a handsome lanky pigeon, grey and slate-blue, rounded puffed teal neck and two darker stripes on folded wing, orange feet, tiny tan letter tube strapped to one leg, chest puffed, looking bashfully TO THE LEFT at his sweetheart; distinct long wing and flat tail.
BOTTOM LEFT – Mianmian, a silly young sheep with cloud-shaped ivory wool, black cloven hooves, warm dark brown face, floppy ears, a bouncy wool fringe, eyes squeezed shut, twirling in the last beat of ballet with one hoof on tiptoe and another kicked out high, facing RIGHT. Keep sheep anatomy.
BOTTOM RIGHT – Daisy, proud round snow-white hen with big white tail feathers, pink comb, purple eyelids, arched brows and a furious sideways glance LEFT. She is holding up a tiny oval violet hand mirror with the wing on the right. Fiery comic attitude. No flower on Daisy. 
The 4 characters must stay completely independent, cuttable with straight lines along the empty center axes.
```

### Mishap

输出到 `Assets/ChapterRecaps/Art/Cast/Mishap.png`

切片为 `Alarmed`、`MudBath`、`Baby`、`Asleep`。

绘制参考按输入顺序排列。

1. `Assets/ChapterRecaps/Art/Cast/Courtyard.png`
2. `Assets/Res/Sprites/DialoguePortrait/DoubleChicken/doublechicken.png`

```text
Use case: identity-preserve, alternate expressions of these same 2D game characters. Edit the reference sprite sheet to feature four new animation cels. Keep the supplied illustration's sweet awkward shapes, lopsided features, no outer strokes, matte single flat fills with no internal gradient. Large, centered, full bodies with good silhouette and a little padding, each firmly in its own isolated quadrant. One square TRANSPARENT 2x2 sprite sheet, no visible grid. Keep cross-shaped gutters at both center axes. 
Top left: Image 1's brown-faced white sheep, now frozen in shock mid step, one cloven hoof lifted very high, eyes wide open, tongue tucked in, jaw dropped, looking down and right. 
Top right: Image 1's white hen Daisy, entirely caked in off-white chalky spa mud, compact round ball shape, distinctly her bright pink comb and violet eyelids poking out, wings pinned tight and short legs sticking out in the air, ONE long white tail feather sticking out to left. A very comic pose with an angry squawk face. No mirror.
Lower left: The tiny newborn in image 2 next to his mother, drawn by himself with NO mother. A soft very small yellow oval with black round dot eyes, orange baby beak, stubby darker-yellow wings, tiny feet, wearing the top half of his shell as a hat with a small pink heart on it, facing three-quarter LEFT mid step. 
Lower right: matching little chick from lower left, same size, snuggled up, curled into a sleeping butter-yellow ball with eyes shut and little wings relaxed. Same sweet broken pink-heart shell cap. No scenery, no words or symbols or floor, no cast shadow or white borders. All four separate, ample clean space between all sprites.
```

### Witnesses

输出到 `Assets/ChapterRecaps/Art/Cast/Witnesses.png`

切片为 `FlightA`、`FlightB`、`Sniff`、`FrogJump`。

绘制参考按输入顺序排列。

1. `Assets/Res/Sprites/DialoguePortrait/WuYa/吝啬.png`
2. `Assets/Res/Sprites/DialoguePortrait/Dog/醉倒.png`
3. `Assets/Res/Sprites/DialoguePortrait/Frog/丧.png`

```text
Use case: identity-preserve. Create ONE square production sprite atlas of four action poses for this same Unity point-and-click game. Adapt the exact characters supplied as reference images. 2 columns, 2 rows, no visible grid, isolated poses centered in four equal quadrants. True transparent background with clear margins around each actor, leave the central cross empty. Zero text, zero background marks, no shadow on the ground, no white sticker contour. Large full body simple cut-paper silhouettes. Preserve the original flat solid colors and deadpan funny expressions, big plain shapes and sparse tapered curves. Absolutely no gradients, no continuous outlines, no modeling or texture, no highlights.
Top row is the wingbeat cycle of the same charcoal grey crow from image 1, small crooked yellow crown and oversized silver chain, orange-free BLACK beak pinching a plain white oval pebble (like a chicken egg but no marks), glaring eye, entirely in profile flying LEFT, legs tucked back. TOP LEFT is the upstroke with wings high. TOP RIGHT is the downstroke with wings low. Keep beak, stone, crown, tail and head shapes identical in both poses. Center the body, no cropped wings.
BOTTOM LEFT – Image 2's orange dog, same very large brown nose, flat honey tan floppy ears and round tummy, now standing on all four stubby legs in profile facing right and sniffing the air, nose raised, tail curved up, eyes shut, one front leg pointing forward. 
BOTTOM RIGHT – The same green frog as image 3 in a startled spring UP, huge white eyes wide open, one long leg extended and one bent, skinny arms out. He's jumped off the green fish toy. No fish or props here. Keep the simple stylization of the provided images.
```

### Homecoming

输出到 `Assets/ChapterRecaps/Art/Cast/Homecoming.png`

切片为 `OpenWings`、`Hug`、`March`、`Relief`。

绘制参考按输入顺序排列。

1. `Assets/Res/Sprites/DialoguePortrait/DoubleChicken/doublechicken.png`
2. `Assets/Res/Sprites/DialoguePortrait/Hen/守望.png`
3. `Assets/Res/Sprites/DialoguePortrait/Duck/正常 1.png`
4. `ArtSource/ld57_egg_202504.mp4 @ 270 s`

```text
Use case: identity-preserve. Adapt our supplied game sprites into 4 new graphic animation cels for the final reunion. Square transparent PNG in an exact 2 by 2 grid with clean empty gutters, no grid lines. Full bodies, generous breathing room in each quadrant, no overlaps between quadrants, no floor shadow, no backgrounds, no ground, NO TEXT. Same funny simplified 2D flat cut shapes as original, no outline or texture, no gradients, subdued warm colors and 2-tone fills. Use first input for the EXACT mother and baby character designs (cream hen with muted reddish comb and pink eyelids, tiny yellow newborn wearing a pink heart eggshell cap). Use second for the mother overall shape. Image 3 gives the EXACT male duck character design. Image 4 is for their emotion in the end of our early demo, NOT their appearance.
Top LEFT: mother hen alone sitting down, wide-eyed and surprised with her two wings flung wide to welcome someone. Feet tucked in. Look down, facing right slightly. 
Top RIGHT: Same mother sitting in exactly that spot, wings now closed around ONE tiny happy baby chick nuzzling against her breast, the baby in his little heart shell hat, with eyes peacefully closed, hen's beak touching the chick's head and eyes gently closed with relief. Heartwarming pose. 
Bottom LEFT: male duck detective from input 3 in profile facing left taking a large exaggerated proud marching step. Deep green head, black oval eye with white sclera, light grey neck and wing, ochre body, webbed feet as in the input exactly.
Bottom RIGHT: male duck detective, facing left, standing, eyes closed in relief, dipping his head forward a little with a contented sigh. No breath puff, no other marks. His little wing relaxed behind him.
No extra animals or marks. Maintain bold clean graphic look.
```

### AtticProps

输出到 `Assets/ChapterRecaps/Art/Props/AtticProps.png`

切片为 `Desk`、`Lamp`、`Cushion`、`CatFlap`。

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 242 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 254 s`
3. `Assets/Res/Sprites/EndingComic/2.png`
4. `Assets/Res/Sprites/EndingComic/9.png`

```text
Use case: style-transfer. Adapt these original game frames into a large square 2x2 transparent SPRITE ATLAS for the same flat 2D farm point-and-click game. Look carefully at the supplied references, reproduce their simple cut paper shapes, slightly irregular wonky contours and precise broad flat colors. No dark outlines, texture, gradients, rendered volume, shine, rim light or bright sticker edges. Limit to 2 tones per material with hand-drawn minimal accents. Front view like a theater set, not isometric. Exactly FOUR independent objects, each entirely visible, one centered per quadrant at maximum usable size with transparent air around it. Maintain an EMPTY gutter at both center axes. Transparent background. NO ground, no cast shadows, no scenery behind, no text or labels, NO animals, no characters, no interface, NO grid lines. 
Adapt the objects from the references into the style of images 1 and 2 for our new 2D animation. Last two inputs are our current comic designs for the gray cushion and cat flap ONLY, ignore their crayon texture.
Top LEFT: a simple wooden yellow writing desk in direct front view, long horizontal rectangular top, two drawers with curved metal handles, chunky legs. Matching reference 1, completely empty surface. 
Top RIGHT: a vintage angle-poise silver lamp in profile shining down to the RIGHT on a short base with two angled arms and conical grey shade with a warm golden yellow bulb inside. Small yellow sticky note with black sunshine doodle on lamp shade. No light rays, just the lamp.
Bottom LEFT: a fluffy light blue-grey round flat pillow with tufts of fur, big soft dip in the middle for an egg, empty. No eggs, no cats, no box. 
Bottom RIGHT: a very small, arched wooden cat door with a single big cream paw print right at its center and a thick warm dark brown arched frame, straight base. Only the flap in its small frame, no walls.
No hearts, no eggshells, no notebook. Simple flat shapes as in the game.
```

### ByTheBarn

输出到 `Assets/ChapterRecaps/Art/Props/ByTheBarn.png`

切片为 `Ladder`、`Water`、`Nest`、`Fish`。

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 36 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 22 s`
3. `Assets/Res/Sprites/DialoguePortrait/Frog/丧.png`

```text
Use case: style-transfer. Adapt these original game frames into a large square 2x2 transparent SPRITE ATLAS for the same flat 2D farm point-and-click game. Look carefully at the supplied references, reproduce their simple cut paper shapes, slightly irregular wonky contours and precise broad flat colors. No dark outlines, texture, gradients, rendered volume, shine, rim light or bright sticker edges. Limit to 2 tones per material with hand-drawn minimal accents. Front view like a theater set, not isometric. Exactly FOUR independent objects, each entirely visible, one centered per quadrant at maximum usable size with transparent air around it. Maintain an EMPTY gutter at both center axes. Transparent background. NO ground, no cast shadows, no scenery behind, no text or labels, NO animals, no characters, no interface, NO grid lines. 
Top LEFT: a slightly wonky short wood ladder with six broad rungs, standing upright slightly askew, made of deep orangey-brown weathered wood, full front view, two rails. 
Top RIGHT: a little oval steel blue-grey bucket with arched wire handle and one white edge highlight. Open at the top, pale golden grain water visible inside with a few rye grains floating. 
Bottom LEFT: a shallow, wide, scruffy brown bird's nest made of stacked dark woody twigs and golden straw, visibly EMPTY, with space on top to put our precious stone. 
Bottom RIGHT: a plump handmade mint green catnip plush fish, profile, facing left, with a dark green stitched X for eye and simple running stitches around the edge, darker green fin and tail, like the toy that the frog is sitting on in reference 3. No cat and no frog.
Images 1 and 2 give the precise style, colors and level of detail for the props.
```

### CoopProps

输出到 `Assets/ChapterRecaps/Art/Props/CoopProps.png`

切片为 `Straw`、`Cask`、`Sacks`、`Bales`。

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 36 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 22 s`
3. `ArtSource/ld57_egg_202504.mp4 @ 270 s`

```text
Use case: style-transfer. Adapt these original game frames into a large square 2x2 transparent SPRITE ATLAS for the same flat 2D farm point-and-click game. Look carefully at the supplied references, reproduce their simple cut paper shapes, slightly irregular wonky contours and precise broad flat colors. No dark outlines, texture, gradients, rendered volume, shine, rim light or bright sticker edges. Limit to 2 tones per material with hand-drawn minimal accents. Front view like a theater set, not isometric. Exactly FOUR independent objects, each entirely visible, one centered per quadrant at maximum usable size with transparent air around it. Maintain an EMPTY gutter at both center axes. Transparent background. NO ground, no cast shadows, no scenery behind, no text or labels, NO animals, no characters, no interface, NO grid lines. Top LEFT: the EMPTY very pale butter-yellow thick, plump straw nest in reference 1, a warm golden depression in the middle for an egg to sit in. Clean simple squat soft oval mass with short sticking out bits of straw, no pillow, no egg, no frame. 
Top RIGHT: intact the horizontal mahogany wooden water cask on the dark metal stand, with two grey bands, and grey spout pointing to the right, as in reference 2. Full prop standing. 
Bottom LEFT: the pair of full buff-colored grain sacks with little cream blank patch labels, one is slouching open and slightly spilling yellow grain, as in reference 2. 
Bottom RIGHT: a small stack of rich golden straw bales tied with two brown bands each. A few loose tufts of straw. Very minimal and funny. Avoid overdetailing, keep it like the demo.
```

### Evidence

输出到 `Assets/ChapterRecaps/Art/Props/Evidence.png`

切片为 `Stone`、`Grin`、`Grey`、`Muddy`。

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 22 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 248 s`

```text
Use case: style-transfer. Adapt these original game frames into a large square 2x2 transparent SPRITE ATLAS for the same flat 2D farm point-and-click game. Look carefully at the supplied references, reproduce their simple cut paper shapes, slightly irregular wonky contours and precise broad flat colors. No dark outlines, texture, gradients, rendered volume, shine, rim light or bright sticker edges. Limit to 2 tones per material with hand-drawn minimal accents. Front view like a theater set, not isometric. Exactly FOUR independent objects, each entirely visible, one centered per quadrant at maximum usable size with transparent air around it. Maintain an EMPTY gutter at both center axes. Transparent background. NO ground, no cast shadows, no scenery behind, no text or labels, NO animals, no characters, no interface, NO grid lines. 
We need 4 large point-and-click evidence items seen against transparent pixels, with the visual simplicity of the first original gameplay frame and the pink heart symbol from the second. 
TOP LEFT: one large warm ivory-white rounded asymmetric oval STONE standing vertically, pretending to be an egg, one or two small chipped angular facets on its edge in pearl grey, a single big slightly messy bright coral pink heart drawn by a child on the center. 
TOP RIGHT: the exact same stone on its reverse side. Same silhouette and size, but a child's crude charcoal doodle of a silly face (a big winking X, one circle eye and a grin with tongue sticking out), INSTEAD of a heart. Keep the face a very simple dark charcoal scribble drawn onto the stone. 
Bottom LEFT: a single elegant long tilted grey pigeon feather with a soft curve from bottom left to upper right, 2 dark grey stripes near its tip, pale grey quill, small angular notches, graphic flat torn-paper edges.
Bottom RIGHT: a single long, slightly ruffled WHITE chicken tail feather, distinctly tipped in clumps of beige dry chalky MUD. One clear shaft and bold feather shape, triangular notches.
No terrain or ground shadow.
```

### Hatch

输出到 `Assets/ChapterRecaps/Art/Props/Hatch.png`

切片为 `Egg`、`Cap`、`Shell`、`Bucket`。

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 242 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 248 s`
3. `Assets/ChapterRecaps/Art/Cast/Mishap.png`
4. `Assets/ChapterRecaps/Art/Props/ByTheBarn.png`

```text
Use case: style-transfer. Adapt these original game frames into a large square 2x2 transparent SPRITE ATLAS for the same flat 2D farm point-and-click game. Look carefully at the supplied references, reproduce their simple cut paper shapes, slightly irregular wonky contours and precise broad flat colors. No dark outlines, texture, gradients, rendered volume, shine, rim light or bright sticker edges. Limit to 2 tones per material with hand-drawn minimal accents. Front view like a theater set, not isometric. Exactly FOUR independent objects, each entirely visible, one centered per quadrant at maximum usable size with transparent air around it. Maintain an EMPTY gutter at both center axes. Transparent background. NO ground, no cast shadows, no scenery behind, no text or labels, NO animals, no characters, no interface, NO grid lines. 
This sheet is for the opening and ending puzzle. Top LEFT: one unhatched chicken egg standing upright in pastel peachy cream with one solid candy-pink hand-painted heart like the original game, centered on the round, lower part. Very smooth egg silhouette, broad flat colors, tiny warm beige cel shadow, no face. 
Top RIGHT: ONLY the top half of the SAME light peachy cream eggshell, cracked OFF the egg. A small dome, pink heart near the top, with jagged edges on its base like a broken shell hat, as in the chick reference. Absolutely NO animal inside.
Bottom LEFT: ONLY the open bottom half of this eggshell (like an empty round jagged bowl) with a warm shadow within it, with the bottom half of a little pink heart painted on the face. Keep it upright. NO characters.
Bottom RIGHT: A steel blue-grey metal pail standing upright, wide opening tipped slightly toward viewer so we can clearly see that it's EMPTY with some sandy brown mud on the very bottom. Arched wire handle, two dark mud splashes on one side, tip of a seaweed leaf hanging off rim. Use the pail in the final reference as design cue, but NO water.
No other items, no loose shell chips.
```

### PaperTrail

输出到 `Assets/ChapterRecaps/Art/Props/PaperTrail.png`

切片为 `Monster`、`Board`、`Bowl`、`Notebook`。

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 103 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 36 s`
3. `ArtSource/ld57_egg_202504.mp4 @ 248 s`

```text
Use case: style-transfer. Adapt these original game frames into a large square 2x2 transparent SPRITE ATLAS for the same flat 2D farm point-and-click game. Look carefully at the supplied references, reproduce their simple cut paper shapes, slightly irregular wonky contours and precise broad flat colors. No dark outlines, texture, gradients, rendered volume, shine, rim light or bright sticker edges. Limit to 2 tones per material with hand-drawn minimal accents. Front view like a theater set, not isometric. Exactly FOUR independent objects, each entirely visible, one centered per quadrant at maximum usable size with transparent air around it. Maintain an EMPTY gutter at both center axes. Transparent background. NO ground, no cast shadows, no scenery behind, no text or labels, NO free-standing animals, no interface, NO grid lines. 
Top LEFT – one large piece of torn cream paper with folds and bent corners. On the paper a child's very funny bold primitive green wax crayon and charcoal drawing of a single THREE-HEADED green lake monster sticking three goofy heads up from blue wavy water, like three loopy sock puppets on swan necks, one head is crosseyed. Visible thick scribble, like the notebook drawings. Absolutely no words.
Top RIGHT – one large empty landscape wooden yellow noticeboard with dark red-brown side posts and little golden trophy on top filled with eggs as in reference 1, seen straight on, wooden yellow blank face, completely empty, NO writing, NO pictures, NO medals. Stand the board on short legs. 
Bottom LEFT – round cat food bowl, low, cream outside with a big dark brown pawprint logo on the front, terracotta red rim and three kibble crumbs inside. 
Bottom RIGHT – one small closed, fat, dark cherry-red notebook at a jaunty angle with a cream paper edge and a metal ring binding, a simple small gold egg symbol on its red cover. Like the little notebook icon from the film, adapted to the current game. 
No floating accessories, no UI, no ground. The four objects are distinct game items.
```

### Farm

输出到 `Assets/ChapterRecaps/Art/Sets/Farm.png`

切片为 `Coop`、`Barn`、`RedRoof`、`Tractor`。

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 52 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 109 s`

```text
Use case: style-transfer. Adapt these original game frames into a large square 2x2 transparent SPRITE ATLAS for the same flat 2D farm point-and-click game. Look carefully at the supplied references, reproduce their simple cut paper shapes, slightly irregular wonky contours and precise broad flat colors. No dark outlines, texture, gradients, rendered volume, shine, rim light or bright sticker edges. Limit to 2 tones per material with hand-drawn minimal accents. Front view like a theater set, not isometric. Exactly FOUR independent objects, each entirely visible, one centered per quadrant at maximum usable size with transparent air around it. Maintain an EMPTY gutter at both center axes. Transparent background. NO ground, no cast shadows, no scenery behind, no text or labels, NO animals, no characters, no interface, NO grid lines. Top LEFT: recreate the honey-yellow wooden chicken coop in image 1 with the curved brown round windows, red triangular tiled roof, two round side windows plus the one in the roof, and the dark empty open arched door. No objects outside it. Entire building. 
Top RIGHT: a tall barn made of deep red vertical planks, blue-black gambrel roof with a small peak at the center, white trim, round cross-bar loft window and a big closed X braced double barn door, all in the same graphic language. Entire building.
Bottom LEFT: a quaint cream-colored two story farmhouse with a very RED brick-red tiled gable roof, one lit golden yellow round attic window under the gable, brown arch-shaped front door and blue windows with muted teal shutters. Little chimney. Entirely visible. 
Bottom RIGHT: one cheerful old scarlet farm tractor facing right in direct side view, charcoal rear tire two times as large as front tire, yellow hubcaps, an exhaust pipe and little saddle. No wagon. 
Keep the simple chunky forms of the reference game. No words or interface. No extra props. No trees, plants or terrain.
```

### Garden

输出到 `Assets/ChapterRecaps/Art/Sets/Garden.png`

切片为 `Oak`、`Bush`、`Fence`、`Logs`。

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 103 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 79 s`
3. `ArtSource/ld57_egg_202504.mp4 @ 120 s`

```text
Use case: style-transfer. Adapt these original game frames into a large square 2x2 transparent SPRITE ATLAS for the same flat 2D farm point-and-click game. Look carefully at the supplied references, reproduce their simple cut paper shapes, slightly irregular wonky contours and precise broad flat colors. No dark outlines, texture, gradients, rendered volume, shine, rim light or bright sticker edges. Limit to 2 tones per material with hand-drawn minimal accents. Front view like a theater set, not isometric. Exactly FOUR independent objects, each entirely visible, one centered per quadrant at maximum usable size with transparent air around it. Maintain an EMPTY gutter at both center axes. Transparent background. NO ground, no cast shadows, no scenery behind, no text or labels, NO animals, no characters, no interface, NO grid lines. Top LEFT: the big tree at far left of image one, a stout and crooked oak, a heavy rounded olive and pear green canopy, short stubby branch to right, warm ochre and sienna exposed roots, tree taller than wide. Show full tree.
Top RIGHT: a small patch of bushes like the one behind the sign in image 2. Two uneven lobes with a dark olive solid shadow crescent and one twig sticking out. No flowers.
Bottom LEFT: a short section of honey-yellow three-picket fence like image 3, with a few tufts of grass at the base, NO chicks hiding behind, nothing else. 
Bottom RIGHT: a small casual uneven pile of dark reddish mahogany firewood, a stick leaning against it as in reference 3. 
No terrain under the props. Very simple bold silhouette and minimal detail.
```

### Pond

输出到 `Assets/ChapterRecaps/Art/Sets/Pond.png`

切片为 `Pad`、`Reeds`、`Bridge`、`Rocks`。

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 109 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 79 s`
3. `ArtSource/ld57_egg_202504.mp4 @ 120 s`

```text
Use case: style-transfer. Adapt these original game frames into a large square 2x2 transparent SPRITE ATLAS for the same flat 2D farm point-and-click game. Look carefully at the supplied references, reproduce their simple cut paper shapes, slightly irregular wonky contours and precise broad flat colors. No dark outlines, texture, gradients, rendered volume, shine, rim light or bright sticker edges. Limit to 2 tones per material with hand-drawn minimal accents. Front view like a theater set, not isometric. Exactly FOUR independent objects, each entirely visible, one centered per quadrant at maximum usable size with transparent air around it. Maintain an EMPTY gutter at both center axes. Transparent background. NO ground, no cast shadows, no scenery behind, no text or labels, NO animals, no characters, no interface, NO grid lines. Top LEFT: a big rounded bright leaf-green lily pad almost horizontal oval with a wedge taken out of it, a couple of very simple vein marks, water drop, no water. 
Top RIGHT: clump of slender golden brown cattails and a few long curved bright green leaves, emerging from pond, without water. 
Bottom LEFT: small picturesque arched wood footbridge in direct SIDE VIEW spanning left to right, honey planks, 4 chunky posts, a rope railing. No ground, no water, no landscape below.
Bottom RIGHT: a short group of rounded warm grey and slate flat rocks with touches of olive green moss, as seen on the stone well. 
Style is the same funny 2D theater props, clean, bold, very little detail. Avoid outlines.
```

### Henhouse

输出到 `Assets/ChapterRecaps/Art/Sets/Henhouse.png`

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 22 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 36 s`

```text
Use case: background-extraction for a 2D point-and-click game. Make a production game background by removing the actors, all loose items and UI from these two gameplay frames. Reconstruct a pristine widescreen 16:9 interior of this exact cosy henhouse in precisely this flat cut-paper Flash game style. A gentle brown wall, far left a hanging ivory web and a tiny spider, two spaced large round crossbar windows along the upper wall with cold pale blue light, a horizontal mahogany shelf between them with olive green trailing plants, heavy brown flat shadow just down and right of shelf, a few structural timber posts by the sides, a couple of tiny sprigs of straw at the seam. Keep the lower 35 percent of frame a totally empty muted honey ochre floor running to both edges so we can place our sprites. Leave the center open. Empty room, NO animals or people, NO barrel, no furniture except the wall shelf, NO hay bales, no nest, no sacks, no eggs, no loose props, NO notebook, no user interface or text. Completely fill the screen, no borders. Broad flat shapes with slightly wonky organic contours, very simple, NO gradient, no texture, no 3D lighting. Match the reference colors.
```

### Attic

输出到 `Assets/ChapterRecaps/Art/Sets/Attic.png`

绘制参考按输入顺序排列。

1. `ArtSource/ld57_egg_202504.mp4 @ 232 s`
2. `ArtSource/ld57_egg_202504.mp4 @ 254 s`

```text
Use case: background-extraction. Make a new wide 16:9 empty wallpapered bedroom, by combining these exact two original game screenshots, same style and color palette. This will be the background plate of the game, we will place actors and furniture separately. Side-on theater view, flat solid simple cut-paper shapes with the feeling of the references. Dusty DEEP TEAL BLUE wall with that repeating pattern of slightly lighter little duck silhouettes, reddish-brown wood plank floor fills the lower 28 percent. String of little yellow duckling fairy lights along the upper edge just as in the second image, subtle muted gold. At far left a small pair of floating wall shelves with just three books and a cactus like the first reference. Right third: closed warm brown wooden door with arch top, a round window with cross muntins and small metal handle, touches the floor. No pet flap, we will add a moving one later. Leave the entire floor and center wall empty. Completely full-bleed, NO cut off sides or dark bars, NO gradients, no glow or texture. Do not include bed, mirror, desk, lamp, incubator, birds, loose footprints, letters, paper, posters, text or notebook or hints or UI. Keep the composition extremely close to the original game, calm, with very few elements.
```

## 直接复用的美术与声音

| 回顾目录下的副本 | 项目源文件 |
| --- | --- |
| `Art/Cast/Cat.png` | `Assets/Res/Sprites/DialoguePortrait/Cat/审视.png` |
| `Art/Cast/CatJump.png` | `Assets/Res/Sprites/DialoguePortrait/Cat/炸毛.png` |
| `Art/Cast/CatProud.png` | `Assets/Res/Sprites/DialoguePortrait/Cat/高傲.png` |
| `Art/Cast/Chicks.png` | `Assets/Res/Sprites/DialoguePortrait/Chicken/装酷.png` |
| `Art/Cast/ChicksCircle.png` | `Assets/Res/Sprites/DialoguePortrait/Chicken/小鸡背身立绘.png` |
| `Art/Cast/ChicksNervous.png` | `Assets/Res/Sprites/DialoguePortrait/Chicken/心虚.png` |
| `Art/Cast/ChicksSorry.png` | `Assets/Res/Sprites/DialoguePortrait/Chicken/愧疚.png` |
| `Art/Cast/Crow.png` | `Assets/Res/Sprites/DialoguePortrait/WuYa/吝啬.png` |
| `Art/Cast/CrowCaw.png` | `Assets/Res/Sprites/DialoguePortrait/WuYa/叫嚣.png` |
| `Art/Cast/CrowKing.png` | `Assets/Res/Sprites/DialoguePortrait/WuYa/得意.png` |
| `Art/Cast/DogAwake.png` | `Assets/Res/Sprites/DialoguePortrait/Dog/振奋.png` |
| `Art/Cast/DogOnDuty.png` | `Assets/Res/Sprites/DialoguePortrait/Dog/执勤.png` |
| `Art/Cast/DogSleeping.png` | `Assets/Res/Sprites/DialoguePortrait/Dog/醉倒.png` |
| `Art/Cast/Frog.png` | `Assets/Res/Sprites/DialoguePortrait/Frog/丧.png` |
| `Art/Cast/FrogTalk.png` | `Assets/Res/Sprites/DialoguePortrait/Frog/介入.png` |
| `Art/Cast/Hen.png` | `Assets/Res/Sprites/DialoguePortrait/Hen/守望.png` |
| `Art/Cast/HenTear.png` | `Assets/Res/Sprites/DialoguePortrait/Hen/护雏.png` |
| `Art/Cast/Reed.png` | `Assets/Res/Sprites/DialoguePortrait/Duck/正常 1.png` |
| `Art/Cast/ReedAha.png` | `Assets/Res/Sprites/DialoguePortrait/Duck/惊讶 1.png` |
| `Art/Cast/ReedAsk.png` | `Assets/Res/Sprites/DialoguePortrait/Duck/疑惑 1.png` |
| `Art/Props/Pages.png` | `Assets/Res/Sprites/BiJiBen/book.png` |
| `Art/Sets/Mill.png` | `Assets/Res/Sprites/StartUi/windmillAndTree/小风车_房子.png` |
| `Art/Sets/Sails.png` | `Assets/Res/Sprites/StartUi/windmillAndTree/小风车_叶片.png` |
| `Audio/EavesCoo.wav` | `Assets/Prefabs/BarnClearing/EavesCoo.wav` |
| `Audio/hello.wav` | `Assets/Res/AudioAssets/audio_hello.wav` |
| `Audio/interactObject.wav` | `Assets/Res/AudioAssets/audio_interactObject.wav` |
| `Audio/openNote.wav` | `Assets/Res/AudioAssets/audio_openNote.wav` |
| `Audio/pickup.wav` | `Assets/Res/AudioAssets/audio_pickup.wav` |
| `Audio/putdown.wav` | `Assets/Res/AudioAssets/audio_putdown.wav` |
| `Audio/question.wav` | `Assets/Res/AudioAssets/audio_question.wav` |
| `Audio/receiveClue.wav` | `Assets/Res/AudioAssets/audio_receiveClue.wav` |
| `Audio/shock.wav` | `Assets/Res/AudioAssets/audio_shock.wav` |
| `Audio/switchPage.wav` | `Assets/Res/AudioAssets/audio_switchPage.wav` |
| `Audio/unlockClue.wav` | `Assets/Res/AudioAssets/audio_unlockClue.wav` |
