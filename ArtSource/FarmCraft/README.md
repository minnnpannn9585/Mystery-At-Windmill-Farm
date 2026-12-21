# Mechanics_Code 农场美术

主场景在 `Assets/Scenes/Mechanics_Code.unity`，场景入口和 GUID 沿用原设置。第一次改造前的副本是 `Assets/Scenes/Mechanics_Code_Backup_BeforeBarn.unity`。备份仍引用原模型和地形，请保留它们在工程里的资源文件。备份可以直接打开看原来的布置。项目的 `GameBootstrap` 按场景名开启线性剧情，因此正常游玩和剧情测试使用 `Mechanics_Code`。如需运行原版，可在工程副本中只把备份的 `.unity` 内容复制到主场景路径，保留主场景的 `.meta`。

## 场景与源文件

主场景的 `environment` 下按建筑、桥与水系、庭院与道路、地形与植被、灯光与特效分组。相机、音乐和场景管理放在 `Scene Systems`，界面放在 `Interface`，出生点和剧情触发物放在 `Spawn and Story`。角色和线索分别保留在 `characters` 和 `InteractionPoint`。启动对象 `EggRescue_Runtime` 和泡沫特效 `PlayerFoam` 保持在根层级。

新版场景预制体在 `Assets/Prefabs/FarmCraft`。其他环境预制体按用途放在 `Assets/Prefabs/Environment`，玩法和界面预制体分别在 `Gameplay` 和 `UI`。旧版合并模型在 `Assets/Res/Model/Environment`，地形在 `Assets/Res/Terrain`，测试场景在 `Assets/Scenes/Tests`。`Assets/ExportedFBX` 中部分文件使用相对贴图路径，保留原导出目录。

下表记录团结引擎的世界坐标，单位为米。第三章的调查空地绕 Y 轴转 50°，其中木推车的世界朝向为 40°。

| 预制体 | Blender 源文件 | 世界坐标 X, Y, Z |
| --- | --- | --- |
| WindmillBarn | Farm_Barn.blend | −28.23, −3.24, −31.68 |
| CrowTowerLeap（乌鸦塔楼跳口） | Farm_Barn.blend、Farm_LeapHay.blend | −42.16, 9.425, −20.445 |
| FieldstonePath | Farm_Flagstones.blend | −19.28, −2.27, −12.50 |
| CreekBridge | Farm_CreekBridge.blend | −33.12, −2.460475, 11.74 |
| WaterfallCliffs | Farm_WaterfallCliffs.blend | −59.42, 0, −14.79 |
| PondStones | Farm_PondStones.blend | −33.12, −3.30, 11.74 |
| TimberWeir（池塘木坝） | Farm_TimberWeir.blend | −35.93, −3.37, −5.04 |
| RoseHouse（红顶大屋） | Farm_RoseHouse.blend | −42.389244, 0.856009, 31.295282 |
| RoseYard（红顶屋庭院） | Farm_RoseYard.blend | 0, 0, 0 |
| BlueCottage（水车小屋） | Farm_BlueCottage.blend | −31.23, −3.63, 36.72 |
| Cartwright（桥头长车库） | Farm_Cartwright.blend | −14.37, −3.52, 17.60 |
| HillMill（山顶风车楼） | Farm_HillMill.blend | −78.00, 13.81, −16.35 |
| MorningRoost（鸡舍、鸽楼、狗屋与侧院） | Farm_Roost.blend | 0, 0, 0 |
| PoultrySheds（门楼、两座棚屋和独轮车） | Farm_PoultrySheds.blend | 0, 0, 0 |
| PoultryTools（农具、草捆和花草） | Farm_PoultryTools.blend | 0, 0, 0 |
| Hedgerows（池边与农场围栏） | Farm_Hedgerows.blend | 0, 0, 0 |
| Footpaths（院地、土路和路肩） | Farm_Footpaths.blend | 0, 0, 0 |
| Cordwood（柴架、树墩和斧头） | Farm_Cordwood.blend | 0, 0, 0 |
| OrchardStores（木箱、酒桶和车库工具） | Farm_Stores.blend | 0, 0, 0 |
| Handcart（调查空地的木推车） | Farm_Handcart.blend | −21.59, −3.30, 3.85 |
| Mianmian（绵棉） | [Mianmian.blend](../CharacterNew202611/Mianmian.blend) | −23.88, −3.31, 7.95 |
| Watertowers（水车和山顶的水塔） | Farm_Watertowers.blend | 0, 0, 0 |
| Riverside（睡莲、叶片、水槽与院落小件） | Farm_Riverside.blend | 0, 0, 0 |
| Terrace（桦树旁的挡土墙） | Farm_Terrace.blend | 0, 0, 0 |
| Furrows（田垄） | Farm_Furrows.blend | 0, 0, 0 |

