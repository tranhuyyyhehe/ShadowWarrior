using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    public abstract class HomePanel
    {
        protected GameObject root;
        protected Transform box;
        protected HomeScreen home;
        protected bool quiet;          // true: mở / đóng bảng không phát tiếng "ui_open" / "ui_close"

        public bool IsOpen
        {
            get
            {
                if (root == null || !root.activeSelf) return false;
                var pop = root.GetComponent<PanelPop>();
                return pop == null || !pop.IsClosing;
            }
        }

        public void Show()
        {
            Refresh();
            if (!quiet && !root.activeSelf) Sfx.Play("ui_open", 0.6f);
            root.SetActive(true);
            var pop = root.GetComponent<PanelPop>();
            if (pop != null) pop.Open();
        }

        public void Hide()
        {
            var pop = root.GetComponent<PanelPop>();
            if (!quiet && root.activeSelf) Sfx.Play("ui_close", 0.5f);
            if (pop != null && root.activeSelf) pop.Close();
            else root.SetActive(false);
        }
        public abstract void Refresh();

        protected static string Stats(ItemData it)
        {
            string s = "";
            if (it.atk != 0) s += "+" + it.atk + " ATK ";
            if (it.def != 0) s += "+" + it.def + " DEF ";
            if (it.hp != 0) s += "+" + it.hp + " HP ";
            if (it.manaPerSecond > 0f) s += "+" + it.ManaGainPct + "% Mana gain";
            return s.Trim();
        }

        protected static string SetName(ItemData it)
        {
            if (it.standalone) return "No set";
            return it.SetId < 0 || it.weaponKind == WeaponKind.Boss ? "" : ItemCatalog.SetNames[Mathf.Clamp(it.SetId, 0, ItemCatalog.SetCount - 1)] + " set";
        }

        /// <summary>So sánh với món đang mặc cùng ô: "ATK +5  DEF -1".</summary>
        protected static string Compare(ItemData it, PlayerProgress p, ItemDatabase db)
        {
            ItemData cur = db.Find(p.EquippedId(it.slot));
            if (cur == null || cur.id == it.id) return "";
            string s = "";
            int la = p.ForgeLevel(it.id), lb = p.ForgeLevel(cur.id);
            int da = Forge.Stat(it.atk, la) - Forge.Stat(cur.atk, lb), dd = Forge.Stat(it.def, la) - Forge.Stat(cur.def, lb), dh = Forge.Stat(it.hp, la) - Forge.Stat(cur.hp, lb);
            if (da != 0) s += "ATK " + Signed(da) + "  ";
            if (dd != 0) s += "DEF " + Signed(dd) + "  ";
            if (dh != 0) s += "HP " + Signed(dh) + "  ";
            return s.Trim();
        }

        static string Signed(int v) { return v > 0 ? "+" + v : v.ToString(); }

        protected static string TraitText(WeaponTrait t)
        {
            switch (t)
            {
                case WeaponTrait.Stun10: return "10% chance to stun 0.5s";
                case WeaponTrait.Bleed: return "Bleed: 20% ATK per second for 3s";
                case WeaponTrait.RangeMana: return "Each hit restores 2 mana";
                case WeaponTrait.ExecuteBonus: return "+25% damage to enemies under 30% HP";
                case WeaponTrait.LifestealStun: return "8% stun chance + lifesteal";
            }
            return "";
        }

        /// <summary>Danh sách cuộn được: content kéo thả dọc. Gán content.sizeDelta.y bằng tổng chiều cao hàng.</summary>
        protected static RectTransform MakeScroll(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            RectTransform holder = UIKit.NewRect("Scroll", parent);
            UIKit.Place(holder, anchor, pos, size);
            var sr = holder.gameObject.AddComponent<ScrollRect>();
            RectTransform vp = UIKit.NewRect("Viewport", holder);
            UIKit.Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            var img = vp.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = UIKit.NewRect("Content", vp);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, size.y);
            sr.viewport = vp;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;
            return content;
        }

        /// <summary>
        /// Dải 5 chỉ số dưới chân dung (Character / Backpack). Nền phẳng thay cho thanh có sẵn 5 vòng tròn
        /// (icon tròn của mình bị lệch tâm, nhỏ hơn vòng nền -> 2 vòng viền đè nhau, chữ đè lên vòng). holder: đáy ở y = 4 của box.
        /// </summary>
        protected static void BuildStatStrip(RectTransform holder, string[] valueLabels)
        {
            UIKit.Clear(holder);
            string[] ic = { "heart", "st_atk", "st_def", "st_mana", "st_regen" };
            for (int i = 0; i < 5; i++)
            {
                float cx = 80f + i * 135f;
                Sprite sp = i == 0 ? UIStyle.Icon(ic[i]) : UIStyle.Bp(ic[i]);
                if (sp != null) UIKit.SpriteImage(holder, "Ico", sp, new Vector2(0f, 0f), new Vector2(cx - 31f, 86f), new Vector2(62f, 62f));
                Text t = UIKit.LabelAt(holder, valueLabels[i], 21, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0f, 0f), new Vector2(cx - 66f, 54f), new Vector2(132f, 28f));
                UIKit.Fit(t, 15, 21);
            }
        }

        /// <summary>Nền dải chỉ số (khung phẳng 9-slice) + băng tối cho dòng chữ.</summary>
        protected static void StatStripBack(Transform box)
        {
            Image statsBack = UIKit.Panel(box, "StatsBack", Palette.BarBack, true);
            statsBack.raycastTarget = false;
            UIKit.Place(statsBack.rectTransform, new Vector2(0f, 0f), new Vector2(40f, 46f), new Vector2(700f, 120f));
            Sprite sp = UIStyle.Bp("detail", new Vector4(40f, 40f, 40f, 40f));
            if (sp != null)
            {
                Transform f = statsBack.transform.Find("Frame");
                if (f != null) { f.gameObject.SetActive(false); f.name = "FrameOff"; }
                statsBack.sprite = sp; statsBack.type = Image.Type.Sliced; statsBack.color = Color.white;
            }
            Image lblBack = UIKit.Panel(box, "StatLabelBack", new Color(0f, 0f, 0f, 0.45f), false);
            lblBack.raycastTarget = false;
            UIKit.Place(lblBack.rectTransform, new Vector2(0f, 0f), new Vector2(64f, 58f), new Vector2(652f, 28f));
        }

        protected static void SetContentHeight(RectTransform content, float h, float minH)
        {
            content.sizeDelta = new Vector2(0f, Mathf.Max(h, minH));
        }

        protected static string CellName(ItemRarity r)
        {
            switch (r)
            {
                case ItemRarity.Rare: return "cell2";
                case ItemRarity.Epic: return "cell3";
                case ItemRarity.Legendary: return "cell4";
                case ItemRarity.Mythic: return "cell4";
                default: return "cell0";
            }
        }

        protected static Color RarityColor(ItemRarity r)
        {
            switch (r)
            {
                case ItemRarity.Rare: return new Color32(0x3A, 0x8F, 0xE0, 0xFF);
                case ItemRarity.Epic: return new Color32(0x9A, 0x4F, 0xD8, 0xFF);
                case ItemRarity.Legendary: return new Color32(0xE0, 0xA0, 0x30, 0xFF);
                case ItemRarity.Mythic: return new Color32(0xD8, 0x3A, 0x3A, 0xFF);
                default: return new Color32(0x9A, 0x9A, 0x9A, 0xFF);
            }
        }

        /// <summary>Ô ảnh trang bị: nền tối, viền theo độ hiếm, ảnh vẽ bên trong.</summary>
        protected static Image MakeItemIcon(Transform parent, ItemData it, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            Sprite cellSp = UIStyle.Bp(CellName(it.rarity), new Vector4(34f, 34f, 34f, 34f));
            Image frame = UIKit.Panel(parent, "Icon", Color.white, cellSp == null);
            if (cellSp != null)
            {
                frame.sprite = cellSp;
                frame.type = Image.Type.Sliced;
                if (it.rarity == ItemRarity.Mythic) frame.color = new Color(1f, 0.45f, 0.45f, 1f);
            }
            else { frame.color = Palette.BarBack; UIKit.SetBorder(frame, RarityColor(it.rarity)); }
            frame.raycastTarget = false;
            UIKit.Place(frame.rectTransform, anchor, pos, size);
            Image art = UIKit.Panel(frame.transform, "Art", Color.white, false);
            UIKit.Stretch(art.rectTransform);
            art.sprite = Icons.Get(it.id);
            art.preserveAspect = true;
            art.raycastTarget = false;
            return frame;
        }
    }
}
