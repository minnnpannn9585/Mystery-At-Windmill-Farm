# 《风车农场悬案》开发交接文档（HANDOFF）

> 面向接手的开发者 / AI 编码代理。**第一次接手先读完本文 §0、§7、§8。**
> 最后更新：2026-12-22　基准提交：以 `git log -1` 为准（含 12-11 批次任务表单修复 + 12-22 交接整理）。
> 冲突时的优先级：**代码 / 实机行为 > 本文件 > 其它文档**。本文件若与 `docs/*.docx` 不一致，以本文和代码为准并把文档改过来。

---

## 0. 一分钟看懂

- **项目**：《风车农场悬案》（内部代号 EggRescue），第三人称侦探解谜游戏。玩家是绿头鸭「芦笛」，在农场里调查失蛋案。目标平台 **Steam · PC**，支持设备 PC（WASD + 鼠标视角 + E 交互）。
- **引擎**：团结引擎（Tuanjie）1.10.1 = `2022.3.62t13`，URP。运行逻辑 **C#**，数据 JSON/PlayerPrefs。
- **入口场景**：`Assets/Scenes/StartMenu.unity`（Build Settings 第一项）→ 玩法场景 `Assets/Scenes/Mechanics_Code.unity`。
- **核心玩法系统**：19 局侦探小游戏 `MiniGameSystem`（7 个模板 T1–T7），全部 19 局已接入场景交互点并实装。代码在 `Assets/MiniGameSystem/`。
- **设计依据**：`MissingEggDoc-main/docs/19-关键线索调查解谜.md`（19 局玩法/成功阈值/题面/提示的权威原文）+ `docs/MiniGameSystem-技术文档-T1至T7.docx`（实现细节，当前 v2.23）+ `docs/MiniGame美术需求文档-资源清单与复用筛查.docx`（美术规格，当前 v1.7）。
- **验证现状**：PlayMode 自动化测试 **43/43 通过**（9 个测试文件，`Assets/Tests/PlayMode/`）。详见 §6。
- **仓库**：`https://github.com/minnnpannn9585/Mystery-At-Windmill-Farm`，分支 `main`。

---

## 1. 本机环境与如何跑起来

| 项 | 值 |
|---|---|
| 工程路径 | `D:/1_CoreWord/Software/WorkBuddyMemory/Unity项目_风车农场悬案_开发/Mystery-At-Windmill-Farm` |
| 编辑器 exe | `D:/1_CoreWord/Unit/TuanJie/Hub/Editor/2022.3.62t13/Editor/Tuanjie.exe` |
| 工程版本 | `ProjectSettings/ProjectVersion.txt`：`2022.3.62t13 (632f6144c187)` / Tuanjie 1.10.1 |
| 启动编辑器 | 双击工作区根目录的 `OpenEditor.bat`（`%~dp0` 规避中文路径） |
| 工程锁 | `Temp/TuanjieLockfile`——若上次编辑器被强杀，先删它再开，否则会提示占用 |
| 文档生成 python | 系统 `python`（3.13）+ `python-docx 1.2.0`，脚本在 `docs/_docx_assets/` |
| git 代理 | 访问 github.com 的 git 操作必须走本机 Clash：`http_proxy=http://127.0.0.1:7890 https_proxy=http://127.0.0.1:7890` |

**注意事项（踩过的坑）**

- 同一时刻只能有一个 Tuanjie 实例打开本工程（工程锁）。跑 `-batchmode` 前先确认没有 `Tuanjie.exe` 在跑（需要的话 `taskkill //IM Tuanjie.exe //F`）。
- 批处理/命令行启动编辑器时先去掉代理环境变量：`env -u https_proxy -u http_proxy -u all_proxy`，否则可能 Bee 崩溃。
- **AI/脚本启动的 GUI 编辑器在工具调用结束会被回收**（无法留在前台）。所以「打开编辑器给人看」只能由人手动开 `OpenEditor.bat`；`-batchmode -runTests` 在一次调用内跑完则没问题。
- 团结引擎识别不了 Unity Hub：任何 CLI 的 `open` 需显式带 `--editor-path`。
- 工程里有个 **Unity-MCP 桥接**（见 §5），AI 可用它直接读编辑器状态/跑测试/实机截图。

**命令行跑 PlayMode 测试（本项目验证过的写法）**

```bash
cd "<工程路径>"
rm -f Temp/TuanjieLockfile
env -u https_proxy -u http_proxy -u all_proxy \
  "D:/1_CoreWord/Unit/TuanJie/Hub/Editor/2022.3.62t13/Editor/Tuanjie.exe" \
  -batchmode -projectPath "<工程路径>" \
  -runTests -testPlatform PlayMode \
  -testResults "<xml输出路径>" -logFile "<log输出路径>"
```

