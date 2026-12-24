using UnityEngine;
using UnityEngine.UI;
namespace EggRescue.MiniGame
{
    // Supplemental content: preserve all existing Q numbers, save keys and replay definitions.
    public static class SheepChapterPuzzles
    {
        static readonly string[] art={"windowTracks","eggBoard","greyFeather","pitHoof","mudFeather"};
        static readonly string[] goals={"沿着小脚印，看看它们在哪里停下。","对照两期榜单，看看翠花的名次。","拨开干草，查看藏在下面的东西。","看清白粉上的两处痕迹。","沿擦痕拨开干粉，检查露出的东西。"};
        static readonly string[] hints={"把镜心移到窗台下面。","把镜心分别对准两张榜单上翠花的名字。","把草束拖到左侧，再点露出的羽轴。","看看擦痕的尽头，再看中间的凹陷。","把干粉移到左侧，再点羽枝。"};
        static int Index(string id) { return id!=null && id.Length==3 && id[0]=='L' && id[1]=='0' && id[2]>='1' && id[2]<='5'?id[2]-'1':-1; }
        public static MiniGameDef Find(string id)
        {
            int i=Index(id);if(i<0)return null;bool uncover=i==2||i==4;
            return new MiniGameDef{ Id=id,ContentKey=id,SourceId=art[i],SubmitVar="SheepPuzzle_"+id,Title=uncover?"拨开遮挡":"放大镜调查",Objective=goals[i],Template=uncover?MiniGameTemplate.Uncover:MiniGameTemplate.Magnifier,Hints=new[]{hints[i]} };
        }
        static MiniGameTarget T(string label,int x,int y){return new MiniGameTarget(label,label,new Vector2(x,y),90);}
        // 榜单文字独立绘制，原图、镜片和发现栏共用内容，存档 id 不随语言切换。
        internal static RectTransform Ranking(RectTransform parent, int column, bool compact)
        {
            var note = MiniGameUIKit.Panel(parent, "Ranking" + column, new Color(.97f,.91f,.74f,.98f), 6f);
            var row = MiniGameUIKit.Label(note, "Rank", compact ? 26f : 24f, new Color(.22f,.19f,.14f));
            MiniGameUIKit.Stretch(row.rectTransform);
            row.margin = new Vector4(4, 3, 4, 3);
            row.enableAutoSizing = true;
            row.fontSizeMax = row.fontSize;
            row.fontSizeMin = 12f;
            if (GameLocale.IsEnglish)
            {
                var week = column == 0 ? "Last week" : "This week";
                var rank = column == 0 ? "Near the top" : "Lower down";
                row.text = week + "\n" + GameLocale.Name("李翠花") + (compact ? "\n" : " · ") + rank;
            }
            else
            {
                var week = column == 0 ? "上周" : "本周";
                var rank = column == 0 ? "前列" : "靠后";
                row.text = week + (compact ? "\n翠花\n" : "　产蛋榜\n翠花　") + rank;
            }
            return note;
        }
        // For the uncover boards the entire feather is under the actual draggable cover.
        public static void Layout(RectTransform body,string id)
        {
            if(Index(id)<0)return;
            if(id=="L03" || id=="L05")
            {
                bool gray=id=="L03";
                var image=MiniGameUIKit.SpriteArt(body,"羽枝","LinearEvidence/"+(gray?"greyFeather":"mudFeather"),Color.white);
                MiniGameUIKit.Place(image,new Vector2(0,1),Vector2.one*.5f,new Vector2(gray?710:716,gray?-302:-348),new Vector2(236,218));
            }
            else
            {
                var backdrop=body.Find("BodyBackdrop");
                if(backdrop) backdrop.GetComponent<Image>().preserveAspect=true;
                if(id!="L02")return;
                for(int i=0;i<2;i++)
                {
                    var note=Ranking(body,i,false);
                    MiniGameUIKit.Place(note,new Vector2(0,1),Vector2.one*.5f,new Vector2(i==0?510:794,-296),new Vector2(214,120));
                }
            }
        }
        public static MiniGameContent Content(string id)
        {
            int i=Index(id);if(i<0)return null;
            var c=new MiniGameContent{Key=id,BackgroundResource="LinearEvidence/"+art[i]};
            switch(i)
            {
                case 0:c.Targets=new[]{T("脚印停在窗下",730,448)};break;
                case 1:c.Targets=new[]{T("上期在前排",510,296),T("这期掉了名次",794,296)};break;
                case 2:c.Targets=new[]{T("干草底的灰羽",710,302)};break;
                case 3:c.Targets=new[]{T("翻滚的擦痕",815,211),T("分瓣蹄印",514,414)};break;
                case 4:c.Targets=new[]{T("羽枝上凝着干泥",716,348)};break;
            }
            c.SlotCount=c.Targets.Length;
            if(i==2||i==4)
            {
                c.BackgroundResource=i==2?"MiniGameArt/Board_L03":"LinearEvidence/pitHoof";
                var cover = new MiniGameSegment("cover",i==2?"干草":"薄粉块",new Vector2(562,i==2?160:194),new Vector2(316,324))
                    { SpritePath = "MiniGameArt/" + id + "_cover" };
                c.Segments = i == 2 ? new[]
                {
                    cover,
                    new MiniGameSegment("cover2","干草",new Vector2(205,104),new Vector2(248,254))
                        { SpritePath = "MiniGameArt/L03_cover2" },
                    new MiniGameSegment("cover3","干草",new Vector2(951,257),new Vector2(274,281))
                        { SpritePath = "MiniGameArt/L03_cover3" }
                } : new[] {cover};
                c.Slots=new[]{new MiniGameSlot("park","移到这里",new Vector2(52,98),new Vector2(335,450))};
            }
            return c;
        }
    }
}
