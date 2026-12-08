using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    public class HomeScreen : MonoBehaviour
    {
        public Sprite avatarFrame;
        public Sprite settingsIcon;
        GameObject homeAvatar;

        Text levelText, expText, goldText;
        RectTransform expFill;
        SmoothBar expBar;
        CountUp goldCount;
        PanelPop levelPop;
        bool shownInit;
        GameObject levelSelection, modeSelect;
        PanelPop modePop;
        Text modeBest;
        RectTransform levelGrid;
        Text chapterTitle, chapterInfo;
        readonly Image[] chapterTabs = new Image[5];
        readonly Button[] chapterButtons = new Button[5];
        readonly Button[] diffButtons = new Button[3];
        int selectedChapter = 1;
        SpellTreePanel spellTree;
        GemPanel gems;
        UpgradePanel character;
        BackpackPanel backpack;
        ShopPanel shop;
        SettingsPanel settings;
        ConfirmDialog confirmNewGame;
        bool starting;

        void Start()
        {
            Time.timeScale = 1f;
            Sfx.PlayMusic("music_menu"); Sfx.Warmup();
            UIKit.EnsureEventSystem();
            Build();
            RefreshHome();
            TitleScreen.ShowOnLaunch();      // màn đăng nhập + loading lúc mở game (1 lần)
        }

        void Update()
        {
            // chấm báo / thẻ trận kế tiếp tự cập nhật (cộng điểm, học phép, New Game... ở các bảng con)
            badgeTimer -= Time.unscaledDeltaTime;
            if (badgeTimer <= 0f && statBadge != null) { badgeTimer = 0.5f; RefreshBadges(); RefreshNextCard(); }
            if (starting || confirmNewGame == null || !Input.GetKeyDown(KeyCode.Escape)) return;
            if (confirmNewGame.IsOpen) confirmNewGame.Hide();
            else if (settings.IsOpen) settings.Hide();
            else if (spellTree.IsOpen) spellTree.Hide();
            else if (gems.IsOpen) gems.Hide();
            else if (shop.IsOpen) shop.Hide();
            else if (backpack.IsOpen) backpack.Hide();
            else if (character.IsOpen) character.Hide();
            else if (levelSelection.activeSelf) CloseLevelSelection();
            else if (modeSelect.activeSelf) CloseModeSelect();
        }

        void Build()
        {
            Canvas canvas = UIKit.CreateCanvas("HomeCanvas", 0);
            Transform root = canvas.transform;

            Texture2D homeTex = Resources.Load<Texture2D>("Backgrounds/home_bg");
            if (homeTex != null)
            {
                // nền Home "sống": ảnh trôi chậm, sương, lá phong rơi, tàn lửa bay
                Image hb = UIKit.Panel(root, "HomeBg", Color.black, false);
                hb.raycastTarget = false;
                UIKit.Stretch(hb.rectTransform);
                SceneAmbience.Attach(hb.transform, Sprite.Create(homeTex, new Rect(0, 0, homeTex.width, homeTex.height), new Vector2(0.5f, 0.5f), 100f), AmbienceTheme.Home);
                // bố cục mới - phủ tối nhẹ bên trái (cột chính), trên (thanh hồ sơ) và dưới (thanh menu);
                // nửa phải để trống cho cảnh + bóng kiếm sĩ trên vách đá (thẻ "trận kế tiếp" cũ từng che vách đá)
                Image shade = UIKit.Panel(root, "LeftShade", new Color(0.1f, 0.04f, 0.08f, 0.5f), false);
                shade.sprite = UIStyle.HorizontalFade; shade.raycastTarget = false;
                shade.rectTransform.anchorMin = new Vector2(0f, 0f); shade.rectTransform.anchorMax = new Vector2(0f, 1f);
                shade.rectTransform.pivot = new Vector2(0f, 0.5f);
                shade.rectTransform.offsetMin = new Vector2(0f, 0f); shade.rectTransform.offsetMax = new Vector2(980f, 0f);
                Image foot = UIKit.Panel(root, "BottomShade", new Color(0.06f, 0.02f, 0.06f, 0.55f), false);
                foot.sprite = UIStyle.VerticalFade; foot.raycastTarget = false;
                foot.rectTransform.anchorMin = new Vector2(0f, 0f); foot.rectTransform.anchorMax = new Vector2(1f, 0f);
                foot.rectTransform.pivot = new Vector2(0.5f, 0f);
                foot.rectTransform.sizeDelta = new Vector2(0f, 300f); foot.rectTransform.anchoredPosition = Vector2.zero;
                Image top = UIKit.Panel(root, "TopShade", new Color(0.06f, 0.02f, 0.06f, 0.45f), false);
                top.sprite = UIStyle.VerticalFade; top.raycastTarget = false;
                top.rectTransform.anchorMin = new Vector2(0f, 1f); top.rectTransform.anchorMax = new Vector2(1f, 1f);
                top.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                top.rectTransform.sizeDelta = new Vector2(0f, 190f); top.rectTransform.anchoredPosition = new Vector2(0f, -95f);
                top.rectTransform.localScale = new Vector3(1f, -1f, 1f);      // lật: đậm ở mép trên, mờ dần xuống
            }

            // ---- Thanh trên: hồ sơ (huy hiệu + Lv + EXP) bên trái, vàng + cài đặt bên phải ----
            Image info = UIKit.Panel(root, "InfoPanel", new Color(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b, 0.82f), true);
            UIKit.Place(info.rectTransform, new Vector2(0f, 1f), new Vector2(96f, -42f), new Vector2(440f, 100f));
            levelText = UIKit.LabelAt(info.transform, "Lv. 1", 40, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(102f, -4f), new Vector2(320f, 50f));
            Image barBg;
            expFill = UIKit.MakeBar(info.transform, Palette.Gold, new Vector2(0f, 1f), new Vector2(102f, -56f), new Vector2(310f, 12f), out barBg);
            expBar = expFill.gameObject.AddComponent<SmoothBar>();
            expBar.fill = expFill;
            expBar.speed = 0.9f;
            expText = UIKit.LabelAt(info.transform, "EXP 0/100", 22, TextAnchor.MiddleLeft, new Color(0.86f, 0.82f, 0.76f, 1f), new Vector2(0f, 1f), new Vector2(102f, -70f), new Vector2(320f, 26f));
            if (avatarFrame != null)      // huy hiệu vòng thép + bóng nhân vật theo vũ khí
                homeAvatar = EnemyPortraits.HeroMedallion(root, new Vector2(0f, 1f), new Vector2(14f, -8f), AvatarSize);

            // ô vàng dùng chung (đồng xu vẽ tay + số có dấu phẩy, tự co khi số quá dài) + nút "+" mở Shop tab Gold
            goldText = UIKit.GoldBadge(root, new Vector2(1f, 1f), new Vector2(-136f, -36f), new Vector2(290f, 72f), 36, 76f);
            Transform gold = goldText.transform.parent;
            goldCount = goldText.gameObject.AddComponent<CountUp>();
            UIKit.ButtonAt(gold, "+", OpenShopGold, new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(56f, 56f), 40);
            if (settingsIcon != null)
                UIKit.IconButton(root, settingsIcon, () => Open(settings), new Vector2(1f, 1f), new Vector2(-22f, -24f), new Vector2(96f, 96f), 0f);
            else
                UIKit.ButtonAt(root, "Settings", () => Open(settings), new Vector2(1f, 1f), new Vector2(-26f, -34f), new Vector2(170f, 80f), 28);

            // ---- Cột chính bên trái: đường chương -> thẻ trận kế tiếp -> nút FIGHT (hành động chính, to và đỏ) -> Game Modes ----
            // (tham khảo: menu chính của game đối kháng / hành động đặt "vào trận" lên đầu, một nút nổi bật duy nhất)
            // Bỏ logo khỏi Home (đã có ở màn tiêu đề) -> chỗ đó thành "đường chương": tên chương + 10 mốc level
            // (kiểu bản đồ chặng của game hành động trên điện thoại), nhìn là biết mình đang ở đâu, bấm vào mở bảng chọn level
            BuildChapterTrack(root);
            BuildNextCard(root);
            Button modes = UIKit.ButtonIcon(UIKit.ButtonAt(root, "Game Modes", OpenModeSelect, new Vector2(0f, 1f), new Vector2(ColX, -724f), new Vector2(ColW, 84f), 36), "quest", 70f);

            // ---- Thanh menu dưới: 5 ô vuông icon + chữ (Character / Backpack / Spell Tree / Gems / Shop) ----
            Button bChar = DockTile(root, 0, "Character", "character", () => Open(character));
            Button bBag = DockTile(root, 1, "Backpack", "backpack", () => Open(backpack));
            Button bTree = DockTile(root, 2, "Spell Tree", "spelltree", () => Open(spellTree));
            Button bGems = DockTile(root, 3, "Gems", "gems", () => Open(gems));
            Button bShop = DockTile(root, 4, "Shop", "coins", OpenShopWeapon);

            // trượt vào khi mở Home: cột chính từ trái, menu dưới từ dưới lên, thanh trên từ trên xuống
            EntranceFx.Add(trackRoot, 0.06f, new Vector2(-160f, 0f));
            EntranceFx.Add(nextCard, 0.12f, new Vector2(-160f, 0f));
            EntranceFx.Add(nextBtn.gameObject, 0.2f, new Vector2(-160f, 0f));
            EntranceFx.Add(modes.gameObject, 0.28f, new Vector2(-160f, 0f));
            Button[] dock = { bChar, bBag, bTree, bGems, bShop };
            for (int i = 0; i < dock.Length; i++) EntranceFx.Add(dock[i].gameObject, 0.3f + i * 0.06f, new Vector2(0f, -150f));
            EntranceFx.Add(info.gameObject, 0.05f, new Vector2(0f, 70f));
            EntranceFx.Add(gold.gameObject, 0.12f, new Vector2(0f, 70f));
            // chấm báo: còn điểm chỉ số chưa cộng / có cuộn phép học được
            statBadge = Badge(bChar.transform);
            scrollBadge = Badge(bTree.transform);

            BuildLevelSelection(root);
            BuildModeSelect(root);
            character = new UpgradePanel(root, this);
            backpack = new BackpackPanel(root, this, RefreshHome);
            backpack.forge = new ForgePanel(root, this, () => { backpack.Refresh(); RefreshHome(); });
            spellTree = new SpellTreePanel(root, this, RefreshHome);
            gems = new GemPanel(root, this, RefreshHome);
            shop = new ShopPanel(root, this);
            settings = new SettingsPanel(root, this);
            // Settings không còn New Game -> hộp xác nhận dùng cho Log out; hộp đăng nhập tạo sau để nằm trên Settings
            confirmNewGame = new ConfirmDialog(root, this, "Log out of this account?");
            settings.SetConfirm(confirmNewGame);
            settings.SetLogin(new LoginDialog(root, this));
        }

        static readonly Vector4 BFrameR = new Vector4(60f, 55f, 60f, 70f), BTab = new Vector4(45f, 0f, 45f, 0f), BCell = new Vector4(34f, 34f, 34f, 34f), BBtn = new Vector4(36f, 0f, 36f, 0f);

        static void SkinBox(Image im)
        {
            Sprite sp = UIStyle.Bp("frame_r", BFrameR);
            if (im == null || sp == null) return;
            Transform f = im.transform.Find("Frame");
            if (f != null) { f.gameObject.SetActive(false); f.name = "FrameOff"; }
            im.sprite = sp; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; im.color = Color.white;
        }

        void BuildLevelSelection(Transform root)
        {
            Image overlay = UIKit.Panel(root, "LevelSelection", new Color(0f, 0f, 0f, 0.8f), false);
            UIKit.Stretch(overlay.rectTransform);
            levelSelection = overlay.gameObject;

            Image box = UIKit.Panel(overlay.transform, "Box", new Color(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b, 0.97f), true);
            UIKit.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1560f, 860f));
            SkinBox(box);
            if (!UIKit.TitleImage(box.transform, "selectlevel", new Vector2(30f, 6f), 116f)) UIKit.LabelAt(box.transform, "Select Level", 56, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(70f, -36f), new Vector2(600f, 80f));

            // độ khó: Normal / Hard / Hell (Hard mở khi thắng màn 50 Normal, Hell khi thắng màn 50 Hard)
            for (int d = 0; d < 3; d++)
            {
                int diff = d;
                Button b = UIKit.MakeButton(box.transform, Difficulty.Names[d], () => OnDifficulty(diff), 30);
                UIKit.Place((RectTransform)b.transform, new Vector2(1f, 1f), new Vector2(-60f - (2 - d) * 196f, -40f), new Vector2(184f, 70f));
                diffButtons[d] = b;
            }

            for (int c = 1; c <= 5; c++)
            {
                int chapter = c;
                Button b = UIKit.MakeButton(box.transform, "Ch. " + c, () => { selectedChapter = chapter; RefreshLevelSelection(); }, 34);
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(60f + (c - 1) * 298f, -124f), new Vector2(284f, 76f));
                chapterTabs[c - 1] = b.GetComponent<Image>();
                chapterButtons[c - 1] = b;
            }
            chapterTitle = UIKit.LabelAt(box.transform, "", 44, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(70f, -206f), new Vector2(1400f, 60f));
            chapterInfo = UIKit.LabelAt(box.transform, "", 25, TextAnchor.UpperLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(70f, -268f), new Vector2(1440f, 64f));
            levelGrid = UIKit.NewRect("Grid", box.transform);
            UIKit.Place(levelGrid, new Vector2(0.5f, 1f), new Vector2(0f, -335f), new Vector2(1480f, 400f));

            Button back = UIKit.MakeButton(box.transform, "Back", CloseLevelSelection);
            UIKit.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(320f, 80f));
            UIKit.Skin(back, UIStyle.Bp("btn_sell", BBtn));

            overlay.color = new Color(0f, 0f, 0f, 0.92f);
            Sprite lvBg = SceneAmbience.LoadBg("tab_levels");
            if (lvBg != null) SceneAmbience.Attach(overlay.transform, lvBg, AmbienceTheme.Levels);
            levelPop = UIKit.AddPop(levelSelection, box.transform);
            levelSelection.SetActive(false);
        }

        static string ChapterEnemies(int c)
        {
            switch (c)
            {
                case 1: return "Duels: Warrior, Brawler (relentless fists), Blade Dancer";
                case 2: return "Duels: + Spearman (long reach, lunges) - rivals start to block";
                case 3: return "Duels: + Iron Guard (sweep low or throw), Odachi Ronin (slow, crushing)";
                case 4: return "Duels: + Bo Monk (spins, parries), Chain Reaper (keeps distance)";
                default: return "Duels: every style, veteran rivals read your attacks";
            }
        }

        static string DifficultyBlurb(int d)
        {
            if (d == Difficulty.Hard) return "<color=#FF9A40>HARD</color>  foes start at Level 50 power and grow, sharper AI, every Elite has a skill, rewards x1.0-1.8";
            if (d == Difficulty.Hell) return "<color=#FF4A3A>HELL</color>  foes x1.7 - x2.8 Level 50 power, near-perfect reads, rewards x2.0-3.2";
            return "";
        }

        void OnDifficulty(int d)
        {
            GameManager gm = GameManager.I;
            if (!gm.Progress.DifficultyUnlocked(d)) return;
            gm.SetDifficulty(d);
            int next = 1;
            while (next < 50 && gm.IsClearedNow(next)) next++;
            selectedChapter = LevelDatabase.ChapterOf(next);
            RefreshLevelSelection();
        }

        void RefreshLevelSelection()
        {
            GameManager gm = GameManager.I;
            int diff = Difficulty.Selected;
            Color dc = Difficulty.ColorOf(diff);
            for (int d = 0; d < 3; d++)
            {
                bool open = gm.Progress.DifficultyUnlocked(d);
                Button db = diffButtons[d];
                db.interactable = open;
                UIKit.Skin(db, UIStyle.Bp(d == diff ? "tab_on" : "tab_off", BTab));
                db.GetComponent<Image>().color = d == diff ? Color.Lerp(Color.white, Difficulty.ColorOf(d), 0.55f) : (open ? Color.white : new Color(0.6f, 0.6f, 0.6f, 1f));
                Text tl = db.GetComponentInChildren<Text>();
                if (tl != null) { tl.text = Difficulty.Names[d] + (open ? "" : "  (locked)"); tl.color = open ? (d == diff ? Color.white : Difficulty.ColorOf(d)) : Palette.Disabled; tl.fontSize = open ? 30 : 22; }
            }
            for (int c = 1; c <= 5; c++)
            {
                bool open = gm.IsLevelUnlocked((c - 1) * 10 + 1);
                chapterButtons[c - 1].interactable = open;
                UIKit.Skin(chapterButtons[c - 1], UIStyle.Bp(c == selectedChapter ? "tab_on" : "tab_off", BTab));
            }
            chapterTitle.text = LevelDatabase.ChapterName(selectedChapter);
            string blurb = DifficultyBlurb(diff);
            if (blurb.Length == 0 && !gm.Progress.DifficultyUnlocked(Difficulty.Hard)) blurb = "<color=#C8B8A8>Win Level 50 to unlock Hard</color>";
            else if (diff == Difficulty.Hard && !gm.Progress.DifficultyUnlocked(Difficulty.Hell)) blurb += "   <color=#C8B8A8>(Hell: win Level 50 on Hard)</color>";
            chapterInfo.supportRichText = true;
            chapterInfo.text = ChapterEnemies(selectedChapter) + "     Boss: " + LevelDatabase.BossName(selectedChapter) + (blurb.Length > 0 ? "\n" + blurb : "");
            UIKit.Clear(levelGrid);
            int nextLevel = 1;
            while (nextLevel < 50 && gm.IsClearedNow(nextLevel)) nextLevel++;
            Color cElite = new Color32(0xFF, 0xB3, 0x4D, 0xFF), cBoss = new Color32(0xFF, 0x6E, 0x5E, 0xFF), cDone = new Color32(0x9C, 0xE0, 0x8A, 0xFF), cMini = new Color32(0xD9, 0x9C, 0xFF, 0xFF);
            for (int i = 0; i < 10; i++)
            {
                int n = (selectedChapter - 1) * 10 + i + 1;
                LevelData d = gm.Levels.Get(n);
                bool unlocked = gm.IsLevelUnlocked(n);
                bool cleared = gm.IsClearedNow(n);
                bool boss = d != null && d.IsBossLevel;
                bool next = unlocked && !cleared && n == nextLevel;
                EnemySpawn op = d != null && !boss ? DuelRoster.OpponentFor(d) : null;
                bool elite = op != null && op.elite;
                bool mini = op != null && op.miniBoss;
                string who = boss ? LevelDatabase.BossName(selectedChapter) : (mini ? DuelRoster.MiniBossName(selectedChapter) : (op != null ? DuelRoster.TypeName(op.type) : ""));
                int level = n;
                // Ô level: chân dung đối thủ bên phải, bên trái: số level, nhãn (ELITE / MINI-BOSS / BOSS), tên, trạng thái
                Button b = UIKit.MakeButton(levelGrid, "", () => OnLevelChosen(level), 30);
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2((i % 5) * 298f, -(i / 5) * 200f), new Vector2(284f, 186f));
                b.interactable = unlocked;
                UIKit.Skin(b, UIStyle.Bp("cell0", BCell));
                Image bg = b.GetComponent<Image>();
                if (boss) bg.color = new Color32(0xFF, 0x80, 0x70, 0xFF);
                else if (mini) bg.color = new Color32(0xE0, 0xB0, 0xFF, 0xFF);
                else if (elite) bg.color = new Color32(0xFF, 0xD0, 0x90, 0xFF);
                if (next) { bg.color = Palette.Gold; var fx = b.GetComponent<ButtonFx>(); if (fx != null) fx.breathe = true; }
                Color main = unlocked ? Palette.Text : Palette.Disabled;
                Transform bt = b.transform;
                EnemyPortraits.Frame(bt, EnemyPortraits.ForLevel(d), EnemyPortraits.TintFor(d), new Vector2(0f, 0f), new Vector2(7f, 7f), new Vector2(270f, 172f), boss || mini ? 184f : 172f, 34f, !unlocked, 0.8f);
                Text lv = UIKit.LabelAt(bt, "Level " + n, 32, TextAnchor.MiddleLeft, main, new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(200f, 40f));
                lv.raycastTarget = false; Shade(lv);
                string tag = boss ? "BOSS" : (mini ? "MINI-BOSS" : (elite ? "ELITE" : ""));
                if (tag.Length > 0)
                {
                    Text tg = UIKit.LabelAt(bt, tag, 20, TextAnchor.MiddleLeft, unlocked ? (boss ? cBoss : (mini ? cMini : cElite)) : Palette.Disabled, new Vector2(0f, 1f), new Vector2(18f, -52f), new Vector2(200f, 26f));
                    tg.raycastTarget = false; tg.fontStyle = FontStyle.Bold; Shade(tg);
                }
                Text wt = UIKit.LabelAt(bt, who, 25, TextAnchor.UpperLeft, unlocked ? (boss ? cBoss : (mini ? cMini : (elite ? cElite : Palette.Text))) : Palette.Disabled,
                    new Vector2(0f, 1f), new Vector2(18f, tag.Length > 0 ? -78f : -56f), new Vector2(150f, 62f));
                wt.raycastTarget = false; UIKit.Fit(wt, 16, 25); Shade(wt);
                if (!unlocked)
                {
                    Sprite lk = UIStyle.Bp("lock");
                    if (lk != null) { Image li = UIKit.SpriteImage(bt, "Lock", lk, new Vector2(0f, 0f), new Vector2(18f, 14f), new Vector2(26f, 31f)); li.raycastTarget = false; li.color = new Color(1f, 1f, 1f, 0.7f); }
                    Text lt = UIKit.LabelAt(bt, "LOCKED", 22, TextAnchor.MiddleLeft, Palette.Disabled, new Vector2(0f, 0f), new Vector2(lk != null ? 52f : 18f, 14f), new Vector2(150f, 30f));
                    lt.raycastTarget = false;
                }
                else if (cleared && diff == Difficulty.Normal && gm.Progress.GetStars(n) > 0)
                    StarIcon.Row(bt, gm.Progress.GetStars(n), 3, new Vector2(0f, 0f), new Vector2(52f, 12f), 30f, 6f);
                else
                {
                    Text st = UIKit.LabelAt(bt, cleared ? "CLEARED" : (next ? "NEXT  >" : "OPEN"), 22, TextAnchor.MiddleLeft, cleared ? (diff > 0 ? dc : cDone) : (next ? Palette.Gold : Palette.Text),
                        new Vector2(0f, 0f), new Vector2(18f, 14f), new Vector2(160f, 30f));
                    st.raycastTarget = false; st.fontStyle = FontStyle.Bold; Shade(st);
                }
            }
            int done = 0;
            for (int n2 = (selectedChapter - 1) * 10 + 1; n2 <= selectedChapter * 10; n2++) if (gm.IsClearedNow(n2)) done++;
            if (diff == Difficulty.Normal)
                chapterTitle.text = LevelDatabase.ChapterName(selectedChapter) + "   <size=30><color=#9CE08A>" + done + " / 10 cleared</color>   <color=#FFD27A>Stars " + gm.Progress.ChapterStars(selectedChapter) + " / 30</color>" + (gm.Progress.NextChest(selectedChapter) > 0 ? "  <color=#C8B8A8>(chest at " + gm.Progress.NextChest(selectedChapter) + ")</color>" : "  <color=#C8B8A8>(all chests opened)</color>") + "</size>";
            else
                chapterTitle.text = LevelDatabase.ChapterName(selectedChapter) + "   <size=30><color=#" + ColorUtility.ToHtmlStringRGB(dc) + ">" + Difficulty.Names[diff].ToUpper() + "   " + done + " / 10 cleared</color></size>";
            chapterTitle.supportRichText = true;
        }

        /// <summary>Viền tối cho chữ nằm đè lên chân dung.</summary>
        static void Shade(Text t)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f); o.effectDistance = new Vector2(1.5f, -1.5f);
        }

        // ---------- Home: chấm báo + thẻ "trận kế tiếp" ----------
        Text statBadge, scrollBadge;
        Text nextTitle, nextWho, nextSub;
        Button nextBtn;
        int nextLevelShown = 1;
        float badgeTimer;

        /// <summary>Chấm đỏ có số ở góc trên phải của nút.</summary>
        Text Badge(Transform button)
        {
            Image dot = UIKit.Panel(button, "Badge", new Color(0.92f, 0.14f, 0.1f, 1f), false);
            dot.sprite = Vfx.Dot; dot.raycastTarget = false;
            UIKit.Place(dot.rectTransform, new Vector2(1f, 1f), new Vector2(4f, 14f), new Vector2(76f, 76f));     // sprite tròn mờ mép nên vẽ to hơn phần nhìn thấy
            Text t = UIKit.Label(dot.transform, "", 28, TextAnchor.MiddleCenter, Color.white);
            var bo = t.gameObject.AddComponent<Outline>(); bo.effectColor = new Color(0.3f, 0f, 0f, 0.9f); bo.effectDistance = new Vector2(1.5f, -1.5f);
            t.fontStyle = FontStyle.Bold; t.raycastTarget = false;
            UIKit.Stretch(t.rectTransform);
            var fx = dot.gameObject.AddComponent<PopScale>();
            dot.gameObject.SetActive(false);
            return t;
        }

        static void SetBadge(Text t, int n)
        {
            if (t == null) return;
            GameObject go = t.transform.parent.gameObject;
            bool on = n > 0;
            if (on && !go.activeSelf) { go.SetActive(true); var pop = go.GetComponent<PopScale>(); if (pop != null) pop.Play(1.6f); }
            else if (!on && go.activeSelf) go.SetActive(false);
            if (on) t.text = n > 99 ? "99+" : n.ToString();
        }

        void RefreshBadges()
        {
            PlayerProgress p = GameManager.I.Progress;
            SetBadge(statBadge, p.statPoints);
            int learn = 0;
            foreach (SpellDef d in Spells.Active) if (p.ScrollCount((int)d.id) > 0 && p.CanLearn((int)d.id)) learn++;
            SetBadge(scrollBadge, learn);
        }

        // cột chính bên trái (toạ độ neo trên-trái, khung 1920x1080) + cỡ huy hiệu hồ sơ
        const float ColX = 48f, ColW = 640f, AvatarSize = 170f;
        GameObject nextCard;
        RectTransform nextPortrait;
        int portraitLevel = -1;

        /// <summary>Ô vuông ở thanh menu dưới: icon vẽ tay ở trên, tên ở dưới (kiểu thanh menu của game nhập vai hành động).</summary>
        Button DockTile(Transform root, int i, string label, string icon, UnityEngine.Events.UnityAction act)
        {
            const float S = 150f, Gap = 16f;
            Button b = UIKit.MakeButton(root, "", act, 26);
            b.name = "Dock_" + label;
            UIKit.Place((RectTransform)b.transform, new Vector2(0f, 0f), new Vector2(ColX + i * (S + Gap), 34f), new Vector2(S, S));
            UIKit.Skin(b, UIStyle.Bp("cell0", BCell));
            Sprite sp = UIStyle.Icon(icon);
            if (sp != null) UIKit.SpriteImage(b.transform, "Icon", sp, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(90f, 90f)).raycastTarget = false;
            Text t = UIKit.LabelAt(b.transform, label, 25, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(S - 14f, 34f));
            UIKit.Fit(t, 16, 25);
            return b;
        }

        /// <summary>
        /// Thẻ "trận kế tiếp" trong cột chính + nút FIGHT to bên dưới: bấm là vào thẳng trận Campaign kế tiếp (không phải mở 2 bảng chọn).
        /// Bên phải thẻ là bóng đối thủ (cùng kiểu chân dung ô level), chữ nằm trên nền tối mờ phía trái.
        /// </summary>
        void BuildNextCard(Transform root)
        {
            Image card = UIKit.Panel(root, "NextDuel", new Color(0.05f, 0.03f, 0.05f, 0.88f), true);
            UIKit.Place(card.rectTransform, new Vector2(0f, 1f), new Vector2(ColX, -404f), new Vector2(ColW, 176f));
            card.raycastTarget = false;
            nextCard = card.gameObject;
            nextPortrait = UIKit.NewRect("Opponent", card.transform);
            UIKit.Stretch(nextPortrait);
            nextPortrait.offsetMin = new Vector2(8f, 8f); nextPortrait.offsetMax = new Vector2(-8f, -8f);
            Image glow = UIKit.Panel(card.transform, "Glow", new Color(1f, 0.3f, 0.2f, 0.3f), false);
            glow.sprite = UIStyle.VerticalFade; glow.raycastTarget = false;
            UIKit.Stretch(glow.rectTransform);
            glow.rectTransform.offsetMin = new Vector2(8f, 8f); glow.rectTransform.offsetMax = new Vector2(-8f, -80f);
            var gp = glow.gameObject.AddComponent<GlowPulse>(); gp.min = 0.1f; gp.max = 0.28f;
            Image accent = UIKit.Panel(card.transform, "Accent", new Color32(0xC8, 0x2A, 0x22, 0xFF), false);
            accent.raycastTarget = false;
            UIKit.Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(6f, 140f));
            nextTitle = UIKit.LabelAt(card.transform, "NEXT DUEL", 24, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(34f, -20f), new Vector2(440f, 32f));
            nextTitle.fontStyle = FontStyle.Bold; nextTitle.raycastTarget = false;
            nextWho = UIKit.LabelAt(card.transform, "", 44, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(34f, -56f), new Vector2(400f, 56f));
            nextWho.raycastTarget = false; nextWho.supportRichText = true;
            UIKit.Fit(nextWho, 22, 44);
            Shade(nextWho);
            nextSub = UIKit.LabelAt(card.transform, "", 22, TextAnchor.MiddleLeft, new Color(0.86f, 0.82f, 0.78f, 1f), new Vector2(0f, 1f), new Vector2(34f, -120f), new Vector2(420f, 32f));
            nextSub.raycastTarget = false;
            UIKit.Fit(nextSub, 15, 22);

            nextBtn = UIKit.ButtonAt(root, "FIGHT", OnNextDuel, new Vector2(0f, 1f), new Vector2(ColX, -592f), new Vector2(ColW, 116f), 54);
            UIKit.ButtonIcon(nextBtn, "sword", 94f);
            nextBtn.GetComponent<Image>().color = new Color32(0xA8, 0x20, 0x20, 0xFF);
            nextBtn.GetComponent<ButtonFx>().breathe = true;
        }

        /// <summary>Bóng đối thủ trận kế tiếp trong thẻ (chỉ dựng lại khi đổi màn).</summary>
        void SetNextPortrait(int n, LevelData d)
        {
            if (nextPortrait == null || n == portraitLevel) return;
            portraitLevel = n;
            UIKit.Clear(nextPortrait);
            if (d == null) return;
            bool big = d.IsBossLevel;
            EnemyPortraits.Frame(nextPortrait, EnemyPortraits.ForLevel(d), EnemyPortraits.TintFor(d), Vector2.zero, Vector2.zero,
                new Vector2(ColW - 16f, 160f), big ? 190f : 176f, -16f, false, 0.9f);
        }

        void RefreshNextCard()
        {
            if (nextWho == null) return;
            GameManager gm = GameManager.I;
            int diff = Difficulty.Selected;
            int n = 1;
            while (n <= 50 && gm.IsClearedNow(n)) n++;
            nextLevelShown = n;
            string dTag = diff > 0 ? "   <color=#" + ColorUtility.ToHtmlStringRGB(Difficulty.ColorOf(diff)) + ">" + Difficulty.Names[diff].ToUpper() + "</color>" : "";
            RefreshTrack(n, dTag);
            if (n > 50)
            {
                nextTitle.text = "CAMPAIGN COMPLETE" + dTag;
                nextWho.text = "All 50 duels won";
                nextWho.color = Palette.Text;
                bool more = diff < Difficulty.Hell && gm.Progress.DifficultyUnlocked(diff + 1);
                nextSub.text = more ? Difficulty.Names[diff + 1] + " mode unlocked - pick it in Levels" : "Replay any level, or try Survival";
                UIKit.SetButtonLabel(nextBtn, "LEVELS");
                SetNextPortrait(n, null);
                return;
            }
            LevelData d = gm.Levels.Get(n);
            SetNextPortrait(n, d);
            bool boss = d != null && d.IsBossLevel;
            EnemySpawn op = d != null && !boss ? DuelRoster.OpponentFor(d) : null;
            string who = boss ? "BOSS  " + LevelDatabase.BossName(d.bossId) : (op == null ? "" : (op.miniBoss ? DuelRoster.MiniBossName(d.chapter) : (op.elite ? "Elite " : "") + DuelRoster.TypeName(op.type)));
            nextTitle.supportRichText = true;
            nextTitle.text = "NEXT DUEL   Level " + n + dTag;
            nextWho.text = who;
            nextWho.color = boss ? new Color32(0xFF, 0x6E, 0x5E, 0xFF) : (op != null && op.miniBoss ? new Color32(0xD9, 0x9C, 0xFF, 0xFF) : (op != null && op.elite ? new Color32(0xFF, 0xB3, 0x4D, 0xFF) : (Color32)Palette.Text));
            nextSub.text = boss ? "Chapter boss - beat it to unlock new gear" : (op != null && op.miniBoss ? "Mini-boss duel" : (op != null && op.elite ? "Elite rival - has a special skill" : "Best of 3 rounds"));
            UIKit.SetButtonLabel(nextBtn, "FIGHT");
        }

        // ---------- "đường chương": tên chương + 10 mốc level (thay chỗ logo cũ) ----------
        GameObject trackRoot;
        Text trackHead, trackName, trackProg;
        RectTransform trackFill, trackGlow;
        readonly Image[] trackPips = new Image[10];
        const float TrackY = -138f, TrackL = 26f;
        static float PipX(int i) { return TrackL + i * (ColW - 2f * TrackL) / 9f; }

        static RectTransform PlaceCentered(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        void BuildChapterTrack(Transform root)
        {
            RectTransform area = UIKit.NewRect("ChapterTrack", root);
            UIKit.Place(area, new Vector2(0f, 1f), new Vector2(ColX, -190f), new Vector2(ColW, 200f));
            trackRoot = area.gameObject;
            Image hit = area.gameObject.AddComponent<Image>(); hit.sprite = UIStyle.HorizontalFade; hit.color = new Color(0.06f, 0.02f, 0.06f, 0.62f);      // nền tối mờ dần sang phải cho chữ nhỏ dễ đọc trên trời sáng
            Button b = area.gameObject.AddComponent<Button>(); b.targetGraphic = hit;
            b.onClick.AddListener(OpenLevelSelection); b.onClick.AddListener(() => Sfx.Play("ui_click", 0.6f));
            trackHead = UIKit.LabelAt(area, "", 24, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(4f, -2f), new Vector2(460f, 30f));
            trackHead.fontStyle = FontStyle.Bold; trackHead.supportRichText = true;
            Text more = UIKit.LabelAt(area, "All levels  >", 22, TextAnchor.MiddleRight, new Color(0.95f, 0.9f, 0.82f, 1f), new Vector2(1f, 1f), new Vector2(-4f, -2f), new Vector2(200f, 30f));
            more.fontStyle = FontStyle.Bold;
            trackName = UIKit.LabelAt(area, "", 56, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(0f, -34f), new Vector2(ColW, 66f));
            UIKit.Fit(trackName, 28, 56); Shade(trackName);

            Image line = UIKit.Panel(area, "Line", new Color(0.05f, 0.02f, 0.05f, 0.7f), false);
            line.raycastTarget = false;
            PlaceCentered(line.rectTransform, new Vector2(ColW * 0.5f, TrackY), new Vector2(ColW - 2f * TrackL, 8f));
            Image fill = UIKit.Panel(area, "Fill", Palette.Gold, false);
            fill.raycastTarget = false;
            trackFill = fill.rectTransform;
            trackFill.anchorMin = trackFill.anchorMax = new Vector2(0f, 1f); trackFill.pivot = new Vector2(0f, 0.5f);
            trackFill.anchoredPosition = new Vector2(TrackL, TrackY); trackFill.sizeDelta = new Vector2(0f, 4f);
            Image glow = UIKit.Panel(area, "NextGlow", new Color(1f, 0.3f, 0.2f, 0.9f), false);
            glow.sprite = UIStyle.Glow; glow.raycastTarget = false;
            trackGlow = PlaceCentered(glow.rectTransform, new Vector2(PipX(0), TrackY), new Vector2(96f, 96f));
            glow.gameObject.AddComponent<GlowPulse>();
            Sprite skull = UIStyle.Icon("skull");
            for (int i = 0; i < 10; i++)
            {
                bool boss = i == 9;
                Image p = UIKit.Panel(area, "Pip" + (i + 1), Color.white, false);
                p.raycastTarget = false;
                if (boss && skull != null)
                {
                    p.sprite = skull; p.preserveAspect = true;
                    PlaceCentered(p.rectTransform, new Vector2(PipX(i), TrackY), new Vector2(64f, 64f));
                }
                else
                {
                    PlaceCentered(p.rectTransform, new Vector2(PipX(i), TrackY), new Vector2(26f, 26f));
                    p.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);      // ô vuông xoay 45 độ = mốc hình thoi
                    var o = p.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0f, 0f, 0f, 0.85f); o.effectDistance = new Vector2(2f, -2f);
                }
                trackPips[i] = p;
            }
            trackProg = UIKit.LabelAt(area, "", 22, TextAnchor.MiddleLeft, new Color(0.95f, 0.9f, 0.84f, 1f), new Vector2(0f, 1f), new Vector2(4f, -168f), new Vector2(ColW, 30f));
            trackProg.supportRichText = true;
        }

        void RefreshTrack(int n, string dTag)
        {
            if (trackHead == null) return;
            GameManager gm = GameManager.I;
            int ch = LevelDatabase.ChapterOf(Mathf.Clamp(n, 1, 50));
            string nm = LevelDatabase.ChapterName(ch);
            int k = nm.IndexOf(" - ");
            if (k >= 0) nm = nm.Substring(k + 3);
            trackHead.text = (n > 50 ? "CAMPAIGN COMPLETE" : "CAMPAIGN  ·  CHAPTER " + ch) + dTag;
            trackName.text = nm;
            int done = 0, nextIdx = -1;
            Color cDone = Palette.Gold, cNext = new Color(1f, 0.3f, 0.22f, 1f), cOpen = new Color(0.85f, 0.82f, 0.78f, 1f), cLock = new Color(0.22f, 0.19f, 0.22f, 0.95f);
            for (int i = 0; i < 10; i++)
            {
                int lv = (ch - 1) * 10 + i + 1;
                bool cleared = gm.IsClearedNow(lv);
                if (cleared) done++;
                if (lv == n) nextIdx = i;
                Color c = cleared ? cDone : (lv == n ? cNext : (gm.IsLevelUnlocked(lv) ? cOpen : cLock));
                if (i == 9 && trackPips[i].sprite != null && !cleared && lv != n) c = new Color(0.55f, 0.5f, 0.52f, 1f);     // đầu lâu boss: xám khi chưa tới
                trackPips[i].color = c;
            }
            int reach = nextIdx >= 0 ? nextIdx : (done >= 10 ? 9 : 0);
            trackFill.sizeDelta = new Vector2(PipX(reach) - TrackL, 4f);
            trackGlow.gameObject.SetActive(nextIdx >= 0);
            if (nextIdx >= 0) trackGlow.anchoredPosition = new Vector2(PipX(nextIdx), TrackY);
            string prog = "<color=#FFD27A>" + done + " / 10</color> cleared";
            if (Difficulty.Selected == Difficulty.Normal) prog += "      Stars <color=#FFD27A>" + gm.Progress.ChapterStars(ch) + " / 30</color>";
            if (nextIdx >= 0 && nextIdx < 9) prog += "      Boss: <color=#FF8A7A>" + LevelDatabase.BossName(ch) + "</color>";
            trackProg.text = prog;
        }

        void OnNextDuel()
        {
            if (starting) return;
            if (nextLevelShown > 50) { OpenLevelSelection(); return; }
            OnLevelChosen(nextLevelShown);
        }

        void Open(HomePanel panel) { if (!starting) panel.Show(); }
        void OnTraining()
        {
            if (starting) return;
            starting = true;
            GameManager.I.StartTraining();
        }

        void OnSurvival()
        {
            if (starting) return;
            starting = true;
            GameManager.I.StartSurvival();
        }

        void OpenShopGold() { if (!starting) shop.Open(ShopTab.Gold); }
        void OpenShopWeapon() { if (!starting) shop.Open(ShopTab.Weapon); }

        void BuildModeSelect(Transform root)
        {
            Image overlay = UIKit.Panel(root, "ModeSelect", new Color(0f, 0f, 0f, 0.8f), false);
            UIKit.Stretch(overlay.rectTransform);
            modeSelect = overlay.gameObject;
            Image box = UIKit.Panel(overlay.transform, "Box", new Color(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b, 0.97f), true);
            UIKit.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1500f, 680f));
            SkinBox(box);
            if (!UIKit.TitleImageAt(box.transform, "selectmode", new Vector2(0.5f, 1f), new Vector2(0f, 10f), 116f)) UIKit.LabelAt(box.transform, "Select Mode", 56, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(800f, 80f));
            ModeCard(box.transform, 0, "Campaign", "50 one-on-one duels, best of 3 rounds. Beat bosses to unlock new gear.", new Color32(0xA8, 0x20, 0x20, 0xFF), () => { CloseModeSelect(); OpenLevelSelection(); });
            modeBest = ModeCard(box.transform, 1, "Survival", "", new Color32(0x7A, 0x24, 0x6C, 0xFF), OnSurvival);
            ModeCard(box.transform, 2, "Training", "Free practice with a dummy. No rewards, every spell unlocked.", new Color32(0x2A, 0x5A, 0x7A, 0xFF), OnTraining);
            rushDesc = ModeCard(box.transform, 3, "Boss Rush", "", new Color32(0xB0, 0x5A, 0x10, 0xFF), OnBossRush);
            Button back = UIKit.MakeButton(box.transform, "Back", CloseModeSelect);
            UIKit.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(320f, 80f));
            UIKit.Skin(back, UIStyle.Bp("btn_sell", BBtn));
            modePop = UIKit.AddPop(modeSelect, box.transform);
            modeSelect.SetActive(false);
        }

        Text rushDesc;

        void OnBossRush()
        {
            if (starting) return;
            if (GameManager.I.ClearedBossLevels().Count == 0) { Sfx.Play("ui_error", 0.7f); return; }
            starting = true;
            GameManager.I.StartBossRush();
        }

        Text ModeCard(Transform box, int i, string title, string desc, Color accent, UnityEngine.Events.UnityAction act)
        {
            const float W = 345f, H = 430f;
            Button b = UIKit.MakeButton(box, "", act, 30);
            UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * (W + 22f), 0f), new Vector2(W, H));
            b.GetComponent<Image>().color = Color.Lerp(accent, Color.black, 0.55f);
            UIKit.SetBorder(b.GetComponent<Image>(), Color.Lerp(accent, Palette.Gold, 0.55f));
            string key = "mode_" + title.ToLower().Replace(" ", "");
            Sprite art = Resources.Load<Sprite>("Backgrounds/" + key);
            if (art == null)
            {
                Texture2D tx = Resources.Load<Texture2D>("Backgrounds/" + key);
                if (tx != null) art = Sprite.Create(tx, new Rect(0, 0, tx.width, tx.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (art != null)
            {
                Image ai = UIKit.SpriteImage(b.transform, "Art", art, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(W - 20f, 250f));
                ai.preserveAspect = false;
            }
            Image banner = UIKit.Panel(b.transform, "Banner", new Color(accent.r, accent.g, accent.b, 0.85f), false);
            banner.raycastTarget = false;
            UIKit.Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(W - 20f, 70f));
            UIKit.LabelAt(b.transform, title, 46, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(W - 30f, 70f));
            Text d = UIKit.LabelAt(b.transform, desc, 22, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -324f), new Vector2(W - 40f, 94f));
            UIKit.Fit(d, 15, 22);
            d.supportRichText = true;
            return d;
        }

        void OpenModeSelect()
        {
            if (starting) return;
            modeBest.text = "Endless waves, harder each time. Gold and EXP per kill.\n<color=#FFD27A>Best wave: " + GameManager.I.Progress.survivalBest + "</color>";
            int nb = GameManager.I.ClearedBossLevels().Count;
            rushDesc.text = nb == 0 ? "Beaten bosses back to back, HP carries over.\n<color=#FF9A7A>Beat the Level 10 boss to unlock.</color>"
                : "Your " + nb + " beaten boss" + (nb > 1 ? "es" : "") + " back to back, one round each, HP carries over.\n<color=#FFD27A>Best: " + GameManager.I.Progress.bossRushBest + " / " + nb + (GameManager.I.Progress.bossRushClears > 0 ? "   Clears: " + GameManager.I.Progress.bossRushClears : "") + "</color>";
            modeSelect.SetActive(true);
        }

        void CloseModeSelect() { if (modePop != null) modePop.Close(); else modeSelect.SetActive(false); }

        void OpenLevelSelection()
        {
            if (starting) return;
            GameManager g = GameManager.I;
            int next = 1;
            while (next < 50 && g.IsClearedNow(next)) next++;
            selectedChapter = LevelDatabase.ChapterOf(next);
            RefreshLevelSelection();
            levelSelection.SetActive(true);
        }

        void CloseLevelSelection() { if (levelPop != null) levelPop.Close(); else levelSelection.SetActive(false); }

        /// <summary>Sau Log in / Log out: tiến trình đã đổi sang tài khoản khác -> làm mới mọi thứ ở Home.</summary>
        public void OnAccountChanged()
        {
            RefreshHome();
        }

        void OnLevelChosen(int n)
        {
            if (starting || !GameManager.I.IsLevelUnlocked(n)) return;
            starting = true;
            GameManager.I.StartLevel(n);
        }

        public void RefreshHome()
        {
            GameManager gm = GameManager.I;
            GameConfig c = gm.Config;
            PlayerProgress p = gm.Progress;
            if (homeAvatar != null)
            {
                // đổi vũ khí -> bóng trong avatar đổi tư thế theo
                Transform bt = homeAvatar.transform.Find("Hole/Mask/Bust");
                if (bt != null) EnemyPortraits.FitHero(bt.GetComponent<Image>(), AvatarSize);
            }
            int need = p.ExpToNext(c);
            float ratio = need > 0 ? (float)p.exp / need : 0f;
            levelText.text = "Lv. " + p.level;
            expText.text = "EXP " + p.exp + "/" + need;

            if (!shownInit)
            {
                // Lần đầu: bắt đầu từ giá trị Home hiển thị lần trước (nếu có) rồi chạy tới giá trị mới.
                shownInit = true;
                float startRatio = gm.HomeShownExpRatio >= 0f ? gm.HomeShownExpRatio : ratio;
                int startGold = gm.HomeShownGold >= 0 ? gm.HomeShownGold : p.gold;
                expBar.Set(startRatio, true);
                goldCount.Set("", startGold, 0f, true);
            }
            if (gm.HomeShownLevel >= 0 && p.level > gm.HomeShownLevel) expBar.SetWrap(ratio);
            else expBar.Set(ratio, false);
            goldCount.Set("", p.gold, 0.6f, false);
            RefreshBadges();
            RefreshNextCard();
            gm.HomeShownExpRatio = ratio;
            gm.HomeShownGold = p.gold;
            gm.HomeShownLevel = p.level;
        }
    }
}