（测试结果看 xml；`-runTests` 跑完自动退出，不要再加 `-quit`。首次打开新资源可能要多等几分钟导入。）
加 `-testFilter "EggRescue.Tests.PlayMode.<类名>"` 只跑某个测试类，缓存后在 30 秒内出结果，适合改完先做专项回归。

---

## 2. 仓库与 Git 约定

- **远端**：`origin` = `https://github.com/minnnpannn9585/Mystery-At-Windmill-Farm.git`，分支 `main`。
  **严禁**推到 `Inaly7/Mystery-At-Windmill-Farm`（那是误建的分叉）。
  本机 git 凭据是 GCM 的 `Inaly7` 账号，它对 minpan 仓库有 Write 权限——正常。
- 提交前先 `git remote -v` 核对。
- **提交信息风格**：中文；首行主题，下面分条列改动，一条一行并带上涉及文件（看 `git log -5` 有范例）。
- 大文件走 git-lfs（`.gitattributes`）；**不要**跑 `git clean -fdx`（会毁掉未跟踪的资产）。
- 历史脉络（重要）：
  - 2026-11-03 ~ 12-11：MiniGameSystem 从设计到 M1–M4、19 局接入、多批《任务表单》修复。
  - **2026-12-15 ~ 12-21 的 8 个远端提交是另一条工作线**（FarmCraft 新资产/模型、ChapterRecaps 章节回顾、材质降色、`梅村`场景整理「清理资产，整理场景和文件夹」等），**没有动 `MiniGameSystem/` 的代码**，但**大改了 `Assets/Scenes/Mechanics_Code.unity` 与 `MiSans-Semibold SDF.asset`**。
  - **2026-12-22**：之前 12-11 在本地未提交的任务表单修复，被 rebase 到 `f7aed932` 之上（提交 `d2177b3f`）。rebase 冲突取舍：
    - `Assets/Scenes/Mechanics_Code.unity` → **取远端**（远端 12-20 的整理版已包含 12-11 本地加过的「广场」/「近岸·第一块桥板」，且更全）。
    - `Assets/Res/Font/MiSans-Semibold SDF.asset` → **取远端**（远端 689 字形 > 本地 611；该字体是 Dynamic 图集，缺字运行时自动补）。
    - `Packages/manifest.json` / `packages-lock.json` 里 12-16 被写进的 `cn.tuanjie.codely.bridge`、`cn.tuanjie.ai.generators`（`file:../.codely-cli/...`）→ **已移除**（`8297c931`）：本地 `.codely-cli` 目录不存在，**留着会让编辑器直接启动失败**。如果以后要用 Codely 插件，让插件重新写回来即可。
    - `Assets/Scenes/StartMenu.unity` 的 3 行编辑器序列化写回差异 → 已还原（`1390ce7d`，无功能变化）。

---

## 3. 目录结构（关键）

```
Mystery-At-Windmill-Farm/
├─ Assets/
│  ├─ MiniGameSystem/            ← 侦探小游戏系统（本项目重点，§4）
│  │  ├─ Core/                   MiniGameHost/Board/Registry/Def/Data/UIKit/Theme/Layout/Save/Replay/Backdrop/Script
│  │  ├─ Data/                   MiniGameContent.cs、MiniGameContents.cs（19局+Q12B 数据）、MiniGameSamples.cs
│  │  ├─ Boards/                 7 个模板 Board + DebugBoard + StoneSketchDrawing
│  │  ├─ Hooks/                  MiniGameClueTrigger（场景交互点）、MiniGameDialogueHook/Gates（对白触发）
│  │  ├─ Flight/                 MiniGameResultFlight、PaperFlyPath（入册飞纸演出）
│  │  ├─ Debug/                  MiniGameDebugMenu（编辑器内左侧调试菜单，整文件 #if UNITY_EDITOR）
│  │  └─ Shaders/                MagnifierGlass.shader（T1 放大镜放大层）
│  ├─ Resources/
│  │  ├─ MiniGameArt/            所有小游戏运行时贴图/材质（Resources.Load 路径前缀 "MiniGameArt/"，118 项）
│  │  └─ LinearEvidence/         线性版用的彩色现场图（放大镜/拨草）
│  ├─ Res/Font/MiSans-Semibold SDF.asset   TMP 字体（Dynamic，1024 图集）
│  ├─ Scenes/                    StartMenu.unity（首场景）、Mechanics_Code.unity（玩法主场景）、若干预览场景
│  ├─ Scripts/Runtime/           游戏主体逻辑（Core/Dialogue/Player/NPC/Interaction/World/Audio/UI/... 共 ~104 个 cs）
│  ├─ Scripts/Editor/            编辑器工具（MiniGameSelfCheckMenu、Dialogue Editor、本地化导入等）
│  ├─ Tests/PlayMode/            PlayMode 自动化测试（§6）
│  ├─ Data/DialogueData/         运行时对话 lua
│  ├─ Editor/DialogueData/       编辑源对话 lua
│  └─ ... (ArtSource / Prefabs / terrain / 第三方包等)
├─ docs/                         文档 + docx 源
│  ├─ MiniGameSystem-技术文档-T1至T7.docx       技术文档 v2.23（正文 = 权威实现细节）
│  ├─ MiniGame美术需求文档-资源清单与复用筛查.docx  美术文档 v1.7
│  ├─ _docx_assets/              build_doc.py / build_art_doc.py + content_*.py / art_*.py（docx 的源）
│  ├─ 小游戏实机-19文档查漏补缺表单.md          19 文档 vs 实机差异清单（§8 待议）
│  ├─ IMPLEMENTATION.md          全项目技术地图（先看这个了解非小游戏系统）
│  ├─ DIALOGUE_PIPELINE.md / DIALOGUE_INDEX.md / 线性版维护说明.md / 线性版试玩验收.md ...
├─ MissingEggDoc-main/docs/      策划文档主库：19-关键线索调查解谜.md 等 00–20 号文档（权威玩法原文）
├─ Packages/manifest.json        包依赖（OpenUPM: com.ivanmurzak.unity.mcp 等）
└─ ProjectSettings/
```

