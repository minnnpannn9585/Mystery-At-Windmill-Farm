# 章末回顾 · 剪纸手帐

## 直接试玩

双击 `Scenes` 下任一场景，按 Play。在画面里点击闪光旁的物件，或直接点星光。每次只需一下。动画会在下一条线索处等你，停留一会儿会有小手指向物件。单独运行时，结束后可以点右上角的手帐再看一遍。

分章依据为 `scripts/dialogue_workbook.py` 中的 `CHAPTERS`。内容依据为 `Assets/Resources/GameData/linear_case.json` 的主线记录。下表的时长不含等候点击的时间。最后一列供以后接入使用，当前没有自动触发。

| 章节 | 场景 | 依次点击 | 动画时长 | 建议播放时机 |
| --- | --- | --- | ---: | --- |
| 鸡舍里有水怪 | [Recap01_Coop](Scenes/Recap01_Coop.unity) | 爱心蛋、涂鸦、蛙、大黄 | 18.50 秒 | `roofLook` 的最后一句结束 |
| 乌鸦的宝贝 | [Recap02_Crow](Scenes/Recap02_Crow.unity) | 谷物水、梯子、白石、真蛋 | 18.44 秒 | `chicksConfess` 招供结束 |
| 白粉坑里的蹄印 | [Recap03_Feathers](Scenes/Recap03_Feathers.unity) | 灰羽、蹄印、泥白羽、声纹 | 21.88 秒 | `bridgeStep` 桥头停顿释放后 |
| 红顶屋的房客 | [Recap04_RedRoof](Scenes/Recap04_RedRoof.unity) | 树根爪痕、空桶、绿边、黄灯 | 23.86 秒 | `comicDone` 十格漫画和离屋对白结束 |
| 尾声 · 回鸡舍看看 | [Recap05_Home](Scenes/Recap05_Home.unity) | 小脚印、戴蛋壳帽的小鸡 | 13.86 秒 | `caseClosed` 淑芬道谢后 |

第三章把绵棉听见的方向与大黄辨出的气味分开。第四章压缩了可以交换顺序的两件委托，用一条固定的回顾线串起空桶和布鱼。小鸡回窝留在尾声，蜗牛的可选证词留给回访。回顾不读写存档、物证、任务或奖励。

## 接入游戏

主场景、启动菜单、漫画流程和打包场景列表保持原样。目录外的 `GameBootstrap.AutoBoot` 增加了本场景目录的判断，单独按 Play 时跳过农场玩家与 HUD 的创建。文件夹改名时要同步调整这一判断和 `RecapScenes.Folder`。

在常驻的主流程协程里可调用 `yield return RecapScenes.Play(RecapChapter.Coop);`。枚举按表格顺序为 `Coop`、`Crow`、`Feathers`、`RedRoof`、`Home`。入口以 Additive 方式加载，保留当前活动场景，等最后一帧停留结束才卸载回顾并返回。一次播放一段，宿主协程应持续到卸载结束。

- 编辑器可以直接按路径测试。发布前，在所用的 Build Settings / Build Profile 中勾选以上五个场景。默认工程的打包列表尚未加入这五项。
- 由宿主管理主角、镜头和快捷键的输入锁。若已处于主流程的对话、过桥或手帐锁中，请沿用原来的锁，等卸载完毕后再释放。播放器支持 `Time.timeScale == 0`，自身不更改全局时间或暂停状态。
- 独立的演出画布盖住原 UI，使用原项目的鼠标和触摸输入。按下时只检测当前热区、星光和提示手。无需额外 EventSystem。加载到已有相机和监听器的场景时停用预览相机和监听器。
- 如需自己管理加载，可以通过 `RecapScenes.PathFor` 取得路径，从新场景的根节点取 `ChapterRecap`，监听 `Finished` 或 Inspector 里的 `onFinished`。每次完整播放触发一次。自行加载时由调用方卸载。独立预览的回放入口只在单场景运行时显示。

下例供主流程已空闲、尚无输入锁时使用，沿用当前项目桥头手帐的输入锁。示例不包含任务推进逻辑。

