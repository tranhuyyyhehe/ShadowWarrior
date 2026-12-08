using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Nguyên tố của phép: phép tấn công / khống chế để lại "dấu" trên đối thủ, phép sau khác nguyên tố gây phản ứng (combo).</summary>
    public enum SpellElement { None, Lightning, Fire, Ice, Shadow, Holy, Force, Water }

    public enum ComboId
    {
        SteamBurst, ThermalShock, Shatter, Overload, Firestorm, Conduction, GlacierCrush, Eclipse, Twilight, NightChain,
        Execution, Empower, Resonance,
        Electrocute, FlashFreeze        // nguyên tố Nước
    }

    public class ComboDef
    {
        public ComboId id;
        public string name;
        public SpellElement mark, cast;     // dấu đang có trên đối thủ -> nguyên tố phép vừa dùng (None = điều kiện đặc biệt)
        public bool both;                  // đúng cả khi đảo thứ tự
        public string recipe;              // cách kích hoạt (hiện trong sổ)
        public string effect;              // hiệu ứng
        public string shortFx;             // hiệu ứng rút gọn (sổ ghi chú dạng icon)
        public string iconA, iconB, joint; // sổ ghi chú: icon điều kiện 1, icon điều kiện 2, ký hiệu nối ("+" hai chiều, ">" có thứ tự)
        public string Icon { get { return "combo_" + id.ToString().ToLower(); } }
        public Color color;
    }

    /// <summary>Bảng combo phép + nguyên tố của từng phép. Sổ ghi chú trong game (Spell Tree > Combo Notes) đọc từ đây.</summary>
    public static class SpellCombos
    {
        public const float MarkSeconds = 5f;      // dấu tồn tại bao lâu
        public const float ComboCooldown = 3f;    // giữa 2 combo
        public const int DiscoverGold = 500;      // thưởng lần đầu kích hoạt mỗi combo

        public static SpellElement ElementOf(SpellId id)
        {
            switch (id)
            {
                case SpellId.StunBolt: case SpellId.ChainLightning: case SpellId.ThunderSnare: case SpellId.Tempest: return SpellElement.Lightning;
                case SpellId.FlameNova: case SpellId.MeteorFall: case SpellId.DragonFlame: return SpellElement.Fire;
                case SpellId.FrostZone: case SpellId.AbsoluteZero: return SpellElement.Ice;
                case SpellId.ShadowRain: case SpellId.ShadowStep: case SpellId.VenomKunai: case SpellId.ThousandCuts:
                case SpellId.PhantomBlades: case SpellId.BlackHole: return SpellElement.Shadow;
                case SpellId.SpearOfLight: case SpellId.RadiantBurst: case SpellId.SacredRain: return SpellElement.Holy;
                case SpellId.Quake: case SpellId.RepelPulse: case SpellId.GravityWell: case SpellId.BindingChains: case SpellId.SlashWave: return SpellElement.Force;
                case SpellId.AquaLance: case SpellId.Flood: case SpellId.Tsunami: return SpellElement.Water;
            }
            return SpellElement.None;
        }

        static string[] upperNames;
        /// <summary>Tên viết hoa đã lưu sẵn (chip trạng thái gọi mỗi khung hình, tránh ToUpper() tạo chuỗi rác).</summary>
        public static string ElementNameUpper(SpellElement e)
        {
            if (upperNames == null)
            {
                var vals = (SpellElement[])System.Enum.GetValues(typeof(SpellElement));
                int max = 0; foreach (var v in vals) max = Mathf.Max(max, (int)v);
                upperNames = new string[max + 1];
                foreach (var v in vals) upperNames[(int)v] = ElementName(v).ToUpper();
            }
            int i = (int)e;
            return i >= 0 && i < upperNames.Length ? upperNames[i] : "NONE";
        }

        public static string ElementName(SpellElement e)
        {
            switch (e)
            {
                case SpellElement.Lightning: return "Lightning";
                case SpellElement.Fire: return "Fire";
                case SpellElement.Ice: return "Ice";
                case SpellElement.Shadow: return "Shadow";
                case SpellElement.Holy: return "Holy";
                case SpellElement.Force: return "Force";
                case SpellElement.Water: return "Water";
            }
            return "None";
        }

        public static Color ElementColor(SpellElement e)
        {
            switch (e)
            {
                case SpellElement.Lightning: return new Color(0.6f, 0.82f, 1f, 1f);
                case SpellElement.Fire: return new Color(1f, 0.5f, 0.18f, 1f);
                case SpellElement.Ice: return new Color(0.7f, 0.95f, 1f, 1f);
                case SpellElement.Shadow: return new Color(0.68f, 0.45f, 1f, 1f);
                case SpellElement.Holy: return new Color(1f, 0.92f, 0.55f, 1f);
                case SpellElement.Force: return new Color(0.85f, 0.72f, 0.5f, 1f);
                case SpellElement.Water: return new Color(0.45f, 0.78f, 1f, 1f);
            }
            return Color.white;
        }

        public static readonly ComboDef[] All =
        {
            C(ComboId.SteamBurst, "Steam Burst", SpellElement.Ice, SpellElement.Fire, false, "Ice mark, then a Fire spell", "The Fire spell deals +80% damage and the scalding steam stuns 0.6s (boss 0.3s).", new Color(0.95f, 0.95f, 1f)),
            C(ComboId.ThermalShock, "Thermal Shock", SpellElement.Fire, SpellElement.Ice, false, "Fire mark, then an Ice spell", "The Ice spell deals +60% damage and the opponent is slowed 50% for 3s.", new Color(1f, 0.7f, 0.6f)),
            C(ComboId.Shatter, "Shatter", SpellElement.Ice, SpellElement.Lightning, true, "Ice + Lightning (any order)", "The ice shatters: an extra hit of 1.5x ATK and stun 1s (boss 0.5s).", new Color(0.75f, 0.95f, 1f)),
            C(ComboId.Overload, "Overload", SpellElement.Fire, SpellElement.Lightning, true, "Fire + Lightning (any order)", "Explosion: an extra hit of 1.5x ATK and the opponent is blasted back.", new Color(1f, 0.6f, 0.3f)),
            C(ComboId.Firestorm, "Firestorm", SpellElement.Force, SpellElement.Fire, true, "Force + Fire (any order)", "A fire whirl: the opponent burns for 60% ATK per second for 4s.", new Color(1f, 0.45f, 0.15f)),
            C(ComboId.Conduction, "Conduction", SpellElement.Force, SpellElement.Lightning, true, "Force + Lightning (any order)", "The lightning arcs: 2 extra bolts of 0.6x ATK.", new Color(0.65f, 0.85f, 1f)),
            C(ComboId.GlacierCrush, "Glacier Crush", SpellElement.Ice, SpellElement.Force, true, "Ice + Force (any order)", "An extra hit of 1.2x ATK that knocks the opponent down (boss: stun 0.6s).", new Color(0.6f, 0.85f, 1f)),
            C(ComboId.Eclipse, "Eclipse", SpellElement.Shadow, SpellElement.Holy, false, "Shadow mark, then a Holy spell", "The Holy spell ignores DEF and deals +20% damage.", new Color(1f, 0.85f, 0.4f)),
            C(ComboId.Twilight, "Twilight", SpellElement.Holy, SpellElement.Shadow, false, "Holy mark, then a Shadow spell", "You heal 10% max HP and gain 15 Mana.", new Color(0.8f, 0.6f, 1f)),
            C(ComboId.NightChain, "Night Chain", SpellElement.Shadow, SpellElement.Shadow, false, "Shadow mark, then another Shadow spell", "Refunds 40% of the spell's Mana and cuts its cooldown by 30%.", new Color(0.6f, 0.4f, 1f)),
            C(ComboId.Execution, "Execution", SpellElement.None, SpellElement.None, false, "A big spell (power 2x or more) on a stunned or knocked-down opponent", "+50% damage.", new Color(1f, 0.3f, 0.25f)),
            C(ComboId.Empower, "Empower", SpellElement.None, SpellElement.None, false, "Any element spell while your ATK buff is active (ATK Buff, Battle Cry, Overdrive, Asura Form...)", "+25% damage.", new Color(1f, 0.75f, 0.3f)),
            C(ComboId.Resonance, "Resonance", SpellElement.None, SpellElement.None, false, "Any other two different elements within 5s", "+15% damage.", new Color(0.9f, 0.9f, 0.9f)),
            C(ComboId.Electrocute, "Electrocute", SpellElement.Water, SpellElement.Lightning, true, "Water + Lightning (any order)", "The soaked opponent is electrocuted: the Lightning spell deals +50% damage and stuns 0.8s (boss 0.4s).", new Color(0.55f, 0.85f, 1f)),
            C(ComboId.FlashFreeze, "Flash Freeze", SpellElement.Water, SpellElement.Ice, false, "Water mark, then an Ice spell", "The water freezes solid: the opponent is frozen 1.5s (boss 0.6s) and the Ice spell deals +30%.", new Color(0.75f, 0.95f, 1f)),
        };

        static ComboDef C(ComboId id, string n, SpellElement m, SpellElement c, bool both, string recipe, string effect, Color col)
        {
            return new ComboDef { id = id, name = n, mark = m, cast = c, both = both, recipe = recipe, effect = effect, color = col };
        }

        public static ComboDef Get(ComboId id) { return All[(int)id]; }

        public static string ElementIcon(SpellElement e) { return "elem_" + e.ToString().ToLower(); }

        static SpellCombos()
        {
            string[] fx = { "Fire +80%, stun", "Ice +60%, slow 50%", "+1.5x hit, stun 1s", "+1.5x blast, knock back", "Burn 60% ATK/s, 4s", "+2 lightning bolts",
                            "+1.2x hit, knockdown", "Ignore DEF, +20%", "Heal 10%, +15 Mana", "-40% Mana, -30% cooldown", "+50% damage", "+25% damage", "+15% damage",
                            "+50%, stun 0.8s", "Freeze 1.5s, +30%" };
            for (int i = 0; i < All.Length; i++)
            {
                ComboDef d = All[i];
                d.shortFx = fx[i];
                if (d.mark != SpellElement.None) { d.iconA = ElementIcon(d.mark); d.iconB = ElementIcon(d.cast); d.joint = d.both ? "+" : ">"; }
            }
            Get(ComboId.Execution).iconA = "spell_meteorfall"; Get(ComboId.Execution).iconB = "spell_stunbolt"; Get(ComboId.Execution).joint = "@";
            Get(ComboId.Empower).iconA = "spell_atkbuff"; Get(ComboId.Empower).iconB = "combo_resonance"; Get(ComboId.Empower).joint = ">";
            Get(ComboId.Resonance).iconA = "elem_holy"; Get(ComboId.Resonance).iconB = "elem_lightning"; Get(ComboId.Resonance).joint = "+";
        }

        /// <summary>Phản ứng nguyên tố giữa dấu đang có và phép vừa dùng; null nếu không có.</summary>
        public static ComboDef React(SpellElement mark, SpellElement cast)
        {
            if (mark == SpellElement.None || cast == SpellElement.None) return null;
            for (int i = 0; i < All.Length; i++)
            {
                ComboDef d = All[i];
                if (d.mark == SpellElement.None) continue;
                if (d.mark == mark && d.cast == cast) return d;
                if (d.both && d.mark == cast && d.cast == mark) return d;
            }
            return mark != cast ? Get(ComboId.Resonance) : null;
        }
    }
}