> 工作区根（工程同级的上一级）还有 `.workbuddy/memory/2026-*.md` 逐日工作日志，可查历史决策；`tmp/` 下是各种一次性脚本和验证产物。

---

## 4. MiniGameSystem 架构（接手重点）

### 4.1 一局的生命周期

1. 玩家靠近场景交互点按 E → `Interactable` 事件 → **`MiniGameClueTrigger.HandleInteract()`**（`Assets/MiniGameSystem/Hooks/`）。
   - 每个交互点挂 `MiniGameClueTrigger`，`defId` 填 `Q01…Q19`（或 `Q12B`）。
   - **同一物体上不要同时留老 `ClueTrigger`**——`GameBootstrap.WireClueAndDesc` 会清掉小游戏点上的老 `ClueTrigger`，否则会「退过一次后再点交互点无反应」。
   - 已完成的局再点：不重开游戏，只补亮 VFX + 重播结果描述（不重复发线索）。
   - 未完成的退出保持原样（粉特效/提示保持），结果描述**只在完成后**播。
2. `MiniGameHost.Open(defId / def)`（`Core/MiniGameHost.cs`）：
   - 静态门面 + `MiniGameHostRunner`（DontDestroyOnLoad）。建 `Canvas`（`MiniGameTheme.CanvasSortingOrder = 400`）、`MiniGameBackdrop`（`BackdropSortingOrder = -100`，就是一层 alpha 0.20 的暗色 Image）以及对应模板 Board。
   - **进游戏时的背景处理口径（用户最终拍板，别改回去）**：不抓帧、不动相机、不对后景做模糊/暗角，只在真实游玩画面上叠 20% 的 UI 压暗（`MiniGameBackdrop.DimColor = (0.06,0.08,0.10,0.20)`）；并且把对白表现层隐藏（`DialogueManager.SetPresentationHidden`），退出恢复。历史上试过的 RenderTexture/模糊方案已全部删掉。
3. 局内：Board 的 `Initialize()` → `BuildBoard()`（子类），读进度 `ApplyProgress()`，交互走基类的拖动/判定框架，`TickBoard()` 每帧回调。
4. 完成 → `MiniGameHost.WriteSubmit(def)` 写提交变量（`GameState`）+ 计数变量（仅第一次完成 +1）；入册演出 `MiniGameResultFlight`；回原流程。
5. 中途退出 → `MiniGameSave.Capture(board.CaptureProgress())` + `SaveService.Save()`，进度保留、线索不发。

### 4.2 数据层

