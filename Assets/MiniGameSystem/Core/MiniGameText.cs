using UnityEngine;

namespace EggRescue.MiniGame
{
    internal static class MiniGameText
    {
        internal static string T(string zh) => GameLocale.Line(zh);

        // 仅翻译显示文字。注册表里的卡、目标和槽位是共享实例，不能跨语言修改。
        internal static MiniGameContent Localize(MiniGameContent source)
        {
            if (!GameLocale.IsEnglish) return source;
            var c = JsonUtility.FromJson<MiniGameContent>(JsonUtility.ToJson(source));
            foreach (var t in c.Targets) t.Label = T(t.Label);
            foreach (var slot in c.Slots) slot.Label = T(slot.Label);
            foreach (var card in c.Cards) card.Text = T(card.Text);
            foreach (var part in c.Segments) part.Label = T(part.Label);
            foreach (var side in c.Faces) side.Label = T(side.Label);
            foreach (var obj in c.FlipObjects)
            {
                obj.Label = T(obj.Label);
                foreach (var side in obj.Faces) side.Label = T(side.Label);
            }
            for (int i = 0; i < c.Labels.Length; i++) c.Labels[i] = T(c.Labels[i]);
            return c;
        }
    }
}
