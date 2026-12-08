using UnityEngine;

namespace ShadowWarrior
{
    public enum GemId { Ruby, Topaz, Garnet, Amethyst, Sapphire, Citrine, Emerald, Moonstone, Jade, Onyx, Opal, Diamond, Sardonyx, Peridot, Obsidian, Quartz }

    public class GemDef
    {
        public GemId id;
        public string name, title;
        public bool armor, proc;
        public Color color;
        public float[] v;
    }

    /// <summary>16 ngọc (12 vũ khí + 4 giáp), mỗi ngọc 3 cấp. Số liệu theo doc "hệ thống khảm ngọc".</summary>
    public static class Gems
    {
        public const int Count = 16, WeaponCount = 12, MaxLevel = 3;
        static readonly string[] Roman = { "", "I", "II", "III" };
        static readonly int[] BuyPrices = { 150, 300, 500, 750, 1000 };

        public static readonly GemDef[] All =
        {
            G(GemId.Ruby, "Ruby", "Power", false, false, 0xE0, 0x30, 0x40, 0.04f, 0.07f, 0.10f),
            G(GemId.Topaz, "Topaz", "Critical", false, true, 0xF2, 0xB0, 0x20, 0.06f, 0.10f, 0.15f),
            G(GemId.Garnet, "Garnet", "Vampire", false, false, 0xA0, 0x20, 0x30, 0.02f, 0.04f, 0.06f),
            G(GemId.Amethyst, "Amethyst", "Bleed", false, true, 0xA0, 0x50, 0xD0, 0.15f, 0.22f, 0.30f),
            G(GemId.Sapphire, "Sapphire", "Frost", false, true, 0x40, 0x80, 0xF0, 0.12f, 0.18f, 0.25f),
            G(GemId.Citrine, "Citrine", "Stun", false, true, 0xF0, 0xD8, 0x40, 0.05f, 0.08f, 0.12f),
            G(GemId.Emerald, "Emerald", "Fury", false, true, 0x30, 0xC8, 0x60, 0.10f, 0.15f, 0.20f),
            G(GemId.Moonstone, "Moonstone", "Mana", false, false, 0xB8, 0xC8, 0xF0, 1f, 2f, 3f),
            G(GemId.Jade, "Jade", "Bomb", false, true, 0x20, 0xA0, 0x80, 0.08f, 0.12f, 0.16f),
            G(GemId.Onyx, "Onyx", "Execute", false, false, 0x50, 0x50, 0x60, 0.10f, 0.18f, 0.25f),
            G(GemId.Opal, "Opal", "Weaken", false, true, 0xE8, 0xD8, 0xF8, 0.10f, 0.15f, 0.20f),
            G(GemId.Diamond, "Diamond", "Overheat", false, false, 0xA0, 0xF0, 0xFF, 8f, 6f, 5f),
            G(GemId.Sardonyx, "Sardonyx", "Shield", true, true, 0xC0, 0x70, 0x30, 0.08f, 0.12f, 0.16f),
            G(GemId.Peridot, "Peridot", "Regen", true, true, 0x90, 0xD0, 0x30, 0.10f, 0.15f, 0.20f),
            G(GemId.Obsidian, "Obsidian", "Reflect", true, true, 0x30, 0x20, 0x48, 0.10f, 0.15f, 0.20f),
            G(GemId.Quartz, "Quartz", "Absorb", true, true, 0xF0, 0xE0, 0xE8, 0.05f, 0.08f, 0.12f)
        };

        static GemDef G(GemId id, string name, string title, bool armor, bool proc, int r, int g, int b, float v1, float v2, float v3)
        {
            return new GemDef { id = id, name = name, title = title, armor = armor, proc = proc, color = new Color32((byte)r, (byte)g, (byte)b, 255), v = new[] { v1, v2, v3 } };
        }

        public static GemDef Get(int id) { return All[Mathf.Clamp(id, 0, Count - 1)]; }
        public static string RomanOf(int level) { return Roman[Mathf.Clamp(level, 1, 3)]; }
        public static string Label(int id, int level) { return Get(id).name + " " + RomanOf(level); }