- `WindmillBarn/Art` 的十组名称与 Blender 的集合对应。帆面和格架在 `09 Windshaft/Sail Lattice`，原点在轮毂中心。门窗、屋顶和草捆可以分组调整。屋面保留了原来能通往阁楼的开口。
- `WindmillBarn/Collision` 按用途和方向归并原碰撞体。石路仍由原有地面支撑。
- `FarmyardProps` 在主场景中保留溪床和原有碰撞。大黄、可借用的梯子、乌鸦、假蛋和其他交互点仍由原对象控制。
- `Assets/Res/Terrain/Mechanics_Code_Grove.asset` 是主场景独立的地形数据。它沿用原高度图，清除了过大的草丛及穿入狗屋、箱子与工具的地被。LoftOak 收拢了一棵栎树伸入阁楼的枝叶。梯脚、倒扣水桶旁和靴印附近的草叶高度已调低。备份继续使用 `New Terrain2.asset`。

## 场景装饰与碰撞

- 第三章在桥头长车库门前。主场景的 `Spawn and Story/谷仓对面 · 调查空地` 包含窗墙、木推车、剧情角色和白盒跳台。窗墙和产蛋榜使用「窗边小路」下的 `Hatchery`，原 `MorningRoost/Hatchery` 在主场景禁用。调整位置见[第三章维护说明](../../docs/线性版维护说明.md)。
- 绵棉的造型参照 `Assets/ChapterRecaps/Art/Cast/Courtyard.png` 和 `Paper/Yard.png` 左下角。模型、调色板和材质在 `Assets/Res/Model/FarmCraft` 下。`Assets/Prefabs/BarnClearing/Mianmian.prefab` 使用 `Mianmian_Waltz.anim` 循环练舞。重新导出时保留六个网格的名称、原点和 UV，站立蹄 `Tiptoe` 固定在地面。

- `Watertowers` 位于 `01 Farm Buildings`，另外六组位于 `03 Yards and Paths`。每个分区的近景部件与同名 `Far_` 网格一起导出到一个 FBX。保留各网格原点、材质顺序与 `Canopy` 顶点色。预制体中的 `Distance` 节点引用远景网格。
- `OrchardStores` 的木箱、桶与木作工具取自 `RoseYard`。`Birches` 对齐坡下的 `Terrace`，`Sluice` 在水车旁，`Spring` 靠近水塔，`Wainwright` 在车库外。移动时同步调整 `Collision`。水塔的支架和台座、劈柴墩和苹果酒桶也有独立碰撞。柴架沿用 `GYB/Collider/stone/Cube (13)`。
- `Handcart` 用木辐轮、弧形车斗和缠绳木柄。碰撞沿用调查空地的 `木推车旁/停放的木推车` 节点。调整车轮或车柄后，先观察白粉坑里的两瓣蹄印，再和绵棉对话，沿擦痕找到白尾羽。奶酪的存档键 `C03_TractorPath` 保持不变。第三章剪纸回顾使用 `ChapterRecaps/Art/Paper/Handcart.png`，绑定动画的图层名保留。窗沿的方块草茎已移除，灰羽保留在原调查节点。
- `Riverside/Cider0` 与 `Cider1` 是谷仓墙角敞口的苹果酒桶。桶内的酒液取自 `Lilypond` 图集右下角，苹果、切片和发酵气泡为独立几何细节。调整位置时保留 E26 在两只桶之间，确保大黄醒酒后能够靠近调查。
- 白粉坑的 `白粉与蹄印` 使用贴合土路的 `PowderTrace.asset` 和带透明边缘的 `Powder_Albedo.png`。移动粉坑时同步检查路面高度、擦痕末端与白羽的位置。`擦痕尽头的白羽` 仍由原剧情控制，和绵棉对话后出现，第二次调查完成后收起。
- `Riverside` 中的 `Waterlilies` 对齐 `GYB/HeYe` 的十二处落脚点，`Sorrel` 是蜗牛身下的叶片。`Lilypond` 的 1024 × 1024 颜色和法线贴图供荷叶、花瓣、叶片和两处槽中水面共用。两只线轴对齐 `GYB/07141` 的碰撞。调整 `KennelBed` 和 `Hatchlings` 时从门洞和下层鸡窝内检查接地。
- `Furrows` 保留八块田里的四十条垄与中间的通道。`M_Furrows` 平铺 `Loam` 的颜色和法线贴图，顶点色控制土壤深浅。两块近景共用一个远景。

