using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.MiniGame
{
    public static class StoneSketchDrawing
    {
        // Keep the original painted rock and add the children's uneven lines on its surface.
        public static void Draw(RectTransform face,bool back,float scale=1f)
        {
            var drawing=MiniGameUIKit.Node(face,back?"CrookedGrin":"PaintedHeart");
            MiniGameUIKit.Place(drawing,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-6f,16f)*scale,new Vector2(156f,108f));
            drawing.localScale=new Vector3(scale,scale,1f);
            var pigment=back?new Color32(62,51,46,244):new Color32(164,66,61,238);
            if (!back)
            {
                StoneStroke(drawing,pigment,7f,new Vector2(0,-36),new Vector2(-19,-19),new Vector2(-39,3),new Vector2(-42,16),
                    new Vector2(-38,29),new Vector2(-28,35),new Vector2(-18,33),new Vector2(-4,17),new Vector2(9,32),
                    new Vector2(21,36),new Vector2(33,31),new Vector2(38,20),new Vector2(35,6),new Vector2(22,-10),new Vector2(0,-36));
                return;
            }
            StoneStroke(drawing,pigment,6f,new Vector2(-49,29),new Vector2(-28,27),new Vector2(-17,20));
            StoneStroke(drawing,pigment,7f,new Vector2(-31,15),new Vector2(-31,7));
            StoneStroke(drawing,pigment,6f,new Vector2(13,21),new Vector2(28,31),new Vector2(40,30));
            StoneStroke(drawing,pigment,7f,new Vector2(26,16),new Vector2(28,10));
            StoneStroke(drawing,pigment,6f,new Vector2(-39,-8),new Vector2(-21,-23),new Vector2(-9,-27),
                new Vector2(7,-25),new Vector2(28,-15),new Vector2(45,1));
            StoneStroke(drawing,pigment,4f,new Vector2(17,-20),new Vector2(21,-26),new Vector2(25,-17));
        }
        static void StoneStroke(RectTransform drawing, Color color,float w,params Vector2[] points)
        {
            for(int i=1;i<points.Length;i++)
            {
                var d=points[i]-points[i-1];var r=MiniGameUIKit.Panel(drawing,"Ink",color,2f,false);
                MiniGameUIKit.Place(r,new Vector2(.5f,.5f),new Vector2(.5f,.5f),(points[i]+points[i-1])*.5f,new Vector2(d.magnitude+2f,w));
                r.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                r.GetComponent<Image>().raycastTarget=false;
            }
        }
    }
}
