using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    public enum ShopTab { Weapon, Armor, Helmet, Pants, Boots, Scroll, Gem, Gold, Stat }

    /// <summary>Shop 8 mục. Trang bị / cuộn phép mua bằng Gold; Gold/Stat là giao diện gói tiền thật (chưa mua được).</summary>
    public class ShopPanel : HomePanel
    {
        const float CardW = 330f, CardH = 580f, Gap = 24f;
        // khung nhìn vừa khít 4 thẻ
        const float VW = 4f * (CardW + Gap) - Gap + 20f;
        RectTransform list, tabBar;
        ScrollRect hscroll;
        Text goldText, message;
        ShopTab tab = ShopTab.Weapon;
        GameObject setPop;
        readonly Image[] tabImages = new Image[9];
        static readonly string[] TabNames = { "Weapon", "Armor", "Helmet", "Legs", "Boots", "Scrolls", "Gems", "Gold", "Stat" };

        public ShopPanel(Transform canvasRoot, HomeScreen homeScreen)
        {
            home = homeScreen;
            quiet = true;
            root = UIKit.Overlay(canvasRoot, "ShopPanel", new Vector2(1700f, 960f), out box);
            if (!UIKit.TitleImage(box, "shop", new Vector2(30f, -6f), 100f)) UIKit.LabelAt(box, "Shop", 64, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(600f, 90f));
            goldText = UIKit.GoldBadge(box, new Vector2(1f, 1f), new Vector2(-50f, -30f), new Vector2(330f, 74f), 40);
            tabBar = UIKit.NewRect("Tabs", box);
            UIKit.Place(tabBar, new Vector2(0.5f, 1f), new Vector2(0f, -125f), new Vector2(1640f, 76f));
            BuildTabs();
            list = MakeHScroll(box, new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(VW, CardH + 20f), out hscroll);
            hscroll.onValueChanged.AddListener(v => UpdatePage());
            UIKit.ButtonAt(box, "<", () => Nudge(-1), new Vector2(0f, 1f), new Vector2(25f, -215f - (CardH + 20f) / 2f + 50f), new Vector2(80f, 100f), 50);
            UIKit.ButtonAt(box, ">", () => Nudge(1), new Vector2(1f, 1f), new Vector2(-25f, -215f - (CardH + 20f) / 2f + 50f), new Vector2(80f, 100f), 50);
            message = UIKit.LabelAt(box, "", 32, TextAnchor.MiddleCenter, Palette.Red, new Vector2(0.5f, 0f), new Vector2(0f, 125f), new Vector2(1200f, 50f));
            UIKit.ButtonAt(box, "Back", Hide, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(260f, 90f), 38);
            UIKit.MakeScene(root, box, AmbienceTheme.Shop);
            UIKit.Backing(box, new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(1640f, CardH + 40f));
            root.SetActive(false);
        }

        void BuildTabs()
        {
            for (int i = 0; i < TabNames.Length; i++)
            {
                ShopTab t = (ShopTab)i;
                Button b = UIKit.MakeButton(tabBar, TabNames[i], () => SetTab(t), 30);
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 0.5f), new Vector2(i * 182f, 0f), new Vector2(176f, 72f));
                tabImages[i] = b.GetComponent<Image>();
                string[] ico = { "weapon", "armor", "helmet", "legs", "boots", "scroll", "gems", "coins", "stat" };
                if (UIStyle.Icon(ico[i]) != null)
                {
                    UIKit.ButtonIcon(b, ico[i], 54f);
                    Text tt = b.GetComponentInChildren<Text>();
                    if (tt != null) tt.fontSize = 24;
                }
            }
        }

        public void Open(ShopTab t) { tab = t; Show(); JumpToTier(); }

        void SetTab(ShopTab t) { tab = t; message.text = ""; list.anchoredPosition = Vector2.zero; Refresh(); JumpToTier(); }

        int firstRelevant = -1;     // chỉ số thẻ đầu tiên của bậc cao nhất đã mở (tab trang bị)

        /// <summary>Trượt danh sách tới món đầu tiên của bậc cao nhất đã mở khoá: không phải lật qua đồ bậc thấp.</summary>
        void JumpToTier()
        {
            if (firstRelevant <= 0 || list == null) { UpdatePage(); return; }
            float w = list.sizeDelta.x, vw = VW;
            float x = Mathf.Clamp(firstRelevant * (CardW + Gap), 0f, Mathf.Max(0f, w - vw));
            list.anchoredPosition = new Vector2(-x, 0f);
            UpdatePage();
        }

        Text pageText;
        void UpdatePage()
        {
            if (pageText == null) pageText = UIKit.LabelAt(box, "", 26, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 0f), new Vector2(430f, 60f), new Vector2(460f, 40f));
            float w = list.sizeDelta.x, vw = VW;
            int total = Mathf.Max(1, Mathf.RoundToInt((w - 10f) / (CardW + Gap)));
            int perPage = Mathf.Max(1, Mathf.FloorToInt((vw + Gap) / (CardW + Gap)));
            int first = Mathf.Clamp(Mathf.RoundToInt(-list.anchoredPosition.x / (CardW + Gap)) + 1, 1, total);
            int last = Mathf.Min(total, first + perPage - 1);
            pageText.text = total <= perPage ? "" : "Items " + first + " - " + last + " of " + total;
        }

        public override void Refresh()
        {
            GameManager gm = GameManager.I;
            PlayerProgress p = gm.Progress;
            goldText.text = UIKit.Gold(p.gold);

            for (int i = 0; i < tabImages.Length; i++)
                tabImages[i].color = (ShopTab)i == tab ? new Color32(0x6A, 0x24, 0x1C, 0xFF) : Palette.Panel;

            float keepX = list.anchoredPosition.x;
            firstRelevant = -1;
            UIKit.Clear(list);
            cardShift = 0f;
            switch (tab)
            {
                case ShopTab.Weapon: BuildItems(gm, p, ItemSlot.Weapon); break;
                case ShopTab.Armor: BuildItems(gm, p, ItemSlot.Armor); break;
                case ShopTab.Helmet: BuildItems(gm, p, ItemSlot.Helmet); break;
                case ShopTab.Pants: BuildItems(gm, p, ItemSlot.Pants); break;
                case ShopTab.Boots: BuildItems(gm, p, ItemSlot.Boots); break;
                case ShopTab.Scroll: firstRelevant = -1; BuildScrolls(gm, p); break;
                case ShopTab.Gem: firstRelevant = -1; BuildGems(gm, p); break;
                case ShopTab.Gold:
                    cardShift = CenterShift(gm.Config.goldPacks.Length);
                    BuildPacks(gm.Config.goldPacks, 0);
                    SetCount(gm.Config.goldPacks.Length);
                    break;
                default:
                    BuildPacks(gm.Config.statPointPacks, 0);
                    BuildPacks(gm.Config.statBoostPacks, gm.Config.statPointPacks.Length);
                    SetCount(gm.Config.statPointPacks.Length + gm.Config.statBoostPacks.Length);
                    break;
            }
            // giữ vị trí trượt (khi mua xong không bị nhảy về đầu)
            float maxX = Mathf.Max(0f, list.sizeDelta.x - VW);
            list.anchoredPosition = new Vector2(Mathf.Clamp(keepX, -maxX, 0f), 0f);
        }

        static RectTransform MakeHScroll(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, out ScrollRect sr)
        {
            RectTransform holder = UIKit.NewRect("HScroll", parent);
            UIKit.Place(holder, anchor, pos, size);
            sr = holder.gameObject.AddComponent<ScrollRect>();
            RectTransform vp = UIKit.NewRect("Viewport", holder);
            UIKit.Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            var img = vp.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = UIKit.NewRect("Content", vp);
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(size.x, 0f);
            sr.viewport = vp;
            sr.content = content;
            sr.horizontal = true;
            sr.vertical = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.08f;
            sr.inertia = true;
            sr.decelerationRate = 0.08f;
            sr.scrollSensitivity = 60f;
            return content;
        }

        void Nudge(int dir)
        {
            float w = list.sizeDelta.x, vw = ((RectTransform)hscroll.viewport).rect.width;
            if (w <= vw) return;
            float x = Mathf.Clamp(-list.anchoredPosition.x + dir * (CardW + Gap) * 2f, 0f, w - vw);
            list.anchoredPosition = new Vector2(-x, 0f);
            UpdatePage();
        }

        float cardShift;   // dồn thẻ vào giữa khi ít hơn 4 thẻ (tab Gold)
        static float CenterShift(int n) { float cw = n * (CardW + Gap) - Gap + 20f; return cw < VW ? (VW - cw) * 0.5f : 0f; }

        void SetCount(int n)
        {
            list.sizeDelta = new Vector2(Mathf.Max(n * (CardW + Gap) - Gap + 20f, VW), 0f);
        }

        /// <summary>Thẻ dọc: dải màu độ hiếm, ô ảnh lớn, tên, mô tả, giá, nút mua.</summary>
        Image Card(int i, Color accent)
        {
            Image card = UIKit.Panel(list, "Card", Palette.Panel, true);
            UIKit.Place(card.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f + cardShift + i * (CardW + Gap), 0f), new Vector2(CardW, CardH));
            UIKit.SetBorder(card, accent);
            Image bar = UIKit.Panel(card.transform, "Accent", accent, false);
            UIKit.Place(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(CardW, 10f));
            bar.raycastTarget = false;
            return card;
        }

        /// <summary>Chữ xuống dòng trong khung, tự thu nhỏ nếu vẫn dài (không tràn ra ngoài thẻ).</summary>
        static void Fit(Text t, int minSize)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = minSize;
            t.resizeTextMaxSize = t.fontSize;
        }

        void BuildItems(GameManager gm, PlayerProgress p, ItemSlot slot)
        {
            int n = 0;
            firstRelevant = -1;
            int topTier = p.MaxUnlockedTier();
            foreach (ItemData it in gm.Items.items)
            {
                if (it.slot != slot || it.bossDrop) continue;
                if (firstRelevant < 0 && it.tier >= topTier && !it.standalone) firstRelevant = n;
                ItemData item = it;
                bool owned = p.Owns(item.id);
                bool unlocked = p.TierUnlocked(item.tier);
                Color rc = RarityColor(item.rarity);
                Image card = Card(n, rc);
                Transform c = card.transform;
                var cardBtn = card.gameObject.AddComponent<Button>();
                cardBtn.transition = Selectable.Transition.None;
                cardBtn.onClick.AddListener(() => ShowSetInfo(item));
                card.raycastTarget = true;
                MakeItemIcon(c, item, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(190f, 190f));
                Fit(UIKit.LabelAt(c, item.displayName, 32, TextAnchor.MiddleCenter, owned ? Palette.Gold : Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -208f), new Vector2(CardW - 24f, 42f)), 20);
                bool wk = slot == ItemSlot.Weapon && item.weaponKind != WeaponKind.Sword;
                string kind = slot == ItemSlot.Weapon ? ItemCatalog.KindLabel(item.weaponKind) : SetName(item);
                Fit(UIKit.LabelAt(c, item.rarity + "  -  " + kind, 22, TextAnchor.MiddleCenter, rc, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(CardW - 24f, 28f)), 18);
                Fit(UIKit.LabelAt(c, (slot == ItemSlot.Weapon || item.standalone) ? item.desc : "", 21, TextAnchor.UpperCenter, new Color(0.88f, 0.86f, 0.8f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -282f), new Vector2(CardW - 20f, 98f)), 16);   // 3.19o: min 19 làm cụt câu cuối (Nightreaper, Shadowneedle)
                Fit(UIKit.LabelAt(c, Stats(item), 26, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -384f), new Vector2(CardW - 24f, 34f)), 16);
                string cmp = owned ? "" : Compare(item, p, gm.Items);
                // so với đồ đang mặc: tăng = xanh, giảm = đỏ, có cả tăng lẫn giảm = vàng
                bool up = cmp.Contains("+"), down = cmp.Contains("-");
                Color cc = up && !down ? new Color32(0xB8, 0xF0, 0xB0, 0xFF) : (down && !up ? new Color32(0xFF, 0x8A, 0x80, 0xFF) : new Color32(0xF0, 0xD8, 0x80, 0xFF));
                Fit(UIKit.LabelAt(c, cmp == "" ? "" : (up && !down ? "▲ " : (down && !up ? "▼ " : "")) + cmp, 22, TextAnchor.MiddleCenter, cc, new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(CardW - 24f, 28f)), 16);
                UIKit.LabelAt(c, unlocked ? item.price + " Gold" : "Beat Boss " + (item.tier - 1), 30, TextAnchor.MiddleCenter, unlocked ? Palette.Gold : Palette.Red, new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(CardW - 20f, 40f));
                Button buy = UIKit.ButtonAt(c, owned ? "Owned" : "Buy", () => OnBuy(item), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(250f, 70f), 32);
                buy.interactable = !owned && unlocked && p.gold >= item.price;
                n++;
            }
            SetCount(n);
        }

        void ShowSetInfo(ItemData item)
        {
            if (item.weaponKind == WeaponKind.Boss || item.standalone) return;
            GameManager gm = GameManager.I;
            int set = Mathf.Clamp(item.SetId, 0, ItemCatalog.SetCount - 1);
            int have = gm.Progress.SetCounts(gm.Items)[set];
            if (setPop != null) Object.Destroy(setPop);
            Image dim = UIKit.Panel(box, "SetPopup", new Color(0f, 0f, 0f, 0.7f), false);
            setPop = dim.gameObject;
            UIKit.Stretch(dim.rectTransform);
            var close = setPop.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(() => { Object.Destroy(setPop); setPop = null; });
            Image pan = UIKit.Panel(setPop.transform, "Pan", Palette.Panel, true);
            UIKit.Place(pan.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 420f));
            UIKit.SetBorder(pan, RarityColor(item.rarity));
            UIKit.LabelAt(pan.transform, item.displayName, 40, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(880f, 56f));
            Text t = UIKit.LabelAt(pan.transform, SetInfoText.Build(set, have, new Color32(0xB8, 0xF0, 0xB0, 0xFF), Palette.Disabled), 30, TextAnchor.UpperLeft, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(880f, 250f));
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.LabelAt(pan.transform, "Tap anywhere to close", 22, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(600f, 34f));
        }

        void BuildGems(GameManager gm, PlayerProgress p)
        {
            int price = Gems.BuyPrice(p.MaxUnlockedTier());
            for (int g = 0; g < Gems.Count; g++)
            {
                int gem = g;
                GemDef d = Gems.Get(g);
                Image card = Card(g, d.color);
                Transform c = card.transform;
                Image frame = UIKit.Panel(c, "Icon", Palette.BarBack, true);
                frame.raycastTarget = false;
                UIKit.Place(frame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(200f, 200f));
                Image stone = UIKit.Panel(frame.transform, "Stone", Color.white, false);
                stone.raycastTarget = false;
                stone.sprite = Icons.Gem((GemId)g);
                stone.preserveAspect = true;
                UIKit.Stretch(stone.rectTransform);
                Fit(UIKit.LabelAt(c, d.name + " (" + d.title + ")", 30, TextAnchor.MiddleCenter, Color.Lerp(d.color, Color.white, 0.35f), new Vector2(0.5f, 1f), new Vector2(0f, -236f), new Vector2(CardW - 24f, 40f)), 18);
                Fit(UIKit.LabelAt(c, (d.armor ? "Armor gem" : "Weapon gem") + "  -  Lv I", 22, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 1f), new Vector2(0f, -278f), new Vector2(CardW - 24f, 28f)), 16);
                Fit(UIKit.LabelAt(c, Gems.Describe(g, 1), 22, TextAnchor.UpperCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(CardW - 30f, 90f)), 14);
                UIKit.LabelAt(c, "Owned: " + (p.GemCount(g, 1) + p.GemCount(g, 2) + p.GemCount(g, 3)), 22, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 0f), new Vector2(0f, 136f), new Vector2(CardW - 20f, 30f));
                UIKit.LabelAt(c, price + " Gold", 30, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(CardW - 20f, 40f));
                Button buy = UIKit.ButtonAt(c, "Buy", () => OnBuyGem(gem), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(250f, 70f), 32);
                buy.interactable = p.gold >= price;
            }
            SetCount(Gems.Count);
        }

        void OnBuyGem(int gem)
        {
            GameManager gm = GameManager.I;
            if (!gm.Progress.BuyGem(gem)) { message.text = "Not enough Gold"; return; }
            message.text = "";
            gm.SaveNow();
            Refresh();
            home.RefreshHome();
        }

        void BuildScrolls(GameManager gm, PlayerProgress p)
        {
            int n = 0;
            foreach (SpellDef d in Spells.Active)
            {
                if (d.shopPrice <= 0) continue;
                SpellDef spell = d;
                bool unlocked = true;      // cuộn phép không còn khoá theo boss (chỉ cần đủ cấp khi học)
                Image card = Card(n, d.SchoolColor);
                Transform c = card.transform;
                Image frame = UIKit.Panel(c, "Icon", Palette.BarBack, true);
                frame.raycastTarget = false;
                UIKit.Place(frame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(200f, 200f));
                Image art = UIKit.Panel(frame.transform, "Art", Color.white, false);
                UIKit.Stretch(art.rectTransform);
                art.sprite = Icons.Scroll(d.school);
                art.raycastTarget = false;
                Image badge = UIKit.Panel(frame.transform, "Badge", Color.white, false);
                UIKit.Place(badge.rectTransform, new Vector2(1f, 0f), new Vector2(-34f, 34f), new Vector2(76f, 76f));
                badge.sprite = Icons.Spell(d.id);
                badge.raycastTarget = false;
                UIKit.LabelAt(c, d.name + "  (T" + d.tier + ")", 32, TextAnchor.MiddleCenter, d.SchoolColor, new Vector2(0.5f, 1f), new Vector2(0f, -236f), new Vector2(CardW - 20f, 42f));
                UIKit.LabelAt(c, d.mana + " mana, " + d.cooldown + "s cooldown", 22, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(CardW - 20f, 30f));
                Fit(UIKit.LabelAt(c, d.desc, 22, TextAnchor.UpperCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -316f), new Vector2(CardW - 30f, 120f)), 14);
                int have = p.ScrollCount((int)d.id);
                bool lvOk = p.level >= d.minLevel;
                UIKit.LabelAt(c, "Owned: " + have + "     " + (lvOk ? "Learn now" : "Learn at Lv " + d.minLevel), 22, TextAnchor.MiddleCenter, lvOk ? Palette.Text : new Color(1f, 0.6f, 0.45f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 136f), new Vector2(CardW - 20f, 30f));
                UIKit.LabelAt(c, unlocked ? d.shopPrice + " Gold" : "Beat Boss " + (d.tier - 1), 30, TextAnchor.MiddleCenter, unlocked ? Palette.Gold : Palette.Red, new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(CardW - 20f, 40f));
                Button buy = UIKit.ButtonAt(c, "Buy", () => OnBuyScroll(spell), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(250f, 70f), 32);
                buy.interactable = unlocked && p.gold >= d.shopPrice;
                n++;
            }
            SetCount(n);
        }

        // Gói tiền thật: chỉ giao diện, bấm Buy chỉ hiện thông báo.
        void BuildPacks(PurchasePack[] packs, int start)
        {
            for (int i = 0; i < packs.Length; i++)
            {
                Image card = Card(start + i, Palette.Gold);
                Transform c = card.transform;
                // đống tiền: icon xu to dần theo gói + quầng vàng; gói lớn nhất có nhãn BEST VALUE
                Image glow = UIKit.Panel(c, "Glow", new Color(1f, 0.8f, 0.3f, 0.25f + 0.12f * i), false);
                glow.sprite = UIStyle.Glow; glow.raycastTarget = false;
                UIKit.Place(glow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(240f, 240f));
                Sprite coin = UIStyle.Icon("coins");
                int pile = Mathf.Min(3, i + 1);
                for (int k = 0; k < pile && coin != null; k++)
                {
                    float off = (k - (pile - 1) * 0.5f) * 46f;
                    UIKit.SpriteImage(c, "Coin", coin, new Vector2(0.5f, 1f), new Vector2(off, -40f - Mathf.Abs(off) * 0.3f), new Vector2(120f + 12f * i, 120f + 12f * i));
                }
                UIKit.LabelAt(c, packs[i].name, 38, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(CardW - 20f, 60f)).fontStyle = FontStyle.Bold;
                UIKit.LabelAt(c, packs[i].priceText, 30, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -270f), new Vector2(CardW - 20f, 44f));
                UIKit.LabelAt(c, "Sample pack - not for sale yet", 19, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(CardW - 20f, 30f));
                if (i == packs.Length - 1)
                {
                    Image rib = UIKit.Panel(c, "Best", new Color(0.75f, 0.12f, 0.1f, 0.95f), false);
                    rib.raycastTarget = false;
                    UIKit.Place(rib.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(200f, 34f));
                    UIKit.LabelAt(rib.transform, "BEST VALUE", 20, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 34f)).fontStyle = FontStyle.Bold;
                }
                Button pb = UIKit.ButtonAt(c, "Buy", OnPackClicked, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(250f, 70f), 32);
                pb.GetComponent<Image>().color = new Color(0.8f, 0.8f, 0.8f, 1f);
            }
        }

        void OnPackClicked() { message.text = "Purchases are not available yet."; }

        void OnBuy(ItemData item) { if (GameManager.I.BuyItem(item)) { Refresh(); home.RefreshHome(); } }

        void OnBuyScroll(SpellDef d) { if (GameManager.I.BuyScroll((int)d.id)) { message.text = ""; Refresh(); home.RefreshHome(); } }
    }
}
