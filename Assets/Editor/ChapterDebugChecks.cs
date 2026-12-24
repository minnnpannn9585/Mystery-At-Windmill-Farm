#if UNITY_EDITOR
using System;
using System.IO;
using EggRescue;
using EggRescue.MiniGame;
using EggRescue.MiniGame.EditorTools;
using EggRescue.Recaps;
using UnityEngine;

// Driven only by LinearCasePlaySmoke, with an isolated save installed before scene boot.
static class ChapterDebugChecks
{
    static readonly string[] starts = { "commission", "wallInspect", "windowTracks", "dogDoor", "caseClosed" };
    static readonly string[] ends = { "roofLook", "chicksConfess", "bridgeStep", "comicDone", "caseClosed" };
    static string original, initialGoal;
    static int preview = -1;
    static ChapterRecap watching;
    static bool finished;
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("[ChapterDebug] " + message);
    }

    static string Read(string path) { return File.Exists(path) ? Convert.ToBase64String(File.ReadAllBytes(path)) : null; }

    static void Checkpoint(int chapter, bool end)
    {
        string expected = (end ? ends : starts)[chapter];
        var next = ChapterDebugSession.Prepare(chapter, end);
        Require(next.id == expected && next.Available(LinearCase.Done), "Next action " + expected);
        Require(ChapterDebugSession.Active && File.Exists(ChapterDebugSession.DebugPath), "Missing debug save");
        string goal = LinearCase.CurrentGoal;
        Require(!string.IsNullOrEmpty(goal), "Missing goal " + expected);
        for (int i = 0; i < 2; i++)
        {
            Require(ChapterDebugSession.CurrentChapter == chapter && !LinearCase.Done(expected), "Wrong chapter " + expected);
            for (int n = 0; n < ends.Length; n++)
                Require(LinearCase.Done(ends[n]) == (n < chapter), "Chapter boundary " + ends[n]);
            Require(MiniGameHost.IsSubmitted("Q01") == (chapter > 0 || end), "Commission");
            Require(LinearCase.Done("note/commission/0") == MiniGameHost.IsSubmitted("Q01"), "Journal");
            Require(MiniGameHost.IsSubmitted("Q12B") == (chapter > 1 || chapter == 1 && end), "Stone");
            Require(MiniGameHost.IsSubmitted("Q13") == (chapter > 1), "Confession");
            Require(MiniGameHost.IsSubmitted("L03") == (chapter > 2 || chapter == 2 && end), "Feather");
            Require(GameState.GetInt("TreeClueCount") == (chapter > 3 || chapter == 3 && end ? 2 : 0), "Tree count");
            Require(!LinearCase.Done("paidFrog") && !LinearCase.Done("frogShortcut"), "Paid route");
            if (i == 0)
            {
                GameState.SaveBranchFlag("test/transient");
                ChapterDebugSession.LoadDebug();
                Require(!GameState.CheckBranchFlag("test/transient") && LinearCase.CurrentGoal == goal, "Debug reload");
            }
        }
    }

    public static void CheckJumps(string scratch)
    {
        Require(Application.isBatchMode && !string.IsNullOrEmpty(scratch) && SaveService.Path == scratch &&
            !ChapterDebugSession.Active, "Refusing to touch a player save");
        original = Read(scratch);
        initialGoal = LinearCase.CurrentGoal;
        Vector3 originalPose = PlayerController.Instance.transform.position;
        foreach (int chapter in new[] { 4, 1, 3, 0, 2 })
        {
            Checkpoint(chapter, true);
            Checkpoint(chapter, false);
        }
        ChapterDebugSession.Return();
        Require(!ChapterDebugSession.Active && SaveService.Path == scratch && original == Read(scratch), "Original save");
        Require(LinearCase.CurrentGoal == initialGoal && !LinearCase.Done("commission") &&
            Vector3.Distance(PlayerController.Instance.transform.position, originalPose) < .01f, "Original progress");
        ChapterDebugSession.LoadDebug();
        Require(ChapterDebugSession.CurrentChapter == 2, "Re-enter debug slot");
        ChapterDebugSession.Return();
        Require(!LinearCase.Busy && original == Read(scratch) && SaveService.Path == scratch, "Return after reload");
        Debug.Log("[ChapterDebug] Ten checkpoints, reloads and return passed.");
    }

    public static bool Tick(string scratch)
    {
        if (preview < 0)
        {
            CheckJumps(scratch);
            preview = 0;
        }
        else if (RecapScenes.IsPlaying)
        {
            Require(LinearCase.Busy && GameEvents.NotebookOpen, "Preview input lock");
            var player = UnityEngine.Object.FindObjectOfType<ChapterRecap>();
            if (!player || player.IsFinished) return false;
            if (player != watching)
            {
                Require(player.gameObject.scene.path == RecapScenes.PathFor((RecapChapter)preview), "Wrong preview");
                watching = player;
                player.Finished += p => finished = true;
            }
            if (player.Waiting)
            {
                var area = player.Current.area;
                Require(player.TryClick(RectTransformUtility.WorldToScreenPoint(null, area.TransformPoint(area.rect.center))),
                    "Preview click");
            }
            return false;
        }
        else
        {
            Require(finished && !LinearCase.Busy && LinearCase.CurrentGoal == initialGoal && !LinearCase.Done("commission") &&
                SaveService.Path == scratch && original == Read(scratch), "Preview changed progress or blocked input");
            if (preview == starts.Length)
            {
                Debug.Log("[ChapterDebug] All five previews finished without changing progress.");
                return true;
            }
        }
        finished = false;
        ChapterDebugSession.Preview(preview++);
        return false;
    }
}
#endif