```csharp
using System.Collections;
using EggRescue;
using EggRescue.Recaps;

IEnumerator ShowRecap(RecapChapter chapter)
{
    if (RecapScenes.IsPlaying || GameEvents.InputLocked) yield break;
    GameEvents.RaiseNotebookOpened();
    try
    {
        yield return RecapScenes.Play(chapter);
    }
    finally
    {
        GameEvents.RaiseNotebookClosed();
    }
}
```

## 剪纸版的层级与节奏

进入任一场景，展开 **分镜** 下的 **手帐 · 纸页**。最外层有底纸、前景植物和章名。沿 `叠画 · 让出一页 / 照片叠层 / 主照片 · 起落 / 沿纸边裁切 / 镜头 / 画面` 展开，可以找到每个编号镜头。名称以 **插镜** 开头的节点独立于主照片，主照片后退时，表情或证物特写会从侧面滑进来。

| 镜头 | 适合检查的动作 | 片段内时间 |
| --- | --- | --- |
| 鸡舍 | 蛋向下压，草窝回弹，淑芬流泪的圆形特写滑进来 | 0.72–3.16 秒 |
| 乌鸦 | 白石翻面，玻璃珠依次跳起，另一张相片带出真蛋作对照 | 6.66–10.34 秒 |
| 蹄印 | 绵棉回忆起脚步声，靴印和三张“咚”字从近到远排开 | 15.32–17.24 秒 |
| 红屋 | 圆窗绕铰链打开，镜头穿过窗框，露出室内的灯和软垫 | 15.04–17.76 秒 |
| 回窝 | 小鸡跳进淑芬怀里，合影落到手帐上，最后盖章 | 5.84–13.86 秒 |

时间以动画片段为准，不含玩家停留的时间。线索下的 `纸铰链` 控制按下和弹起，子物件 `剪片` 控制悬停。点中后在输入帧内前进 0.025 秒，接着播放这一段的压缩、抬起和回落。草窝、荷叶、树叶等图层各有延迟。最后一帧的回放手帐只在单独试玩时显示。

## 调整画面

1. **检查线索。** 选中场景里以章节命名的根节点，点 Inspector 顶部的快捷入口选中分镜或某个点击区域。`Clues` 的 `time` 是该段等待点击的起点，`area` 的 RectTransform 决定热区，`glint` 是星光相对热区中心的画布偏移。画幅为 1920 × 1080，其他比例完整保留画面并留边。
2. **改动作。** 选中分镜后在 Animation 窗口拖动时间轴。场景中保留完整图层，位移、旋转、缩放、透明度、遮罩尺寸及换图保存在同名 `.anim`。控制器供编辑器预览，运行时由 Playables 逐段播放。改名或更换父级时要更新曲线路径。两个重叠的换姿剪片需要对齐退场和登场帧。
3. **改等待时的动作。** `RecapIdle` 的 `period` 和 `phase` 控制周期和相位，`drift`、`tilt`、`breath` 和 `spin` 控制位移、摆角、伸缩和连续旋转。将 `clue` 指向本章的热区，可让剪片在轮到它时轻轻抬起，悬停时幅度加大。脚印等多个剪片可以指向同一个热区。同一属性的主动作和等待动作分在父子两层。
4. **改纸片和文字。** [剪纸图集与提示词](Art/Paper/Sources.md) 列出全部切片。保留 PNG 和配套 `.meta` 一起移动。`RecapPaperShadow` 跟随图片轮廓绘制纸边和投影。标有“裁切”“圆形开窗”“剪开的圆孔”的 Image 是隐藏的模板，颜色透明度刻意调低，避免撕纸边缘的残留像素漏出。成句的字幕在 `RecapLine` 上，跟随 `GameLocale` 使用中英文和项目的 MiSans-Bold 字体。`settle` 从 0 变为 1 时文字依次回弹。章名和拟声字按单张纸排布。
5. **改声音。** `Sounds` 按时间升序排列，`click` 在按下时播放。用项目的短音效配合纸张落下、脚步和翻页，背景音乐由宿主管理。[项目素材与声音来源](Art/Sources.md) 保留首版原画和音频的出处。
6. **复核。** 非运行状态下使用 `Tools / 章节回顾 / 检查场景和动画引用`，检查换图帧、同名绑定路径、等待动作与关键帧冲突、点击时间、音效和双语文案。命令行入口为 `-executeMethod EggRescue.Recaps.RecapChecks.Run -quit`。