## 乌鸦塔楼的信仰之跃

谷仓 `Loft_Skylight` 的下窗沿在两根立柱之间断开，`Crows_Nest` 含五块伸出屋檐的踏板。两边的窗沿碰撞在 `WindmillBarn/Collision/Windmill frame/Plane 05`。踏板和边缘保护在 `CrowTowerLeap/Takeoff boards`。玩家在开口处按空格起跳，旁边的黑色细毛仍用 E 调查。

`CrowTowerLeap` 根节点标记起跳时的脚底位置，子节点 `Haystack` 标记落点（−43.48, −2.71, −19.40）。草垛沿用 `environment/GYB/0715/Cube (6)` 承接，主场景中已移除旧的 `jiangLuoDian` 网格。重新导出草垛时一并选中 `FlyingStraw` 和 `Far_LeapHay`，四个网格的原点都在落点。附近的栎树和草丛给镜头留了空间。改动树冠后，复查出窗、俯视和落地三个机位。

## 溪桥

在 `environment/02 Bridge and Water/CreekBridge` 下，`Walkable Deck` 用一张连续的静态碰撞网格连接两岸。36 块木板沿同一条拱线铺设，木板缝和钉帽不参与碰撞。`Rail Guides` 控制两边的通行边界，桥中段净宽 3.28 米，入口向外展开。桥下 48 丛草和 1 株花保留原位置，已降低高度以免穿过木板。

主场景在 `environment/GYB/Collider/Pool` 上用预制体覆盖停用旧侧墙 `Cube (6)` 和 `Cube (7)` 的碰撞，并缩短 `Cube (5)`、`Cube (8)`、`Cube (11)` 和 `Cube (13)` 靠桥的一端。保留这些覆盖，避免池岸边角再次伸进通道。近岸剧情触发器在 `Spawn and Story/近岸 · 第一块桥板`，与通行面分开。

重新导出 `Farm_CreekBridge.blend` 时，显示 `Collision` 集合中隐藏的 `Walkable_Deck` 和 `Rail_Guides`，与十个可见网格一起导出。两张碰撞网格均以桥根节点为原点，只供预制体的 MeshCollider 使用。改坡度后，从两岸沿中线和两侧各步行、跑步过桥一次，复查桥头接地和剧情触发。

## 瀑布和池塘

- `WaterfallCliffs` 的 `02 Cataract` 是主水帘两侧的岩架，`04 Pool edge` 是入水石。草叶、蕨丛和垂藤在 `05 Rock gardens`。
- `PondStones` 的 `01 Headwater` 包含木桩坝到桥头的石块，`02 Mill race` 延伸到水车边。`03 Water margin` 下的 `Earth Under Stones` 贴合原地形三角面，给石脚增加泥色和接触阴影。编辑地形时同步检查这层网格。
- 大块岩石用 `Limestone`，岸石用 `Riverbed`。两套贴图按摆放位置烘焙，包含石缝暗部和靠水处的湿痕。若移动单块石头，需要检查接缝和水位。两组岸草共用 `Maidenhair` 双面裁切材质。
- 主场景沿用 `FarmyardProps/Scenery` 的溪床。旧芦苇和木箱已从场景实例移除，共享网格仍保存在 `Scenery.asset`。瀑布、池塘和泡沫粒子沿用场景原有对象。新岩石负责显示，角色通行沿用原有地形和独立碰撞体。
- `environment/02 Bridge and Water/Millstream` 从池塘圆弧边缘接出，穿过木桥，延伸到水车下游。预制体原点为 (−29, −3.5, 19)。`Assets/Res/Model/FarmCraft/Millstream.asset` 同时用于河面、碰撞查询和水下视图。它和池塘共用 `M_Water`，顶点色 R 控制水色和岸边泡沫。改河岸时检查接缝和水车入水深度，并保留 `WaterSurface` 的 `Mesh` 模式，避免把两岸也算进河道。

- `TimberWeir` 的 28 根木桩按原来的弯道排列。桩身和端面在 `Art/01 Cedar piles`，横木、绳扣和箍带在 `02 Oak stays`，水草在 `03 Shore herbs`。湿痕在 `WaterTimber` 贴图里，以水面高度 Y = −3.30 为准。岸边判定由场景控制。

