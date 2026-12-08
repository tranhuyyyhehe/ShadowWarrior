using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    public enum ItemSlot { Weapon, Helmet, Armor, Pants, Boots }
    public enum ItemRarity { Common, Rare, Epic, Legendary, Mythic }
    public enum WeaponKind { Sword, Dagger, Spear, Greatsword, Staff, Kusarigama, Gloves, Boss }
    public enum WeaponTrait { None, Stun10, Bleed, RangeMana, ExecuteBonus, LifestealStun, Momentum, Opener, Frostbite, Thunderclap, Venom, Phantom, Berserk, Guardian, Arcane }

    [Serializable]
    public class ItemData
    {
        public string id;
        public string displayName;
        public ItemSlot slot;
        public int price;
        public int atk;
        public int def;
        public int hp;
        public float manaPerSecond;       // (tên cũ giữ cho save) = điểm "Mana gain": mỗi điểm +25% Mana nhận khi đánh/bị đánh/đỡ
        public ItemRarity rarity;

        public const float ManaGainPerPoint = 0.25f;
        public int ManaGainPct { get { return Mathf.RoundToInt(manaPerSecond * ManaGainPerPoint * 100f); } }
        public int tier;              // 1..5, cũng là chỉ số bộ (set = tier - 1)
        public WeaponKind weaponKind;
        public WeaponTrait trait;
        public float cooldownMult = 1f;   // hồi chiêu đánh
        public float rangeMult = 1f;      // tầm đánh
        public bool bossDrop;             // chỉ nhận khi thắng boss lần đầu, không bán ở shop
        public bool standalone;           // món lẻ: không thuộc bộ nào, không tính hiệu ứng bộ
        public string desc = "";
        public Sprite icon;

        public int setIndex = -1;         // bộ không theo bậc (Zephyr / Thornguard / Wraith); -1 = bộ của bậc (tier - 1)
        public int SetId { get { return standalone ? -1 : (setIndex >= 0 ? setIndex : tier - 1); } }
    }

    public class ItemDatabase : ScriptableObject
    {
        public List<ItemData> items = new List<ItemData>();

        public ItemData Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < items.Count; i++)
                if (items[i].id == id) return items[i];
            return null;
        }
    }

    /// <summary>Danh mục trang bị: 5 bộ x 5 món + 15 vũ khí kiểu khác + 5 vũ khí boss.</summary>
    public static class ItemCatalog
    {
        public const int SlotCount = 5;
        // 5 bộ đầu = 5 bậc (tier). Bản 3.19 thêm 3 bộ riêng (setIndex 5..7), mỗi bộ thuộc 1 bậc ở SetTierOf.
        public static readonly string[] SetNames = { "Iron", "Crimson", "Nightfall", "Sun", "Eclipse", "Zephyr", "Thornguard", "Wraith" };
        public static readonly string[] SetThemes = { "Defense", "Lifesteal", "Speed", "Magic", "Hybrid", "Evasion", "Counter", "Critical" };
        public static int SetCount { get { return SetNames.Length; } }
        public static readonly int[] SetTierOf = { 1, 2, 3, 4, 5, 3, 4, 5 };
        public static readonly string[] SlotNames = { "Weapon", "Helmet", "Armor", "Leggings", "Boots" };
        static readonly string[] SlotIds = { "sword", "helm", "armor", "legs", "boots" };
        static readonly string[] SlotLabels = { "Sword", "Helm", "Armor", "Leggings", "Boots" };
        static readonly int[] SetPrice = { 1200, 4500, 8500, 12500, 17500 };
        static readonly int[] WeaponAtk = { 10, 24, 42, 65, 95 };
        static readonly int[] DefBudget = { 6, 14, 24, 36, 50 };
        static readonly int[] HpBudget = { 20, 60, 120, 200, 300 };
        static readonly float[] BootsMana = { 0.2f, 0.4f, 0.6f, 0.8f, 1.0f };
        static readonly ItemRarity[] Rarity = { ItemRarity.Common, ItemRarity.Rare, ItemRarity.Epic, ItemRarity.Legendary, ItemRarity.Mythic };
        // Tỉ lệ ngân sách theo ô: weapon, helm, armor, legs, boots
        static readonly float[] PriceShare = { 0.30f, 0.15f, 0.25f, 0.18f, 0.12f };
        static readonly float[] DefShare = { 0f, 0.20f, 0.35f, 0.25f, 0.20f };
        static readonly float[] HpShare = { 0f, 0.20f, 0.35f, 0.25f, 0.20f };

        /// <summary>Mô tả bonus [bộ][mốc 2,3,4,5].</summary>
        public static readonly string[][] SetBonusText =
        {
            new[] { "+20 max HP", "Blocking takes 25% damage instead of 30%", "Perfect block window 0.2s -> 0.3s", "After a block, next strike within 2s deals +30% damage" },
            new[] { "3% lifesteal", "Combo finishers heal 4% max HP", "Below 40% HP: +15% ATK and 6% lifesteal", "Every 10th hit heals 8% max HP" },
            new[] { "+10% move speed", "-8% attack cooldown", "+20% attack speed for 3s after you block a hit", "+12% move speed; every 6th hit in a row deals +40% damage" },
            new[] { "Spell cooldown -10%", "+20% max Mana", "Mana gain +30%, spell damage +15%", "After a spell: +20% ATK for 3s and next spell costs 30% less" },
            new[] { "+7% all stats", "+10% damage to Elites and Bosses", "Once per level: shield of 25% max HP when HP < 30%", "+12% all stats; once per level, revive with 30% HP and 2s invulnerability" },
            new[] { "8% chance to evade any hit; +6% move speed", "Each dodge (crouch under a high attack or evade) restores 6 Mana; next strike within 2s deals +30%", "Evade chance 15%; after a dodge: +25% attack speed for 2s", "Evade chance 20%; every dodge sends a wind slash back at the attacker (80% ATK)" },
            new[] { "+10% DEF; 15% of damage taken is reflected", "Blocking a hit strikes back for 50% ATK", "Perfect blocks heal 5% max HP", "After a block, next strike within 2s deals +40%" },
            new[] { "+8% critical chance", "Critical hits deal 2.5x instead of 2x", "Critical hits restore 4 Mana and 2% max HP", "+10% critical chance; every 5th hit in a row is a sure critical" }
        };
        public static readonly int[] SetTiers = { 2, 3, 4, 5 };

        static ItemDatabase cached;

        public static ItemDatabase Build()
        {
            if (cached != null) return cached;
            var db = ScriptableObject.CreateInstance<ItemDatabase>();
            for (int t = 0; t < 5; t++)
            {
                string n = SetNames[t];
                for (int s = 1; s < SlotCount; s++)       // giáp 4 ô; vũ khí của bộ ở bảng TierWeapons bên dưới
                {
                    int atk = s == 0 ? WeaponAtk[t] : 0;
                    int def = Mathf.RoundToInt(DefBudget[t] * DefShare[s]);
                    int hp = Mathf.RoundToInt(HpBudget[t] * HpShare[s]);
                    float mana = s == 4 ? BootsMana[t] : 0f;
                    int price = Mathf.RoundToInt(SetPrice[t] * PriceShare[s]);
                    ItemData made = Make(n.ToLower() + "_" + SlotIds[s], s == 0 ? WeaponName(WeaponKind.Sword, t) : n + " " + SlotLabels[s], (ItemSlot)s, t, price, atk, def, hp, mana);
                    if (s == 0) made.desc = WeaponStyle.For(WeaponKind.Sword).blurb;
                    Add(db, made);
                }
                // vũ khí của bộ: mỗi bậc chỉ 3 loại, phần lớn có 1 nội tại nhỏ theo chủ đề bộ
                foreach (TierWeapon tw in TierWeapons)
                    if (tw.tier == t) AddTierWeapon(db, n, t, tw.kind, tw.trait);
            }
            AddBoss(db, "boss1_cleaver", "Brute's Cleaver", 0, 12, WeaponTrait.Stun10, "10% chance to stun on hit");
            AddBoss(db, "boss2_fang", "Duelist's Fang", 1, 28, WeaponTrait.Bleed, "Hits cause bleeding: 20% ATK per second for 3s");
            AddBoss(db, "boss3_glaive", "Marksman's Glaive", 2, 48, WeaponTrait.RangeMana, "+20% range, +2 Mana per hit");
            AddBoss(db, "boss4_edge", "Caster's Edge", 3, 75, WeaponTrait.ExecuteBonus, "+25% damage to enemies below 30% HP");
            AddBoss(db, "boss5_blade", "Final Blade", 4, 109, WeaponTrait.LifestealStun, "5% lifesteal, 8% chance to stun");
            AddExtraSets(db);
            AddUniques(db);
            AddUniques2(db);
            AddLegendaries(db);
            cached = db;
            return db;
        }

        static void Add(ItemDatabase db, ItemData it)
        {
            it.icon = Icons.Get(it.id);
            db.items.Add(it);
        }

        static ItemData Make(string id, string name, ItemSlot slot, int tier, int price, int atk, int def, int hp, float mana)
        {
            return new ItemData
            {
                id = id, displayName = name, slot = slot, tier = tier + 1, price = price, atk = atk, def = def, hp = hp,
                manaPerSecond = mana, rarity = Rarity[tier], weaponKind = WeaponKind.Sword
            };
        }

        public static string KindLabel(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Sword: return "Long Sword";
                case WeaponKind.Dagger: return "Dagger";
                case WeaponKind.Spear: return "Spear";
                case WeaponKind.Greatsword: return "Odachi";
                case WeaponKind.Staff: return "Bo Staff";
                case WeaponKind.Kusarigama: return "Kusarigama";
                case WeaponKind.Gloves: return "Gauntlets";
                default: return "Boss weapon";
            }
        }

        // Tên riêng cho từng vũ khí [loại][bộ]; id giữ nguyên để không hỏng save.
        static readonly string[][] WeaponNames =
        {
            new[] { "Iron Katana", "Bloodthorn", "Duskreaver", "Sunsplitter", "Eclipse Blade" },
            new[] { "Iron Tanto", "Crimson Fang", "Shadowneedle", "Sunstinger", "Void Kris" },
            new[] { "Iron Yari", "Bloodspire", "Nightpiercer", "Sunlance", "Eclipse Glaive" },
            new[] { "Iron Cleaver", "Crimson Ravager", "Nightfall Executioner", "Sunforged Odachi", "Eclipse Doom" },
            new[] { "Iron Bo", "Crimson Rod", "Nightwood Staff", "Sunstaff", "Eclipse Scepter" },
            new[] { "Iron Chain-Sickle", "Bloodchain", "Nightreaper", "Sunchain", "Eclipse Reaper" },
            new[] { "Iron Fists", "Crimson Knuckles", "Nightclaws", "Sunfist", "Eclipse Gauntlets" }
        };

        static string WeaponName(WeaponKind k, int t)
        {
            int i = k == WeaponKind.Sword ? 0 : k == WeaponKind.Dagger ? 1 : k == WeaponKind.Spear ? 2 : k == WeaponKind.Greatsword ? 3 : k == WeaponKind.Staff ? 4 : k == WeaponKind.Kusarigama ? 5 : 6;
            return WeaponNames[i][t];
        }

        struct TierWeapon { public int tier; public WeaponKind kind; public WeaponTrait trait; public TierWeapon(int t, WeaponKind k, WeaponTrait tr) { tier = t; kind = k; trait = tr; } }

        /// <summary>
        /// Vũ khí bán theo bậc: mỗi bậc 3 loại (mỗi loại xuất hiện ở 2-3 bậc), id giữ dạng bộ_loại như cũ.
        /// Nội tại nhỏ theo chủ đề bộ: Crimson chảy máu, Nightfall nhanh / kết liễu, Sun phép, Eclipse lai.
        /// </summary>
        static readonly TierWeapon[] TierWeapons =
        {
            new TierWeapon(0, WeaponKind.Sword, WeaponTrait.None), new TierWeapon(0, WeaponKind.Dagger, WeaponTrait.None), new TierWeapon(0, WeaponKind.Staff, WeaponTrait.None),
            new TierWeapon(1, WeaponKind.Sword, WeaponTrait.Bleed), new TierWeapon(1, WeaponKind.Spear, WeaponTrait.None), new TierWeapon(1, WeaponKind.Gloves, WeaponTrait.Momentum),
            new TierWeapon(2, WeaponKind.Greatsword, WeaponTrait.Stun10), new TierWeapon(2, WeaponKind.Kusarigama, WeaponTrait.None), new TierWeapon(2, WeaponKind.Dagger, WeaponTrait.ExecuteBonus),
            new TierWeapon(3, WeaponKind.Spear, WeaponTrait.RangeMana), new TierWeapon(3, WeaponKind.Staff, WeaponTrait.Opener), new TierWeapon(3, WeaponKind.Gloves, WeaponTrait.None),
            new TierWeapon(4, WeaponKind.Sword, WeaponTrait.Momentum), new TierWeapon(4, WeaponKind.Greatsword, WeaponTrait.ExecuteBonus), new TierWeapon(4, WeaponKind.Kusarigama, WeaponTrait.Bleed),
        };

        static string SmallTraitText(WeaponTrait t)
        {
            switch (t)
            {
                case WeaponTrait.Bleed: return "Hits cause bleeding (20% ATK per second for 3s).";
                case WeaponTrait.Momentum: return "Momentum: each hit in a row +5% damage (max +30%).";
                case WeaponTrait.Stun10: return "10% chance to stun on hit.";
                case WeaponTrait.ExecuteBonus: return "+25% damage to foes below 30% HP.";
                case WeaponTrait.RangeMana: return "+20% range, +2 Mana per hit.";
                case WeaponTrait.Opener: return "Opener: +35% damage to foes above 70% HP.";
            }
            return "";
        }

        static void AddTierWeapon(ItemDatabase db, string set, int t, WeaponKind kind, WeaponTrait trait)
        {
            float a, cd, rg;
            KindStats(kind, out a, out cd, out rg);
            if (trait != WeaponTrait.None) a *= 0.95f;                // nội tại bù 5% ATK
            int price = Mathf.RoundToInt(SetPrice[t] * PriceShare[0] * (kind == WeaponKind.Sword ? 1f : 1.2f));
            ItemData it = Make(set.ToLower() + "_" + kind.ToString().ToLower(), WeaponName(kind, t), ItemSlot.Weapon, t, price, Mathf.RoundToInt(WeaponAtk[t] * a), 0, 0, 0f);
            it.weaponKind = kind;
            it.cooldownMult = cd;
            it.rangeMult = rg;
            it.trait = trait;
            string blurb = WeaponStyle.For(kind).blurb + (kind == WeaponKind.Dagger ? ", +6% move speed" : "");
            string tt = SmallTraitText(trait);
            it.desc = blurb + (tt.Length > 0 ? ". " + tt : "");
            Add(db, it);
        }

        /// <summary>Vũ khí bộ đã bỏ ở bản 3.0 (mỗi bậc chỉ còn 3 loại): đổi sang cùng loại ở bậc gần nhất (ưu tiên bậc thấp hơn). null = không phải vũ khí bộ.</summary>
        public static string ReplaceRemovedWeapon(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            int us = id.IndexOf("_");
            if (us <= 0) return null;
            int tier = System.Array.IndexOf(SetNames, char.ToUpper(id[0]) + id.Substring(1, us - 1));
            if (tier < 0 || tier >= 5) return null;      // bộ thêm từ bản 3.19 (Zephyr...) không có vũ khí bị bỏ
            WeaponKind kind;
            try { kind = (WeaponKind)System.Enum.Parse(typeof(WeaponKind), id.Substring(us + 1), true); } catch { return null; }
            int best = -1, bestD = 99;
            foreach (TierWeapon tw in TierWeapons)
            {
                if (tw.kind != kind) continue;
                int d = tw.tier <= tier ? (tier - tw.tier) * 2 : (tw.tier - tier) * 2 + 1;
                if (d < bestD) { bestD = d; best = tw.tier; }
            }
            return best < 0 ? null : SetNames[best].ToLower() + "_" + kind.ToString().ToLower();
        }

        /// <summary>
        /// 3 bộ mới không theo bậc. Chỉ số giáp = 95% bộ cùng bậc (hiệu ứng bộ mạnh), vũ khí như vũ khí bậc cùng loại.
        /// Zephyr (né, bậc 3, dao găm), Thornguard (phản đòn, bậc 4, găng), Wraith (chí mạng, bậc 5, kiếm).
        /// </summary>
        static void AddExtraSets(ItemDatabase db)
        {
            ExtraSet(db, 5, WeaponKind.Dagger, "Zephyr Fang", new[] { "Zephyr Hood", "Zephyr Vest", "Zephyr Wraps", "Zephyr Striders" });
            ExtraSet(db, 6, WeaponKind.Gloves, "Thornguard Knuckles", new[] { "Thornguard Helm", "Thornguard Plate", "Thornguard Greaves", "Thornguard Sabatons" });
            ExtraSet(db, 7, WeaponKind.Sword, "Wraith Katana", new[] { "Wraith Cowl", "Wraith Shroud", "Wraith Leggings", "Wraith Treads" });
        }

        static readonly string[] ExtraSlotIds = { "", "helm", "armor", "legs", "boots" };

        static void ExtraSet(ItemDatabase db, int set, WeaponKind kind, string weaponName, string[] armorNames)
        {
            int t = SetTierOf[set] - 1;
            string pre = SetNames[set].ToLower();
            float a, cd, rg;
            KindStats(kind, out a, out cd, out rg);
            ItemData w = Make(pre + "_" + kind.ToString().ToLower(), weaponName, ItemSlot.Weapon, t,
                Mathf.RoundToInt(SetPrice[t] * PriceShare[0] * 1.25f), Mathf.RoundToInt(WeaponAtk[t] * a), 0, 0, 0f);
            w.weaponKind = kind; w.cooldownMult = cd; w.rangeMult = rg; w.setIndex = set;
            w.desc = WeaponStyle.For(kind).blurb + (kind == WeaponKind.Dagger ? ", +6% move speed" : "");
            Add(db, w);
            for (int s = 1; s < SlotCount; s++)
            {
                int def = Mathf.RoundToInt(DefBudget[t] * DefShare[s] * 0.95f);
                int hp = Mathf.RoundToInt(HpBudget[t] * HpShare[s] * 0.95f);
                float mana = s == 4 ? BootsMana[t] : 0f;
                ItemData it = Make(pre + "_" + ExtraSlotIds[s], armorNames[s - 1], (ItemSlot)s, t, Mathf.RoundToInt(SetPrice[t] * PriceShare[s] * 1.25f), 0, def, hp, mana);
                it.setIndex = set;
                Add(db, it);
            }
        }

        static void AddBoss(ItemDatabase db, string id, string name, int tier, int atk, WeaponTrait trait, string desc)
        {
            ItemData it = Make(id, name, ItemSlot.Weapon, tier, 0, atk, 0, 0, 0f);
            it.weaponKind = WeaponKind.Boss;
            it.trait = trait;
            it.bossDrop = true;
            it.desc = desc;
            it.price = Mathf.RoundToInt(SetPrice[tier] * 0.35f);   // chỉ để tính giá bán lại
            Add(db, it);
        }

        /// <summary>Món lẻ không đi theo bộ: bậc chỉ dùng để mở khoá shop, độ hiếm và số ô ngọc.</summary>
        static void AddUniques(ItemDatabase db)
        {
            Unique(db, "u_bloodletter", "Bloodletter", ItemSlot.Weapon, 2, 3000, 28, 0, 0, 0f, WeaponKind.Sword, WeaponTrait.Bleed, 1f, 1f, "Hits cause bleeding. No set bonus.");
            Unique(db, "u_stormpiercer", "Stormpiercer", ItemSlot.Weapon, 3, 6100, 46, 0, 0, 0f, WeaponKind.Spear, WeaponTrait.RangeMana, 1.1f, 1.7f, "Longer thrust, +2 Mana per hit. No set bonus.");
            Unique(db, "u_skullsplitter", "Skullsplitter", ItemSlot.Weapon, 3, 6700, 84, 0, 0, 0f, WeaponKind.Greatsword, WeaponTrait.Stun10, 1.45f, 1.35f, "Heavy smash with 10% stun. No set bonus.");
            Unique(db, "u_whispertwins", "Whisper Twins", ItemSlot.Weapon, 4, 9900, 37, 0, 0, 0f, WeaponKind.Dagger, WeaponTrait.ExecuteBonus, 0.65f, 0.8f, "+25% damage to enemies below 30% HP. No set bonus.");
            Unique(db, "u_soulchain", "Soulchain", ItemSlot.Weapon, 5, 13900, 90, 0, 0, 0f, WeaponKind.Kusarigama, WeaponTrait.LifestealStun, 1.1f, 2.4f, "5% lifesteal, 8% stun. No set bonus.");
            Unique(db, "u_travelerhood", "Traveler's Hood", ItemSlot.Helmet, 1, 450, 0, 1, 8, 0.4f, WeaponKind.Sword, WeaponTrait.None, 1f, 1f, "Light hood: +10% Mana gained in combat. No set bonus.");
            Unique(db, "u_duelistmask", "Duelist Mask", ItemSlot.Helmet, 3, 3000, 10, 3, 18, 0f, WeaponKind.Sword, WeaponTrait.None, 1f, 1f, "Trades defense for attack. No set bonus.");
            Unique(db, "u_berserkervest", "Berserker Vest", ItemSlot.Armor, 2, 2100, 8, 2, 16, 0f, WeaponKind.Sword, WeaponTrait.None, 1f, 1f, "Offensive armor. No set bonus.");
            Unique(db, "u_wardenplate", "Warden Plate", ItemSlot.Armor, 4, 9000, 0, 18, 105, 0f, WeaponKind.Sword, WeaponTrait.None, 1f, 1f, "Heavy plate, high defense and HP. No set bonus.");
            Unique(db, "u_windstep", "Windstep Hakama", ItemSlot.Pants, 3, 3300, 0, 4, 35, 0.5f, WeaponKind.Sword, WeaponTrait.None, 1f, 1f, "Light leggings: +13% Mana gained in combat. No set bonus.");
            Unique(db, "u_skyrunner", "Skyrunner Boots", ItemSlot.Boots, 5, 5200, 0, 6, 40, 1.6f, WeaponKind.Sword, WeaponTrait.None, 1f, 1f, "+40% Mana gained from hits, blocks and taking damage. No set bonus.");
        }

        /// <summary>Món lẻ thêm ở bản 2.6: 2 vũ khí có nội tại mới + 3 món giáp có hiệu ứng riêng (xem PlayerProgress.Bonus).</summary>
        static void AddUniques2(ItemDatabase db)
        {
            Unique(db, "u_moonpetal", "Moonpetal Katana", ItemSlot.Weapon, 2, 3200, 25, 0, 0, 0f, WeaponKind.Sword, WeaponTrait.Momentum, 1f, 1f, "Momentum: each hit in a row deals +5% damage (max +30%), lost when you get hit. No set bonus.");
            Unique(db, "u_dawnbreaker", "Dawnbreaker Staff", ItemSlot.Weapon, 4, 9600, 64, 0, 0, 0f, WeaponKind.Staff, WeaponTrait.Opener, 1f, 1.45f, "Opener: +35% damage to opponents above 70% HP. No set bonus.");
            Unique(db, "u_phantomgreaves", "Phantom Greaves", ItemSlot.Boots, 2, 1900, 0, 2, 10, 0.4f, WeaponKind.Sword, WeaponTrait.None, 1f, 1f, "+8% move speed, +10% Mana gained in combat. No set bonus.");
            Unique(db, "u_thornmail", "Thornmail", ItemSlot.Armor, 3, 5200, 0, 7, 36, 0f, WeaponKind.Sword, WeaponTrait.None, 1f, 1f, "25% chance to reflect 60% of a hit back at the attacker. No set bonus.");
            Unique(db, "u_onimask", "Oni Mask", ItemSlot.Helmet, 4, 8800, 6, 5, 30, 0f, WeaponKind.Sword, WeaponTrait.None, 1f, 1f, "+8% critical chance (crits deal double damage). No set bonus.");
        }

        /// <summary>Hệ số ATK / hồi đòn / tầm theo loại vũ khí (giống bản vũ khí theo bộ).</summary>
        static void KindStats(WeaponKind k, out float atk, out float cd, out float range)
        {
            switch (k)
            {
                case WeaponKind.Dagger: atk = 0.5f; cd = 0.7f; range = 0.8f; break;      // tầm (x1.5 đơn vị): găng 1.05 < dao 1.2 < kiếm 1.5 < đại đao 1.95 < gậy 2.1 < giáo 2.4 < xích liềm 3.45
                case WeaponKind.Spear: atk = 1f; cd = 1f; range = 1.6f; break;
                case WeaponKind.Greatsword: atk = 1.8f; cd = 1.4f; range = 1.3f; break;
                case WeaponKind.Staff: atk = 0.95f; cd = 1f; range = 1.4f; break;
                case WeaponKind.Kusarigama: atk = 0.9f; cd = 1.12f; range = 2.3f; break;   // 0.85 -> 0.9
                case WeaponKind.Gloves: atk = 0.6f; cd = 0.85f; range = 0.7f; break;
                default: atk = 1f; cd = 1f; range = 1f; break;
            }
        }

        /// <summary>Vũ khí huyền thoại: 2 món mỗi loại, mỗi món một nội tại mới. ATK ~ 92% vũ khí cùng bậc vì nội tại đã mạnh.</summary>
        static void AddLegendaries(ItemDatabase db)
        {
            L(db, "lg_frostfang", "Frostfang Katana", 3, WeaponKind.Sword, WeaponTrait.Frostbite);
            L(db, "lg_raijin", "Raijin's Edge", 5, WeaponKind.Sword, WeaponTrait.Thunderclap);
            L(db, "lg_vipertwins", "Viper Twins", 3, WeaponKind.Dagger, WeaponTrait.Venom);
            L(db, "lg_ghostwhisper", "Ghostwhisper", 5, WeaponKind.Dagger, WeaponTrait.Phantom);
            L(db, "lg_thunderspire", "Thunderspire", 4, WeaponKind.Spear, WeaponTrait.Thunderclap);
            L(db, "lg_serpentspear", "Serpent Fang Spear", 5, WeaponKind.Spear, WeaponTrait.Venom);
            L(db, "lg_onicleaver", "Oni Cleaver", 4, WeaponKind.Greatsword, WeaponTrait.Berserk);
            L(db, "lg_mountain", "Mountain Breaker", 5, WeaponKind.Greatsword, WeaponTrait.Guardian);
            L(db, "lg_sagestaff", "Sage's Staff", 3, WeaponKind.Staff, WeaponTrait.Arcane);
            L(db, "lg_stormstaff", "Storm God Staff", 5, WeaponKind.Staff, WeaponTrait.Thunderclap);
            L(db, "lg_serpentchain", "Serpent Chain", 4, WeaponKind.Kusarigama, WeaponTrait.Venom);
            L(db, "lg_specterchain", "Specter Chain", 5, WeaponKind.Kusarigama, WeaponTrait.Phantom);
            L(db, "lg_tigerclaws", "Tiger Claws", 3, WeaponKind.Gloves, WeaponTrait.Berserk);
            L(db, "lg_frostknuckles", "Frost Knuckles", 5, WeaponKind.Gloves, WeaponTrait.Frostbite);
            // giáp huyền thoại: chỉ số = 85% món cùng ô cùng bậc của bộ, đổi lại có hiệu ứng riêng (PlayerProgress.Bonus)
            LA(db, "lg_dragonhelm", "Dragonscale Helm", ItemSlot.Helmet, 4, "+12% critical chance (crits deal double damage).");
            LA(db, "lg_kitsunemask", "Kitsune Mask", ItemSlot.Helmet, 5, "Spell cooldowns -15%, +20% max Mana.");
            LA(db, "lg_roninhaori", "Ronin's Haori", ItemSlot.Armor, 3, "5% lifesteal on weapon hits.");
            LA(db, "lg_shogunplate", "Shogun Plate", ItemSlot.Armor, 5, "Blocking takes only 15% damage; perfect block window +0.1s.");
            LA(db, "lg_windhakama", "Wind Hakama", ItemSlot.Pants, 4, "+12% move speed, -8% attack cooldown.");
            LA(db, "lg_bloodgreaves", "Bloodbound Greaves", ItemSlot.Pants, 5, "Below 40% HP: +25% ATK and 5% lifesteal.");
            LA(db, "lg_shadowtabi", "Shadowstep Tabi", ItemSlot.Boots, 3, "+10% move speed; after a block your next strike within 2s deals +25%.");
            LA(db, "lg_celestial", "Celestial Sandals", ItemSlot.Boots, 5, "+12% damage to Elites and Bosses, spells +8% damage.");
        }

        static void LA(ItemDatabase db, string id, string name, ItemSlot slot, int tier, string effect)
        {
            int s = (int)slot;
            int def = Mathf.RoundToInt(DefBudget[tier - 1] * DefShare[s] * 0.85f);
            int hp = Mathf.RoundToInt(HpBudget[tier - 1] * HpShare[s] * 0.85f);
            float mana = slot == ItemSlot.Boots ? BootsMana[tier - 1] : 0f;
            int price = Mathf.RoundToInt(SetPrice[tier - 1] * PriceShare[s] * 1.5f);
            Unique(db, id, name, slot, tier, price, 0, def, hp, mana, WeaponKind.Sword, WeaponTrait.None, 1f, 1f, "Legendary " + SlotNames[s].ToLower() + ". " + effect + " No set bonus.");
            db.items[db.items.Count - 1].rarity = ItemRarity.Mythic;
        }

        public static string TraitText(WeaponTrait t)
        {
            switch (t)
            {
                case WeaponTrait.Frostbite: return "Frostbite: 25% chance to chill (slow 40% for 2s); hits on a chilled foe deal +15% damage.";
                case WeaponTrait.Thunderclap: return "Thunderclap: every 5th hit calls lightning for +80% ATK.";
                case WeaponTrait.Venom: return "Venom: each hit adds a poison stack (max 5): 6% ATK per second per stack for 4s.";
                case WeaponTrait.Phantom: return "Phantom: 18% chance that a shadow strikes again for 50% damage.";
                case WeaponTrait.Berserk: return "Berserk: +1% damage for every 2% HP you are missing (max +40%).";
                case WeaponTrait.Guardian: return "Guardian: after a block or clash, your next hit deals +35% and heals 3% max HP.";
                case WeaponTrait.Arcane: return "Arcane: +3 Mana per hit, spells deal +15% damage.";
            }
            return "";
        }

        static void L(ItemDatabase db, string id, string name, int tier, WeaponKind kind, WeaponTrait trait)
        {
            float a, cd, rg;
            KindStats(kind, out a, out cd, out rg);
            int atk = Mathf.RoundToInt(WeaponAtk[tier - 1] * a * 0.92f);
            int price = Mathf.RoundToInt(SetPrice[tier - 1] * 0.45f);
            Unique(db, id, name, ItemSlot.Weapon, tier, price, atk, 0, 0, 0f, kind, trait, cd, rg, "Legendary " + KindLabel(kind) + ". " + TraitText(trait) + " No set bonus.");
            db.items[db.items.Count - 1].rarity = ItemRarity.Mythic;
        }

        static void Unique(ItemDatabase db, string id, string name, ItemSlot slot, int tier, int price, int atk, int def, int hp, float mana, WeaponKind kind, WeaponTrait trait, float cd, float range, string desc)
        {
            ItemData it = Make(id, name, slot, tier - 1, price, atk, def, hp, mana);
            it.weaponKind = kind;
            it.trait = trait;
            it.cooldownMult = cd;
            it.rangeMult = range;
            it.desc = desc;
            it.standalone = true;
            Add(db, it);
        }

        public static string BossWeaponId(int bossId)
        {
            switch (bossId)
            {
                case 1: return "boss1_cleaver";
                case 2: return "boss2_fang";
                case 3: return "boss3_glaive";
                case 4: return "boss4_edge";
                default: return "boss5_blade";
            }
        }

        /// <summary>Id vật phẩm có thể rơi từ Elite: mọi món không phải vũ khí boss ở bậc cho trước.</summary>
        public static List<ItemData> ElitePool(ItemDatabase db, int tier)
        {
            var l = new List<ItemData>();
            for (int i = 0; i < db.items.Count; i++)
                if (!db.items[i].bossDrop && db.items[i].tier == tier) l.Add(db.items[i]);
            return l;
        }

        /// <summary>Chuyển id vật phẩm của save v1 sang id mới.</summary>
        public static string MigrateLegacyId(string id)
        {
            switch (id)
            {
                case "weapon1": return "iron_sword";
                case "weapon2": return "crimson_sword";
                case "weapon3": return "nightfall_sword";
                case "weapon4": return "sun_sword";
                case "armor1": return "iron_armor";
                case "armor2": return "crimson_armor";
                case "armor3": return "nightfall_armor";
                default: return id;
            }
        }
    }
}
