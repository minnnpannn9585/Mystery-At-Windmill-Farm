# Mechanics_Code 农场美术

主场景在 `Assets/Scenes/Mechanics_Code.unity`，场景入口和 GUID 沿用原设置。第一次改造前的副本是 `Assets/Scenes/Mechanics_Code_Backup_BeforeBarn.unity`。备份仍引用原模型和地形，请保留它们在工程里的资源文件。备份可以直接打开看原来的布置。项目的 `GameBootstrap` 按场景名开启线性剧情，因此正常游玩和剧情测试使用 `Mechanics_Code`。如需运行原版，可在工程副本中只把备份的 `.unity` 内容复制到主场景路径，保留主场景的 `.meta`。

## 场景与源文件

主场景的 `environment` 下按建筑、桥与水系、庭院与道路、地形与植被、灯光与特效分组。相机、音乐和场景管理放在 `Scene Systems`，界面放在 `Interface`，出生点和剧情触发物放在 `Spawn and Story`。角色和线索分别保留在 `characters` 和 `InteractionPoint`。启动对象 `EggRescue_Runtime` 和泡沫特效 `PlayerFoam` 保持在根层级。

新版场景预制体在 `Assets/Prefabs/FarmCraft`。其他环境预制体按用途放在 `Assets/Prefabs/Environment`，玩法和界面预制体分别在 `Gameplay` 和 `UI`。旧版合并模型在 `Assets/Res/Model/Environment`，地形在 `Assets/Res/Terrain`，测试场景在 `Assets/Scenes/Tests`。`Assets/ExportedFBX` 中部分文件使用相对贴图路径，保留原导出目录。

下表记录团结引擎的世界坐标，单位为米。各预制体的根节点均为零旋转和单位缩放。

| 预制体 | Blender 源文件 | 世界坐标 X, Y, Z |
| --- | --- | --- |
| WindmillBarn | Farm_Barn.blend | −28.23, −3.24, −31.68 |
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

- `WindmillBarn/Art` 的十组名称与 Blender 的集合对应。帆面和格架在 `09 Windshaft/Sail Lattice`，原点在轮毂中心。门窗、屋顶和草捆可以分组调整。屋面保留了原来能通往阁楼的开口。
- `WindmillBarn/Collision` 按用途和方向归并原碰撞体。石路仍由原有地面支撑。
- `FarmyardProps` 收纳原先混在谷仓层级里的其他院落道具。大黄、可借用的梯子、乌鸦、假蛋和其他交互点仍由原对象控制。
- `Assets/Res/Terrain/Mechanics_Code_Grove.asset` 是主场景独立的地形数据。它沿用原高度图和植被落点。LoftOak 只收拢一棵栎树伸入阁楼的枝叶。梯脚的 135 丛草、倒扣水桶旁的 5 丛草和靴印附近的 13 丛草保留了根部位置，草叶高度已调低。备份继续使用 `New Terrain2.asset`。

## 溪桥

在 `environment/02 Bridge and Water/CreekBridge` 下，`Walkable Deck` 用一张连续的静态碰撞网格连接两岸。36 块木板沿同一条拱线铺设，木板缝和钉帽不参与碰撞。`Rail Guides` 控制两边的通行边界，桥中段净宽 3.28 米，入口向外展开。桥下 48 丛草和 1 株花保留原位置，已降低高度以免穿过木板。

主场景在 `environment/GYB/Collider/Pool` 上用预制体覆盖停用旧侧墙 `Cube (6)` 和 `Cube (7)` 的碰撞，并缩短 `Cube (5)`、`Cube (8)`、`Cube (11)` 和 `Cube (13)` 靠桥的一端。保留这些覆盖，避免池岸边角再次伸进通道。近岸剧情触发器在 `Spawn and Story/近岸 · 第一块桥板`，与通行面分开。

重新导出 `Farm_CreekBridge.blend` 时，显示 `Collision` 集合中隐藏的 `Walkable_Deck` 和 `Rail_Guides`，与十个可见网格一起导出。两张碰撞网格均以桥根节点为原点，只供预制体的 MeshCollider 使用。改坡度后，从两岸沿中线和两侧各步行、跑步过桥一次，复查桥头接地和剧情触发。