- **`MiniGameRegistry`**（`Core/`）：全部 Def（19 局 + `Q12B` 续段）。`TitleOf()` 返回任务表单口径的**逐字子标题**（见 §4.5）；`TemplateName()` 返回短名。`Sample(...)` 是样例/自检局（不在正式 Index 里）。
- **`MiniGameDef`**：`Id / Template / Objective / SubmitVar / CountVar / IsInt / IntSubmitValue / ContinuationId / TitleRow / Hints`。
- **`MiniGameContent`**（`Data/MiniGameContent.cs`）：`Key`、`BackgroundKey` / `BackgroundResource`、`Targets`、`Slots`、`Segments`、`Cards`、`FlipObjects`、`FlipObject` ... 具体字段见文件。
- **`MiniGameContents`**（`Data/`）：`Q01()`…`Q19()` + `Q12B()` 共 20 份内容数据（M3 定稿）。
- **`MiniGameScript`**：每局题面 `TitleRow` 与两级提示 `Hints` —— **逐字取自 19 文档（不压缩、不改写、标点原样）**。
- **`MiniGameSave`**：局内进度扁平快照（`DefId/Done/Total/InProgress/MaskBase64`）。T2 现在存每束草坐标（`id@x:y|confirmed...`），兼容旧的无坐标存档。
- **19 局 → 模板 / 提交变量**（出自 `MiniGameRegistry.Defs`）：

| 局 | 模板 | 提交变量 | 计数 | 备注 |
|---|---|---|---|---|
| Q01 | T7 证词归位 | `Shufen_CommissionDone` | | 2 槽 3 卡（1 干扰） |
| Q02 | T3 翻转查验 | `E01_ViewCharcoal` | `ChickTraceCount` | 2 处（炭尖 / 草上炭粉），多物体翻转 |
| Q03 | T6 证物分析 | `E02_ViewFeather` | `ChickTraceCount` | 3 根，Count 模式 |
| Q04 | T7 | `E03_Overheard` | `ChickTraceCount` | 3 槽 3 卡 |
| Q05 | T7 | （`ChickStatus=2` 门槛） | | 3 槽 3 卡 |
| Q06 | T1 镜片调查 | `E12_ViewGreenPad` | | 2 处 |
| Q07 | T7 | `Frog_WaterMonsterQueried` | | 3 槽按顺序 |
| Q08 | T7 | （`DogStatus=2` 门槛） | | 3 槽 3 卡 |
| Q09 | T1 | `E05_GrainSoakGet` | | 2 处（水面反光层） |
| Q10 | T2 寻找线索 | `E07_ViewNapSpot` | | 拨 2 束 + 2 确认 |
| Q11 | T1 | `E08_ViewBurnMark` | | 2 处 |
| Q12 | T2 | （无；接 Q12B） | | 拨 3 束巢草，前半 |
| Q12B | T3 | `E10_ViewWhiteStone` | | 续段（翻面双面 2/2） |
| Q13 | T7 | （`ChickStatus=3` 门槛） | | 2 槽 3 卡（一槽多卡） |
| Q14 | T1 | `E14_ViewCatDoor` | `TreeClueCount` | 2 处 |
| Q15 | T3 | `E15_ViewFoodBowl` | `TreeClueCount` | 2 处 |
| Q16 | T6 | `E16_ViewFur` | `TreeClueCount` | Step 模式（1 撮 2 步） |
| Q17 | T5 痕迹拓印 | `E28_ViewTreeScratch` | `TreeClueCount` | 3 段 ≥80% |
| Q18 | T3 | `E17_ViewEmptyBucket` | | 2 处 |
| Q19 | T4 线索拼合 | `E18_ViewBootprints` | | 6/6 + 选方向 |

（`JudgeMode`：多数 Discrete；Q03=Count；Q16=Step；Q17=Coverage。）

### 4.3 七个模板与对应 Board（`Assets/MiniGameSystem/Boards/`）

