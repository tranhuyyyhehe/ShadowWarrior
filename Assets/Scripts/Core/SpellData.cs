using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    public enum SpellSchool { Attack, Buff, Heal, Control }

    public enum SpellId
    {
        SlashWave, Quake, ChainLightning, ShadowRain,
        AtkBuff, IronSkin, Haste, Barrier,
        Heal, Regeneration, Purify, Phoenix,
        StunBolt, FrostZone, RepelPulse, BindingChains,
        FlameNova, SpearOfLight, MeteorFall,
        ManaSurge, BattleCry, Overdrive,
        ManaBloom, LifeSiphon, Sanctuary,
        GravityWell, ThunderSnare, TimeRift,
        // phép thêm cho đấu tay đôi (thêm cuối enum để không hỏng save)
        BloodPact, CounterStance, SoulLink, RadiantBurst, ShadowStep, VenomKunai, ThousandCuts,
        TwinShadow,
        // phép tối thượng - hàng 5 của cây
        Tempest, DragonFlame, MirrorAegis, AsuraForm, WarBanner, PhoenixRebirth, SacredRain, AbsoluteZero, PhantomBlades, BlackHole,
        // nhánh Nước - thêm cuối enum để save cũ không lệch
        AquaLance, MistVeil, Flood, Tsunami
    }

    public class SpellDef
    {
        public SpellId id;
        public string name;
        public SpellSchool school;
        public int tier;            // 1..5 (5 = tối thượng)
        public float mana;
        public float cooldown;
        public float coeff;         // hệ số theo loại phép (xem SpellController)
        public int shopPrice;       // 0 = không bán
        public string desc;
        public string mastery = ""; // hiệu ứng thêm riêng của phép khi đạt rank tối đa
        public int parent = -1;     // cây phép: phép cha (-1 = gốc)
        public int minLevel = 1;    // cấp nhân vật tối thiểu để học
        public float treeX, treeY;  // vị trí trên cây (cột, hàng)
        public bool removed;        // đã gỡ khỏi game (trùng hiệu ứng với phép khác) - giữ id để không hỏng save

        public Color SchoolColor
        {
            get
            {
                switch (school)
                {
                    case SpellSchool.Attack: return new Color32(0xE8, 0x6A, 0x3A, 0xFF);
                    case SpellSchool.Buff: return new Color32(0xE8, 0xC0, 0x3A, 0xFF);
                    case SpellSchool.Heal: return new Color32(0x4A, 0xC8, 0x6A, 0xFF);
                    default: return new Color32(0x4A, 0x9A, 0xE8, 0xFF);
                }
            }
        }
    }

    public static class Spells
    {
        public const int MaxRank = 3;
        public const int SlotCount = 4;
        public static readonly SpellDef[] All = Build();
        /// <summary>Các phép còn dùng trong game (bỏ phép đã gỡ) - dùng cho cây phép, shop, sổ phép, bot.</summary>
        public static readonly SpellDef[] Active = System.Array.FindAll(All, d => !d.removed);
        public static bool IsActive(int id) { return id >= 0 && id < All.Length && !All[id].removed; }

        static SpellDef[] Build()
        {
            var l = new List<SpellDef>
            {
                D(SpellId.SlashWave, "Slash Wave", SpellSchool.Attack, 1, 18, 6, 1.6f, 400, "A sword wave flies at the opponent. 1.6x ATK."),
                D(SpellId.Quake, "Quake", SpellSchool.Attack, 2, 32, 12, 1.4f, 1500, "Slams the ground around you (radius 3). 1.4x ATK and knocks the opponent down (boss: pushed back, stunned 0.6s)."),
                D(SpellId.ChainLightning, "Chain Lightning", SpellSchool.Attack, 3, 50, 14, 1.2f, 5200, "4 lightning strikes hit the opponent in a row. 1.2x ATK, -15% per strike, each strike slows briefly."),
                D(SpellId.ShadowRain, "Shadow Rain", SpellSchool.Attack, 4, 95, 40, 1.1f, 0, "Blades rain on the opponent and follow them for 3s. 6 hits of 1.1x ATK."),
                D(SpellId.AtkBuff, "ATK Buff", SpellSchool.Buff, 1, 20, 15, 0.15f, 400, "+15% ATK for 6s."),
                D(SpellId.IronSkin, "Iron Skin", SpellSchool.Buff, 2, 28, 16, 0.25f, 1500, "Take 25% less damage for 6s."),
                D(SpellId.Haste, "Haste", SpellSchool.Buff, 2, 28, 18, 0.30f, 1400, "+30% move speed, -25% attack cooldown for 6s."),
                D(SpellId.Barrier, "Barrier", SpellSchool.Buff, 3, 45, 22, 0.25f, 4800, "Shield worth 25% max HP for 8s."),
                D(SpellId.Heal, "Heal", SpellSchool.Heal, 1, 15, 15, 0.18f, 350, "Restore 18% max HP (at least 20)."),
                D(SpellId.Regeneration, "Regeneration", SpellSchool.Heal, 2, 30, 20, 0.30f, 1500, "Restore 30% max HP over 6s."),
                D(SpellId.Purify, "Purify", SpellSchool.Heal, 3, 40, 20, 0.15f, 0, "Heal 15%, remove debuffs, immune to control for 3s."),
                D(SpellId.Phoenix, "Phoenix Blessing", SpellSchool.Heal, 4, 100, 60, 0.60f, 0, "Restore 60% max HP and become invulnerable for 2s."),
                D(SpellId.StunBolt, "Stun Bolt", SpellSchool.Control, 1, 20, 10, 0.8f, 450, "A bolt hits the opponent. 0.8x ATK, stun 1.2s. Ignores shields."),
                D(SpellId.FrostZone, "Frost Zone", SpellSchool.Control, 2, 32, 16, 0.4f, 1600, "Frost follows the opponent for 4s: slows 50% (boss 25%) and deals 0.4x ATK per second."),
                D(SpellId.RepelPulse, "Repel Pulse", SpellSchool.Control, 3, 40, 18, 4f, 0, "0.9x ATK, pushes the opponent back 4 and stuns 0.8s (boss pushed 1.5)."),
                D(SpellId.BindingChains, "Binding Chains", SpellSchool.Control, 4, 90, 45, 1.0f, 0, "Chains bind the opponent: 1.0x ATK and stun 2s (boss: stun 1s, slowed 60% for 3s)."),
                D(SpellId.FlameNova, "Flame Nova", SpellSchool.Attack, 2, 34, 13, 1.2f, 1600, "Fire ring around you (radius 3). 1.2x ATK and burns the opponent for 3s."),
                D(SpellId.SpearOfLight, "Spear of Light", SpellSchool.Attack, 3, 48, 14, 2.4f, 5000, "A beam of light straight ahead (length 10). 2.4x ATK, ignores shields."),
                D(SpellId.MeteorFall, "Meteor Fall", SpellSchool.Attack, 4, 90, 38, 3.0f, 0, "After 0.8s a meteor lands on the opponent. 3.0x ATK and knocks down (boss stunned 0.8s)."),
                D(SpellId.ManaSurge, "Mana Surge", SpellSchool.Buff, 1, 5, 25, 30f, 450, "Restore 30 Mana instantly."),
                D(SpellId.BattleCry, "Battle Cry", SpellSchool.Buff, 3, 42, 24, 0.25f, 4800, "+25% ATK and take 15% less damage for 8s."),
                D(SpellId.Overdrive, "Overdrive", SpellSchool.Buff, 4, 85, 50, 0.40f, 0, "+40% ATK and Haste for 8s."),
                D(SpellId.ManaBloom, "Mana Bloom", SpellSchool.Heal, 2, 20, 18, 0.12f, 1400, "Restore 12% max HP and 15 Mana."),
                D(SpellId.LifeSiphon, "Life Siphon", SpellSchool.Heal, 3, 38, 20, 1.4f, 5000, "Drains the opponent (range 6) for 1.4x ATK and heals you for 70% of it."),
                D(SpellId.Sanctuary, "Sanctuary", SpellSchool.Heal, 4, 95, 55, 0.40f, 0, "Shield worth 40% max HP for 8s and control immunity for 3s."),
                D(SpellId.GravityWell, "Gravity Well", SpellSchool.Control, 2, 30, 15, 2.5f, 1500, "Pulls the opponent toward you (range 7, boss pulled 1), 0.7x ATK and slows 40% for 2s."),
                D(SpellId.ThunderSnare, "Thunder Snare", SpellSchool.Control, 3, 44, 20, 0.6f, 4800, "3 thunderbolts strike the opponent. Stun 1.5s (boss 0.8s), 0.6x ATK per bolt."),
                D(SpellId.TimeRift, "Time Rift", SpellSchool.Control, 4, 95, 50, 0.6f, 0, "Traps the opponent in slowed time for 5s: slowed 60% (boss 30%) and takes 15% more damage."),
                D(SpellId.BloodPact, "Blood Pact", SpellSchool.Buff, 3, 30, 22, 0.40f, 4600, "Pay 10% of your current HP: +40% ATK and Haste for 6s."),
                D(SpellId.CounterStance, "Counter Stance", SpellSchool.Buff, 4, 60, 30, 2.0f, 0, "For 2.5s the next hit is fully parried: strike back for 2.0x ATK and stun the attacker 1.2s."),
                D(SpellId.SoulLink, "Soul Link", SpellSchool.Heal, 4, 70, 40, 0.30f, 0, "For 8s your weapon hits heal you for 30% of the damage dealt, and gain a 15% max HP shield."),
                D(SpellId.RadiantBurst, "Radiant Burst", SpellSchool.Heal, 4, 75, 36, 1.6f, 0, "Holy light: heal 20% max HP and smite the opponent for 1.6x ATK (range 8)."),
                D(SpellId.ShadowStep, "Shadow Step", SpellSchool.Control, 2, 26, 12, 1.3f, 1600, "Teleport behind the opponent and slash: 1.3x ATK and stun 0.6s."),
                D(SpellId.VenomKunai, "Venom Kunai", SpellSchool.Control, 3, 34, 15, 0.8f, 4900, "Throw a poisoned kunai: 0.8x ATK, poison 25% ATK/s for 5s and slow 30% for 3s."),
                D(SpellId.ThousandCuts, "Thousand Cuts", SpellSchool.Control, 4, 95, 48, 0.55f, 0, "Vanish and strike the opponent from all sides: 6 slashes of 0.55x ATK, you are invulnerable meanwhile."),
                D(SpellId.TwinShadow, "Twin Shadow", SpellSchool.Buff, 4, 80, 45, 0.40f, 0, "For 8s a shadow twin repeats each of your weapon hits for 40% of the damage."),
                // ---- tối thượng ----
                D(SpellId.Tempest, "Tempest", SpellSchool.Attack, 5, 110, 50, 0.55f, 16000, "A storm gathers over the opponent: 8 lightning strikes over 2.4s, 0.55x ATK each, each slows briefly."),
                D(SpellId.DragonFlame, "Dragon Flame", SpellSchool.Attack, 5, 115, 52, 2.6f, 16500, "A fire dragon sweeps across the arena: 2.6x ATK and burns 50% ATK/s for 4s."),
                D(SpellId.MirrorAegis, "Mirror Aegis", SpellSchool.Buff, 5, 90, 50, 0.6f, 15000, "For 6s take 50% less damage and reflect 60% of each hit back at the attacker."),
                D(SpellId.AsuraForm, "Asura Form", SpellSchool.Buff, 5, 100, 55, 0.45f, 16000, "Awaken for 8s: +45% ATK, Haste and 12% lifesteal on weapon hits."),
                D(SpellId.WarBanner, "War Banner", SpellSchool.Buff, 5, 85, 48, 0.30f, 15000, "Plant a banner for 10s. Near it (range 4): +30% ATK, heal 2% max HP and gain 3 Mana per second."),
                D(SpellId.PhoenixRebirth, "Phoenix Rebirth", SpellSchool.Heal, 5, 110, 70, 0.25f, 17000, "Heal 25% max HP. For 15s, the first killing blow instead revives you with 50% HP."),
                D(SpellId.SacredRain, "Sacred Rain", SpellSchool.Heal, 5, 95, 50, 0.35f, 15500, "Holy rain for 8s: you heal 4% max HP per second and the opponent within 8 takes 0.35x ATK per second."),
                D(SpellId.AbsoluteZero, "Absolute Zero", SpellSchool.Control, 5, 105, 55, 1.8f, 16500, "Encase the opponent in ice for 2.5s (boss 1.2s), then shatter it for 1.8x ATK."),
                D(SpellId.PhantomBlades, "Phantom Blades", SpellSchool.Control, 5, 95, 50, 0.35f, 15500, "3 shadow blades orbit you for 8s and strike an opponent within 3.5 every 0.6s for 0.35x ATK."),
                D(SpellId.BlackHole, "Black Hole", SpellSchool.Control, 5, 120, 60, 0.5f, 17500, "A singularity swallows the opponent for 2s (pulled in, stunned, 5 hits of 0.5x ATK), then collapses for 1.5x ATK."),
                // ---- nhánh Nước ----
                D(SpellId.AquaLance, "Aqua Lance", SpellSchool.Attack, 1, 18, 7, 1.5f, 450, "A lance of water pierces the opponent: 1.5x ATK, soaks them and slows 20% for 3s."),
                D(SpellId.MistVeil, "Mist Veil", SpellSchool.Buff, 2, 30, 20, 0.35f, 1600, "Wrap yourself in mist for 5s: 35% chance to evade each hit, and every evade restores 6 Mana."),
                D(SpellId.Flood, "Flood", SpellSchool.Control, 4, 90, 45, 0.30f, 0, "The arena floods for 6s: the opponent takes 0.3x ATK per second and is slowed 30% (boss 15%). You drain 4 Mana per second from the water."),
                D(SpellId.Tsunami, "Tsunami", SpellSchool.Attack, 5, 110, 52, 2.4f, 16500, "A giant wave sweeps the arena: 2.4x ATK, carries the opponent to the far wall (boss pushed 2), knocks them down and soaks them."),
            };
            // Cây phép: gốc = Heal. T(id, cha, cấp tối thiểu, cột, hàng)
            T(l, SpellId.Heal, -1, 1, 5f, 0f);
            T(l, SpellId.SlashWave, SpellId.Heal, 3, 0.5f, 1f);
            T(l, SpellId.Quake, SpellId.SlashWave, 8, 0f, 2f);
            T(l, SpellId.FlameNova, SpellId.SlashWave, 10, 1f, 2f);
            T(l, SpellId.ChainLightning, SpellId.Quake, 15, 0f, 3f);
            T(l, SpellId.SpearOfLight, SpellId.FlameNova, 18, 1f, 3f);
            T(l, SpellId.MeteorFall, SpellId.SpearOfLight, 35, 1f, 4f);
            T(l, SpellId.AtkBuff, SpellId.Heal, 3, 3f, 1f);
            T(l, SpellId.IronSkin, SpellId.AtkBuff, 8, 2f, 2f);
            T(l, SpellId.ManaSurge, SpellId.AtkBuff, 5, 3f, 2f);
            T(l, SpellId.Haste, SpellId.AtkBuff, 8, 4f, 2f);
            T(l, SpellId.Barrier, SpellId.IronSkin, 15, 2f, 3f);
            T(l, SpellId.BattleCry, SpellId.Haste, 12, 4f, 3f);
            T(l, SpellId.Regeneration, SpellId.Heal, 8, 5f, 1f);
            T(l, SpellId.Purify, SpellId.Regeneration, 15, 5f, 2f);
            T(l, SpellId.LifeSiphon, SpellId.Regeneration, 16, 6f, 2f);
            T(l, SpellId.StunBolt, SpellId.Heal, 3, 8f, 1f);
            T(l, SpellId.FrostZone, SpellId.StunBolt, 8, 7f, 2f);
            T(l, SpellId.GravityWell, SpellId.StunBolt, 10, 9f, 2f);
            T(l, SpellId.RepelPulse, SpellId.FrostZone, 15, 7f, 3f);
            T(l, SpellId.BindingChains, SpellId.RepelPulse, 30, 7f, 4f);
            // Mastery riêng từng phép (mở ở rank tối đa)
            M(l, SpellId.SlashWave, "Bleeding wind: the wave shoves the opponent back and they bleed 25% ATK/s for 4s.");
            M(l, SpellId.Quake, "Stone skin: you gain a shield that absorbs 15% max HP for 5s.");
            M(l, SpellId.ChainLightning, "Recharge: refunds half of its Mana.");
            M(l, SpellId.ShadowRain, "A final giant blade falls: 1.5x ATK and knockdown.");
            M(l, SpellId.FlameNova, "Scorched earth: the burn deals 40% ATK/s for 4s.");
            M(l, SpellId.SpearOfLight, "The beam knocks the opponent down (boss: stun 0.6s).");
            M(l, SpellId.MeteorFall, "Starfall rush: your other spells finish 3s of their cooldown at once.");
            M(l, SpellId.AtkBuff, "Also grants Haste for the duration.");
            M(l, SpellId.IronSkin, "Also immune to stuns and slows for the duration.");
            M(l, SpellId.Haste, "Also +15% ATK for the duration.");
            M(l, SpellId.Barrier, "Also restores 25 Mana.");
            M(l, SpellId.ManaSurge, "Also heals 12% max HP.");
            M(l, SpellId.BattleCry, "The roar stuns the opponent within 4 for 0.8s.");
            M(l, SpellId.Overdrive, "Invulnerable for the first 1.5s.");
            M(l, SpellId.BloodPact, "No longer costs HP.");
            M(l, SpellId.CounterStance, "A successful counter also heals 15% max HP.");
            M(l, SpellId.Heal, "Also cleanses debuffs and blocks control for 2s.");
            M(l, SpellId.Regeneration, "Also take 15% less damage while it heals.");
            M(l, SpellId.Purify, "Also invulnerable for 1s.");
            M(l, SpellId.Phoenix, "Rebirth fury: +25% ATK for 6s.");
            M(l, SpellId.ManaBloom, "Restores double Mana.");
            M(l, SpellId.LifeSiphon, "The drained opponent is stunned 0.8s.");
            M(l, SpellId.Sanctuary, "Also +20% ATK for 8s.");
            M(l, SpellId.SoulLink, "Also grants Haste for 8s.");
            M(l, SpellId.RadiantBurst, "The holy light blinds: opponent stunned 1s.");
            M(l, SpellId.StunBolt, "Paralysis: after the stun the opponent stays slowed 50% for 3s.");
            M(l, SpellId.FrostZone, "Shatter at the end: 1.0x ATK and freeze 1.2s.");
            M(l, SpellId.RepelPulse, "The pulse knocks the opponent down (boss: stun +0.5s).");
            M(l, SpellId.BindingChains, "Bound opponent takes +20% damage for 4s.");
            M(l, SpellId.GravityWell, "The pull also stuns for 1s.");
            M(l, SpellId.ThunderSnare, "2 extra thunderbolts.");
            M(l, SpellId.TimeRift, "You also gain Haste for 5s.");
            M(l, SpellId.ShadowStep, "+30% ATK for 3s after the step.");
            M(l, SpellId.VenomKunai, "Paralytic venom: opponent stunned 1s.");
            M(l, SpellId.ThousandCuts, "Bloodletting: every cut heals you 1.5% max HP.");
            M(l, SpellId.TwinShadow, "The twin lasts 3s longer and each of its hits restores 2 Mana.");
            // phép mới vào các ô còn trống của cây
            T(l, SpellId.BloodPact, SpellId.ManaSurge, 18, 3f, 3f);
            T(l, SpellId.CounterStance, SpellId.BloodPact, 32, 3f, 4f);
            T(l, SpellId.SoulLink, SpellId.Purify, 30, 5f, 3f);
            T(l, SpellId.ShadowStep, SpellId.StunBolt, 9, 8f, 2f);
            T(l, SpellId.VenomKunai, SpellId.ShadowStep, 17, 8f, 3f);
            T(l, SpellId.ThousandCuts, SpellId.VenomKunai, 34, 8f, 4f);
            T(l, SpellId.TwinShadow, SpellId.Barrier, 33, 2f, 4f);
            // hàng 5: mỗi cột một phép tối thượng, mở từ cấp 40 (nhánh không cần dài bằng nhau - cột 0/4/6/9 ngắn hơn)
            T(l, SpellId.Tempest, SpellId.ChainLightning, 40, 0f, 5f);
            T(l, SpellId.DragonFlame, SpellId.MeteorFall, 42, 1f, 5f);
            T(l, SpellId.MirrorAegis, SpellId.TwinShadow, 40, 2f, 5f);
            T(l, SpellId.AsuraForm, SpellId.CounterStance, 44, 3f, 5f);
            T(l, SpellId.WarBanner, SpellId.BattleCry, 41, 4f, 5f);
            T(l, SpellId.PhoenixRebirth, SpellId.SoulLink, 46, 5f, 5f);
            T(l, SpellId.SacredRain, SpellId.LifeSiphon, 43, 6f, 5f);
            T(l, SpellId.AbsoluteZero, SpellId.BindingChains, 42, 7f, 5f);
            T(l, SpellId.PhantomBlades, SpellId.ThousandCuts, 44, 8f, 5f);
            T(l, SpellId.BlackHole, SpellId.GravityWell, 48, 9f, 5f);
            // Gỡ phép trùng vai trò / hiệu ứng (giữ id để save cũ không lệch; save cũ được hoàn Gold):
            // Shadow Rain (= Thousand Cuts / Phantom Blades), Thunder Snare (= Stun Bolt + Chain Lightning), Overdrive (= Blood Pact / Asura Form),
            // Sanctuary (= Barrier + Purify), Mana Bloom (= Mana Surge), Radiant Burst (= Life Siphon / Sacred Rain), Time Rift (= Frost Zone),
            // Phoenix Blessing (= Phoenix Rebirth, cùng đôi cánh lửa).
            SpellId[] removed = { SpellId.ShadowRain, SpellId.ThunderSnare, SpellId.Overdrive, SpellId.Sanctuary,
                                  SpellId.ManaBloom, SpellId.RadiantBurst, SpellId.TimeRift, SpellId.Phoenix };
            foreach (SpellId r in removed)
                for (int i = 0; i < l.Count; i++) if (l[i].id == r) { l[i].removed = true; l[i].parent = -1; }
            M(l, SpellId.Tempest, "The final strike stuns the opponent 1s.");
            M(l, SpellId.DragonFlame, "Dragon's blessing: heal 15% max HP and +25% ATK for 5s.");
            M(l, SpellId.MirrorAegis, "Also +20% ATK for the duration.");
            M(l, SpellId.AsuraForm, "Invulnerable for the first 1.5s and the twin shadow fights beside you.");
            M(l, SpellId.WarBanner, "Every 2s the banner burns an opponent within 4 for 0.5x ATK.");
            M(l, SpellId.PhoenixRebirth, "Revive with 80% HP instead.");
            M(l, SpellId.SacredRain, "Also cleanses debuffs and blocks control for the duration.");
            M(l, SpellId.AbsoluteZero, "The shattered opponent takes +25% damage for 4s.");
            M(l, SpellId.PhantomBlades, "When they fade, each blade explodes for 1.0x ATK.");
            M(l, SpellId.BlackHole, "The collapse knocks the opponent down (boss: stun 1s).");
            // nhánh Nước: cột 10, mở từ Heal. Không có hàng 3 - nhánh không cần dài bằng nhau
            T(l, SpellId.AquaLance, SpellId.Heal, 4, 10f, 1f);
            T(l, SpellId.MistVeil, SpellId.AquaLance, 12, 10f, 2f);
            T(l, SpellId.Flood, SpellId.MistVeil, 33, 10f, 4f);
            T(l, SpellId.Tsunami, SpellId.Flood, 45, 10f, 5f);
            M(l, SpellId.AquaLance, "The lance bursts on impact: a splash of 0.6x ATK.");
            M(l, SpellId.MistVeil, "Lasts 3s longer and the evade chance rises to 45%.");
            M(l, SpellId.Flood, "When the water drains it erupts: 1.2x ATK and stun 1s (boss 0.5s).");
            M(l, SpellId.Tsunami, "Undertow: the draining water drags the opponent back to you and stuns them 1.2s (boss 0.6s).");
            // Không còn phép "chỉ rơi từ boss": phép trước đây giá 0 nay bán bằng Gold, giá cao (bậc 3: 9000, bậc 4: 14000).
            // Boss vẫn cho chọn cuộn miễn phí lần đầu như cũ.
            for (int i = 0; i < l.Count; i++)
                if (l[i].shopPrice <= 0) l[i].shopPrice = l[i].tier >= 4 ? 14000 : 9000;
            return l.ToArray();
        }

        static void M(List<SpellDef> l, SpellId id, string text)
        {
            for (int i = 0; i < l.Count; i++) if (l[i].id == id) { l[i].mastery = text; return; }
        }

        static void T(List<SpellDef> l, SpellId id, SpellId parent, int minLevel, float x, float y)
        {
            T(l, id, (int)parent, minLevel, x, y);
        }

        static void T(List<SpellDef> l, SpellId id, int parent, int minLevel, float x, float y)
        {
            for (int i = 0; i < l.Count; i++)
                if (l[i].id == id) { l[i].parent = parent; l[i].minLevel = minLevel; l[i].treeX = x; l[i].treeY = y; return; }
        }

        static SpellDef D(SpellId id, string n, SpellSchool s, int t, float mana, float cd, float coeff, int price, string desc)
        {
            // phép tối thượng rẻ đi 20% (85-120 -> 68-96)
            if (t >= 5) mana = Mathf.Round(mana * 0.8f);
            return new SpellDef { id = id, name = n, school = s, tier = t, mana = mana, cooldown = cd, coeff = coeff, shopPrice = price, desc = desc };
        }

        public static SpellDef Get(int id) { return All[Mathf.Clamp(id, 0, All.Length - 1)]; }
        public static SpellDef Get(SpellId id) { return All[(int)id]; }

        /// <summary>Hệ số sức mạnh theo rank: R1 x1.0, R2 x1.3, R3 x1.6 (sát thương, hồi máu, khiên, thời gian khống chế).</summary>
        public static float RankEffect(int rank) { return 1f + 0.3f * (Mathf.Clamp(rank, 1, MaxRank) - 1); }
        /// <summary>Hồi chiêu theo rank: R1 100%, R2 88%, R3 76%.</summary>
        public static float RankCooldown(int rank) { return 1f - 0.12f * (Mathf.Clamp(rank, 1, MaxRank) - 1); }
        /// <summary>Mana theo rank: R3 rẻ hơn 15%.</summary>
        public static float RankMana(int rank) { return rank >= MaxRank ? 0.85f : 1f; }

        /// <summary>Thưởng "Mastery" riêng của phép, mở khi đạt rank tối đa.</summary>
        public static string Mastery(SpellDef d) { return "Mastery: " + d.mastery; }

        /// <summary>Danh sách cuộn có thể rơi từ boss lần đầu.</summary>
        public static int[] BossPool(int bossId)
        {
            switch (bossId)
            {
                case 1: return new[] { (int)SpellId.Quake, (int)SpellId.IronSkin, (int)SpellId.Haste, (int)SpellId.Regeneration, (int)SpellId.FrostZone,
                                       (int)SpellId.FlameNova, (int)SpellId.ShadowStep, (int)SpellId.GravityWell, (int)SpellId.MistVeil };
                case 2:
                case 3: return new[] { (int)SpellId.ChainLightning, (int)SpellId.Barrier, (int)SpellId.Purify, (int)SpellId.RepelPulse,
                                       (int)SpellId.SpearOfLight, (int)SpellId.BattleCry, (int)SpellId.LifeSiphon,
                                       (int)SpellId.BloodPact, (int)SpellId.VenomKunai, (int)SpellId.CounterStance };
                default: return new[] { (int)SpellId.BindingChains,
                                        (int)SpellId.MeteorFall,
                                        (int)SpellId.CounterStance, (int)SpellId.SoulLink, (int)SpellId.ThousandCuts,
                                        (int)SpellId.TwinShadow, (int)SpellId.Tempest, (int)SpellId.DragonFlame, (int)SpellId.MirrorAegis, (int)SpellId.AsuraForm,
                                        (int)SpellId.WarBanner, (int)SpellId.PhoenixRebirth, (int)SpellId.SacredRain, (int)SpellId.AbsoluteZero, (int)SpellId.PhantomBlades, (int)SpellId.BlackHole,
                                        (int)SpellId.Flood, (int)SpellId.Tsunami };
            }
        }
    }
}
