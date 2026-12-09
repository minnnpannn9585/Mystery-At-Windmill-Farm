using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EggRescue.Tests.PlayMode
{
    /// <summary>
    /// 任务表单（第二批，2026-12-09）逐项修复的回归闸：
    ///   · 第 1(1) 项：DialogueManager 有 SetPresentationHidden（只藏表现、不动 gate 状态）。
    ///   · 第 3 项：T6 目标可配 SpritePath，Q03/Q16 挂了绒毛/兽毛贴图，放入观察区后放大到 1.9x。
    ///   · 第 4 项：T7 六局底图资源仍在（低多边形重做后路径不变）。
    ///   · 第 6 项：放大镜覆盖判定——镜片圆与目标热区重叠即算命中（不是镜心精对）。
    ///   · 第 7 项：编辑器调试菜单提供 Q1–Q19 跳局入口。
    ///   · 后续反馈：进局背景改为与对话系统同口径的纯半透明 UI，不再抓帧/模糊。
    ///   · 后续反馈：调试菜单第一列按钮必须完整落在屏幕内。
    /// </summary>
    public class TaskForm2FixTests
    {
        const BindingFlags Inst = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const BindingFlags Stat = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        static readonly string[] T7Ids = { "Q01", "Q04", "Q05", "Q07", "Q08", "Q13" };

        [Test]
        public void Dialogue_HasHidePresentationApi()
        {
            var t = Type.GetType("EggRescue.DialogueManager, Assembly-CSharp");
            Assert.IsNotNull(t, "DialogueManager 未找到");
            Assert.IsNotNull(t.GetMethod("SetPresentationHidden", Inst),
                "缺少只藏表现的接口——开局关对话会误伤 gate 状态");
        }

        [Test]
        public void Tweezer_Targets_HaveSprites()
        {
            var t = Type.GetType("EggRescue.MiniGame.MiniGameContents, Assembly-CSharp");
            var forMethod = t.GetMethod("For", Stat, null, new[] { typeof(string) }, null);
            var spriteField = Type.GetType("EggRescue.MiniGame.MiniGameTarget, Assembly-CSharp")
                .GetField("SpritePath", Inst);
            Assert.IsNotNull(spriteField, "MiniGameTarget 缺少 SpritePath 字段");

            var q3 = forMethod.Invoke(null, new object[] { "Q03" });
            var q16 = forMethod.Invoke(null, new object[] { "Q16" });
            foreach (var c in new[] { q3, q16 })
            {
                var targets = (Array)c.GetType().GetField("Targets", Inst).GetValue(c);
                foreach (var target in targets)
                {
                    var path = (string)spriteField.GetValue(target);
                    Assert.IsFalse(string.IsNullOrEmpty(path), "T6 目标缺贴图：夹起无法放大辨认轮廓");
                    Assert.IsNotNull(Resources.Load<Sprite>(path), "贴图无法加载：" + path);
                }
            }
        }

        [Test]
        public void DebugMenu_HasAllCaseIds()
        {
#if UNITY_EDITOR
            var t = Type.GetType("EggRescue.MiniGame.EditorTools.MiniGameDebugMenu, Assembly-CSharp-Editor");
            if (t == null) t = Type.GetType("EggRescue.MiniGame.EditorTools.MiniGameDebugMenu, Assembly-CSharp");
            Assert.IsNotNull(t, "调试菜单未找到");
            var f = t.GetField("CaseIds", Stat);
            Assert.IsNotNull(f, "调试菜单缺少跳局清单");
            var ids = (string[])f.GetValue(null);
            Assert.AreEqual(19, ids.Length, "Q1–Q19 跳局入口不全");
            for (var i = 0; i < 19; i++)
                Assert.AreEqual("Q" + (i + 1).ToString("00"), ids[i]);
#endif
        }

        [UnityTest]
        public IEnumerator Backdrop_IsPlainDimOverlay()
        {
            var host = Type.GetType("EggRescue.MiniGame.MiniGameHost, Assembly-CSharp");
            var open = host.GetMethod("Open", Stat, null, new[] { typeof(string), typeof(Action) }, null);
            var close = host.GetMethod("Close", Stat, null, Type.EmptyTypes, null);
            var isOpenProp = host.GetProperty("IsOpen", Stat);
            close.Invoke(null, null);
            yield return null; yield return null;

            Assert.IsTrue((bool)open.Invoke(null, new object[] { "Q09", null }), "Q09 打开失败");
            yield return null; yield return null;

            var backdrop = GameObject.Find("MiniGameBackdrop");
            Assert.IsNotNull(backdrop, "压暗层未创建");
            Assert.AreEqual(0, backdrop.GetComponentsInChildren<RawImage>(true).Length,
                "背景层不应再抓帧/模糊——与对话系统同口径，只叠 UI");

            var images = backdrop.GetComponentsInChildren<Image>(true);
            Assert.AreEqual(1, images.Length, "压暗层应只有一张 Dim");
            Assert.AreEqual(0.20f, images[0].color.a, 0.001f, "压暗仍按 20% 口径");
            Assert.Less(backdrop.GetComponent<Canvas>().sortingOrder, 0,
                "压暗层必须排在场景之上、全部 UI 之下");

            close.Invoke(null, null);
            var w = 0f;
            while ((bool)isOpenProp.GetValue(null, null) && w < 3f)
            {
                w += 0.05f;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            yield return null; yield return null;
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator DebugMenu_FirstColumn_OnScreen()
        {
            var t = Type.GetType("EggRescue.MiniGame.EditorTools.MiniGameDebugMenu, Assembly-CSharp-Editor");
            if (t == null) t = Type.GetType("EggRescue.MiniGame.EditorTools.MiniGameDebugMenu, Assembly-CSharp");
            Assert.IsNotNull(t, "调试菜单未找到");

            var go = new GameObject("DebugMenuLayoutProbe", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var comp = go.AddComponent(t);
            t.GetMethod("Build", Inst).Invoke(comp, null);
            yield return null; yield return null;

            var first = go.transform.Find("Panel/Body/Jump_Q01");
            Assert.IsNotNull(first, "Q01 跳局按钮未找到");
            var rt = (RectTransform)first;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var minX = float.MaxValue;
            var maxX = float.MinValue;
            foreach (var c in corners)
            {
                var sx = RectTransformUtility.WorldToScreenPoint(null, c).x;
                minX = Mathf.Min(minX, sx);
                maxX = Mathf.Max(maxX, sx);
            }
            Assert.GreaterOrEqual(minX, 0f, "调试菜单第一列跑出屏幕左侧");
            Assert.LessOrEqual(maxX, Screen.width, "调试菜单按钮跑出屏幕右侧");
            UnityEngine.Object.Destroy(go);
        }
#endif

        [UnityTest]
        public IEnumerator T7_Slot_IsDarkTranslucent_WithWhiteText()
        {
            var host = Type.GetType("EggRescue.MiniGame.MiniGameHost, Assembly-CSharp");
            var open = host.GetMethod("Open", Stat, null, new[] { typeof(string), typeof(Action) }, null);
            var close = host.GetMethod("Close", Stat, null, Type.EmptyTypes, null);
            var isOpenProp = host.GetProperty("IsOpen", Stat);
            close.Invoke(null, null);
            yield return null; yield return null;

            Assert.IsTrue((bool)open.Invoke(null, new object[] { "Q08", null }), "Q08 打开失败");
            yield return null; yield return null;

            var bt = Type.GetType("EggRescue.MiniGame.Boards.TestimonyBoard, Assembly-CSharp");
            var board = UnityEngine.Object.FindObjectOfType(bt) as Component;
            Assert.IsNotNull(board, "T7 板未找到");
            var slots = (System.Collections.IList)bt.GetField("_slots", Inst).GetValue(board);
            Assert.Greater(slots.Count, 0, "T7 没有槽位");
            var slot = slots[0];
            var rect = (RectTransform)slot.GetType().GetField("Rect", Inst).GetValue(slot);
            var graphic = rect.GetComponent<Graphic>();
            Assert.IsNotNull(graphic, "槽位缺少 Graphic");
            Assert.GreaterOrEqual(graphic.color.a, 0.6f, "待放置框不够黑，白字读不清");
            Assert.LessOrEqual(graphic.color.r, 0.05f, "待放置框不是黑底");
            var name = slot.GetType().GetField("Name", Inst).GetValue(slot);
            Assert.IsNotNull(name, "槽位文字未找到");
            var nameColor = (Color)name.GetType().GetProperty("color", Inst).GetValue(name, null);
            Assert.AreEqual(Color.white, nameColor, "黑底框内文字应为纯白");

            close.Invoke(null, null);
            var w = 0f;
            while ((bool)isOpenProp.GetValue(null, null) && w < 3f)
            {
                w += 0.05f;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator Tweezer_Enlarge_OnlyAfterDrop()
        {
            var host = Type.GetType("EggRescue.MiniGame.MiniGameHost, Assembly-CSharp");
            var open = host.GetMethod("Open", Stat, null, new[] { typeof(string), typeof(Action) }, null);
            var close = host.GetMethod("Close", Stat, null, Type.EmptyTypes, null);
            var isOpenProp = host.GetProperty("IsOpen", Stat);
            close.Invoke(null, null);
            yield return null; yield return null;

            Assert.IsTrue((bool)open.Invoke(null, new object[] { "Q03", null }), "Q03 打开失败");
            yield return null; yield return null;

            var bt = Type.GetType("EggRescue.MiniGame.Boards.TweezerBoard, Assembly-CSharp");
            var board = UnityEngine.Object.FindObjectOfType(bt) as Component;
            Assert.IsNotNull(board, "镊取板未找到");
            var items = (System.Collections.IList)bt.GetField("_items", Inst).GetValue(board);
            var item = items[0];
            var rect = (RectTransform)item.GetType().GetField("Rect", Inst).GetValue(item);
            var piece = item.GetType().GetField("Piece", Inst).GetValue(item);
            var handle = piece.GetType().GetField("Handle", Inst).GetValue(piece);
            var targets = (System.Collections.IList)bt.BaseType.GetField("Targets", Inst).GetValue(board);
            Assert.Greater(targets.Count, 0, "观察盘未找到");

            // 直接调用模板钩子，绕开 TickPointer 的自动松手（测试里没有真实按住鼠标）
            bt.GetMethod("OnCarryBegin", Inst).Invoke(board, new object[] { rect.anchoredPosition });
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.Less(rect.localScale.x, 1.1f, "夹起时不应放大");

            var dropped = (bool)bt.GetMethod("OnDrop", Inst).Invoke(board, new object[] { targets[0], handle });
            Assert.IsTrue(dropped, "放入观察盘失败");
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual(1.9f, rect.localScale.x, 0.05f, "松手放入后才应放大到 1.9x");

            close.Invoke(null, null);
            var w = 0f;
            while ((bool)isOpenProp.GetValue(null, null) && w < 3f)
            {
                w += 0.05f;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator Magnifier_Coverage_NotPinpoint()
        {
            var host = Type.GetType("EggRescue.MiniGame.MiniGameHost, Assembly-CSharp");
            var open = host.GetMethod("Open", Stat, null, new[] { typeof(string), typeof(Action) }, null);
            var close = host.GetMethod("Close", Stat, null, Type.EmptyTypes, null);
            close.Invoke(null, null);
            yield return null; yield return null;
            var ok = (bool)open.Invoke(null, new object[] { "Q06", null });
            Assert.IsTrue(ok, "Q06 打开失败");
            yield return null;

            var boardType = Type.GetType("EggRescue.MiniGame.Boards.MagnifierBoard, Assembly-CSharp");
            var board = UnityEngine.Object.FindObjectOfType(boardType) as Component;
            Assert.IsNotNull(board, "放大镜板未找到");
            var ty = board.GetType();
            var investigate = ty.GetMethod("Investigate", Inst);
            var judgeF = ty.BaseType.GetField("Judge", Inst);
            var judge = judgeF.GetValue(board);
            var doneProp = judge.GetType().GetProperty("Done", Inst);
            Assert.IsNotNull(doneProp, "JudgeStep.Done 属性未找到");
            var before = (int)doneProp.GetValue(judge, null);

            // 镜心距目标中心 150px：旧判定 Radius=82 会失败，新判定 120+82=202 应成功
            investigate.Invoke(board, new object[] { new Vector2(438f + 150f, -288f) });
            var after = (int)doneProp.GetValue(judge, null);
            Assert.AreEqual(before + 1, after, "镜片覆盖到目标却没有判定成功");
            close.Invoke(null, null);
            // Close 走异步 FadeOut -> FinishTeardown 才销毁 CanvasGroup。
            // 只等一帧会让残留协程在下一个测试的 SetUp 窗口销毁 CanvasGroup，
            // 触发 LogAssert 的 MissingReferenceException（全套跑才复现）。
            var isOpenProp = host.GetProperty("IsOpen", Stat);
            var w = 0f;
            while ((bool)isOpenProp.GetValue(null, null) && w < 3f)
            {
                w += 0.05f;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            yield return null;
            yield return null;
        }
    }
}
