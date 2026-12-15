using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.Recaps
{
    /// <summary>Local text for the movable signs. Keep the reference film's uneven lettering.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class RecapLine : BaseMeshEffect
    {
        [TextArea] public string chinese;
        [TextArea] public string english;
        public bool loose = true;
        [Range(0, 1), Tooltip("贴纸落下时，铅字从左往右逐个回弹")]
        public float settle = 1;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Application.isPlaying) return;
            GameLocale.Changed += Refresh;
            Refresh();
        }

        protected override void OnDisable()
        {
            GameLocale.Changed -= Refresh;
            base.OnDisable();
        }

        void Refresh()
        {
            GetComponent<Text>().text = GameLocale.IsEnglish ? english : chinese;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!loose || !IsActive()) return;
            var v = new UIVertex();
            var opposite = new UIVertex();
            int glyphs = mesh.currentVertCount / 4;
            for (int glyph = 0; glyph < glyphs; glyph++)
            {
                int first = glyph * 4;
                mesh.PopulateUIVertex(ref v, first);
                mesh.PopulateUIVertex(ref opposite, first + 2);
                Vector3 middle = (v.position + opposite.position) * .5f;
                float delay = .52f * glyph / Mathf.Max(1, glyphs - 1);
                float phase = Mathf.Clamp01((settle - delay) / .48f);
                float bounce = Mathf.Sin(phase * Mathf.PI);
                float tilt = Mathf.Sin(glyph * 2.67f) * (.038f + bounce * .12f);
                float height = Mathf.Sin(glyph * 2.2f) * 1.9f + bounce * 8;
                for (int j = 0; j < 4; j++)
                {
                    mesh.PopulateUIVertex(ref v, first + j);
                    Vector3 local = v.position - middle;
                    v.position.x += local.y * (.043f - tilt);
                    v.position.y += height + local.x * tilt + local.y * bounce * .09f;
                    mesh.SetUIVertex(v, first + j);
                }
            }
        }
    }
}
