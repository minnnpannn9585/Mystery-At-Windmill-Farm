# Mechanics_Code 农场美术

主场景在 `Assets/Scenes/Mechanics_Code.unity`，场景入口和 GUID 沿用原设置。第一次改造前的副本是 `Assets/Scenes/Mechanics_Code_Backup_BeforeBarn.unity`。备份仍引用原模型和地形，请保留它们在工程里的资源文件。备份可以直接打开看原来的布置。项目的 `GameBootstrap` 按场景名开启线性剧情，因此正常游玩和剧情测试使用 `Mechanics_Code`。如需运行原版，可在工程副本中只把备份的 `.unity` 内容复制到主场景路径，保留主场景的 `.meta`。

## 场景与源文件

在主场景的 `environment` 下可以直接选中这些预制体。坐标按团结引擎的世界空间记录，单位为米。各根节点均为零旋转和单位缩放。

| 预制体 | Blender 源文件 | 世界坐标 X, Y, Z |
| --- | --- | --- |
| WindmillBarn | Farm_Barn.blend | −28.23, −3.24, −31.68 |
| FieldstonePath | Farm_Flagstones.blend | −19.28, −2.27, −12.50 |
| CreekBridge | Farm_CreekBridge.blend | −33.12, −2.460475, 11.74 |
| WaterfallCliffs | Farm_WaterfallCliffs.blend | −59.42, 0, −14.79 |
| PondStones | Farm_PondStones.blend | −33.12, −3.30, 11.74 |

- `WindmillBarn/Art` 的十组名称与 Blender 的集合对应。帆面和格架在 `09 Windshaft/Sail Lattice`，原点在轮毂中心。门窗、屋顶和草捆可以分组调整。屋面保留了原来能通往阁楼的开口。
- `WindmillBarn/Collision` 按用途和方向归并原碰撞体。桥的六段坡面在 `CreekBridge/Walkable Deck`。旧桥远端的台阶会卡住步行返回的角色。新桥在 `05 Crest` 和 `06 Far Ramp` 原有坡面的交线处拼接木板，只改了两个碰撞盒在接缝侧的长度和中心偏移，两岸落点、宽度和坡度不变。石路仍由原有地面支撑。调整外观时保留这些独立的通行面。
- `FarmyardProps` 收纳原先混在谷仓层级里的其他院落道具。大黄、可借用的梯子、乌鸦、假蛋和其他交互点仍由原对象控制。
- `Assets/terrain/Mechanics_Code_Grove.asset` 是主场景独立的地形数据。它沿用原高度图和植被落点。LoftOak 只收拢一棵栎树伸入阁楼的枝叶。梯脚的 135 丛草保留根部位置并降低草叶高度。备份继续使用 `New Terrain2.asset`。

## 瀑布和池塘

- `WaterfallCliffs` 的 `02 Cataract` 是主水帘两侧的岩架，`04 Pool edge` 是入水石。草叶、蕨丛和垂藤在 `05 Rock gardens`。
- `PondStones` 的 `01 Headwater` 包含木桩坝到桥头的石块，`02 Mill race` 延伸到水车边。`03 Water margin` 下的 `Earth Under Stones` 贴合原地形三角面，给石脚增加泥色和接触阴影。编辑地形时同步检查这层网格。
- 大块岩石用 `Limestone`，岸石用 `Riverbed`。两套贴图按摆放位置烘焙，包含石缝暗部和靠水处的湿痕。若移动单块石头，需要检查接缝和水位。两组岸草共用 `Maidenhair` 双面裁切材质。
- 原先合并网格中的芦苇、木箱、远景和溪床保留在 `FarmyardProps/Scenery`，网格保存在 `Scenery.asset`。木桩坝、水帘、水面、泡沫粒子和水域判定沿用场景原有对象。新岩石负责显示，角色通行沿用原有地形和独立碰撞体。

## 继续编辑

源文件由 Blender 5.1.2 保存，已内嵌贴图。运行时使用 `Assets/Res/Model/FarmCraft` 里的 FBX、Materials 和 Textures。对应预制体在 `Assets/Prefabs/FarmCraft`。实际色彩请在团结引擎 2022.3.62t16 的运行模式下确认。

1. 保留对象、网格和材质名称，以及各部件原点。单位使用公制，比例为 1。若要移动整个分组，在预制体中调整分组节点。
2. 导出 FBX 时只选网格，对象类型选 Mesh，前向 −Z，上向 Y，缩放模式 FBX Units Scale，开启 Apply Unit、Apply Transform 和 Triangulate Faces。关闭动画、摄像机和灯光。法线使用 Normals Only，路径模式用 Strip Path。
3. 沿用原 FBX 文件名和 `.meta`。引擎预制体直接引用命名子网格。若在 Blender 中更改了对象级变换或原点，请同步预制体下对应节点的本地变换。若在 Blender 内重绘了贴图，请把修改后的 PNG 同步到 Textures。

