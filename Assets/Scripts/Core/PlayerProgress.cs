using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowWarrior
{
    public enum StatKind { HP, ATK, DEF, Mana }

    /// <summary>Hiệu ứng tổng hợp từ trang bị và bộ (set).</summary>
    public struct EquipBonus
    {
        public int atk, def, hp;
        public float manaPerSecond;
        public float statMult;           // Eclipse: nhân mọi chỉ số
        public float blockTakes;         // phần sát thương nhận khi đỡ
        public float perfectWindow;      // cửa sổ đỡ hoàn hảo (giây)
        public float postBlockBonus;     // +% sát thương đòn kế trong 2s sau khi đỡ
        public float lifesteal;
        public float finisherHealPct;     // Crimson 3 món: đòn kết combo hồi % máu tối đa
        public float lowHpAtk;           // dưới 40% HP: +% ATK
        public float lowHpLifesteal;     // dưới 40% HP: +% hút máu
        public float tenHitHeal;         // mỗi 10 đòn trúng hồi % máu tối đa
        public float moveMult;
        public float postKillSpeed;      // Nightfall 4 món: sau khi đỡ được đòn: +% tốc đánh 3s (tên cũ giữ nguyên)
        public bool sixthHit;            // đòn trúng thứ 6 liên tiếp +40%
        public float spellCdMult;
        public float maxManaMult;
        public float manaRegenMult;
        public float spellDmgMult;
        public bool sunBuff;             // sau phép: +20% ATK 3s, phép kế rẻ 30%
        public float eliteBossDmg;       // +% sát thương lên Elite / Boss
        public bool lowHpShield;         // 1 lần/màn: khiên 25% máu khi dưới 30%
        public bool revive;              // 1 lần/màn: hồi sinh 30% máu + 2s bất tử
        public float cooldownMult, rangeMult;
        public WeaponKind kind;          // kiểu vũ khí đang cầm (Boss = tính như kiếm)
        public WeaponTrait trait;
        // Ngọc khảm
        public float atkPct, crit, bleedChance, slowChance, stunChance, hasteChance, manaOnHit, bombChance, executePct, weakenChance;
        public int diamondN;
        public float shieldChance, regenChance, reflectChance, blockChance;
        // bộ Zephyr (né): tỉ lệ né mọi đòn; sau mỗi lần né (ngồi né đòn cao / né): mana, đòn kế mạnh hơn, tốc đánh, chém gió trả
        public float evadeChance, dodgeMana, dodgeCounter, dodgeHaste, dodgeSlash;
        // bộ Thornguard (phản đòn): phản % sát thương nhận, đỡ thì đánh trả (xATK), đỡ hoàn hảo hồi % máu
        public float thornsPct, blockRetaliate, perfectHeal;
        // bộ Wraith (chí mạng): hệ số chí mạng (0 = mặc định 2x), chí mạng hồi mana / % máu, đòn thứ N liên tiếp chắc chắn chí mạng
        public float critMult, critMana, critHealPct;
        public int sureCritEvery;
    }

    /// <summary>Toàn bộ dữ liệu lưu (JsonUtility). Thêm trường mới phải có giá trị mặc định.</summary>
    [Serializable]
    public class PlayerProgress
    {
        public const int CurrentVersion = 3;
        public const int LevelCap = 60;

        public int saveVersion = CurrentVersion;
        public int level = 1;
        public int exp = 0;
        public int gold = 0;
        public int survivalBest = 0;      // wave cao nhất ở chế độ Survival
        public int bossRushBest = 0;      // số boss hạ liên tiếp nhiều nhất ở Boss Rush
        public int bossRushClears = 0;    // số lần hạ hết boss trong một lượt Boss Rush
        public List<int> combosFound = new List<int>();   // combo phép đã kích hoạt ít nhất 1 lần (sổ Combo Notes)
        public List<string> forgeIds = new List<string>();  // rèn đồ: id món -> cấp rèn (forgeLvls cùng chỉ số)
        public List<int> forgeLvls = new List<int>();
        public List<int> levelStars = new List<int>();
        public List<int> starChests = new List<int>();
        public int difficulty;                                 // độ khó Campaign đang chọn: 0 Normal, 1 Hard, 2 Hell
        public List<int> clearedHard = new List<int>();        // màn đã thắng ở Hard
        public List<int> clearedHell = new List<int>();        // màn đã thắng ở Hell   // rương sao đã nhận: chapter * 10 + mốc (1..3)   // sao tốt nhất của từng màn Campaign (chỉ số = level - 1), 0 = chưa có

        /// <summary>Giá bán: giá gốc x tỉ lệ bán + 30% số Gold đã tốn để rèn tới cấp hiện tại.</summary>
        public int SellPrice(ItemData item, GameConfig c)
        {
            int lv = ForgeLevel(item.id), spent = 0;
            for (int i = 0; i < lv; i++) spent += Forge.Cost(item, i);
            return Mathf.FloorToInt(item.price * c.sellRatio + spent * 0.3f + 0.5f);
        }

        public int ForgeLevel(string id)
        {
            int i = forgeIds.IndexOf(id);
            return i >= 0 && i < forgeLvls.Count ? forgeLvls[i] : 0;
        }

        public void SetForgeLevel(string id, int lv)
        {
            int i = forgeIds.IndexOf(id);
            lv = Mathf.Clamp(lv, 0, Forge.MaxLevel);
            if (i < 0) { if (lv > 0) { forgeIds.Add(id); forgeLvls.Add(lv); } return; }
            if (lv <= 0) { forgeIds.RemoveAt(i); forgeLvls.RemoveAt(i); }
            else forgeLvls[i] = lv;
        }

        /// <summary>Rèn món id thêm 1 cấp (tốn Gold, có thể thất bại / rớt cấp).</summary>
        public ForgeResult ForgeItem(ItemData it)
        {
            if (it == null || !Owns(it.id)) return ForgeResult.Fail;
            int lv = ForgeLevel(it.id);
            if (lv >= Forge.MaxLevel) return ForgeResult.MaxLevel;
            int cost = Forge.Cost(it, lv);
            if (gold < cost) return ForgeResult.NoGold;
            gold -= cost;
            if (UnityEngine.Random.value < Forge.SuccessChance(lv)) { SetForgeLevel(it.id, lv + 1); return ForgeResult.Success; }
            if (UnityEngine.Random.value < Forge.DropChance(lv)) { SetForgeLevel(it.id, lv - 1); return ForgeResult.FailDrop; }
            return ForgeResult.Fail;
        }
        public int statPoints = 0;
        public int hpPoints, atkPoints, defPoints, manaPoints;
        /// <summary>Tổng chỉ số nhận từ điểm đã cộng. Mỗi điểm có giá trị theo cấp nhận được điểm đó (Balance.PointTier) nên không còn là số điểm x hằng số.</summary>
        public float hpVal, atkVal, defVal, manaVal;
        public int pointValVer;
        /// <summary>Cấp nhận được điểm kế tiếp sẽ cộng (điểm thứ i nhận ở cấp i/3 + 2) - quyết định giá trị điểm đó.</summary>
        public int NextPointLevel { get { return PointsSpent / Balance.PointsPerLevel + 2; } }
        public List<int> clearedLevels = new List<int>();
        public List<int> unlockedSpells = new List<int>();     // save v1 (chỉ để chuyển đổi)
        public List<string> ownedItems = new List<string>();
        public string equippedWeapon = "";
        public string equippedArmor = "";
        public string equippedHelmet = "";
        public string equippedBoots = "";
        public string equippedPants = "";

        // v2: phép thuật
        public List<int> learnedIds = new List<int>();
        public List<int> learnedRanks = new List<int>();
        public List<int> scrollIds = new List<int>();
        public List<int> scrollCounts = new List<int>();
        public List<int> spellSlots = new List<int> { -1, -1, -1, -1 };
        public bool starterScrollGiven;
        public List<int> bossRewardsClaimed = new List<int>();   // boss id đã nhận thưởng lần đầu

        // v3+: ngọc (kho + ô khảm). Trường mới, mặc định rỗng nên không cần đổi saveVersion.
        public List<int> gemIds = new List<int>();
        public List<int> gemLevels = new List<int>();
        public List<int> gemCounts = new List<int>();
        public List<string> sockItem = new List<string>();
        public List<int> sockIdx = new List<int>();
        public List<int> sockGem = new List<int>();
        public List<int> sockLvl = new List<int>();
        [NonSerialized] public bool allGemsMode;   // Training: mọi ngọc cấp III cùng hoạt động

        // ---------- Level / EXP ----------
        public bool IsCleared(int levelNumber) { return clearedLevels.Contains(levelNumber); }

        List<int> ClearedList(int d) { return d == 2 ? clearedHell : (d == 1 ? clearedHard : clearedLevels); }
        public bool IsClearedAt(int levelNumber, int d) { return ClearedList(d).Contains(levelNumber); }
        public void MarkClearedAt(int levelNumber, int d) { var l = ClearedList(d); if (!l.Contains(levelNumber)) l.Add(levelNumber); }
        /// <summary>Hard mở khi thắng màn 50 Normal, Hell mở khi thắng màn 50 Hard.</summary>
        public bool DifficultyUnlocked(int d) { return d <= 0 || IsClearedAt(50, d - 1); }

        public int GetStars(int levelNumber)
        {
            int i = levelNumber - 1;
            return i >= 0 && i < levelStars.Count ? levelStars[i] : 0;
        }

        /// <summary>Ghi sao nếu cao hơn kỷ lục cũ. Trả về số sao trước đó.</summary>
        public int SetStars(int levelNumber, int stars)
        {
            int i = levelNumber - 1;
            if (i < 0) return 0;
            while (levelStars.Count <= i) levelStars.Add(0);
            int old = levelStars[i];
            if (stars > old) levelStars[i] = Mathf.Clamp(stars, 0, 3);
            return old;
        }

        public static readonly int[] ChestStars = { 10, 20, 30 };

        /// <summary>Mở các rương sao vừa đạt mốc của chương: Gold + ngọc (mốc 2: ngọc cấp II, mốc 3: ngọc cấp III). Trả về mô tả phần thưởng, "" nếu không có.</summary>
        public string ClaimStarChests(int chapter)
        {
            string s = "";
            int have = ChapterStars(chapter);
            for (int t = 1; t <= ChestStars.Length; t++)
            {
                int key = chapter * 10 + t;
                if (have < ChestStars[t - 1] || starChests.Contains(key)) continue;
                starChests.Add(key);
                int g = 300 * chapter * t;
                gold += g;
                string part = "+" + g + " gold";
                if (t >= 2)
                {
                    int gem = UnityEngine.Random.Range(0, Gems.Count);
                    AddGem(gem, t, 1);
                    part += ", " + Gems.Label(gem, t);
                }
                s += (s.Length > 0 ? "  |  " : "") + ChestStars[t - 1] + "-star chest: " + part;
            }
            return s;
        }

        public int NextChest(int chapter)
        {
            for (int t = 1; t <= ChestStars.Length; t++) if (!starChests.Contains(chapter * 10 + t)) return ChestStars[t - 1];
            return 0;
        }

        public int ChapterStars(int chapter)
        {
            int s = 0;
            for (int n = (chapter - 1) * 10 + 1; n <= chapter * 10; n++) s += GetStars(n);
            return s;
        }

        public void MarkCleared(int levelNumber)
        {
            if (!clearedLevels.Contains(levelNumber)) clearedLevels.Add(levelNumber);
        }

        /// <summary>EXP cần để lên cấp từ cấp L: 100 + 45(L-1) + (L-1)^2.</summary>
        public static int ExpToNext(GameConfig c, int level)
        {
            int k = Mathf.Max(0, level - 1);
            return 100 + 45 * k + k * k;
        }

        public int ExpToNext(GameConfig c) { return ExpToNext(c, level); }
        public bool AtCap { get { return level >= LevelCap; } }

        public void AddExp(GameConfig c, int amount)
        {
            if (amount <= 0 || AtCap) return;
            exp += amount;
            while (!AtCap && exp >= ExpToNext(c, level))
            {
                exp -= ExpToNext(c, level);
                level++;
                statPoints += Balance.PointsForLevel(level);
            }
            if (AtCap) exp = 0;
        }

        // ---------- Mở khoá ----------
        public int SpellSlotsUnlocked
        {
            get
            {
                int n = 2;
                if (IsCleared(10)) n = 3;
                if (IsCleared(20)) n = 4;
                return n;
            }
        }

        public void RefreshUnlocks(GameConfig c)
        {
            if (IsCleared(3) && !starterScrollGiven)
            {
                starterScrollGiven = true;
                AddScroll((int)SpellId.Heal, 1);
            }
        }

        // ---------- Phép ----------
        public int SpellRank(int id)
        {
            int i = learnedIds.IndexOf(id);
            return i < 0 ? 0 : learnedRanks[i];
        }

        public bool Knows(int id) { return SpellRank(id) > 0; }

        public int ScrollCount(int id)
        {
            int i = scrollIds.IndexOf(id);
            return i < 0 ? 0 : scrollCounts[i];
        }

        public void AddScroll(int id, int n)
        {
            int i = scrollIds.IndexOf(id);
            if (i < 0) { scrollIds.Add(id); scrollCounts.Add(n); }
            else scrollCounts[i] += n;
        }

        bool TakeScroll(int id)
        {
            int i = scrollIds.IndexOf(id);
            if (i < 0 || scrollCounts[i] <= 0) return false;
            scrollCounts[i]--;
            if (scrollCounts[i] <= 0) { scrollIds.RemoveAt(i); scrollCounts.RemoveAt(i); }
            return true;
        }

        /// <summary>Dùng 1 cuộn: học phép (rank 1) hoặc nâng rank (tối đa 3).</summary>
        public bool UseScroll(int id)
        {
            int rank = SpellRank(id);
            if (rank >= Spells.MaxRank || !CanLearn(id)) return false;
            if (!TakeScroll(id)) return false;
            if (rank == 0) { learnedIds.Add(id); learnedRanks.Add(1); }
            else learnedRanks[learnedIds.IndexOf(id)] = rank + 1;
            return true;
        }

        /// <summary>Có thể học/nâng phép này theo cây phép không (cha đã học + đủ cấp).</summary>
        public bool CanLearn(int id)
        {
            if (!Spells.IsActive(id)) return false;
            SpellDef d = Spells.Get(id);
            if (Knows(id)) return SpellRank(id) < Spells.MaxRank;
            if (level < d.minLevel) return false;
            return d.parent < 0 || Knows(d.parent);
        }

        public bool BuyScroll(int id)
        {
            SpellDef d = Spells.Get(id);
            if (!Spells.IsActive(id) || d.shopPrice <= 0 || gold < d.shopPrice) return false;
            gold -= d.shopPrice;
            AddScroll(id, 1);
            return true;
        }

        public int SlotOf(int id) { return spellSlots.IndexOf(id); }

        public bool EquipSpell(int id, int slot)
        {
            if (slot < 0 || slot >= SpellSlotsUnlocked || !Knows(id)) return false;
            int old = SlotOf(id);
            if (old >= 0) spellSlots[old] = -1;
            spellSlots[slot] = id;
            return true;
        }

        public void UnequipSpell(int slot) { if (slot >= 0 && slot < spellSlots.Count) spellSlots[slot] = -1; }

        // ---------- Chỉ số ----------
        public int PointsSpent { get { return hpPoints + atkPoints + defPoints + manaPoints; } }

        public string EquippedId(ItemSlot s)
        {
            switch (s)
            {
                case ItemSlot.Weapon: return equippedWeapon;
                case ItemSlot.Armor: return equippedArmor;
                case ItemSlot.Helmet: return equippedHelmet;
                case ItemSlot.Pants: return equippedPants;
                default: return equippedBoots;
            }
        }

        void SetEquipped(ItemSlot s, string id)
        {
            switch (s)
            {
                case ItemSlot.Weapon: equippedWeapon = id; break;
                case ItemSlot.Armor: equippedArmor = id; break;
                case ItemSlot.Helmet: equippedHelmet = id; break;
                case ItemSlot.Pants: equippedPants = id; break;
                default: equippedBoots = id; break;
            }
        }

        /// <summary>Số món đang đeo của mỗi bộ (0..5).</summary>
        public int[] SetCounts(ItemDatabase db)
        {
            var counts = new int[ItemCatalog.SetCount];
            for (int s = 0; s < ItemCatalog.SlotCount; s++)
            {
                ItemData it = db != null ? db.Find(EquippedId((ItemSlot)s)) : null;
                if (it != null && it.SetId >= 0 && it.SetId < counts.Length) counts[it.SetId]++;
            }
            return counts;
        }

        public EquipBonus Bonus(GameConfig c, ItemDatabase db)
        {
            var b = new EquipBonus
            {
                statMult = 1f, blockTakes = c.blockDamageMultiplier, perfectWindow = 0.2f, spellCdMult = 1f, maxManaMult = 1f,
                manaRegenMult = 1f, spellDmgMult = 1f, cooldownMult = 1f, rangeMult = 1f, moveMult = 1f
            };
            for (int s = 0; s < ItemCatalog.SlotCount; s++)
            {
                ItemData it = db != null ? db.Find(EquippedId((ItemSlot)s)) : null;
                if (it == null) continue;
                int fl = ForgeLevel(it.id);
                b.atk += Forge.Stat(it.atk, fl); b.def += Forge.Stat(it.def, fl); b.hp += Forge.Stat(it.hp, fl); b.manaPerSecond += it.manaPerSecond;
                if (s == 0) { b.cooldownMult = it.cooldownMult; b.rangeMult = it.rangeMult; b.trait = it.trait; b.kind = it.weaponKind == WeaponKind.Boss ? WeaponKind.Sword : it.weaponKind; }
                // hiệu ứng riêng của món lẻ
                switch (it.id)
                {
                    case "u_phantomgreaves": b.moveMult += 0.08f; break;
                    case "u_thornmail": b.reflectChance += 0.25f; break;
                    case "u_onimask": b.crit += 0.08f; break;
                }
            }
            ApplyGems(ref b, db);
            if (b.kind == WeaponKind.Dagger) b.moveMult += 0.06f;
            if (b.kind == WeaponKind.Kusarigama) b.moveMult -= 0.10f;      // kéo theo cả dây xích: kém linh hoạt
            if (b.trait == WeaponTrait.RangeMana) b.rangeMult *= 1.2f;
            if (b.trait == WeaponTrait.LifestealStun) b.lifesteal += 0.05f;
            int[] n = SetCounts(db);
            // Iron: phòng thủ
            if (n[0] >= 2) b.hp += 20;
            if (n[0] >= 3) b.blockTakes = Mathf.Min(b.blockTakes, 0.25f);
            if (n[0] >= 4) b.perfectWindow = 0.3f;
            if (n[0] >= 5) b.postBlockBonus = 0.3f;
            // Crimson: hút máu
            if (n[1] >= 2) b.lifesteal += 0.03f;
            if (n[1] >= 3) b.finisherHealPct = 0.04f;
            if (n[1] >= 4) { b.lowHpAtk = 0.15f; b.lowHpLifesteal = 0.06f; }
            if (n[1] >= 5) b.tenHitHeal = 0.08f;
            // Nightfall: tốc độ
            if (n[2] >= 2) b.moveMult += 0.10f;
            if (n[2] >= 3) b.cooldownMult *= 0.92f;
            if (n[2] >= 4) b.postKillSpeed = 0.20f;
            if (n[2] >= 5) { b.moveMult += 0.12f; b.sixthHit = true; }
            // Sun: phép thuật
            if (n[3] >= 2) b.spellCdMult = 0.9f;
            if (n[3] >= 3) b.maxManaMult = 1.2f;
            if (n[3] >= 4) { b.manaRegenMult = 1.3f; b.spellDmgMult = 1.15f; }
            if (n[3] >= 5) b.sunBuff = true;
            // Eclipse: lai
            if (n[4] >= 2) b.statMult = 1.07f;
            if (n[4] >= 3) b.eliteBossDmg = 0.10f;
            if (n[4] >= 4) b.lowHpShield = true;
            if (n[4] >= 5) { b.statMult = 1.12f; b.revive = true; }
            // Zephyr: né
            if (n[5] >= 2) { b.evadeChance = 0.08f; b.moveMult += 0.06f; }
            if (n[5] >= 3) { b.dodgeMana = 6f; b.dodgeCounter = 0.3f; }
            if (n[5] >= 4) { b.evadeChance = 0.15f; b.dodgeHaste = 0.25f; }
            if (n[5] >= 5) { b.evadeChance = 0.20f; b.dodgeSlash = 0.8f; }
            // Thornguard: phản đòn
            if (n[6] >= 2) { b.def += Mathf.RoundToInt(b.def * 0.10f); b.thornsPct = 0.15f; }
            if (n[6] >= 3) b.blockRetaliate = 0.5f;
            if (n[6] >= 4) b.perfectHeal = 0.05f;
            if (n[6] >= 5) b.postBlockBonus = Mathf.Max(b.postBlockBonus, 0.4f);
            // Wraith: chí mạng
            if (n[7] >= 2) b.crit += 0.08f;
            if (n[7] >= 3) b.critMult = 2.5f;
            if (n[7] >= 4) { b.critMana = 4f; b.critHealPct = 0.02f; }
            if (n[7] >= 5) { b.crit += 0.10f; b.sureCritEvery = 5; }
            // giáp huyền thoại: áp sau hiệu ứng bộ để không bị ghi đè
            for (int s = 1; s < ItemCatalog.SlotCount; s++)
            {
                ItemData it = db != null ? db.Find(EquippedId((ItemSlot)s)) : null;
                if (it == null) continue;
                switch (it.id)
                {
                    case "lg_dragonhelm": b.crit += 0.12f; break;
                    case "lg_kitsunemask": b.spellCdMult *= 0.85f; b.maxManaMult *= 1.2f; break;
                    case "lg_roninhaori": b.lifesteal += 0.05f; break;
                    case "lg_shogunplate": b.blockTakes = Mathf.Min(b.blockTakes, 0.15f); b.perfectWindow += 0.1f; break;
                    case "lg_windhakama": b.moveMult += 0.12f; b.cooldownMult *= 0.92f; break;
                    case "lg_bloodgreaves": b.lowHpAtk = Mathf.Max(b.lowHpAtk, 0.25f); b.lowHpLifesteal = Mathf.Max(b.lowHpLifesteal, 0.05f); break;
                    case "lg_shadowtabi": b.moveMult += 0.10f; b.postBlockBonus = Mathf.Max(b.postBlockBonus, 0.25f); break;
                    case "lg_celestial": b.eliteBossDmg += 0.12f; b.spellDmgMult *= 1.08f; break;
                }
            }
            return b;
        }

        void ApplyGems(ref EquipBonus b, ItemDatabase db)
        {
            float pm = Gems.ProcMult(b.kind);
            if (allGemsMode)
            {
                for (int g = 0; g < Gems.Count; g++) Gems.Apply(ref b, g, 3, pm);
                return;
            }
            for (int s = 0; s < ItemCatalog.SlotCount; s++)
            {
                string id = EquippedId((ItemSlot)s);
                if (string.IsNullOrEmpty(id)) continue;
                for (int i = 0; i < sockItem.Count; i++)
                    if (sockItem[i] == id) Gems.Apply(ref b, sockGem[i], sockLvl[i], pm);
            }
        }

        // ---------- Ngọc ----------
        public int MaxUnlockedTier()
        {
            for (int t = 5; t >= 1; t--) if (TierUnlocked(t)) return t;
            return 1;
        }

        public int GemCount(int id, int lvl)
        {
            for (int i = 0; i < gemIds.Count; i++) if (gemIds[i] == id && gemLevels[i] == lvl) return gemCounts[i];
            return 0;
        }

        public void AddGem(int id, int lvl, int n)
        {
            for (int i = 0; i < gemIds.Count; i++)
                if (gemIds[i] == id && gemLevels[i] == lvl) { gemCounts[i] += n; return; }
            gemIds.Add(id); gemLevels.Add(lvl); gemCounts.Add(n);
        }

        bool TakeGem(int id, int lvl, int n)
        {
            for (int i = 0; i < gemIds.Count; i++)
            {
                if (gemIds[i] != id || gemLevels[i] != lvl) continue;
                if (gemCounts[i] < n) return false;
                gemCounts[i] -= n;
                if (gemCounts[i] <= 0) { gemIds.RemoveAt(i); gemLevels.RemoveAt(i); gemCounts.RemoveAt(i); }
                return true;
            }
            return false;
        }

        int SocketIndex(string itemId, int idx)
        {
            for (int i = 0; i < sockItem.Count; i++) if (sockItem[i] == itemId && sockIdx[i] == idx) return i;
            return -1;
        }

        public bool SocketOf(string itemId, int idx, out int gem, out int lvl)
        {
            int i = SocketIndex(itemId, idx);
            gem = i >= 0 ? sockGem[i] : -1; lvl = i >= 0 ? sockLvl[i] : 0;
            return i >= 0;
        }

        public bool HasGemOn(string itemId, int gem)
        {
            for (int i = 0; i < sockItem.Count; i++) if (sockItem[i] == itemId && sockGem[i] == gem) return true;
            return false;
        }

        /// <summary>Khảm miễn phí: đúng loại (vũ khí / giáp), ô trống, không trùng loại ngọc trên cùng món.</summary>
        public bool SocketGem(ItemData it, int idx, int gem, int lvl)
        {
            if (it == null || idx < 0 || idx >= Gems.Sockets(it)) return false;
            if (Gems.Get(gem).armor == (it.slot == ItemSlot.Weapon)) return false;
            if (SocketIndex(it.id, idx) >= 0 || HasGemOn(it.id, gem)) return false;
            if (!TakeGem(gem, lvl, 1)) return false;
            sockItem.Add(it.id); sockIdx.Add(idx); sockGem.Add(gem); sockLvl.Add(lvl);
            return true;
        }

        public bool UnsocketGem(ItemData it, int idx)
        {
            int i = it != null ? SocketIndex(it.id, idx) : -1;
            int fee = it != null ? Gems.RemoveFee(it) : 0;
            if (i < 0 || gold < fee) return false;
            gold -= fee;
            AddGem(sockGem[i], sockLvl[i], 1);
            sockItem.RemoveAt(i); sockIdx.RemoveAt(i); sockGem.RemoveAt(i); sockLvl.RemoveAt(i);
            return true;
        }

        void ReturnSockets(string itemId)
        {
            for (int i = sockItem.Count - 1; i >= 0; i--)
            {
                if (sockItem[i] != itemId) continue;
                AddGem(sockGem[i], sockLvl[i], 1);
                sockItem.RemoveAt(i); sockIdx.RemoveAt(i); sockGem.RemoveAt(i); sockLvl.RemoveAt(i);
            }
        }

        public bool BuyGem(int id)
        {
            int price = Gems.BuyPrice(MaxUnlockedTier());
            if (gold < price) return false;
            gold -= price;
            AddGem(id, 1, 1);
            return true;
        }

        public bool CombineGem(int id, int lvl)
        {
            if (lvl < 1 || lvl >= Gems.MaxLevel || GemCount(id, lvl) < 3) return false;
            int fee = Gems.CombineFee(lvl + 1, MaxUnlockedTier());
            if (gold < fee) return false;
            gold -= fee;
            TakeGem(id, lvl, 3);
            AddGem(id, lvl + 1, 1);
            return true;
        }

        ItemData Item(ItemDatabase db, string id) { return db != null ? db.Find(id) : null; }

        public int MaxHP(GameConfig c, ItemDatabase db)
        {
            EquipBonus b = Bonus(c, db);
            return Mathf.RoundToInt((c.baseHP + Balance.AutoHp(level) + hpVal + b.hp) * b.statMult);
        }

        public int MaxMana(GameConfig c, ItemDatabase db)
        {
            EquipBonus b = Bonus(c, db);
            return Mathf.RoundToInt((c.baseMana + Balance.AutoMana(level) + manaVal) * b.statMult * b.maxManaMult);
        }

        public int Atk(GameConfig c, ItemDatabase db)
        {
            EquipBonus b = Bonus(c, db);
            return Mathf.RoundToInt((c.baseATK + atkVal + b.atk) * b.statMult * (1f + b.atkPct));
        }

        public int Def(GameConfig c, ItemDatabase db)
        {
            EquipBonus b = Bonus(c, db);
            return Mathf.RoundToInt((c.baseDEF + defVal + b.def) * b.statMult);
        }

        public float ManaBonusPerSecond(ItemDatabase db) { return Bonus(GameManager.I.Config, db).manaPerSecond; }

        /// <summary>Hệ số Mana nhận khi đánh trúng / bị đánh / đỡ (không còn hồi Mana theo giây). 1 = gốc.</summary>
        public static float ManaGainMult(float itemMana, float setMult) { return (1f + itemMana * ItemData.ManaGainPerPoint) * setMult; }

        public float ManaGainMult(GameConfig c, ItemDatabase db)
        {
            EquipBonus b = Bonus(c, db);
            return ManaGainMult(b.manaPerSecond, b.manaRegenMult);
        }

        public bool SpendStatPoint(StatKind k)
        {
            if (statPoints <= 0) return false;
            GameConfig c = GameManager.I != null ? GameManager.I.Config : null;
            if (c == null) return false;
            int lv = NextPointLevel;
            statPoints--;
            switch (k)
            {
                case StatKind.HP: hpPoints++; hpVal += Balance.HpPerPoint(c, lv); break;
                case StatKind.ATK: atkPoints++; atkVal += Balance.AtkPerPoint(c, lv); break;
                case StatKind.DEF: defPoints++; defVal += Balance.DefPerPoint(c, lv); break;
                default: manaPoints++; manaVal += Balance.ManaPerPoint(c, lv); break;
            }
            return true;
        }

        public bool ResetStats(int cost)
        {
            if (PointsSpent <= 0 || gold < cost) return false;
            gold -= cost;
            statPoints += PointsSpent;
            hpPoints = atkPoints = defPoints = manaPoints = 0;
            hpVal = atkVal = defVal = manaVal = 0f;
            return true;
        }

        // ---------- Trang bị ----------
        public bool Owns(string id) { return ownedItems.Contains(id); }
        public bool IsEquipped(string id)
        {
            return !string.IsNullOrEmpty(id) && (id == equippedWeapon || id == equippedArmor || id == equippedHelmet || id == equippedBoots || id == equippedPants);
        }

        public bool Buy(ItemData item)
        {
            if (item == null || item.bossDrop || Owns(item.id) || gold < item.price) return false;
            gold -= item.price;
            ownedItems.Add(item.id);
            return true;
        }

        public bool Sell(ItemData item, GameConfig c)
        {
            if (item == null || !Owns(item.id)) return false;
            if (EquippedId(item.slot) == item.id) SetEquipped(item.slot, "");
            ReturnSockets(item.id);
            ownedItems.Remove(item.id);
            gold += SellPrice(item, c);
            SetForgeLevel(item.id, 0);
            return true;
        }

        public bool Equip(ItemData item)
        {
            if (item == null || !Owns(item.id)) return false;
            SetEquipped(item.slot, item.id);
            return true;
        }

        public bool Unequip(ItemSlot slot)
        {
            bool had = EquippedId(slot) != "";
            SetEquipped(slot, "");
            return had;
        }

        /// <summary>Mở shop bậc: bậc 1 luôn mở, bậc N mở khi đã thắng boss chương N-1.</summary>
        public bool TierUnlocked(int tier) { return tier <= 1 || IsCleared((tier - 1) * 10); }

        // ---------- Chuẩn hoá / chuyển save ----------
        public void Normalize(GameConfig c, ItemDatabase db)
        {
            if (clearedLevels == null) clearedLevels = new List<int>();
            if (unlockedSpells == null) unlockedSpells = new List<int>();
            if (ownedItems == null) ownedItems = new List<string>();
            if (combosFound == null) combosFound = new List<int>();
            if (forgeIds == null) forgeIds = new List<string>();
            if (forgeLvls == null) forgeLvls = new List<int>();
            if (levelStars == null) levelStars = new List<int>();
            if (starChests == null) starChests = new List<int>();
            if (clearedHard == null) clearedHard = new List<int>();
            if (clearedHell == null) clearedHell = new List<int>();
            difficulty = Mathf.Clamp(difficulty, 0, 2);
            while (forgeLvls.Count < forgeIds.Count) forgeLvls.Add(0);
            while (forgeLvls.Count > forgeIds.Count) forgeLvls.RemoveAt(forgeLvls.Count - 1);
            if (learnedIds == null) learnedIds = new List<int>();
            if (learnedRanks == null) learnedRanks = new List<int>();
            if (scrollIds == null) scrollIds = new List<int>();
            if (scrollCounts == null) scrollCounts = new List<int>();
            if (bossRewardsClaimed == null) bossRewardsClaimed = new List<int>();
            if (spellSlots == null) spellSlots = new List<int>();
            if (gemIds == null) gemIds = new List<int>();
            if (gemLevels == null) gemLevels = new List<int>();
            if (gemCounts == null) gemCounts = new List<int>();
            if (sockItem == null) sockItem = new List<string>();
            if (sockIdx == null) sockIdx = new List<int>();
            if (sockGem == null) sockGem = new List<int>();
            if (sockLvl == null) sockLvl = new List<int>();
            MigrateRemovedWeapons(db);
            NormalizeGems(db);
            while (spellSlots.Count < Spells.SlotCount) spellSlots.Add(-1);

            if (saveVersion < 2) MigrateFromV1(c);
            saveVersion = CurrentVersion;

            level = Mathf.Clamp(level, 1, LevelCap);
            exp = Mathf.Max(0, exp);
            gold = Mathf.Max(0, gold);
            statPoints = Mathf.Max(0, statPoints);
            hpPoints = Mathf.Max(0, hpPoints); atkPoints = Mathf.Max(0, atkPoints);
            defPoints = Mathf.Max(0, defPoints); manaPoints = Mathf.Max(0, manaPoints);
            if (pointValVer < 1)
            {
                // save trước 3.19b chỉ có số điểm: mỗi chỉ số nhận giá trị trung bình của các điểm đã cộng (theo cấp nhận từng điểm)
                float h = 0f, a = 0f, d = 0f, m = 0f; int n = PointsSpent;
                for (int i = 0; i < n; i++) { int lv = i / Balance.PointsPerLevel + 2; h += Balance.HpPerPoint(c, lv); a += Balance.AtkPerPoint(c, lv); d += Balance.DefPerPoint(c, lv); m += Balance.ManaPerPoint(c, lv); }
                if (n > 0) { hpVal = hpPoints * h / n; atkVal = atkPoints * a / n; defVal = defPoints * d / n; manaVal = manaPoints * m / n; }
                else hpVal = atkVal = defVal = manaVal = 0f;
                pointValVer = 1;
            }
            if (db != null)
            {
                ownedItems.RemoveAll(id => string.IsNullOrEmpty(id) || db.Find(id) == null);
            }
            equippedWeapon = equippedWeapon ?? ""; equippedArmor = equippedArmor ?? "";
            equippedHelmet = equippedHelmet ?? ""; equippedBoots = equippedBoots ?? ""; equippedPants = equippedPants ?? "";
            if (!Owns(equippedWeapon)) equippedWeapon = "";
            if (!Owns(equippedArmor)) equippedArmor = "";
            if (!Owns(equippedHelmet)) equippedHelmet = "";
            if (!Owns(equippedBoots)) equippedBoots = "";
            if (!Owns(equippedPants)) equippedPants = "";
            // dữ liệu phép
            while (learnedRanks.Count < learnedIds.Count) learnedRanks.Add(1);
            while (scrollCounts.Count < scrollIds.Count) scrollCounts.Add(1);
            MigrateRemovedSpells();
            for (int i = 0; i < Spells.SlotCount; i++)
                if (spellSlots[i] >= 0 && (!Knows(spellSlots[i]) || i >= SpellSlotsUnlocked)) spellSlots[i] = -1;
            if (AtCap) exp = 0; else exp = Mathf.Min(exp, ExpToNext(c, level) - 1);
            // save thiếu điểm so với 3 điểm / cấp thì bù
            int owed = Balance.TotalPoints(level) - (PointsSpent + statPoints);
            if (owed > 0) statPoints += owed;
            RefreshUnlocks(c);
        }

        /// <summary>Phép bị gỡ ở bản 3.2 (trùng hiệu ứng): hoàn Gold = giá cuộn cho mỗi rank đã học và mỗi cuộn còn giữ, gỡ khỏi ô phép.</summary>
        void MigrateRemovedSpells()
        {
            for (int i = learnedIds.Count - 1; i >= 0; i--)
            {
                if (Spells.IsActive(learnedIds[i])) continue;
                if (learnedIds[i] >= 0 && learnedIds[i] < Spells.All.Length) gold += Spells.Get(learnedIds[i]).shopPrice * Mathf.Max(1, learnedRanks[i]);
                for (int s = 0; s < spellSlots.Count; s++) if (spellSlots[s] == learnedIds[i]) spellSlots[s] = -1;
                learnedIds.RemoveAt(i); learnedRanks.RemoveAt(i);
            }
            for (int i = scrollIds.Count - 1; i >= 0; i--)
            {
                if (Spells.IsActive(scrollIds[i])) continue;
                if (scrollIds[i] >= 0 && scrollIds[i] < Spells.All.Length) gold += Spells.Get(scrollIds[i]).shopPrice * Mathf.Max(0, scrollCounts[i]);
                scrollIds.RemoveAt(i); scrollCounts.RemoveAt(i);
            }
        }

        /// <summary>Vũ khí bộ bị bỏ ở bản 3.0 (mỗi bậc chỉ còn 3 loại): đổi sang cùng loại ở bậc gần nhất, chuyển ngọc đã gắn sang món mới.</summary>
        void MigrateRemovedWeapons(ItemDatabase db)
        {
            if (db == null) return;
            for (int i = 0; i < ownedItems.Count; i++)
            {
                if (db.Find(ownedItems[i]) != null) continue;
                string old = ownedItems[i];
                string rep = ItemCatalog.ReplaceRemovedWeapon(old);
                if (rep == null || db.Find(rep) == null) continue;
                bool had = ownedItems.Contains(rep);
                for (int k = 0; k < sockItem.Count; k++) if (sockItem[k] == old && !had) sockItem[k] = rep;
                if (equippedWeapon == old) equippedWeapon = rep;
                int ofl = ForgeLevel(old);
                if (ofl > 0) { SetForgeLevel(old, 0); if (!had) SetForgeLevel(rep, Mathf.Max(ofl, ForgeLevel(rep))); }
                ownedItems[i] = had ? "" : rep;
            }
        }

        void NormalizeGems(ItemDatabase db)
        {
            int n = Mathf.Min(gemIds.Count, Mathf.Min(gemLevels.Count, gemCounts.Count));
            gemIds.RemoveRange(n, gemIds.Count - n); gemLevels.RemoveRange(n, gemLevels.Count - n); gemCounts.RemoveRange(n, gemCounts.Count - n);
            for (int i = gemIds.Count - 1; i >= 0; i--)
                if (gemIds[i] < 0 || gemIds[i] >= Gems.Count || gemLevels[i] < 1 || gemLevels[i] > 3 || gemCounts[i] <= 0) { gemIds.RemoveAt(i); gemLevels.RemoveAt(i); gemCounts.RemoveAt(i); }
            int m = Mathf.Min(Mathf.Min(sockItem.Count, sockIdx.Count), Mathf.Min(sockGem.Count, sockLvl.Count));
            sockItem.RemoveRange(m, sockItem.Count - m); sockIdx.RemoveRange(m, sockIdx.Count - m); sockGem.RemoveRange(m, sockGem.Count - m); sockLvl.RemoveRange(m, sockLvl.Count - m);
            for (int i = sockItem.Count - 1; i >= 0; i--)
            {
                ItemData it = db != null ? db.Find(sockItem[i]) : null;
                if (it == null || sockGem[i] < 0 || sockGem[i] >= Gems.Count || sockLvl[i] < 1 || sockLvl[i] > 3 || sockIdx[i] < 0 || sockIdx[i] >= Gems.Sockets(it))
                { sockItem.RemoveAt(i); sockIdx.RemoveAt(i); sockGem.RemoveAt(i); sockLvl.RemoveAt(i); }
            }
        }

        void MigrateFromV1(GameConfig c)
        {
            // giữ cấp và tỉ lệ EXP theo đường cong mới
            float oldNeed = Mathf.Max(1f, c.expToLevel1 * Mathf.Pow(c.expGrowth, Mathf.Max(0, level - 1)));
            float ratio = Mathf.Clamp01(exp / oldNeed);
            level = Mathf.Clamp(level, 1, LevelCap);
            exp = Mathf.RoundToInt(ratio * ExpToNext(c, level));
            // vật phẩm
            var mapped = new List<string>();
            for (int i = 0; i < ownedItems.Count; i++)
            {
                string id = ItemCatalog.MigrateLegacyId(ownedItems[i]);
                if (!mapped.Contains(id)) mapped.Add(id);
            }
            ownedItems = mapped;
            equippedWeapon = ItemCatalog.MigrateLegacyId(equippedWeapon ?? "");
            equippedArmor = ItemCatalog.MigrateLegacyId(equippedArmor ?? "");
            // phép v1: 0 Heal, 1 ATK Buff, 2 DEF Buff (khoá) => đã học
            int[] map = { (int)SpellId.Heal, (int)SpellId.AtkBuff, (int)SpellId.IronSkin };
            for (int i = 0; i < unlockedSpells.Count; i++)
            {
                int idx = unlockedSpells[i];
                if (idx >= 0 && idx < map.Length && !Knows(map[idx])) { learnedIds.Add(map[idx]); learnedRanks.Add(1); }
            }
            if (IsCleared(3)) starterScrollGiven = true;
            saveVersion = CurrentVersion;
        }
    }
}
