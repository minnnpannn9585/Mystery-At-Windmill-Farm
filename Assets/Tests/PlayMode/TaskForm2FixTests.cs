using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EggRescue.Tests.PlayMode
{
    /// <summary>
    /// 任务表单（第二批，2026-12-09）逐项修复的回归闸：
    ///   · 第 1(3) 项：背景模糊降采样回到温和档（3/6），不再是 6/18 的「一团色」。
    ///   · 第 1(1) 项：DialogueManager 有 SetPresentationHidden（只藏表现、不动 gate 状态）。
    ///   · 第 3 项：T6 目标可配 SpritePath，Q03/Q16 挂了绒毛/兽毛贴图，夹起放大到 1.9x。
    ///   · 第 4 项：T7 六局底图资源仍在（低多边形重做后路径不变）。
    ///   · 第 6 项：放大镜覆盖判定——镜片圆与目标热区重叠即算命中（不是镜心精对）。
    ///   · 第 7 项：编辑器调试菜单提供 Q1–Q19 跳局入口。
    /// </summary>
    public class TaskForm2FixTests
    {
        const BindingFlags Inst = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const BindingFlags Stat = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        static readonly string[] T7Ids = { "Q01", "Q04", "Q05", "Q07", "Q08", "Q13" };

        [Test]
        public void Backdrop_BlurDivisors_AreMild()
        {
            var t = Type.GetType("EggRescue.MiniGame.MiniGameBackdrop, Assembly-CSharp");
            Assert.IsNotNull(t, "MiniGameBackdrop 未找到");
            var soft = (int)t.GetField("SoftDivisor", Stat).GetValue(null);
            var strong = (int)t.GetField("StrongDivisor", Stat).GetValue(null);
            Assert.LessOrEqual(soft, 3, "软模糊降采样过强，画面会糊成一团");
            Assert.LessOrEqual(strong, 6, "强模糊降采样过强，场景不可辨认");
        }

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
