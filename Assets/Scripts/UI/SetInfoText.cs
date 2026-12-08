using UnityEngine;

namespace ShadowWarrior
{
    public static class SetInfoText
    {
        static string Hex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }

        public static string Build(int set, int have, Color on, Color off)
        {
            set = Mathf.Clamp(set, 0, ItemCatalog.SetCount - 1);
            string t = "<color=" + Hex(Palette.Gold) + ">" + ItemCatalog.SetNames[set] + " set - " + ItemCatalog.SetThemes[set] + " (" + have + "/5)</color>\n";
            for (int k = 0; k < 4; k++)
            {
                bool ok = have >= ItemCatalog.SetTiers[k];
                t += "<color=" + Hex(ok ? on : off) + ">" + ItemCatalog.SetTiers[k] + " pcs: " + ItemCatalog.SetBonusText[set][k] + "</color>\n";
            }
            return t;
        }
    }
}
