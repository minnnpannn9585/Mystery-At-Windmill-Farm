using UnityEngine;
using UnityEngine.UI;

namespace EggRescue.Recaps
{
    /// <summary>A narrow paper edge and a softer shadow, both using the current sprite silhouette.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class RecapPaperShadow : Shadow
    {
        readonly UIVertex[] quad = new UIVertex[4];

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            if (mesh.currentVertCount != 4)
            {
                base.ModifyMesh(mesh);
                return;
            }

            for (int i = 0; i < quad.Length; i++) mesh.PopulateUIVertex(ref quad[i], i);
            mesh.Clear();
            Vector2 offset = effectDistance;
            Color ink = effectColor;
            // The edge is the darkest where the cutout almost touches the backing sheet.
            Layer(mesh, offset * 1.34f, ink, .29f);
            Layer(mesh, offset * .86f, ink, .53f);
            Layer(mesh, offset * .38f, ink, .69f);
            mesh.AddUIVertexQuad(quad);
        }

        void Layer(VertexHelper mesh, Vector2 offset, Color ink, float weight)
        {
            int first = mesh.currentVertCount;
            float alpha = ink.a * weight;
            for (int i = 0; i < quad.Length; i++)
            {
                var v = quad[i];
                v.position += (Vector3)offset;
                ink.a = useGraphicAlpha ? alpha * v.color.a / 255f : alpha;
                v.color = ink;
                mesh.AddVert(v);
            }
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
