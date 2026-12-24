#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EggRescue.Tests.PlayMode
{
    // MiniGameHost.Close 也会调用 SaveService.Save。让编辑器里的整组测试共用独立路径。
    [SetUpFixture]
    public class PlayModeSaveScope
    {
        FieldInfo _field;
        string _prior;

        [OneTimeSetUp]
        public void Enter()
        {
            _field = Type.GetType("EggRescue.SaveService, Assembly-CSharp", true).GetField("TestPath");
            _prior = (string)_field.GetValue(null);
            _field.SetValue(null, Path.Combine(Application.temporaryCachePath, "Windmill-" + Guid.NewGuid().ToString("N") + ".json"));
        }

        [OneTimeTearDown]
        public void Exit()
        {
            if (_field != null) _field.SetValue(null, _prior);
        }
    }

    public class MiniGameArtTests
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static Type MG(string name) => Type.GetType("EggRescue.MiniGame." + name + ", Assembly-CSharp", true);
        static readonly Type Host = MG("MiniGameHost");

        static object Content(string id)
        {
            var registry = MG("MiniGameRegistry");
            var def = registry.GetMethod("Get").Invoke(null, new object[] { id });
            return registry.GetMethod("Content").Invoke(null, new[] { def });
        }

        static Sprite Art(object source, string field)
        {
            var path = (string)source.GetType().GetField(field).GetValue(source);
            Assert.IsNotEmpty(path, field);
            var sprite = Resources.Load<Sprite>(path);
            Assert.IsNotNull(sprite, path);
            return sprite;
        }

        [Test]
        public void OnlyStoneAndPowderPitShareBackgrounds()
        {
            var paths = new HashSet<Sprite>();
            for (var i = 1; i <= 23; i++)
            {
                var id = i <= 19 ? "Q" + i.ToString("00") : "L" + (i - 19).ToString("00");
                var bg = Art(Content(id), "BackgroundResource");
                Assert.AreEqual(new Vector2(1285, 637), bg.rect.size, id);
                Assert.IsTrue(paths.Add(bg), id);
            }
            Assert.AreEqual(Art(Content("Q12"), "BackgroundResource"), Art(Content("Q12B"), "BackgroundResource"));
            Assert.AreEqual(Art(Content("L04"), "BackgroundResource"), Art(Content("L05"), "BackgroundResource"));
        }

        [Test]
        public void FlipFacesAndMovableCoversHaveTheirOwnArt()
        {
            var coal = Content("Q02");
            var objects = (Array)coal.GetType().GetField("FlipObjects").GetValue(coal);
            Assert.AreEqual(2, objects.Length);
            Assert.AreEqual("M04_flat", Art(objects.GetValue(0), "BackSpritePath").name);
            Assert.AreEqual("M15_dust", Art(objects.GetValue(1), "BackSpritePath").name);
            Assert.AreEqual("M06_tilt55", Art(Content("Q15"), "ObjectBackSpritePath").name);
            Assert.AreEqual("SP_M07_bucket_Q18", Art(Content("Q18"), "ObjectSpritePath").name);
            Assert.AreEqual("M07_bottom", Art(Content("Q18"), "ObjectBackSpritePath").name);
            var stone = Content("Q12B");
            Assert.AreEqual(Art(stone, "ObjectSpritePath"), Art(stone, "ObjectBackSpritePath"));
            foreach (var id in new[] { "Q10", "Q12", "L03", "L05" })
            {
                var c = Content(id);
                foreach (var cover in (Array)c.GetType().GetField("Segments").GetValue(c))
                    Art(cover, "SpritePath");
            }
        }

        Component Open(string id)
        {
            Assert.IsNotEmpty((string)Type.GetType("EggRescue.SaveService, Assembly-CSharp").GetField("TestPath").GetValue(null));
            MG("MiniGameSave").GetMethod("Clear").Invoke(null, new object[] { id });
            var open = Host.GetMethod("Open", new[] { typeof(string), typeof(Action) });
            Assert.IsTrue((bool)open.Invoke(null, new object[] { id, null }), id);
            return (Component)UnityEngine.Object.FindObjectOfType(MG("MiniGameBoard"));
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Host.GetMethod("Close").Invoke(null, null);
            var end = Time.realtimeSinceStartup + 4f;
            while ((bool)Host.GetProperty("IsOpen").GetValue(null) && Time.realtimeSinceStartup < end)
                yield return null;
            yield return null;
        }

        static IEnumerator WaitForPlay(Component board)
        {
            var type = MG("MiniGameBoard");
            var end = Time.realtimeSinceStartup + 6f;
            while ((bool)type.GetProperty("InputLocked", Instance).GetValue(board) && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.AreEqual("Play", type.GetProperty("State").GetValue(board).ToString());
        }

        [UnityTest]
        public IEnumerator StoneAcceptsOnlyTheVisibleFaceAfterZoom()
        {
            var board = Open("Q12B");
            var type = MG("MiniGameBoard");
            type.GetMethod("RequestExit").Invoke(board, null);
            Assert.IsFalse(board.transform.Find("Confirm").gameObject.activeSelf);
            Assert.IsFalse(board.GetComponent<CanvasGroup>().interactable);
            yield return WaitForPlay(board);
            var heart = board.transform.Find("Body/Object/Target_heart").GetComponent<Button>();
            var ghost = board.transform.Find("Body/Object/Target_ghost").GetComponent<Button>();
            Assert.IsTrue(heart.IsInteractable());
            Assert.IsFalse(ghost.IsInteractable());
            Assert.IsFalse(ghost.gameObject.activeInHierarchy && ghost.targetGraphic.raycastTarget &&
                (ghost.GetComponent<CanvasGroup>() == null || ghost.GetComponent<CanvasGroup>().blocksRaycasts), "The hidden face still participates in raycasts.");
        }

        [UnityTest]
        public IEnumerator ExitDuringCompletionCannotInterruptSubmission()
        {
            var board = Open("Q03");
            yield return WaitForPlay(board);
            var type = MG("MiniGameBoard");
            type.GetMethod("MarkComplete", Instance).Invoke(board, null);
            type.GetMethod("RequestExit").Invoke(board, null);
            Assert.IsFalse(board.transform.Find("Confirm").gameObject.activeSelf);
            Assert.IsFalse(board.GetComponent<CanvasGroup>().interactable);
            Assert.IsFalse(board.transform.Find("CloseX").GetComponent<Button>().IsInteractable());
            var end = Time.realtimeSinceStartup + 7f;
            while ((bool)Host.GetProperty("IsOpen").GetValue(null) && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.IsFalse((bool)Host.GetProperty("IsOpen").GetValue(null));
            Assert.IsTrue((bool)Host.GetMethod("IsSubmitted", new[] { typeof(string) }).Invoke(null, new object[] { "Q03" }));
        }

        [UnityTest]
        public IEnumerator FullPuzzleCheckpointStillRequiresDirection()
        {
            var board = Open("Q19");
            var snapshot = board.GetType().GetMethod("CaptureProgress").Invoke(board, null);
            var pairs = "0>0,1>1,2>2,3>3,4>4,5>5|1";
            snapshot.GetType().GetField("MaskBase64").SetValue(snapshot,
                Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(pairs)));
            board.GetType().GetMethod("ApplyProgress", Instance).Invoke(board, new[] { snapshot });
            yield return WaitForPlay(board);
            var choice = board.transform.Find("Choice");
            Assert.IsTrue(choice.gameObject.activeInHierarchy);
            choice.Find("Dir_往红顶屋").GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(.9f);
            Assert.IsFalse((bool)Host.GetMethod("IsSubmitted", new[] { typeof(string) }).Invoke(null, new object[] { "Q19" }));
            MG("MiniGameBoard").GetMethod("RequestExit").Invoke(board, null);
            var modal = board.transform.Find("Confirm");
            Assert.IsTrue(modal.gameObject.activeInHierarchy && modal.GetSiblingIndex() > choice.GetSiblingIndex());
        }

        [UnityTest]
        public IEnumerator BucketShowsInteriorThenMuddyBase()
        {
            var board = Open("Q18");
            yield return null;
            var obj = board.transform.Find("Body/Object");
            var front = obj.Find("FaceFront").GetComponent<Image>();
            var back = obj.Find("FaceBack").GetComponent<Image>();
            Assert.IsTrue(front.enabled && !back.enabled);
            Assert.AreEqual("SP_M07_bucket_Q18", front.sprite.name);
            board.GetType().GetMethod("ApplyAngle", Instance).Invoke(board, new object[] { 180f, true });
            Assert.IsTrue(back.enabled && !front.enabled);
            Assert.AreEqual("M07_bottom", back.sprite.name);
            Assert.IsTrue(obj.Find("Target_mud_bottom").GetComponent<Button>().interactable);
            Assert.IsFalse(obj.Find("Target_empty_inside").GetComponent<Button>().interactable);
        }

        [UnityTest]
        public IEnumerator RubbingUsesOneSavedMaskWithThreeDistinctReveals()
        {
            var board = Open("Q17");
            yield return null;
            var body = board.transform.Find("Body");
            var sections = new[] { "top", "mid", "low" };
            Texture texture = null;
            for (var i = 0; i < sections.Length; i++)
            {
                var section = body.Find("Reveal_trace_" + sections[i]);
                Assert.IsFalse(section.GetComponent<Mask>().showMaskGraphic);
                Assert.AreEqual("T5-0" + (i + 1) + "_reveal", section.Find("Ink").GetComponent<Image>().sprite.name);
                var raw = section.GetComponent<RawImage>();
                if (i == 0) texture = raw.texture;
                Assert.AreSame(texture, raw.texture);
            }
            var type = board.GetType();
            type.GetMethod("Stamp", Instance).Invoke(board, new object[] { new Vector2(210, -160), new Vector2(680, -160) });
            type.GetMethod("Flush", Instance).Invoke(board, null);
            var orig = ((Texture2D)texture).GetPixels32();
            var progress = type.GetMethod("CaptureProgress").Invoke(board, null);
            Assert.IsTrue(Array.Exists(orig, p => p.a > 0));
            type.GetMethod("Stamp", Instance).Invoke(board, new object[] { new Vector2(250, -500), new Vector2(910, -500) });
            type.GetMethod("ApplyProgress", Instance).Invoke(board, new[] { progress });
            CollectionAssert.AreEqual(orig, ((Texture2D)texture).GetPixels32());
        }

        [UnityTest]
        public IEnumerator BootPiecesAndDirectionArtAreSeparateStages()
        {
            var board = Open("Q19");
            yield return null;
            var images = board.GetComponentsInChildren<Image>(true);
            for (var i = 0; i < 6; i++)
            {
                var tile = Array.Find(images, im => im.name == "Tile_" + i);
                Assert.AreEqual("M08_piece" + (i + 1), tile.sprite.name);
            }
            Assert.IsNull(board.transform.Find("Choice"));
            board.GetType().GetMethod("BuildChoice", Instance).Invoke(board, null);
            var choice = board.transform.Find("Choice");
            Assert.AreEqual("T4_route", choice.Find("Route").GetComponent<Image>().sprite.name);
            Assert.AreEqual(2, choice.GetComponentsInChildren<Button>().Length);
        }
    }
}
#endif
