using System;
using UnityEngine;
namespace EggRescue
{
    [CreateAssetMenu(menuName="Windmill Farm/Notebook illustrations")]
    public sealed class CaseIllustrations : ScriptableObject
    {
        [Serializable] public sealed class Illustration {
            public string fact, caption;
            public string resource;
            public Sprite sprite;
            public Sprite Resolve() { if(!sprite && !string.IsNullOrEmpty(resource)) sprite=Resources.Load<Sprite>(resource); return sprite; }
        }
        [Tooltip("调查插画资料。手帐第五页的速写、文字和位置在 Notebook.prefab 的 book/page5 中编辑。")]
        public Illustration[] sheep;
        [Tooltip("旧手帐的原始插图，沿用原资源引用。")]
        public Illustration[] original;
        public Sprite For(string fact) {
            foreach(var e in original) if(e.fact==fact) return e.Resolve();
            return null;
        }
    }
}
