using System;
using System.Collections.Generic;
using UnityEngine;
namespace EggRescue
{
    // Import old receipts and evidence using the original meanings. Past chapter gates may
    // be skipped, but no note or picture is synthesized for an investigation never played.
    internal static class CaseMigration
    {
        static readonly string[] early={
            "commission","chicksMeet","chicksMonster","frogMeet","frogWords","dogWakeLook","dogWitness","roofLook",
            "wallInspect","dogCall","remedy","waterTaken","dogSober","ladderBorrow","ladderSet","crowMeet","stoneSketch","chicksConfess",
            "windowTracks","eggBoard","daisyGuess","greyFeather","cuihuaFeather","pigeonTalk","pitHoof","sheepStep","mudFeather","daisyAdmits","bootsHeard","dogTrail","bridgeStep","dogDoor","doorTried","catReveal","catTasks"};
        public static void Import()
        {
            var script=JsonUtility.FromJson<CaseScript>(Resources.Load<TextAsset>("GameData/linear_case").text);
            var known=new HashSet<string>();
            Action<string,string> test=(old,id)=>{if(GameState.GetBool(old))known.Add(id);};
            test("Shufen_CommissionDone","commission");
            if(GameState.GetInt("ChickStatus")>=1)known.Add("chicksMeet");
            if(GameState.GetInt("ChickStatus")>=2)known.Add("chicksMonster");
            if(GameState.GetInt("ChickStatus")>=3)known.Add("chicksConfess");
            int dog=GameState.GetInt("DogStatus",1);
            if(dog>=2)known.Add("dogWitness");
            if(dog>=3)known.Add("dogSober");
            if(dog>=4)known.Add("bridgeStep");
            test("Frog_WaterMonsterQueried","frogWords");
            test("E06_ViewNeedLadder","wallInspect");
            test("Shufen_DaHuangWakeAsked","henRemedy");test("Chick_WakeDogHintShown","chickRemedy");
            test("E06_LadderBorrowed","ladderBorrow"); test("E06_LadderPlaced","ladderSet");
            test("Crow_RoofIntroShown","crowMeet");test("E10_ViewWhiteStone","stoneSketch");
            test("E01_ViewCharcoal","chickCharcoal");test("E02_ViewFeather","chickDown");test("E03_Overheard","chickEaves");
            test("E05_GrainSoakGet","waterTaken");test("E07_ViewNapSpot","napSpot");test("E08_ViewBurnMark","burnSpot");
            test("E09_AnimalPawPrints","nestPrint");test("E34_Glass","nestBead");test("E30_BlackFurSeen","nestBlackFur");
            test("E23_dabble","pondPrint");test("E13_ViewDoorBlocked","doorTried");
            test("E14_ViewCatDoor","catDoor");test("E15_ViewFoodBowl","catBowl");test("E16_ViewFur","catFur");test("E28_ViewTreeScratch","catMarks");
            test("Dog_BlackCatSummoned","catReveal");test("BlackCat_MintFishPending","catTasks");
            test("E17_ViewEmptyBucket","bucketFound");test("E18_ViewBootprints","bootsFound");
            test("BlackCat_CaseLineBucketSaid","bucketTold");test("BlackCat_CaseLineBootSaid","bootsTold");
            test("BlackCat_CaseLineDone","caseTold"); test("E12_ViewGreenPad","greenSeen");
            test("Mouse_MintFishPaid","paidFrog");test("MintFish_Obtained","fishTaken");
            test("BlackCat_MintFishLineDone","fishGiven");test("BlackCat_Entered","windowOpen");
            test("Comic_Revealed","windowOpen"); test("NGPlus","comicDone");test("Shufen_NGPlusShown","caseClosed");
            test("Mouse_CheapSold_07","mouseRemedy");test("Mouse_CheapSold_09","mouseChicks");
            test("Mouse_PremiumSold_02","mouseLaunch");test("Mouse_PremiumSold_04","mouseBoots");

            foreach(var id in known) LinearCase.Mark(id);
            foreach(var a in script.actions)if(known.Contains(a.id))
            {
                if(a.grants!=null)foreach(var g in a.grants)LinearCase.Mark(g);
                if(a.notes!=null)for(int i=0;i<a.notes.Length;i++)
                    if(CaseAction.ReadLine(a.notes[i],LinearCase.Done)!=null)LinearCase.Mark("note/"+a.id+"/"+i);
            }
            if(LinearCase.Done("fishGiven")) LinearCase.Mark("fishTaken");
            if(LinearCase.Done("fishTaken")) LinearCase.Mark("frogYield");
            if(LinearCase.Done("bucketTold"))LinearCase.Mark("bucketFound");
            if(LinearCase.Done("bootsTold"))LinearCase.Mark("bootsFound");
            if(LinearCase.Done("caseClosed"))LinearCase.Mark("comicDone");
            if(LinearCase.Done("comicDone"))LinearCase.Mark("windowOpen");
            if(LinearCase.Done("windowOpen")){LinearCase.Mark("caseTold");LinearCase.Mark("fishGiven");}
            if(LinearCase.Done("caseTold"))foreach(var id in new[]{"bucketTold","bucketFound","bootsTold","bootsFound"})LinearCase.Mark(id);
            if(LinearCase.Done("fishGiven")){LinearCase.Mark("fishTaken");LinearCase.Mark("frogYield");}
            if(LinearCase.Done("windowOpen") || known.Contains("fishGiven") || known.Contains("caseTold") || known.Contains("bucketTold") || known.Contains("bootsTold") || known.Contains("paidFrog"))LinearCase.Mark("catTasks");
            // Clues acquired out of order stay in the archive. A free-roam clue alone cannot
            // move the player across the bridge; an actual door/dog/cat story flag can.
            int last=-1;for(int i=0;i<early.Length;i++)if(LinearCase.Done(early[i]))last=i;
            for(int i=0;i<=last;i++)LinearCase.Mark(early[i]);
            if(LinearCase.Done("ladderSet") && known.Contains("ladderBorrow") && !known.Contains("ladderSet"))
                LinearCase.Mark("imported/ladderSetSkipped");
            if(known.Contains("chickCharcoal") || known.Contains("chickDown") || known.Contains("chickEaves"))
            { LinearCase.Mark("commission");LinearCase.Mark("chicksMeet"); }
        }
        public static void AppendOldReceipts(List<string> lines)
        {
            if(GameState.GetBool("Mouse_CheapSold_01"))lines.Add("旧账　大黄的项圈是镀银的。");
            if(GameState.GetBool("Mouse_CheapSold_02"))lines.Add("旧账　青蛙年轻时是这片水域的第一情圣。");
            if(GameState.GetBool("Mouse_CheapSold_03"))lines.Add("旧账　淑芬十年前是隔壁村的斗鸡冠军。");
            if(GameState.GetBool("Mouse_CheapSold_04"))lines.Add("旧账　Flash 是隔壁农场派来的商业间谍，画了三年地图了。");
            if(GameState.GetBool("Mouse_CheapSold_05"))lines.Add("旧账　主人是鸡科圣手，尤其精通《母鸡的产后护理》。");
            if(GameState.GetBool("Mouse_CheapSold_06"))lines.Add("旧账　大橡树会走路——一年挪一厘米。");
            if(GameState.GetBool("Mouse_CheapSold_07"))lines.Add("旧账　上次大黄偷喝主人的发酵苹果渣，是淑芬用谷物泡水叫醒的。");
            if(GameState.GetBool("Mouse_CheapSold_08"))lines.Add("旧账　主人这几天常趴窗看鸡舍方向——看完又不进去。");
            if(GameState.GetBool("Mouse_CheapSold_09"))lines.Add("旧账　小鸡昨晚都缩在鸡舍里不出来，像在等什么");
            if(GameState.GetBool("Mouse_CheapSold_10"))lines.Add("旧账　黑猫前天下午自己爬上过谷仓顶");
            if(GameState.GetBool("Mouse_PremiumSold_01"))lines.Add("旧账　水怪是老鼠兄弟随口编的。");
            if(GameState.GetBool("Mouse_PremiumSold_02"))lines.Add("旧账　乌鸦前天早上从鸡舍门口草丛搞了个东西回屋顶。");
            if(GameState.GetBool("Mouse_PremiumSold_03"))lines.Add("旧账　昨晚红顶屋里亮黄灯，墙里嗡嗡响——像有个不会落山的小太阳。");
            if(GameState.GetBool("Mouse_PremiumSold_04"))lines.Add("旧账　昨晚主人雨靴来回两趟——一趟带湿泥，一趟朝鸡舍。");
            if(GameState.GetBool("Mouse_PremiumSold_05"))lines.Add("旧账　昨晚那阵'水怪低吼'其实是大黄打的呼噜。");
            if(GameState.GetBool("Mouse_PremiumSold_06"))lines.Add("旧账　黑猫昨晚在篱笆边和自己的影子咬耳朵。");
            if(GameState.GetBool("Mouse_PremiumSold_07"))lines.Add("旧账　以前还有一家卖情报的，被老鼠兄弟搞垮了。");
            if(GameState.GetBool("Mouse_PremiumSold_08"))lines.Add("旧账　Flash 昨晚从宽叶上飞起来盘旋了一圈。");
        }
    }
}