## 瀑布和池塘

- `WaterfallCliffs` 的 `02 Cataract` 是主水帘两侧的岩架，`04 Pool edge` 是入水石。草叶、蕨丛和垂藤在 `05 Rock gardens`。
- `PondStones` 的 `01 Headwater` 包含木桩坝到桥头的石块，`02 Mill race` 延伸到水车边。`03 Water margin` 下的 `Earth Under Stones` 贴合原地形三角面，给石脚增加泥色和接触阴影。编辑地形时同步检查这层网格。
- 大块岩石用 `Limestone`，岸石用 `Riverbed`。两套贴图按摆放位置烘焙，包含石缝暗部和靠水处的湿痕。若移动单块石头，需要检查接缝和水位。两组岸草共用 `Maidenhair` 双面裁切材质。
- 原先合并网格中的芦苇、木箱、远景和溪床保留在 `FarmyardProps/Scenery`，网格保存在 `Scenery.asset`。水帘、水面、泡沫粒子和水域判定沿用场景原有对象。新岩石负责显示，角色通行沿用原有地形和独立碰撞体。

- `TimberWeir` 的 28 根木桩按原来的弯道排列。桩身和端面在 `Art/01 Cedar piles`，横木、绳扣和箍带在 `02 Oak stays`，水草在 `03 Shore herbs`。湿痕在 `WaterTimber` 贴图里，以水面高度 Y = −3.30 为准。岸边判定由场景控制。

## 四栋房子

- 红顶大屋的攀爬路线经过侧面的斜风帆、窗台、雨棚、厨房和阁楼。斜帆在 `RoseHouse/Art/09 Resting sails`，沿用原来的固定角度。屋顶踏板和窗台的碰撞在 `RoseHouse/Collision`，屋顶线轴的碰撞在 `RoseYard/Collision/Roof/Bobbin`。黄漆提示和独立的 `GYB/Collider` 仍由场景管理。改屋顶或窗台后，检查角色脚底、猫爪痕和两道黄漆的可见性。
- 阁楼的两副窗扇在 Blender 的 `10 Sashes` 集合中，默认显示关窗。可以切换 `WindowsFrameClose` 和 `WindowsFrameOpen` 的显示。导出近景时同时选中两者。场景内两者分别挂在原剧情节点 E19 和 E20 上，由剧情负责切换。单独拖入 `RoseHouse` 预制体时，阁楼只会有固定窗框和内景。
- 蓝顶小屋的水车、轴座、提升绳和配重在 `BlueCottage/Art/08 Waterwheel`。水车保持场景原先的静止状态。长车库的三组门在 `Cartwright/Art/03 Bay doors`，中门和边门的碰撞保留原角度。水车旁的物品与车库工具从旧网格中分离，分别存为 `RaceSupplies.asset`、`WorkshopTools.asset`，在各自预制体的 `Yard props` 下。
- 山顶风车楼在 `HillMill/Art/08 Windshaft/windmillcore` 上旋转。这个节点是场景中 `SceneObjectManager/Windmill Rotator` 的目标，绕本地 Z 轴每秒转 30°。轮毂、帆架和帆布共用原轴心，世界坐标为 (−70.66188, 20.57525, −8.86639)。引擎里请保留父子节点的相对旋转。改帆形后需检查整圈扫过屋檐和廊桥的间距。

## 红顶屋庭院

