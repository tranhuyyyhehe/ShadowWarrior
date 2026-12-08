using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Bảng ngọc: trái là 5 món đang mặc cùng ô khảm; phải là túi ngọc (khảm / ghép). Khảm miễn phí, tháo tốn Gold.</summary>
    public class GemPanel : HomePanel
    {
        const float RowH = 130f, TileW = 150f, TileH = 138f, TileGap = 8f;
        bool combineMode;
        Button tabBag, tabCombine;
        readonly System.Action onChanged;
        RectTransform left, bag;
        Text goldText, message, hint;
        string selItem = "";
        int selIdx = -1;

        public GemPanel(Transform canvasRoot, HomeScreen homeScreen, System.Action changed)
        {
            home = homeScreen;
            quiet = true;
            onChanged = changed;
            root = UIKit.Overlay(canvasRoot, "GemPanel", new Vector2(1700f, 960f), out box);
            if (!UIKit.TitleImage(box, "gems", new Vector2(30f, -2f), 104f)) UIKit.LabelAt(box, "Gems", 60, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(40f, -18f), new Vector2(600f, 80f));
            goldText = UIKit.GoldBadge(box, new Vector2(1f, 1f), new Vector2(-130f, -26f), new Vector2(330f, 74f), 40);
            UIKit.CloseButton(box, Hide, new Vector2(-20f, -18f));
            UIKit.MakeScene(root, box, AmbienceTheme.Gems);

            SkinPanel(UIKit.Backing(box, new Vector2(1f, 1f), new Vector2(-40f, -100f), new Vector2(820f, 640f)), UIStyle.Bp("frame_r", BFrameR));
            left = UIKit.NewRect("Left", box);
            UIKit.Place(left, new Vector2(0f, 1f), new Vector2(40f, -110f), new Vector2(760f, 5f * RowH));
            tabBag = UIKit.MakeButton(box, "Bag", () => { combineMode = false; Refresh(); }, 36);
            UIKit.Place((RectTransform)tabBag.transform, new Vector2(1f, 1f), new Vector2(-440f, -130f), new Vector2(385f, 64f));
            tabCombine = UIKit.MakeButton(box, "Combine", () => { combineMode = true; hint.text = ""; Refresh(); }, 36);
            UIKit.Place((RectTransform)tabCombine.transform, new Vector2(1f, 1f), new Vector2(-55f, -130f), new Vector2(385f, 64f));
            UIKit.ButtonIcon(tabCombine, "gems", 48f);
            bag = MakeVScroll(box, new Vector2(1f, 1f), new Vector2(-55f, -214f), new Vector2(790f, 500f));
            Image infoBar = UIKit.Panel(box, "InfoBar", new Color(0.03f, 0.02f, 0.05f, 0.85f), true);
            infoBar.raycastTarget = false;
            UIKit.Place(infoBar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(1500f, 100f));
            SkinPanel(infoBar, UIStyle.Bp("detail", BDetail));
            hint = UIKit.LabelAt(box, "", 26, TextAnchor.MiddleCenter, new Color32(0xB8, 0xF0, 0xB0, 0xFF), new Vector2(0.5f, 0f), new Vector2(0f, 166f), new Vector2(1400f, 40f));
            UIKit.LabelAt(box, "Chance gems scale with weapon: Gauntlets x0.5, Dagger x0.6, Kusarigama x0.8, Odachi x1.6", 24, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 0f), new Vector2(0f, 126f), new Vector2(1400f, 36f));
            message = UIKit.LabelAt(box, "", 30, TextAnchor.MiddleLeft, Palette.Red, new Vector2(0f, 0f), new Vector2(40f, 66f), new Vector2(1000f, 40f));
            root.SetActive(false);
        }


        static readonly Vector4 BDetail = new Vector4(40f, 40f, 40f, 40f), BTab = new Vector4(45f, 0f, 45f, 0f), BCell = new Vector4(34f, 34f, 34f, 34f), BSlot = new Vector4(44f, 44f, 44f, 44f), BFrameR = new Vector4(60f, 55f, 60f, 70f);

        static void SkinPanel(Image im, Sprite sp)
        {
            if (im == null || sp == null) return;
            Transform f = im.transform.Find("Frame");
            if (f != null) { f.gameObject.SetActive(false); f.name = "FrameOff"; }
            im.sprite = sp;
            im.type = sp.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            im.pixelsPerUnitMultiplier = 1f;
            im.color = Color.white;
        }

        static RectTransform MakeVScroll(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            RectTransform holder = UIKit.NewRect("VScroll", parent);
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
            sr.scrollSensitivity = 50f;
            return content;
        }

        void Say(string s) { message.text = s; }
        void Changed() { if (onChanged != null) onChanged(); }

        public override void Refresh()
        {
            GameManager gm = GameManager.I;
            PlayerProgress p = gm.Progress;
            goldText.text = UIKit.Gold(p.gold);
            UIKit.Skin(tabBag, UIStyle.Bp(combineMode ? "tab_off" : "tab_on", BTab));
            UIKit.Skin(tabCombine, UIStyle.Bp(combineMode ? "tab_on" : "tab_off", BTab));
            BuildLeft(gm, p);
            BuildBag(gm, p);
        }

        void BuildLeft(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(left);
            for (int s = 0; s < ItemCatalog.SlotCount; s++)
            {
                ItemData it = gm.Items.Find(p.EquippedId((ItemSlot)s));
                Image row = UIKit.Panel(left, "Row", Palette.BarBack, true);
                UIKit.Place(row.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -s * RowH), new Vector2(760f, RowH - 10f));
                row.raycastTarget = false;
                SkinPanel(row, UIStyle.Bp("detail", BDetail));
                if (it == null)
                {
                    UIKit.LabelAt(row.transform, "(empty) " + ItemCatalog.SlotNames[s], 30, TextAnchor.MiddleLeft, Palette.Disabled, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(660f, 50f));
                    continue;
                }
                MakeItemIcon(row.transform, it, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(96f, 96f));
                UIKit.LabelAt(row.transform, ItemCatalog.SlotNames[s], 30, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 0.5f), new Vector2(146f, 22f), new Vector2(200f, 40f));
                Text nm = UIKit.LabelAt(row.transform, it.displayName, 24, TextAnchor.UpperLeft, RarityColor(it.rarity), new Vector2(0f, 0.5f), new Vector2(146f, -34f), new Vector2(200f, 50f));
                nm.horizontalOverflow = HorizontalWrapMode.Wrap; nm.verticalOverflow = VerticalWrapMode.Truncate;
                int n = Gems.Sockets(it);
                if (n == 0)
                {
                    UIKit.LabelAt(row.transform, "No sockets (tier 2+)", 24, TextAnchor.MiddleRight, Palette.Disabled, new Vector2(1f, 0.5f), new Vector2(-44f, 0f), new Vector2(320f, 36f));
                    continue;
                }
                for (int k = 0; k < n; k++)
                {
                    ItemData item = it; int idx = k;
                    int g, lv;
                    bool filled = p.SocketOf(it.id, k, out g, out lv);
                    string label = filled ? Gems.Get(g).name + "\n" + Gems.RomanOf(lv) : "+";
                    // ô khảm nhỏ hơn hàng (92 trong hàng 120) và lùi vào trong khung, viền mảnh hơn -> không còn đè lên khung ngoài
                    Button b = UIKit.MakeButton(row.transform, label, () => OnSocketClick(item, idx), 22);
                    UIKit.Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(-58f - (n - 1 - k) * 104f, 0f), new Vector2(94f, 92f));
                    UIKit.Skin(b, UIStyle.Bp("slot0", BSlot));
                    var img = b.GetComponent<Image>();
                    img.pixelsPerUnitMultiplier = 1.7f;
                    if (filled)
                    {
                        Image gi = UIKit.UIKitGemIcon(b.transform, (GemId)g);
                        UIKit.Place(gi.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(48f, 48f));
                    }
                    else if (selItem == it.id && selIdx == k) img.color = new Color(1.4f, 1.1f, 0.8f, 1f);
                    else img.color = new Color(0.8f, 0.8f, 0.8f, 1f);
                    if (filled) { Text t = b.GetComponentInChildren<Text>(); if (t != null) { t.color = Palette.Text; t.fontSize = 15; t.alignment = TextAnchor.LowerCenter; t.rectTransform.offsetMin = new Vector2(6f, 10f); t.rectTransform.offsetMax = new Vector2(-6f, 0f); t.text = Gems.Get(g).name + " " + Gems.RomanOf(lv); t.resizeTextForBestFit = true; t.resizeTextMinSize = 11; t.resizeTextMaxSize = 15; } }
                }
            }
        }

        string removeItem = "";
        int removeIdx = -1;

        /// <summary>Dòng thông số buff của 1 viên ngọc.</summary>
        static string GemInfo(int g, int lv)
        {
            GemDef d = Gems.Get(g);
            return Gems.Label(g, lv) + " (" + (d.armor ? "armor" : "weapon") + " gem): " + Gems.Describe(g, lv);
        }

        void OnSocketClick(ItemData it, int idx)
        {
            PlayerProgress p = GameManager.I.Progress;
            int g, lv;
            if (p.SocketOf(it.id, idx, out g, out lv))
            {
                int fee = Gems.RemoveFee(it);
                // lần bấm đầu: xem thông số; bấm lần nữa mới tháo
                if (removeItem != it.id || removeIdx != idx)
                {
                    removeItem = it.id; removeIdx = idx;
                    hint.text = GemInfo(g, lv);
                    Say("Click again to remove it (" + fee + " Gold).");
                    return;
                }
                removeItem = ""; removeIdx = -1;
                if (!p.UnsocketGem(it, idx)) { Say("Removing costs " + fee + " Gold"); return; }
                Say(""); hint.text = Gems.Label(g, lv) + " returned to the bag (-" + fee + " Gold)";
                selItem = ""; selIdx = -1;
                GameManager.I.SaveNow(); Changed(); Refresh();
                return;
            }
            removeItem = ""; removeIdx = -1;
            selItem = it.id; selIdx = idx;
            Say(""); hint.text = "Pick a " + (it.slot == ItemSlot.Weapon ? "weapon" : "armor") + " gem from the bag.";
            Refresh();
        }

        /// <summary>
        /// Tab Combine: mỗi loại ngọc đang có là 1 hàng — icon + tên, số lượng cấp I / II / III,
        /// 2 nút "3x I -> II" và "3x II -> III" kèm phí; nút sáng khi đủ 3 viên và đủ Gold.
        /// </summary>
        void BuildCombine(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(bag);
            int tier = p.MaxUnlockedTier();
            const float RowHt = 112f, W = 780f;
            int n = 0;
            for (int g = 0; g < Gems.Count; g++)
            {
                int c1 = p.GemCount(g, 1), c2 = p.GemCount(g, 2), c3 = p.GemCount(g, 3);
                if (c1 + c2 + c3 == 0) continue;
                int gem = g;
                GemDef d = Gems.Get(g);
                Image row = UIKit.Panel(bag, "Row", new Color(0.05f, 0.03f, 0.06f, 0.85f), true);
                row.raycastTarget = false;
                UIKit.Place(row.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -n * (RowHt + 8f)), new Vector2(W, RowHt));
                SkinPanel(row, UIStyle.Bp("detail", BDetail));
                // 3 dòng chữ chồng nhau trong hàng 112 px -> dòng số lượng đè lên viền dưới của khung.
                // Giờ 2 dòng: tên + loại ngọc trên cùng một dòng, số lượng từng cấp ở dòng 2 (nằm gọn trong lòng khung).
                UIKit.Fit(UIKit.LabelAt(row.transform, d.name, 27, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(108f, -12f), new Vector2(142f, 36f)), 20);
                UIKit.LabelAt(row.transform, d.armor ? "Armor gem" : "Weapon gem", 19, TextAnchor.MiddleLeft, Palette.Disabled, new Vector2(0f, 1f), new Vector2(254f, -16f), new Vector2(126f, 30f));
                // số lượng từng cấp
                int[] cnt = { c1, c2, c3 };
                for (int lv = 1; lv <= 3; lv++)
                {
                    Color col = cnt[lv - 1] >= 3 && lv < 3 ? Palette.Gold : (cnt[lv - 1] > 0 ? Palette.Text : Palette.Disabled);
                    UIKit.LabelAt(row.transform, Gems.RomanOf(lv) + " x" + cnt[lv - 1], 24, TextAnchor.MiddleLeft, col, new Vector2(0f, 1f), new Vector2(108f + (lv - 1) * 88f, -50f), new Vector2(86f, 30f));
                }
                // 2 nút ghép
                for (int lv = 1; lv <= 2; lv++)
                {
                    int from = lv;
                    int fee = Gems.CombineFee(from + 1, tier);
                    bool ok = cnt[from - 1] >= 3 && p.gold >= fee;
                    string lbl = "3x " + Gems.RomanOf(from) + " > " + Gems.RomanOf(from + 1) + "\n" + fee + " Gold";
                    Button b = UIKit.MakeButton(row.transform, lbl, () => OnCombine(gem, from), 25);
                    UIKit.Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(-14f - (2 - lv) * 196f, 0f), new Vector2(186f, 86f));
                    UIKit.Skin(b, UIStyle.Bp(ok ? "btn_equip" : "btn_sell", new Vector4(36f, 0f, 36f, 0f)));
                    b.interactable = ok;
                    Text t = b.GetComponentInChildren<Text>();
                    if (t != null) { t.color = ok ? Color.white : new Color(0.6f, 0.58f, 0.55f, 1f); t.fontStyle = FontStyle.Bold; }
                }
                // bấm vào hàng (icon) để xem buff
                UIKit.IconButton(row.transform, Icons.Gem((GemId)g), () => { hint.text = GemInfo(gem, 1) + "   |   III: " + Gems.Describe(gem, 3); }, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(84f, 84f));
                n++;
            }
            if (n == 0)
            {
                Text t = UIKit.LabelAt(bag, "No gems to combine yet.", 30, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 80f));
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            else if (string.IsNullOrEmpty(hint.text)) hint.text = "Combine 3 gems of the same level into 1 gem of the next level. Click a gem icon to see its buffs.";
            bag.sizeDelta = new Vector2(0f, Mathf.Max(500f, n * (RowHt + 8f) + 10f));
        }

        void BuildBag(GameManager gm, PlayerProgress p)
        {
            if (combineMode) { BuildCombine(gm, p); return; }
            UIKit.Clear(bag);
            int tier = p.MaxUnlockedTier();
            int n = 0;
            const int cols = 5;
            for (int g = 0; g < Gems.Count; g++)
            {
                for (int lv = 3; lv >= 1; lv--)
                {
                    int count = p.GemCount(g, lv);
                    if (count <= 0) continue;
                    int gem = g, level = lv;
                    int cx = n % cols, cy = n / cols;
                    Button b = UIKit.MakeButton(bag, "", () => { if (combineMode) OnCombine(gem, level); else OnBagClick(gem, level); }, 24);
                    UIKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(cx * (TileW + TileGap), -cy * (TileH + TileGap)), new Vector2(TileW, TileH));
                    UIKit.Skin(b, UIStyle.Bp("cell0", BCell));
                    UIKit.SpriteImage(b.transform, "Gem", Icons.Gem((GemId)g), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(76f, 76f));
                    UIKit.LabelAt(b.transform, "x" + count, 24, TextAnchor.LowerRight, Palette.Text, new Vector2(1f, 1f), new Vector2(-10f, -62f), new Vector2(60f, 30f));
                    UIKit.LabelAt(b.transform, Gems.Label(g, lv), 22, TextAnchor.LowerCenter, Palette.Text, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(TileW - 12f, 30f));
                    if (combineMode)
                    {
                        if (lv < Gems.MaxLevel)
                        {
                            int fee = Gems.CombineFee(lv + 1, tier);
                            bool ok = count >= 3 && p.gold >= fee;
                            b.interactable = ok;
                            UIKit.LabelAt(b.transform, fee + "g", 20, TextAnchor.UpperLeft, ok ? Palette.Gold : Palette.Disabled, new Vector2(0f, 1f), new Vector2(10f, -6f), new Vector2(70f, 26f));
                        }
                        else b.interactable = false;
                    }
                    n++;
                }
            }
            if (n == 0)
            {
                Text t = UIKit.LabelAt(bag, "No gems yet.\nBuy them in Shop > Gems or get them from drops.", 30, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 140f));
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            bag.sizeDelta = new Vector2(0f, Mathf.Max(500f, ((n + cols - 1) / cols) * (TileH + TileGap) + 10f));
        }

        void OnBagClick(int gem, int level)
        {
            GameManager gm = GameManager.I;
            PlayerProgress p = gm.Progress;
            ItemData it = string.IsNullOrEmpty(selItem) ? null : gm.Items.Find(selItem);
            removeItem = ""; removeIdx = -1;
            hint.text = GemInfo(gem, level);           // luôn hiện thông số buff của viên vừa bấm
            if (it == null || selIdx < 0) { Say("To socket it: pick an empty socket on the left, then this gem."); return; }
            GemDef d = Gems.Get(gem);
            if (d.armor == (it.slot == ItemSlot.Weapon)) { Say(d.armor ? "Armor gems go on armor pieces." : "Weapon gems go on the weapon."); return; }
            if (p.HasGemOn(it.id, gem)) { Say("This item already has a " + d.name + "."); return; }
            if (!p.SocketGem(it, selIdx, gem, level)) { Say("Cannot socket this gem here."); return; }
            Say(""); hint.text = Gems.Label(gem, level) + " socketed: " + Gems.Describe(gem, level);
            selItem = ""; selIdx = -1;
            gm.SaveNow(); Changed(); Refresh();
        }

        void OnCombine(int gem, int level)
        {
            PlayerProgress p = GameManager.I.Progress;
            hint.text = GemInfo(gem, level) + (level < Gems.MaxLevel ? "  ->  " + Gems.Label(gem, level + 1) + ": " + Gems.Describe(gem, level + 1) : "");
            if (!p.CombineGem(gem, level)) { Say("Need 3 gems and enough Gold."); return; }
            Say(""); hint.text = "Combined into " + Gems.Label(gem, level + 1) + ".";
            GameManager.I.SaveNow(); Changed(); Refresh();
        }
    }
}
