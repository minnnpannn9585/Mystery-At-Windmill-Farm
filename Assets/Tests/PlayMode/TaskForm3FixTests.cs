using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EggRescue.Tests.PlayMode
{
    /// <summary>
    /// 任务表单（第三批，2026-12-11）逐项修复的回归闸。
    /// 全反射访问主程序集，不引用 Assembly-CSharp 类型。
    /// </summary>
    public class TaskForm3FixTests
    {
        const BindingFlags Inst = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const BindingFlags Stat = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        static Type T(string full) { return Type.GetType(full + ", Assembly-CSharp"); }

        static MethodInfo OpenMethod(Type host)
        {
            return host.GetMethod("Open", Stat, null, new[] { typeof(string), typeof(Action) }, null);
        }

        static IEnumerator CloseBoard(Type host)
        {
            var close = host.GetMethod("Close", Stat);
            if (close != null) close.Invoke(null, null);
            var isOpen = host.GetProperty("IsOpen", Stat);
            var w = 0f;
            while (isOpen != null && (bool)isOpen.GetValue(null, null) && w < 3f)
            {
                w += 0.05f;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            yield return null;
            yield return null;
        }

        static void ClearSave(string id)
        {
            var save = T("EggRescue.MiniGame.MiniGameSave");
            save.GetMethod("Clear", Stat).Invoke(null, new object[] { id });
        }

        static Component FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t.GetComponent<Component>();
            return null;
        }

        [Test]
        public void Subtitles_MatchTaskFormVerbatim()
        {
            var reg = T("EggRescue.MiniGame.MiniGameRegistry");
            var titleOf = reg.GetMethod("TitleOf", Stat);
            var en = T("EggRescue.MiniGame.MiniGameTemplate");
            var expected = new Dictionary<string, string>
            {
                { "Testimony", "证词归位|拖动卡片至对应区域完成推理" },
                { "Magnifier", "镜片调查|拖动放大镜点击调查可疑的地方" },
                { "Rotate", "翻转查验|翻转可疑物体并点击线索" },
                { "Tweezer", "证物分析|镊取可疑证物拖动至右侧观察盘进行分析" },
                { "Uncover", "寻找线索|拨开障碍并找到真正的线索" },
                { "Rubbing", "痕迹拓印|拖动碳条把线索拓印出来" },
                { "Jigsaw", "线索拼合|完成线索拼图" },
            };
            foreach (var kv in expected)
            {
                var value = Enum.Parse(en, kv.Key);
                Assert.AreEqual(kv.Value, (string)titleOf.Invoke(null, new object[] { value }),
                    "子标题不符：" + kv.Key);
            }
        }

        [Test]
        public void Rubbing_BrushRadius_IncreasedBy150Percent()
        {
            var bt = T("EggRescue.MiniGame.Boards.RubbingBoard");
            var f = bt.GetField("BrushRadius", Stat);
            Assert.IsNotNull(f, "BrushRadius 常量未找到");
            Assert.AreEqual(70f, (float)f.GetValue(null), 0.01f,
                "拓印笔刷应为 28×(1+150%)=70");
        }

        [UnityTest]
        public IEnumerator T7_SecondHint_HighlightsCardAndSlotTogether()
        {
            var host = T("EggRescue.MiniGame.MiniGameHost");
            yield return CloseBoard(host);
            ClearSave("Q01");
            var open = OpenMethod(host);
            Assert.IsTrue((bool)open.Invoke(null, new object[] { "Q01", null }), "Q01 打开失败");
            yield return null; yield return null;

            var bt = T("EggRescue.MiniGame.Boards.TestimonyBoard");
            var board = UnityEngine.Object.FindObjectOfType(bt) as Component;
            Assert.IsNotNull(board, "T7 板未找到");
            var baseT = bt.BaseType;
            baseT.GetMethod("ApplyHint", Inst).Invoke(board, new object[] { 2, "" });

            var list = (IList)baseT.GetField("_highlights", Inst).GetValue(board);
            Assert.GreaterOrEqual(list.Count, 2, "卡片+槽位应各有一个独立高亮实例");
            var parents = new HashSet<Transform>();
            var active = 0;
            foreach (var h in list)
            {
                var c = h as Component;
                if (c == null || !c.gameObject.activeSelf) continue;
                active++;
                parents.Add(c.transform.parent);
            }
            Assert.GreaterOrEqual(active, 2, "同时可见的高亮不足两个");
            Assert.GreaterOrEqual(parents.Count, 2, "两个高亮仍挂在同一目标下——会互相顶掉");

            yield return CloseBoard(host);
        }

        [UnityTest]
        public IEnumerator RailLabels_WrapInsteadOfOverflow()
        {
            var host = T("EggRescue.MiniGame.MiniGameHost");
            yield return CloseBoard(host);
            ClearSave("Q02");
            var open = OpenMethod(host);
            Assert.IsTrue((bool)open.Invoke(null, new object[] { "Q02", null }), "Q02 打开失败");
            yield return null; yield return null;

            var bt = T("EggRescue.MiniGame.Boards.RotateBoard");
            var board = UnityEngine.Object.FindObjectOfType(bt) as Component;
            Assert.IsNotNull(board, "T3 板未找到");
            var rail = (RectTransform)bt.BaseType.GetField("RailSlots", Inst).GetValue(board);
            Assert.IsNotNull(rail, "右栏槽容器未找到");
            var tmp = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
            var wrapProp = tmp.GetProperty("enableWordWrapping");
            var overflowProp = tmp.GetProperty("overflowMode");
            var checkedCount = 0;
            foreach (Transform slot in rail)
            {
                var labels = slot.GetComponentsInChildren(tmp, true);
                if (labels.Length == 0) continue;
                var label = labels[0];
                checkedCount++;
                Assert.IsTrue((bool)wrapProp.GetValue(label, null), "已发现控件未开启自动换行");
                Assert.AreEqual(1, (int)overflowProp.GetValue(label, null),
                    "超长文案应以省略号兜底，避免出格");
            }
            Assert.Greater(checkedCount, 0, "右栏没有可检查的已发现控件");

            yield return CloseBoard(host);
        }

        [UnityTest]
        public IEnumerator Tweezer_Drop_KeepsReleasePoint()
        {
            var host = T("EggRescue.MiniGame.MiniGameHost");
            yield return CloseBoard(host);
            ClearSave("Q03");
            var open = OpenMethod(host);
            Assert.IsTrue((bool)open.Invoke(null, new object[] { "Q03", null }), "Q03 打开失败");
            yield return null; yield return null;

            var bt = T("EggRescue.MiniGame.Boards.TweezerBoard");
            var board = UnityEngine.Object.FindObjectOfType(bt) as Component;
            Assert.IsNotNull(board, "T6 板未找到");
            var items = (IList)bt.GetField("_items", Inst).GetValue(board);
            var item = items[0];
            var piece = item.GetType().GetField("Piece", Inst).GetValue(item);
            var handle = piece.GetType().GetField("Handle", Inst).GetValue(piece);
            var targets = (IList)bt.BaseType.GetField("Targets", Inst).GetValue(board);
            var center = (Vector2)bt.GetField("_dishCenter", Inst).GetValue(board);

            // 故意放在观察盘中心之外一点：旧实现会排回 center，新实现必须原地留下。
            var release = center + new Vector2(42f, -26f);
            handle.GetType().GetMethod("SyncTo").Invoke(handle, new object[] { release });
            Assert.IsTrue((bool)bt.GetMethod("OnDrop", Inst).Invoke(board, new object[] { targets[0], handle }),
                "放入观察盘失败");

            var home = (Vector2)item.GetType().GetField("Home", Inst).GetValue(item);
            Assert.AreEqual(release.x, home.x, 0.5f, "放下物体横向被重新排列了");
            Assert.AreEqual(release.y, home.y, 0.5f, "放下物体纵向被重新排列了");

            yield return CloseBoard(host);
        }

        [UnityTest]
        public IEnumerator Uncover_HasNoParkAndUsesGuardZone()
        {
            var host = T("EggRescue.MiniGame.MiniGameHost");
            yield return CloseBoard(host);
            ClearSave("Q10");
            var open = OpenMethod(host);
            Assert.IsTrue((bool)open.Invoke(null, new object[] { "Q10", null }), "Q10 打开失败");
            yield return null; yield return null;

            var bt = T("EggRescue.MiniGame.Boards.UncoverBoard");
            var board = UnityEngine.Object.FindObjectOfType(bt) as Component;
            Assert.IsNotNull(board, "T2 板未找到");
            Assert.IsNull(FindDeep(board.transform, "Park"), "停放区仍存在");
            var baseT = bt.BaseType;
            var targets = (IList)baseT.GetField("Targets", Inst).GetValue(board);
            foreach (var t in targets)
                Assert.AreNotEqual("park", (string)t.GetType().GetField("Id", Inst).GetValue(t),
                    "停放区 DropTarget 仍存在");

            var views = (IList)bt.GetField("_targets", Inst).GetValue(board);
            var target = views[0];
            var targetRect = (RectTransform)target.GetType().GetField("Rect", Inst).GetValue(target);
            var button = (Button)target.GetType().GetField("Button", Inst).GetValue(target);
            var group = (CanvasGroup)target.GetType().GetField("Group", Inst).GetValue(target);
            Assert.IsFalse(button.interactable, "障碍还在判定框里，目标不应可点");
            Assert.AreEqual(1f, group.alpha, 0.001f, "目标应始终显示，不能渐隐渐显");

            var bundles = (IList)bt.GetField("_bundles", Inst).GetValue(board);
            for (var i = 0; i < bundles.Count; i++)
            {
                var rect = (RectTransform)bundles[i].GetType().GetField("Rect", Inst).GetValue(bundles[i]);
                rect.anchoredPosition = new Vector2(60f + i * 110f, -70f);
                var piece = bundles[i].GetType().GetField("Piece", Inst).GetValue(bundles[i]);
                var handle = piece.GetType().GetField("Handle", Inst).GetValue(piece);
                handle.GetType().GetMethod("SyncTo").Invoke(handle, new object[] { rect.anchoredPosition });
            }
            bt.GetMethod("RefreshCoverage", Inst).Invoke(board, null);
            var gc = (Vector2)target.GetType().GetField("GuardCenter", Inst).GetValue(target);
            var gs = (Vector2)target.GetType().GetField("GuardSize", Inst).GetValue(target);
            var still = (IList)bt.GetMethod("CurrentBlockers", Inst).Invoke(board, new object[] { target });
            var detail = " guardCenter=" + gc + " guardSize=" + gs + " still=" + still.Count;
            for (var i = 0; i < bundles.Count; i++)
            {
                var r = (RectTransform)bundles[i].GetType().GetField("Rect", Inst).GetValue(bundles[i]);
                detail += " b" + i + "=" + r.anchoredPosition;
            }
            Assert.IsTrue(button.interactable, "障碍全部移出判定框后目标仍不可点：" + detail);
            Assert.IsTrue(targetRect.gameObject.activeInHierarchy, "目标节点不应被隐藏");

            yield return CloseBoard(host);
        }

        [UnityTest]
        public IEnumerator Magnifier_UsesGlassShaderAndImageRail()
        {
            var host = T("EggRescue.MiniGame.MiniGameHost");
            yield return CloseBoard(host);
            ClearSave("Q06");
            var open = OpenMethod(host);
            Assert.IsTrue((bool)open.Invoke(null, new object[] { "Q06", null }), "Q06 打开失败");
            yield return null; yield return null;

            var bt = T("EggRescue.MiniGame.Boards.MagnifierBoard");
            var board = UnityEngine.Object.FindObjectOfType(bt) as Component;
            Assert.IsNotNull(board, "T1 板未找到");
            var glass = FindDeep(board.transform, "LensGlass") as RectTransform;
            Assert.IsNotNull(glass, "镜片放大层未创建");
            var image = glass.GetComponent<UnityEngine.UI.Image>();
            Assert.IsNotNull(image.material, "镜片 shader 材质未挂上");
            Assert.AreEqual("EggRescue/UI/MagnifierGlass", image.material.shader.name,
                "镜片未使用放大 shader");
            var backdrop = FindDeep(board.transform, "BodyBackdrop") as RectTransform;
            Assert.IsNotNull(backdrop, "主区背景图未找到");
            Assert.AreEqual(backdrop.GetComponent<UnityEngine.UI.Image>().sprite, image.sprite,
                "镜片取样图和主区背景图不一致");

            var list = (IList)bt.GetField("_targets", Inst).GetValue(board);
            var target = list[0];
            bt.GetMethod("ShowFoundImage", Inst).Invoke(board, new object[] { target });
            var iconRect = (RectTransform)target.GetType().GetField("RailIcon", Inst).GetValue(target);
            var icon = iconRect.gameObject;
            Assert.IsTrue(icon.activeSelf, "已发现控件未显示图像");
            var label = target.GetType().GetField("RailLabel", Inst).GetValue(target);
            var textProp = label.GetType().GetProperty("text");
            Assert.AreEqual("", (string)textProp.GetValue(label, null), "已发现控件仍用文字呈现");

            yield return CloseBoard(host);
        }
    }
}