- `RoseYard` 的根节点在世界原点，`Art` 原点和 `RoseHouse` 对齐。两个 Blender 源文件中的部件可以在原坐标拼合。主场景已通过预制体覆盖移除旧道具。查看时请从主场景进入，单独打开 `FarmyardProps` 等共享预制体仍能看到原始布置。
- `Art` 下的 `01 Forecourt` 是门前的条凳、木柜、小梯、花箱、石板、小门和屋顶线轴，`02 Kitchen` 是窗下的登高木箱和果摊，`03 Store` 是屋后货箱，`04 Orchard` 是果园木箱和草卷，`05 Sail shed` 是木工棚和酒桶，`06 Hayfield` 是柴架、工具、粮袋和草垛。六区各自切换远近模型。`Collision` 下的 47 个碰撞体按原有世界坐标保存。挪动美术时注意能站立的箱盖、斜板和工作台。
- 木板、陶器、布纹和手绘果标共用 `Orchard` 的 2048 × 2048 颜色及法线贴图，木纹沿板材长边展开，顶点色保留接缝暗部。`07 Footings/Earth Wash` 贴合院地，用 `YardSoil` 的透明颜色贴图画脚边阴影和沙粒。地面或大件道具改位后请复看阴影和石板边缘。
- 屋后有两块踏板原本就位于远端树冠中。它们连同托枝和绑绳在 `RoseHouse/Art/03 Orchard/Climbing Shelves`。碰撞对应 `RoseHouse/Collision/Perches` 下的 `Rear step 5` 和 `Rear step 6`。托枝贴合场景中栎树和桦树的树干。挪动房屋或这两棵树时，留意树干、托枝和板面是否仍然衔接。
- Blender 的 `08 Story` 含 E14 猫门、E15 陶碗、E16 兽毛、E17 倒扣水桶和 E18 靴印。五件模型在主场景挂在各自原剧情对象下，由剧情控制显隐。单独打开 `RoseYard` 预制体时不包含它们。
- 庭院近景导出 `01` 至 `08` 的网格到 `Farm_RoseYard.fbx`。远景导出默认隐藏的 `09 Distance` 中 `Far_01` 至 `Far_06` 到 `Farm_RoseYard_Distance.fbx`，每个网格对应同编号分区。保持文件名、网格名、材质顺序和对象原点，导出设置同下。

## 材质与远景

`Sunwash` 用于暖色灰泥、木门和窗玻璃，`PanTiles` 用于屋瓦，`Highland` 用于塔楼和风帆，`WaterTimber` 用于湿木。每套有 2048 × 2048 的颜色和法线贴图。`VillageOak` 复用谷仓的 `Joinery` 贴图。以上五个材质会读取 `Canopy` 顶点颜色层的接触阴影。调整材质时保留顶点色开关，重新展开长木料时使木纹沿长边分段延续。

四栋建筑各有一个含两级细节的 `LODGroup`，挂在预制体的 `Art` 节点。近景保留分件，远景用单独的 `Distance` 网格。转动的风帆、剧情窗扇、院子道具和碰撞独立于切换。Blender 中的 `11 Distance` 集合默认隐藏网格。修改屋顶、梁架或轮廓时同步检查两级模型，以免拉远镜头时跳变。

## 继续编辑

源文件由 Blender 5.1.2 保存，已内嵌贴图。运行时使用 `Assets/Res/Model/FarmCraft` 里的 FBX、Materials 和 Textures。对应预制体在 `Assets/Prefabs/FarmCraft`。实际色彩请在工程指定版本的团结引擎运行模式下确认。

1. 保留对象、网格和材质名称，以及各部件原点。单位使用公制，比例为 1。若要移动整个分组，在预制体中调整分组节点。
2. 导出 FBX 时只选网格，对象类型选 Mesh，前向 −Z，上向 Y，缩放模式 FBX Units Scale，开启 Apply Unit、Apply Transform 和 Triangulate Faces。关闭动画、摄像机和灯光。法线使用 Normals Only，路径模式用 Strip Path，顶点色使用 Linear。四栋建筑按选择分别导出，近景文件名为 `Farm_名称.fbx`，只选 `11 Distance` 中的 `名称_Vale` 网格时导出为 `Farm_名称_Distance.fbx`。
3. 沿用原 FBX 文件名和 `.meta`。引擎预制体直接引用命名子网格。若在 Blender 中更改了对象级变换或原点，请同步预制体下对应节点的本地变换。若在 Blender 内重绘了贴图，请把修改后的 PNG 同步到 Textures。