        /// <summary>Hệ số cơ hội kích hoạt theo loại vũ khí.</summary>
        public static float ProcMult(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Gloves: return 0.5f;
                case WeaponKind.Dagger: return 0.6f;
                case WeaponKind.Kusarigama: return 0.8f;
                case WeaponKind.Greatsword: return 1.6f;
                default: return 1f;
            }
        }

        /// <summary>Số ô khảm: vũ khí bậc 1-2: 1, bậc 3-4: 2, bậc 5: 3 (+1 nếu vũ khí boss); giáp: 1 ô từ bậc 2.</summary>
        public static int Sockets(ItemData it)
        {
            if (it == null) return 0;
            if (it.slot == ItemSlot.Weapon)
            {
                int n = it.tier <= 2 ? 1 : (it.tier <= 4 ? 2 : 3);
                return it.bossDrop ? n + 1 : n;
            }
            return it.tier >= 2 ? 1 : 0;
        }

        public static int BuyPrice(int maxTier) { return BuyPrices[Mathf.Clamp(maxTier, 1, 5) - 1]; }
        public static int CombineFee(int toLevel, int maxTier) { return (toLevel >= 3 ? 300 : 100) * Mathf.Clamp(maxTier, 1, 5); }
        public static int RemoveFee(ItemData it) { return 50 * Mathf.Max(1, it.tier); }

        static string P(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }

        public static string Describe(int id, int level)
        {
            GemDef d = Get(id);
            float v = d.v[Mathf.Clamp(level, 1, 3) - 1];
            switch (d.id)
            {
                case GemId.Ruby: return "+" + P(v) + " ATK";
                case GemId.Topaz: return P(v) + " chance: critical hit (x2 damage)";
                case GemId.Garnet: return P(v) + " lifesteal";
                case GemId.Amethyst: return P(v) + " chance: bleed 25% ATK/s for 3s";
                case GemId.Sapphire: return P(v) + " chance: slow 30% for 2s";
                case GemId.Citrine: return P(v) + " chance: stun 0.5s";
                case GemId.Emerald: return P(v) + " chance: +30% attack speed for 3s";
                case GemId.Moonstone: return "+" + Mathf.RoundToInt(v) + " Mana per hit";
                case GemId.Jade: return P(v) + " chance: bomb after 2s (150% ATK)";
                case GemId.Onyx: return "+" + P(v) + " damage to enemies under 30% HP";
                case GemId.Opal: return P(v) + " chance: enemy deals -40% damage for 4s";
                case GemId.Diamond: return "Every " + Mathf.RoundToInt(v) + "th hit: next hit +150% damage";
                case GemId.Sardonyx: return P(v) + " chance when hit: -50% damage for 4s";
                case GemId.Peridot: return P(v) + " chance when hit: heal 3% HP/s for 4s";
                case GemId.Obsidian: return P(v) + " chance when hit: reflect 60% damage";
                default: return P(v) + " chance when hit: block the hit completely";
            }
        }

        /// <summary>Cộng hiệu ứng của 1 ngọc vào bonus. procMult chỉ áp cho ngọc "cơ hội" của vũ khí.</summary>
        public static void Apply(ref EquipBonus b, int id, int level, float procMult)
        {
            GemDef d = Get(id);
            float v = d.v[Mathf.Clamp(level, 1, 3) - 1];
            float c = d.armor ? v : v * procMult;
            switch (d.id)
            {
                case GemId.Ruby: b.atkPct += v; break;
                case GemId.Topaz: b.crit += c; break;
                case GemId.Garnet: b.lifesteal += v; break;
                case GemId.Amethyst: b.bleedChance += c; break;
                case GemId.Sapphire: b.slowChance += c; break;
                case GemId.Citrine: b.stunChance += c; break;
                case GemId.Emerald: b.hasteChance += c; break;
                case GemId.Moonstone: b.manaOnHit += v; break;
                case GemId.Jade: b.bombChance += c; break;
                case GemId.Onyx: b.executePct += v; break;
                case GemId.Opal: b.weakenChance += c; break;
                case GemId.Diamond: b.diamondN = Mathf.RoundToInt(v); break;
                case GemId.Sardonyx: b.shieldChance += c; break;
                case GemId.Peridot: b.regenChance += c; break;
                case GemId.Obsidian: b.reflectChance += c; break;
                default: b.blockChance += c; break;
            }
        }
    }
}