## 四栋房子

- 红顶大屋的攀爬路线经过侧面的斜风帆、窗台、雨棚、厨房和阁楼。斜帆在 `RoseHouse/Art/09 Resting sails`，沿用原来的固定角度。屋顶踏板和窗台的碰撞在 `RoseHouse/Collision`，屋顶线轴的碰撞在 `RoseYard/Collision/Roof/Bobbin`。黄漆提示和独立的 `GYB/Collider` 仍由场景管理。改屋顶或窗台后，检查角色脚底、猫爪痕和两道黄漆的可见性。
- 阁楼的两副窗扇在 Blender 的 `10 Sashes` 集合中，默认显示关窗。可以切换 `WindowsFrameClose` 和 `WindowsFrameOpen` 的显示。导出近景时同时选中两者。场景内两者分别挂在原剧情节点 E19 和 E20 上，由剧情负责切换。单独拖入 `RoseHouse` 预制体时，阁楼只会有固定窗框和内景。
- 蓝顶小屋的水车、轴座、提升绳和配重在 `BlueCottage/Art/08 Waterwheel`。水车保持场景原先的静止状态。长车库的三组门在 `Cartwright/Art/03 Bay doors`，中门和边门的碰撞保留原角度。主场景在 `Yard props` 下移除了 `RaceSupplies.asset` 和 `WorkshopTools.asset` 的旧网格，改用 `OrchardStores`。
- 山顶风车楼在 `HillMill/Art/08 Windshaft/windmillcore` 上旋转。这个节点是场景中 `SceneObjectManager/Windmill Rotator` 的目标，绕本地 Z 轴每秒转 30°。轮毂、帆架和帆布共用原轴心，世界坐标为 (−70.66188, 20.57525, −8.86639)。引擎里请保留父子节点的相对旋转。改帆形后需检查整圈扫过屋檐和廊桥的间距。

## 红顶屋庭院

- `RoseYard` 的根节点在世界原点，`Art` 原点和 `RoseHouse` 对齐。两个 Blender 源文件中的部件可以在原坐标拼合。主场景已通过预制体覆盖移除旧道具。查看时请从主场景进入，单独打开 `FarmyardProps` 等共享预制体仍能看到原始布置。
- `Art` 下的 `01 Forecourt` 是门前的条凳、木柜、小梯、花箱、石板、小门和屋顶线轴，`02 Kitchen` 是窗下的登高木箱和果摊，`03 Store` 是屋后货箱，`04 Orchard` 是果园木箱和草卷，`05 Sail shed` 是木工棚和酒桶，`06 Hayfield` 是柴架、工具、粮袋和草垛。六区各自切换远近模型。`Collision` 下的 47 个碰撞体按原有世界坐标保存。挪动美术时注意能站立的箱盖、斜板和工作台。
- 木板、陶器、布纹和手绘果标共用 `Orchard` 的 2048 × 2048 颜色及法线贴图，木纹沿板材长边展开，顶点色保留接缝暗部。`07 Footings/Earth Wash` 贴合院地，用 `YardSoil` 的透明颜色贴图画脚边阴影和沙粒。地面或大件道具改位后请复看阴影和石板边缘。
- 屋后有两块踏板原本就位于远端树冠中。它们连同托枝和绑绳在 `RoseHouse/Art/03 Orchard/Climbing Shelves`。碰撞对应 `RoseHouse/Collision/Perches` 下的 `Rear step 5` 和 `Rear step 6`。托枝贴合场景中栎树和桦树的树干。挪动房屋或这两棵树时，留意树干、托枝和板面是否仍然衔接。
- Blender 的 `08 Story` 含 E14 猫门、E15 陶碗、E16 兽毛、E17 倒扣水桶和 E18 靴印。五件模型在主场景挂在各自原剧情对象下，由剧情控制显隐。单独打开 `RoseYard` 预制体时不包含它们。
- 庭院近景导出 `01` 至 `08` 的网格到 `Farm_RoseYard.fbx`。远景导出默认隐藏的 `09 Distance` 中 `Far_01` 至 `Far_06` 到 `Farm_RoseYard_Distance.fbx`，每个网格对应同编号分区。保持文件名、网格名、材质顺序和对象原点，导出设置同下。

## 鸡舍、围栏与土路

- `Far_Henhouse` 与近景共用灰绿瓦面的弧度、瓦垄位置和纹理坐标。调整屋面时要同步改两级模型，避免平直的木衬板穿出弯曲的瓦面。