| 模板 | 文件 | 玩法要点（已实装口径） |
|---|---|---|
| T1 镜片调查 | `MagnifierBoard.cs` | 拖动放大镜（`SP_W01_magnifier` PNG 外框）盖住目标热区后，点镜片任意位置判定。**放大画面不是画出来的**：镜片内圈 176×176 用同一张 `BodyBackdrop` sprite 挂 `MagnifierGlass` shader 实时 2.4× 放大（每帧 `UpdateLensShader()` 写 `_LensCenter/_LensSize`）。右栏「已发现」显示 **56×56 半透明圆点图像**（文字留空），不是文字。 |
| T2 寻找线索 | `UncoverBoard.cs` | **无停放区、无吸附、无渐显**。被遮目标始终显示（被草束挡住而已）；围绕目标建不可见**判定框**（热区 + `GuardPadding=44`，并扩到覆盖初始压住它的草束，`BlockerCaptureRadius=340`）。每帧按草束矩形与判定框的真实重叠算剩余 blocker；全部移出后目标 `Button.interactable` 才为 true。草束松手就地留下。二级提示同时高亮剩余障碍（黄）与目标（蓝）。存档记每束草坐标。 |
| T3 翻转查验 | `RotateBoard.cs` | 「压扁 → 换图 → 展开」翻面；支持单物体 `Content.ObjectSpritePath` 与多物体 `FlipObjects`（`MiniGameFlipObject` / `FlipShape`）。背面统一铺不透明 `SP_BlankView` 占位（不再用半透明假透视），等用户交付第二视角图再换 `BackSpritePath`。翻面随时可翻回（自由），判定范围不因线索点改变。二级提示用箭头 `FlipArrow_W04`（渐显在未点/未翻的物体上）+ 高亮物体。 |
| T4 线索拼合 | `JigsawBoard.cs` | 6 块拼图从右栏「线索集」（2 列，宽 240）拖进主区 3×2 格子；6/6 后进入第二阶段方向选择卡。 |
| T5 痕迹拓印 | `RubbingBoard.cs` | 按住炭条在取样纸上涂，按**覆盖率**判定（每段 ≥80%，`Threshold=0.80`）；**笔刷半径 `BrushRadius=70`**（2026-12-11 由 28 提升 150%）。炭条光标 `W-03` 同尺寸 140×140。 |
| T6 证物分析 | `TweezerBoard.cs` | 镊子夹起物体（按住合拢/松开放下）；放入观察盘**松手后原地放大 1.9x**；**放在观察区哪个坐标就停在哪个坐标**（`handle.LocalPosition` 夹到盘内），不按索引排列、不归位。Q03 是 Count（3 根），Q16 是 Step（夹起+放盘两步）。 |
| T7 证词归位 | `TestimonyBoard.cs` | 无右栏（`HasRail=false`），三区：上方槽 + 下方卡片。卡片可拖出任何位置不裁切；放到错误槽 → 闪红后渐入**回到拖拽前的位置**（`ReturnHome`，不是留槽里）；槽有标准卡后不能再加卡；多卡时自适应间隙堆叠/平铺、鼠标悬浮置顶 + 随机微旋 + 投影；Debug 菜单可增减卡。槽底色半透明黑（空槽 #000@66% 等），框内文字白。 |

通用 UI 与布局：`MiniGameTheme`（配色/字体/排序常量：`CanvasSortingOrder=400`、`BackdropSortingOrder=-100`；7 个便签色低饱和暖灰黄绿吉卜力色卡）、`MiniGameUIKit`（组件工厂）、`MiniGameLayout`（1920×1080 坐标换算、右便签上宽下窄梯形区）。**所有可拖物都能移出主区/屏幕，不裁切。**

### 4.4 基类 `MiniGameBoard` 的坑（改子类前必读）

- `ShowHighlight(target, color, duration, margin)`：**每次调用新建一个 `TargetHighlight` 实例**（不再有单例 `_activeHighlight`）。历史上用单例导致「连调两次只亮最后一个」——T7 卡+槽、T4 块+格、T3 件+物、T2 障碍+目标都是这样坏的。**别改回单例。**
- `AddRailSlot(label, index, ...)`：右栏槽统一在这里建，**自动换行 + Ellipsis**（`enableWordWrapping=true`、`overflowMode = TextOverflowModes.Ellipsis`）。所有模板共用，别在单个 Board 里单独修。
- 高亮原语 `Primitives/TargetHighlight.cs`；其它原语同目录。
- 拖动：`BeginCarry` / `ReleaseCarry` / `OnCarryBegin` / `OnDrop(DropTarget, CarryHandle)` / `OnReject` / `OnPieceClick` / `HitTest` / `TryPickupPoint`（用 `ScreenToLocal` 不用 `Contains`，移出主区后仍能拾回）；`ReturnHome` / `ReturnHomeFade`；`RejectFlashDuration`。
- 右栏条目首次发现才渐显（`RevealRail`），T4/T7 的右栏元素是操作控件保持常显。
- 布局是 1920×1080 基准；区坐标、便签梯形范围见美术文档 §2 与 `MiniGameLayout`。

### 4.5 七模板子标题（逐字，**不可改字**）

来自《任务表单》第 3 项，`MiniGameRegistry.TitleOf()` 和文档里都是这个口径（`名称|玩法`）：

```
镜片调查|拖动放大镜点击调查可疑的地方
寻找线索|拨开障碍并找到真正的线索
翻转查验|翻转可疑物体并点击线索
线索拼合|完成线索拼图
痕迹拓印|拖动碳条把线索拓印出来
证物分析|镊取可疑证物拖动至右侧观察盘进行分析
证词归位|拖动卡片至对应区域完成推理
```

（注意：**每局**的题面/提示仍逐字取自 19 文档 `MiniGameScript`，不被模板子标题覆盖。）

