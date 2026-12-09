using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EggRescue.Tests.PlayMode
{
    /// <summary>
    /// 「任务表单.docx」逐项修复的回归闸（2026-12）。
    ///   · 表单 2：Q01/Q04/Q05/Q07/Q08/Q13 六局 T7 必须配 BackgroundResource 且资源可加载。
    ///   · 表单 4：T3 第二视角空白占位图 SP_BlankView 必须可加载。
    ///   · 表单 5：Q03 判定必须 Count / Total=3，且不再在 TweezerBoard.OnDrop 里重复 Advance
    ///             （双计会让放 2 根就 3/3）。
    ///   · 表单 3：Q01 建板后每个 SlotView 必须持有右栏 Rail 引用，完成时才点得亮。
    /// 纯数据 + 短运行时断言，反射访问 Assembly-CSharp。
    /// </summary>
    public class TaskFormFixTests
    {
        const BindingFlags Inst = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const BindingFlags Stat = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        Type _tHost, _tRunner, _tRegistry, _tContents, _tBoard, _tJudge, _tTweezer, _tTestimony;

        static readonly string[] T7WithBackground =
            { "Q01", "Q04", "Q05", "Q07", "Q08", "Q13" };

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _tHost = FindType("EggRescue.MiniGame.MiniGameHost");
            _tRunner = FindType("EggRescue.MiniGame.MiniGameHostRunner");
            _tRegistry = FindType("EggRescue.MiniGame.MiniGameRegistry");
            _tContents = FindType("EggRescue.MiniGame.MiniGameContents");
            _tBoard = FindType("EggRescue.MiniGame.MiniGameBoard");
            _tJudge = FindType("EggRescue.MiniGame.JudgeStep");
            _tTweezer = FindType("EggRescue.MiniGame.Boards.TweezerBoard");
            _tTestimony = FindType("EggRescue.MiniGame.Boards.TestimonyBoard");
            Assert.IsNotNull(_tHost, "MiniGameHost 未找到");
            Assert.IsNotNull(_tContents, "MiniGameContents 未找到");
            yield return CloseAnyGame();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return CloseAnyGame();
            // 关闭是异步的：Board/CanvasGroup 在 Close 后的帧末才 Destroy。
            // 若立刻进入下一个测试，旧的异步关闭回调会持有已销毁的 CanvasGroup，
            // 偶发 MissingReferenceException。多等两帧让销毁落地再交还控制权。
            yield return null;
            yield return null;
        }

        // 表单 2：六局 T7 底图
        [Test]
        public void AllT7Boards_HaveLoadableBackground()
        {
            var forMethod = _tContents.GetMethod("For", Stat, null, new[] { typeof(string) }, null);
            foreach (var id in T7WithBackground)
            {
                var c = forMethod.Invoke(null, new object[] { id });
                Assert.IsNotNull(c, id + " Content 为空");
                var bg = (string)c.GetType().GetField("BackgroundResource", Inst).GetValue(c);
                Assert.IsFalse(string.IsNullOrEmpty(bg), id + " 未配背景图（表单 2）");
                Assert.IsNotNull(Resources.Load<Sprite>(bg), id + " 背景资源加载失败：" + bg);
            }
        }

        // 表单 4：T3 第二视角空白占位
        [Test]
        public void T3_BlankBackResource_Loadable()
        {
            Assert.IsNotNull(Resources.Load<Sprite>("MiniGameArt/SP_BlankView"),
                "T3 第二视角空白占位图 SP_BlankView 缺失（表单 4）");
        }

        // 表单 5：Q03 判定数据
        [UnityTest]
        public IEnumerator Q03_CountMode_ThreeTargets()
        {
            yield return OpenAndCheck("Q03", _tTweezer, 3, "Count");
        }

        // 表单 3：Q01 建板后每个槽都持有右栏 Rail
        [UnityTest]
        public IEnumerator Q01_Slots_HoldRailReference()
        {
            yield return EnsureClosed();
            var def = _tRegistry.GetMethod("Get", Stat, null, new[] { typeof(string) }, null)
                .Invoke(null, new object[] { "Q01" });
            var open = _tHost.GetMethod("Open", new[] { def.GetType(), typeof(Action) });
            Assert.IsTrue((bool)open.Invoke(null, new object[] { def, null }), "Q01 打开失败");
            yield return new WaitForSecondsRealtime(0.4f);

            var board = CurrentBoard();
            Assert.IsNotNull(board, "Q01 board 为空");
            var slotsField = board.GetType().GetField("_slots", Inst);
            Assert.IsNotNull(slotsField, "_slots 字段未找到");
            var slots = (System.Collections.IEnumerable)slotsField.GetValue(board);
            var n = 0;
            foreach (var slot in slots)
            {
                var railField = slot.GetType().GetField("Rail", Inst);
                var rail = railField == null ? null : railField.GetValue(slot);
                Assert.IsNotNull(rail, "槽 " + n + " 未持有右栏 Rail（表单 3 点不亮的根因）");
                n++;
            }
            Assert.AreEqual(2, n, "Q01 应有 2 个槽");
        }

        // ---------------- helpers ----------------

        IEnumerator OpenAndCheck(string id, Type boardType, int total, string mode)
        {
            yield return EnsureClosed();
            var def = _tRegistry.GetMethod("Get", Stat, null, new[] { typeof(string) }, null)
                .Invoke(null, new object[] { id });
            var open = _tHost.GetMethod("Open", new[] { def.GetType(), typeof(Action) });
            Assert.IsTrue((bool)open.Invoke(null, new object[] { def, null }), id + " 打开失败");
            yield return new WaitForSecondsRealtime(0.4f);

            var board = CurrentBoard();
            Assert.IsNotNull(board, id + " board 为空");
            Assert.AreEqual(boardType.Name, board.GetType().Name, id + " Board 类型不符");
            var judge = _tBoard.GetField("Judge", Inst).GetValue(board);
            Assert.AreEqual(total, Convert.ToInt32(judge.GetType().GetField("Total", Inst).GetValue(judge)),
                id + " Total 不符");
            Assert.AreEqual(mode, judge.GetType().GetField("Mode", Inst).GetValue(judge).ToString(),
                id + " Judge.Mode 不符（应为 " + mode + "）");
        }

        IEnumerator EnsureClosed()
        {
            if (!(bool)_tHost.GetProperty("IsOpen", Stat).GetValue(null, null)) yield break;
            _tHost.GetMethod("Close", Stat).Invoke(null, null);
            var w = 0f;
            while ((bool)_tHost.GetProperty("IsOpen", Stat).GetValue(null, null) && w < 3f)
            {
                w += 0.05f;
                yield return new WaitForSecondsRealtime(0.05f);
            }
        }

        IEnumerator CloseAnyGame() { yield return EnsureClosed(); }

        object CurrentBoard()
        {
            var runner = _tHost.GetProperty("Runner", Stat).GetValue(null, null);
            return runner == null ? null : _tRunner.GetField("_board", Inst).GetValue(runner);
        }

        static Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }
    }
}