- 红瓦是红顶屋的辨识色。鸡舍和鸽楼用 `Roost` 图集里的灰绿瓦，两座棚屋取 `PanTiles` 的蓝灰区域。谷仓的 `Terracotta` 网格保留原名，屋面改用 `LimeAndClay` 的蓝灰瓦。山顶风车楼的 `Gambrel_Tiles` 和 `HillMill_Vale` 同步使用青瓦。
- `MorningRoost` 中的 `Henhouse` 是主屋、草料廊和鸡窝，`Bellcote` 是鸽楼，`Kennel` 是池边狗屋，`Hatchery` 是侧院窗墙和产蛋榜。鸡舍前门、侧门和两层鸡窝对齐原有通行与调查位置。窗沿的灰羽、门口稻草、旧蛋壳、翻倒的独轮车旁的木炭和任务门禁仍由原剧情节点控制。
- `PoultrySheds` 的门牌与青漆木件用 `Poultry` 图集。南棚水槽的包边在 `PoultrySheds/Sundries`，槽底和水面在 `Riverside/Dairy`，鸡舍内的木槽在 `Riverside/Drinker`。`PoultryTools` 与分成 16 组的 `Hedgerows` 共用风化木、白漆和叶片图集 `Hedgerows`。这三套与 `MorningRoost` 的近远景都在各自同一份 FBX 中。重新导出时显示并选中隐藏的 `Far_` 网格，保留各对象原点、材质顺序和 `Canopy` 顶点色。
- `Footpaths` 包含四个分区的地表、衔接原地形的 `Verge` 路肩和零散的碎石、落叶、幼芽。土路用 `FarmCraft/Loam` 着色器，`Loam_Lanes` 的红、绿、蓝通道分别控制泥土覆盖、踩踏与车辙明暗、接触阴影。地表 UV0 对应世界坐标 `(XZ + (80, 54)) / 128`。若编辑高度或挪动路边大件，复查路肩接缝、脚边阴影和石板是否露出。
- 五套预制体均只负责显示。主场景通过预制体覆盖关闭旧地面、围栏和道具的渲染，保留原地形、碰撞体和触发器。检查替换效果时从主场景进入运行模式，独立打开旧预制体仍会看到原模型。

## 材质与远景

`Sunwash` 用于暖色灰泥、木门和窗玻璃，`PanTiles` 用于屋瓦，`Highland` 用于塔楼和风帆，`WaterTimber` 用于湿木。每套有 2048 × 2048 的颜色和法线贴图。`VillageOak` 复用谷仓的 `Joinery` 贴图。以上五个材质会读取 `Canopy` 顶点颜色层的接触阴影。调整材质时保留顶点色开关，重新展开长木料时使木纹沿长边分段延续。

四栋建筑各有一个含两级细节的 `LODGroup`，挂在预制体的 `Art` 节点。近景保留分件，远景用单独的 `Distance` 网格。转动的风帆、剧情窗扇、院子道具和碰撞独立于切换。Blender 中的 `11 Distance` 集合默认隐藏网格。修改屋顶、梁架或轮廓时同步检查两级模型，以免拉远镜头时跳变。

## 继续编辑

源文件由 Blender 5.1.2 保存，已内嵌贴图。运行时使用 `Assets/Res/Model/FarmCraft` 里的 FBX、Materials 和 Textures。对应预制体在 `Assets/Prefabs/FarmCraft`。实际色彩请在工程指定版本的团结引擎运行模式下确认。

1. 保留对象、网格和材质名称，以及各部件原点。单位使用公制，比例为 1。若要移动整个分组，在预制体中调整分组节点。
2. 导出 FBX 时只选网格，对象类型选 Mesh，前向 −Z，上向 Y，缩放模式 FBX Units Scale，开启 Apply Unit、Apply Transform 和 Triangulate Faces。关闭动画、摄像机和灯光。法线使用 Normals Only，路径模式用 Strip Path，顶点色使用 Linear。四栋建筑按选择分别导出，近景文件名为 `Farm_名称.fbx`，只选 `11 Distance` 中的 `名称_Vale` 网格时导出为 `Farm_名称_Distance.fbx`。
3. 沿用原 FBX 文件名和 `.meta`。引擎预制体直接引用命名子网格。若在 Blender 中更改了对象级变换或原点，请同步预制体下对应节点的本地变换。若在 Blender 内重绘了贴图，请把修改后的 PNG 同步到 Textures。