### 4.6 调试菜单

- `Assets/MiniGameSystem/Debug/MiniGameDebugMenu.cs`：编辑器 Play 时自动出现在屏幕左侧（整个文件 `#if UNITY_EDITOR`），可折叠；**Q01–Q19 任意跳局** + T7 增减卡片。Canvas sortingOrder 900 永远最上层。
- 场景里按 **F7** 直接开 T7 样例局（`GameBootstrap`）；F8 是玩家调试倍速（别占）。

---

## 5. 其它系统（非小游戏，接手时可能碰到）

- **Unity-MCP 桥接（AI 读写编辑器的通道）**：工程装了 `com.ivanmurzak.unity.mcp` 1.14.1（OpenUPM）。本机 HTTP 端点 **`http://localhost:25764/mcp/p/b4933743`**（端口由项目路径确定性生成）。配置在 `UserSettings/AI-Game-Developer-Config.json`（必须 `connectionMode=Custom` 且 `keepServerRunning=true`）、`~/.workbuddy/mcp.json`、工程根 `.env`（已 gitignore）。服务由 Editor 打开时自启。
  - 连接器不可用时可用直连脚本 `工作区/tmp/unity_mcp_direct.py`（`tools` / `call <tool> '<json>'` / `call csharp-exec --file <cs>`；rql-query 参数是 `{"query":"console | where logType == \"Error\" | count"}`——**源名小写、不用 from**）。
  - 可用工具：`csharp-exec`、`tests-run`、`rql-query`、`rql-schema`、`rql-mutate`、`screenshot-isolated` 等 13 个。
- **全局音乐场**：`Assets/Scripts/Runtime/Audio/MusicZone.cs`（纯 Trigger 的 BoxCollider，无刚体，`Indoor`/`Underwater` 两型，可自由摆放缩放，Scene 视图画线框）+ `MusicZoneDirector.cs`（`RuntimeInitializeOnLoadMethod` 常驻，跨场景；室内 BGM 平滑到 2/3，水下挂低通 cutoff 700Hz / Q1.2，离开恢复 22000Hz；多区栈；**只改 `AudioSource.volume`，绝不写 `AudioListener.volume`**——全局音效设置是最终总闸）。
- **草地被玩家挤开**：`Assets/Scripts/Runtime/World/GrassInteractionDriver.cs` 每帧写全局 shader 参数（`_GrassPushCenter/_GrassPushDir/_GrassPushRadius=0.95/_GrassPushStrength=0.26/_GrassPushDirBias=0.2`）；`S_Grass.shader`（`ANGRYMESH/Stylized Pack/Grass` 路径上的实例共用）在顶点阶段按顶点色 R（根0尖1）做径向推力。草是 6 个 Terrain Tree Prototype（约 12090 实例，GPU Instancing），**不是** Detail。
- **对话管线**：`docs/DIALOGUE_PIPELINE.md`（树状 md → `doc_to_lua.py` → Editor 对话图 → 发布 `Assets/Data/DialogueData/*.lua` → 运行时）；角色对照 `docs/DIALOGUE_INDEX.md`；对白文本 `Assets/Localization/Source/dialogue_zh.txt` / `dialogue_en.txt`。
- **线性版（绵羊章对照版）**：`docs/线性版维护说明.md` / `docs/线性版试玩验收.md`，自定义案件流程 `Assets/Scripts/Runtime/Linear`、`ChapterRecaps` 等。
- **核心运行时**：`GameBootstrap`（`Assets/Scripts/Runtime/Core/`，Play 后自动生成玩家、F7 等）、`GameState`（全局状态变量 `GetBool/SetBool/GetInt/SetInt`）、`SaveService`（存档）。
- `IMPLEMENTATION.md` 是全局技术地图，先读它再碰非小游戏系统。

---

## 6. 自动化测试

- 位置：`Assets/Tests/PlayMode/`，asmdef `EggRescue.Tests.PlayMode`（只引用 Unity TestRunner + nunit，**用反射访问主程序集**，所以不直接引用 `Assembly-CSharp`）。
- 现有 9 个文件共 43 个用例：
  | 文件 | 用例数 | 覆盖 |
  |---|---|---|
  | `M3ContentTests.cs` | 6 | 19 局 + Q12B 内容数据齐全/关键字段 |
  | `M3RuntimeSmokeTests.cs` | 2 | 打开/关闭冒烟 |
  | `M19DetailsTests.cs` | 4 | 19 文档细节 |
  | `TaskFormFixTests.cs` | 4 | 第一批任务表单修复 |
  | `TaskForm2FixTests.cs` | 8 | 第二批任务表单修复 |
  | `TaskForm3FixTests.cs` | 7 | 第三批表单修复（双高亮/换行/子标题/T6原地/T2判定框/T1 shader+图像/T5 70px） |
  | `T7StackAndDropTests.cs` | 6 | T7 堆叠/浮动/拖出 |
  | `T7RejectReturnTests.cs` | 1 | T7 错误卡回位 |
  | `WorldSystemsTests.cs` | 5 | 音乐场/草地参数 |
- 跑法：编辑器 Test Runner（PlayMode）或 §1 的 batchmode 命令。最近一次结果 **43/43 通过**（2026-12-22 batchmode 全量复验，耗时约 30s）。
- **写测试的坑**（都踩过）：
  - 每个 UnityTest 开头先关掉上一个残留 Board（`CloseBoard(host)` + 清存档），再开目标局。
  - 关闭是异步的：TearDown 多等 2 帧（偶发 CanvasGroup MissingReference）。
  - TMP 的 `TextOverflowModes` 在本版本里 `Ellipsis = 1`（`Masking = 2`），别写成 2。
  - 反射取 `TargetView.RailIcon` 拿到的是 `RectTransform`，要 `.gameObject`；`Label` 是子节点，要 `GetComponentsInChildren`。
  - T2 判定框很宽：测「全部移出后可点」时障碍坐标要放到框外（例如 Q10 用 `(60 + i*110, -70)`）。
  - 测 T6 不要依赖「抓鼠标」路径，直接反射调 `OnCarryBegin/OnDrop` 更稳。
  - 草地参数别断言等于玩家实时坐标（测试间会漂移），断言等于 driver 的 `PushCenter`。
  - **`WaitForEndOfFrame` 在 batchmode `-runTests` 下不恢复**：测试会挂到 180 秒超时（12-22 踩坑，`WorldSystemsTests` 两处已改成 `yield return null`）。等一帧用 `yield return null`，等时长用 `WaitForSeconds` / `WaitForSecondsRealtime`。
  - **测试场景会自动启动 `GameBootstrap`**（`RuntimeInitializeOnLoadMethod` 无差别 AutoBoot，生成玩家/音频/系统）。所以：① `BackgroundMusic.CurrentSource` 是存在的；② 玩家会出生在原点附近并下坠——测试里新建的 `MusicZone`/带 Trigger 的物体**别放原点**（已挪到 `(0,500,0)`），否则玩家掉出触发盒会触发 `OnTriggerExit` 把音量渐回，断言截到过渡中间值（12-22 踩坑：室内音量断言得到 0.6958 而非 0.6667）。

---

## 7. 用户硬规则（**必读，违反会被骂**）

这些都是用户反复强调、明确否定的做法，不是建议：

1. **不要私自关闭用户的编辑器。** 用户在编辑器中工作时不要关/杀它。
2. **不要擅自 commit / push 和做「收尾清理」。** 只有用户明确说「拉一版 / 提交 / 今日任务完成」才做（本次 12-22 是用户明确要求「先拉一版 git」才提交推送）。收尾清理的规则：只在用户说「今日任务完成」后做，且只清过程噪音、保留产物/证据，一次性脚本归档到 `_archive/` 不是直接删。
3. **做完先自检、再交审核。** 用真实验证（编辑器/MCP/自动化测试/截图）确认，不要只写代码就说完成。「任何小游戏打开后……」这种体验类改动要实机确认。
4. **原型素材规则**：做任何任务原型时**优先从美术文档查对应素材编号与规格**；文档里没有 → **用最简单的形状替代**（单个矩形/椭圆+中性色）；**禁止程序自己发挥**（自创配色、拼叶片、多层堆叠、花式旋转都不行）。文档里确实缺美术需求 → **补进美术文档**（新增编号+规格表+反查表+升版本），不能默默画了就算。
5. **除了可交互目标，其他都是底图的工作。** 程序不建非交互背景对象、美术不单列这些素材编号。
6. **文档迭代规范**：直接删旧结论、只留最终正确版本，**禁止写「本节作废」「⚠️ 已被 X 推翻」这种标记**。改完文档要重建 docx 并自检（见 §9）。
7. **文案口径**：19 文档的题面/提示「不压缩、直接读文本照搬，标点保持原样」；7 个模板子标题要与《任务表单》逐字一致（§4.5）。
8. **音乐场与草地交互的验收用户说过先搁置**——功能已完成、测试已过，但不要自作主张去改/交付验收，等用户发话。
9. 用户要求遇到新一轮技术坑时沉淀为 Skill（都在 `~/.workbuddy/skills/`）。

---

## 8. 当前进度、未完成与已知问题

### 已完成
- 19 局全部接入交互点（12 环境点 + 6 证词局），7 模板全部实装；M1–M4 完成。
- 三批《任务表单.docx》逐项修复并自检，最近一批（2026-12-11）：
  1) 双高亮（T7 卡+槽、T4/T3/T2 同类）；2) 已发现槽自动换行；3) 七模板子标题逐字统一；4) T6 原地放下；5) T2 去停放区改判定框；6) T1 镜片 shader；7) T1 已发现图像化；8) T5 笔刷 +150%。
- 全局音乐场、草地交互（已实现 + 5 个测试）。
- 技术文档 v2.23、美术文档 v1.7。

### 待用户决定 / 未做（**不要擅自改**）
- **音乐场 & 草地交互验收**：用户明确「先搁置」。
- **`docs/小游戏实机-19文档查漏补缺表单.md` 的 A–F 待议**（等用户拍板）：
  - A: Q13 `SlotCount=3` 与 2 个实际槽的字段冗余（无功能影响）。
  - B: T7 部分卡面图标语义偏差（T7-10/11/12 抽象符号、T7-05 青蛙细节），等美术概念图。
  - C: Q02 木炭 sprite 偏细（观感），需要更粗的碳条图。
  - D: T3 第二视角目前是不透明占位 `SP_BlankView`，等用户给每件素材第二视角图后接 `BackSpritePath`（可能需新增字段）。
  - E: Q08 的 E04/D07 同批入册属剧情层职责，小游戏层未核验。
  - F: T7 满幅场景底图影响卡片可读性（暂时按用户要求原样保留）。

### 已知限制 / 小坑
- 美术文档里还有若干「待新出」素材：按清点表当前**待新出 72 张**（美术文档 §12.1），美术侧尚未全部交付正式图；当前实机用的是已投入的 ComfyUI 生成/概念图版本。
- T1/T2/T3/T4/T5/T6/T7 的二级提示有 `TargetHighlight` 光照圈原语，颜色 `MiniGameTheme.Yellow/Blue`。
- `Packages/manifest.json` 里 codely 插件包已移除（§2），别误重新加回来除非 `.codely-cli` 真存在。
- 工程里同时存在多套历史文档（`docs/MiniGameSystem-设计案-v1.md` 是草稿已被 v2 取代，MD 头部有说明）；以 docx 为准。
- 12-15~12-21 那条线的改动（FarmCraft 模型、ChapterRecaps 等）与 MiniGame 无关，但改了主场景 `Mechanics_Code.unity`——改动小游戏相关场景对象前留意别跟新场景结构冲突。

---

## 9. 文档怎么改/怎么重建

两份 docx 都由 python 脚本从源生成，**不要直接改 docx**，要改源再重建：

```bash
cd <工程>/docs/_docx_assets
python build_doc.py        # → ../MiniGameSystem-技术文档-T1至T7.docx
python build_art_doc.py    # → ../MiniGame美术需求文档-资源清单与复用筛查.docx
```

- 技术文档源：`content_a.py`（封面/目录/总览/§1–5）、`content_b.py`（§6–12、§20 修订等）、`build_doc.py`（标题版本号）。
- 美术文档源：`art_content_a.py`、`art_content_b.py`、`art_kit.py`、`build_art_doc.py`。
- 改完每次都要：**升版本号 + 在附录「版本修订」表加一条**（`content_b.py` / `art_content_b.py` 末尾），然后重新跑脚本、用 python-docx 抽查文本确认新口径进了成品（`python -c "import docx; ..."`）。
- **唯一权威的玩法原文**是 `MissingEggDoc-main/docs/19-关键线索调查解谜.md`；技术/美术文档里与它冲突的地方以 19 文档为准并修文档。

---

## 10. 接手第一步建议

1. 读 §0、§7；然后打开 `docs/小游戏实机-19文档查漏补缺表单.md` 和 19 文档。
2. 双击 `OpenEditor.bat`，确认进 Play 无 Console 编译错误。
3. 用 Test Runner 或 §1 的 batchmode 命令跑一遍 PlayMode 测试（预期 43/43）。
4. 进入 `Mechanics_Code` 场景 Play：左侧应出现 Debug 菜单，可用 Q01–Q19 跳局逐局抽检实机效果；F7 直接开 T7。
5. 读 `git log -10` 与 `.workbuddy/memory/2026-12-*.md` 了解最近决策（尤其 12-09/10/11 三天）。
6. 等用户派下一批任务；或从 §8 的「待用户决定」里挑已放行的做。

---

*有任何信息缺失或不准确的地方，先以代码和实机为准，并把本文档更新过来。*
