using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Quầng sáng ô đồ đang mặc: nhấp nháy nhẹ.</summary>
    public class EqPulse : MonoBehaviour
    {
        Image img;
        void Awake() { img = GetComponent<Image>(); }
        void Update()
        {
            if (img == null) return;
            Color c = img.color;
            c.a = 0.45f + 0.3f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f));
            img.color = c;
        }
    }

    /// <summary>Cập nhật ảnh nhân vật trong Balo theo sprite đang chạy của nhân vật thật (Idle sống động).</summary>
    public class PortraitSync : MonoBehaviour
    {
        /// <summary>
        /// Chân dung vẽ tay (Resources/Portraits/hero_&lt;loại vũ khí&gt;, thiếu thì hero) thay cho khung hình sprite chiến đấu phóng to.
        /// Có thì gán vào img + thêm nhịp thở nhẹ, trả về true.
        /// </summary>
        static readonly System.Collections.Generic.Dictionary<string, Sprite> painted = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>Gọi lại mỗi lần bảng làm mới: đổi vũ khí thì tư thế chân dung đổi theo ngay.</summary>
        public static bool TryPainted(Image img)
        {
            string kind = "";
            var gm = GameManager.I;
            if (gm != null && gm.Progress != null)
            {
                ItemData w = gm.Items.Find(gm.Progress.EquippedId(ItemSlot.Weapon));
                if (w != null) kind = w.weaponKind.ToString().ToLower();
            }
            Sprite sp;
            if (!painted.TryGetValue(kind, out sp))
            {
                Texture2D tex = null;
                if (kind.Length > 0) tex = Resources.Load<Texture2D>("Portraits/hero_" + kind);
                if (tex == null) tex = Resources.Load<Texture2D>("Portraits/hero");
                sp = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 100f) : null;
                painted[kind] = sp;
            }
            if (sp == null) return false;
            img.sprite = sp;
            // Panel tạo Image kiểu Sliced -> preserveAspect bị bỏ qua và ảnh bị kéo thành hình vuông (nhân vật bè, méo).
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.enabled = true;
            img.color = EnemyPortraits.HeroRim;     // chân dung dạng bóng: thân đen, viền sáng xanh như trong trận
            if (img.GetComponent<PortraitBreath>() == null) img.gameObject.AddComponent<PortraitBreath>();
            return true;
        }

        public SpriteRenderer source;
        public Image target;
        void LateUpdate()
        {
            if (source == null || target == null) return;
            // Đứng yên: chỉ lấy một khung hình đầu tiên, không chạy idle
            if (target.sprite == null && source.sprite != null) target.sprite = source.sprite;
            target.enabled = target.sprite != null;
        }
    }

    /// <summary>Nhịp thở nhẹ cho chân dung vẽ tay (giãn dọc 1.2%, chạy cả khi game dừng).</summary>
    public class PortraitBreath : MonoBehaviour
    {
        void Update()
        {
            float k = Mathf.Sin(Time.unscaledTime * 1.6f);
            transform.localScale = new Vector3(1f + 0.004f * k, 1f + 0.012f * k, 1f);
        }
    }

    /// <summary>
    /// Balo: bên trái là nhân vật + 5 ô trang bị (mũ/áo/quần ở cột trái, vũ khí/giày ở cột phải);
    /// bên phải là kho đồ chia 2 mục: Equipment và Spell Book.
    /// </summary>
    public class BackpackPanel : HomePanel
    {
        enum Section { Equipment, Spells, Gems }

        readonly Action onChanged;
        Section section = Section.Equipment;
        int filter = -1;                       // -1 = tất cả, 0..4 = ô trang bị
        string selectedItem = "";
        int selectedSpell = -1;

        RectTransform slotsHolder, tabs, filters, grid, detail, spellBar, sets, statsHolder;
        Image portrait;
        Button tabEquip, tabSpell, tabGems;
        int selectedGem = -1;
        int gemFilter;                         // 0 tất cả, 1 đang có, 2 ngọc vũ khí, 3 ngọc giáp

        static readonly Color Sel = new Color32(0x6A, 0x24, 0x1C, 0xFF);
        static readonly Color Ok = new Color32(0xB8, 0xF0, 0xB0, 0xFF);

        public ForgePanel forge;

        public BackpackPanel(Transform canvasRoot, HomeScreen homeScreen, Action changed)
        {
            home = homeScreen;
            onChanged = changed;
            quiet = true;
            root = UIKit.Overlay(canvasRoot, "BackpackPanel", new Vector2(1800f, 1000f), out box);
            if (!UIKit.TitleImage(box, "backpack", new Vector2(30f, -4f), 104f)) UIKit.LabelAt(box, "Backpack", 60, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(40f, -18f), new Vector2(600f, 80f));
            UIKit.CloseButton(box, Hide, new Vector2(-20f, -18f));
            UIKit.MakeScene(root, box, AmbienceTheme.Backpack);

            Image backR = UIKit.Backing(box, new Vector2(1f, 1f), new Vector2(-40f, -176f), new Vector2(980f, 816f));
            SkinPanel(backR, UIStyle.Bp("frame_r", BFrameR));

            // ----- bên trái: nhân vật -----
            Image stage = UIKit.Panel(box, "Stage", new Color(0.30f, 0.24f, 0.36f, 1f), true);
            UIKit.Place(stage.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -110f), new Vector2(700f, 596f));
            Texture2D stageTex = Resources.Load<Texture2D>("Backgrounds/bp_stage");
            if (stageTex != null)
            {
                Transform sf = stage.transform.Find("Frame");
                if (sf != null) sf.gameObject.SetActive(false);
                stage.sprite = Sprite.Create(stageTex, new Rect(0, 0, stageTex.width, stageTex.height), new Vector2(0.5f, 0.5f), 100f);
                stage.type = Image.Type.Simple;
                stage.color = Color.white;
            }
            else
            {
                Image moon = UIKit.Panel(stage.transform, "MoonGlow", new Color(0.62f, 0.72f, 1f, 0.55f), false);
                moon.sprite = UIStyle.Glow;
                moon.raycastTarget = false;
                UIKit.Place(moon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(620f, 620f));
                Image fire = UIKit.Panel(stage.transform, "FireGlow", new Color(0.9f, 0.25f, 0.1f, 0.35f), false);
                fire.sprite = UIStyle.VerticalFade;
                fire.raycastTarget = false;
                UIKit.Place(fire.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(690f, 220f));
            }
            Image back = UIKit.Panel(stage.transform, "Backlight", new Color(1f, 0.5f, 0.3f, 0.30f), false);
            back.sprite = UIStyle.Glow;
            back.raycastTarget = false;
            UIKit.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(460f, 460f));
            portrait = UIKit.Panel(stage.transform, "Portrait", Color.white, false);
            portrait.raycastTarget = false;
            portrait.preserveAspect = true;
            UIKit.Place(portrait.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(370f, 370f));      // chân giữa mặt bục, nhỏ lại chút để bục lộ quanh chân
            SetupPortrait();
            Image frameL = UIKit.Panel(stage.transform, "FrameL", Color.white, false);
            frameL.raycastTarget = false;
            UIKit.Stretch(frameL.rectTransform);
            SkinPanel(frameL, UIStyle.Bp("frame_l", BFrameL));
            slotsHolder = UIKit.NewRect("Slots", stage.transform);
            UIKit.Stretch(slotsHolder);
            Image setsBack = UIKit.Panel(box, "SetsBack", Palette.BarBack, true);
            setsBack.raycastTarget = false;
            UIKit.Place(setsBack.rectTransform, new Vector2(0f, 0f), new Vector2(40f, 176f), new Vector2(700f, 114f));
            SkinPanel(setsBack, UIStyle.Bp("detail", BDetail));
            sets = UIKit.NewRect("Sets", box);
            UIKit.Place(sets, new Vector2(0f, 0f), new Vector2(84f, 180f), new Vector2(600f, 106f));
            StatStripBack(box);
            statsHolder = UIKit.NewRect("Stats", box);
            UIKit.Place(statsHolder, new Vector2(0f, 0f), new Vector2(40f, 4f), new Vector2(700f, 140f));

            // ----- bên phải: kho đồ 2 mục -----
            tabs = UIKit.NewRect("Tabs", box);
            UIKit.Place(tabs, new Vector2(1f, 1f), new Vector2(-40f, -110f), new Vector2(980f, 76f));
            tabEquip = UIKit.MakeButton(tabs, "Equipment", () => SetSection(Section.Equipment), 32);
            UIKit.Place((RectTransform)tabEquip.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(320f, 72f));
            tabSpell = UIKit.MakeButton(tabs, "Spell Book", () => SetSection(Section.Spells), 32);
            UIKit.Place((RectTransform)tabSpell.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 72f));
            tabGems = UIKit.MakeButton(tabs, "Gems", () => SetSection(Section.Gems), 32);
            UIKit.Place((RectTransform)tabGems.transform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(320f, 72f));
            UIKit.ButtonIcon(tabEquip, "weapon", 50f);
            UIKit.ButtonIcon(tabSpell, "spelltree", 50f);
            Sprite gemTabIcon = Icons.Gem(GemId.Ruby);
            if (gemTabIcon != null)
            {
                Image gi = UIKit.SpriteImage(tabGems.transform, "TabIcon", gemTabIcon, new Vector2(0f, 0.5f), new Vector2(15f, 0f), new Vector2(50f, 50f));
                gi.raycastTarget = false;
                Text tt = tabGems.GetComponentInChildren<Text>();
                if (tt != null) tt.rectTransform.offsetMin = new Vector2(69f, tt.rectTransform.offsetMin.y);
            }

            filters = UIKit.NewRect("Filters", box);
            UIKit.Place(filters, new Vector2(1f, 1f), new Vector2(-62f, -232f), new Vector2(940f, 52f));
            grid = MakeScroll(box, new Vector2(1f, 1f), new Vector2(-62f, -292f), new Vector2(940f, GridH));
            Image detailBack = UIKit.Panel(box, "DetailBack", new Color(0.07f, 0.05f, 0.08f, 0.9f), true);
            detailBack.raycastTarget = false;
            SkinPanel(detailBack, UIStyle.Bp("detail", BDetail));
            UIKit.Place(detailBack.rectTransform, new Vector2(1f, 0f), new Vector2(-52f, 142f), new Vector2(956f, 312f));
            detail = UIKit.NewRect("Detail", box);
            UIKit.Place(detail, new Vector2(1f, 0f), new Vector2(-92f, 152f), new Vector2(876f, 292f));
            spellBar = UIKit.NewRect("SpellBar", box);
            UIKit.Place(spellBar, new Vector2(1f, 0f), new Vector2(-52f, 76f), new Vector2(956f, 56f));
            root.SetActive(false);
        }

        const float GridH = 252f;
        static readonly Vector4 BFrameL = new Vector4(70f, 60f, 70f, 75f), BFrameR = new Vector4(60f, 55f, 60f, 70f), BTab = new Vector4(45f, 0f, 45f, 0f),
            BCell = new Vector4(34f, 34f, 34f, 34f), BSlot = new Vector4(44f, 44f, 44f, 44f), BFilt = new Vector4(26f, 0f, 26f, 0f),
            BDetail = new Vector4(40f, 40f, 40f, 40f), BStat = new Vector4(80f, 0f, 80f, 0f), BBtn = new Vector4(36f, 0f, 36f, 0f);

        /// <summary>
        /// Nút lọc / ô phép: nền xanh sáng khi đang chọn (filt_on), tối khi không. Chữ trắng trên nền xanh sáng
        /// ("1: Heal", "2: Slash Wave") gần như không đọc được -> nút đang chọn có chữ trắng hẳn kèm viền chữ xanh đen.
        /// </summary>
        static void Filt(Button b, bool on)
        {
            UIKit.Skin(b, UIStyle.Bp(on ? "filt_on" : "filt_off", BFilt));
            if (!on) return;
            Text t = b.GetComponentInChildren<Text>();
            if (t == null) return;
            t.color = Color.white;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.02f, 0.05f, 0.14f, 0.95f);
            o.effectDistance = new Vector2(1.6f, -1.6f);
        }

        /// <summary>Thay nền một Panel (dựng bằng UIKit.Panel) bằng ảnh ChatGPT; bỏ khung code vẽ.</summary>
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

        /// <summary>Nút trong suốt (ô lưới): chỉ hiện nền khi được chọn.</summary>
        static void FlatCell(Button b, bool selected)
        {
            Transform f = b.transform.Find("Frame");
            if (f != null) { f.gameObject.SetActive(false); f.name = "FrameOff"; }
            Image im = b.GetComponent<Image>();
            im.sprite = null;
            im.type = Image.Type.Simple;
            im.color = selected ? new Color(0.95f, 0.6f, 0.3f, 0.32f) : new Color(0f, 0f, 0f, 0.28f);
        }

        /// <summary>Ô lưới có khung ảnh (cell) nhuộm theo màu hệ; ô đang chọn sáng hơn.</summary>
        static void CellSkin(Button b, Color tint, bool selected)
        {
            Sprite cs = UIStyle.Bp("cell0", BCell);
            if (cs == null) { FlatCell(b, selected); return; }
            UIKit.Skin(b, cs);
            Color t = Color.Lerp(Color.white, tint, 0.55f);
            b.GetComponent<Image>().color = selected ? Color.Lerp(t, Color.white, 0.45f) : new Color(t.r * 0.8f, t.g * 0.8f, t.b * 0.8f, 1f);
        }

        void SetupPortrait()
        {
            if (PortraitSync.TryPainted(portrait)) return;
            SpriteRenderer src = null;
            if (PlayerController.Instance != null && PlayerController.Instance.visual != null)
                src = PlayerController.Instance.visual.GetComponent<SpriteRenderer>();
            if (src == null)
            {
                GameObject ch = GameObject.Find("Character");
                if (ch != null) { Transform v = ch.transform.Find("Visual"); if (v != null) src = v.GetComponent<SpriteRenderer>(); }
            }
            if (src == null) { portrait.enabled = false; return; }
            var sync = portrait.gameObject.AddComponent<PortraitSync>();
            sync.source = src;
            sync.target = portrait;
            portrait.color = Color.white;
        }

        void SetSection(Section s) { section = s; selectedItem = ""; selectedSpell = -1; selectedGem = -1; Refresh(); }
        void Changed() { if (onChanged != null) onChanged(); }

        public override void Refresh()
        {
            GameManager gm = GameManager.I;
            PlayerProgress p = gm.Progress;
            UIKit.Skin(tabEquip, UIStyle.Bp(section == Section.Equipment ? "tab_on" : "tab_off", BTab));
            UIKit.Skin(tabSpell, UIStyle.Bp(section == Section.Spells ? "tab_on" : "tab_off", BTab));
            UIKit.Skin(tabGems, UIStyle.Bp(section == Section.Gems ? "tab_on" : "tab_off", BTab));
            if (portrait != null && portrait.GetComponent<PortraitSync>() == null) PortraitSync.TryPainted(portrait);
            BuildSlots(gm, p);
            BuildSets(gm, p);
            BuildStats(gm, p);
            if (section == Section.Equipment) BuildEquipmentSection(gm, p);
            else if (section == Section.Spells) BuildSpellSection(gm, p);
            else BuildGemSection(gm, p);
        }

        // ---------- mục Gems ----------
        /// <summary>Số ngọc theo cấp (1..3): trong túi + đang khảm trên trang bị.</summary>
        static void GemTotals(PlayerProgress p, int gem, out int[] bag, out int[] socketed)
        {
            bag = new int[4]; socketed = new int[4];
            for (int lv = 1; lv <= Gems.MaxLevel; lv++) bag[lv] = p.GemCount(gem, lv);
            for (int i = 0; i < p.sockGem.Count; i++)
                if (p.sockGem[i] == gem && i < p.sockLvl.Count) socketed[Mathf.Clamp(p.sockLvl[i], 1, 3)]++;
        }

        static int Sum(int[] a) { int s = 0; for (int i = 1; i < a.Length; i++) s += a[i]; return s; }

        void BuildGemSection(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(filters);
            string[] names = { "All", "Owned", "Weapon", "Armor" };
            for (int i = 0; i < names.Length; i++)
            {
                int f = i;
                Button b = UIKit.MakeButton(filters, names[i], () => { gemFilter = f; selectedGem = -1; Refresh(); }, 26);
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 0.5f), new Vector2(i * 157f, 0f), new Vector2(150f, 52f));
                Filt(b, f == gemFilter);
            }

            UIKit.Clear(grid);
            int n = 0, typesOwned = 0, total = 0;
            const int cols = 8;
            for (int g = 0; g < Gems.Count; g++)
            {
                GemDef d = Gems.Get(g);
                int[] bag, sock;
                GemTotals(p, g, out bag, out sock);
                int own = Sum(bag) + Sum(sock);
                if (own > 0) { typesOwned++; total += own; }
                if (gemFilter == 1 && own == 0) continue;
                if (gemFilter == 2 && d.armor) continue;
                if (gemFilter == 3 && !d.armor) continue;
                int gem = g;
                int cx = n % cols, cy = n / cols;
                Button b = UIKit.MakeButton(grid, "", () => { selectedGem = gem; Refresh(); });
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(cx * 118f, -cy * 118f), new Vector2(110f, 110f));
                CellSkin(b, d.color, gem == selectedGem);
                Sprite ic = Icons.Gem(d.id);
                Image art = UIKit.Panel(b.transform, "Art", own > 0 ? Color.white : new Color(0.25f, 0.25f, 0.28f, 0.55f), false);
                art.raycastTarget = false;
                art.sprite = ic;
                art.preserveAspect = true;
                if (ic == null) art.color = own > 0 ? d.color : new Color(d.color.r * 0.3f, d.color.g * 0.3f, d.color.b * 0.3f, 0.6f);
                UIKit.Place(art.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(72f, 72f));
                if (own > 0) UIKit.LabelAt(b.transform, "x" + own, 24, TextAnchor.LowerRight, Palette.Gold, new Vector2(1f, 0f), new Vector2(-8f, 4f), new Vector2(60f, 30f));
                else UIKit.LabelAt(b.transform, "?", 34, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(60f, 50f));
                UIKit.LabelAt(b.transform, d.armor ? "A" : "W", 20, TextAnchor.UpperLeft, d.armor ? new Color(0.6f, 0.8f, 1f, 1f) : new Color(1f, 0.7f, 0.5f, 1f), new Vector2(0f, 1f), new Vector2(10f, -6f), new Vector2(30f, 26f));
                n++;
            }
            SetContentHeight(grid, ((n + cols - 1) / cols) * 118f, GridH);
            if (n == 0) UIKit.LabelAt(grid, "No gems yet. Elites, bosses and Survival drop gems; the Shop sells them too.", 28, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(920f, 50f));

            UIKit.Clear(spellBar);
            UIKit.LabelAt(spellBar, "Gem types owned: " + typesOwned + "/" + Gems.Count + "     Total gems: " + total + "     W = weapon gem, A = armor gem",
                24, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 50f));
            BuildGemDetail(gm, p);
        }

        void BuildGemDetail(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(detail);
            if (selectedGem < 0)
            {
                UIKit.LabelAt(detail, "Select a gem to see what it does at each level.", 30, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 60f));
                return;
            }
            int g = selectedGem;
            GemDef d = Gems.Get(g);
            int[] bag, sock;
            GemTotals(p, g, out bag, out sock);
            int own = Sum(bag) + Sum(sock);

            Image frame = UIKit.Panel(detail, "Icon", Palette.BarBack, true);
            frame.raycastTarget = false;
            UIKit.Place(frame.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -4f), new Vector2(110f, 110f));
            Image art = UIKit.Panel(frame.transform, "Art", Color.white, false);
            UIKit.Stretch(art.rectTransform);
            art.rectTransform.offsetMin = new Vector2(10f, 10f);
            art.rectTransform.offsetMax = new Vector2(-10f, -10f);
            art.sprite = Icons.Gem(d.id);
            art.preserveAspect = true;
            art.raycastTarget = false;
            if (art.sprite == null) art.color = d.color;

            UIKit.LabelAt(detail, d.name + " - " + d.title, 38, TextAnchor.MiddleLeft, Color.Lerp(d.color, Color.white, 0.25f), new Vector2(0f, 1f), new Vector2(128f, -2f), new Vector2(720f, 48f));
            string kind = d.armor ? "Armor gem - socket into Helmet / Armor / Legs / Boots (tier 2+)"
                                  : "Weapon gem - socket into weapons" + (d.proc ? " (chance x weapon: Greatsword 1.6, Dagger 0.6, Gloves 0.5)" : "");
            Text kt = UIKit.LabelAt(detail, kind, 21, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(128f, -46f), new Vector2(740f, 30f));
            kt.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIKit.LabelAt(detail, own > 0 ? "You own " + own + "  (in bag " + Sum(bag) + ", socketed " + Sum(sock) + ")" : "Not owned yet",
                24, TextAnchor.MiddleLeft, own > 0 ? Ok : Palette.Disabled, new Vector2(0f, 1f), new Vector2(128f, -80f), new Vector2(740f, 32f));

            for (int lv = 1; lv <= Gems.MaxLevel; lv++)
            {
                int have = bag[lv] + sock[lv];
                string line = "Level " + Gems.RomanOf(lv) + ":  " + Gems.Describe(g, lv) + (have > 0 ? "    (x" + have + (sock[lv] > 0 ? ", " + sock[lv] + " socketed" : "") + ")" : "");
                Text t = UIKit.LabelAt(detail, line, 23, TextAnchor.MiddleLeft, have > 0 ? Palette.Text : Palette.Disabled, new Vector2(0f, 1f), new Vector2(0f, -122f - (lv - 1) * 34f), new Vector2(870f, 32f));
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            // đang khảm ở đâu
            var where = new System.Collections.Generic.List<string>();
            for (int i = 0; i < p.sockGem.Count && i < p.sockItem.Count; i++)
            {
                if (p.sockGem[i] != g) continue;
                ItemData it = gm.Items.Find(p.sockItem[i]);
                string nm = it != null ? it.displayName : p.sockItem[i];
                if (!where.Contains(nm)) where.Add(nm);
            }
            string foot = where.Count > 0 ? "Socketed in: " + string.Join(", ", where.ToArray())
                                          : "Combine 3 of the same level into the next level at the Gems workshop (Home).";
            Text ft = UIKit.LabelAt(detail, foot, 21, TextAnchor.MiddleLeft, where.Count > 0 ? Ok : Palette.Disabled, new Vector2(0f, 1f), new Vector2(0f, -232f), new Vector2(870f, 56f));
            ft.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        void BuildStats(GameManager gm, PlayerProgress p)
        {
            BuildStatStrip(statsHolder, new[] { "HP " + p.MaxHP(gm.Config, gm.Items), "ATK " + p.Atk(gm.Config, gm.Items), "DEF " + p.Def(gm.Config, gm.Items),
                "Mana " + p.MaxMana(gm.Config, gm.Items), "Gain x" + p.ManaGainMult(gm.Config, gm.Items).ToString("0.00") });
        }

        // ---------- ô trang bị quanh nhân vật ----------
        // Cột trái: Helmet, Armor, Pants. Cột phải: Weapon, Boots.
        static readonly ItemSlot[] LeftSlots = { ItemSlot.Helmet, ItemSlot.Armor, ItemSlot.Pants };
        static readonly ItemSlot[] RightSlots = { ItemSlot.Weapon, ItemSlot.Boots };

        void BuildSlots(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(slotsHolder);
            for (int i = 0; i < LeftSlots.Length; i++) MakeSlot(gm, p, LeftSlots[i], new Vector2(0f, 1f), new Vector2(20f, -16f - i * 192f));
            MakeSlot(gm, p, ItemSlot.Weapon, new Vector2(1f, 1f), new Vector2(-20f, -16f));
            MakeSlot(gm, p, ItemSlot.Boots, new Vector2(1f, 1f), new Vector2(-20f, -16f - 2 * 192f));
        }

        void MakeSlot(GameManager gm, PlayerProgress p, ItemSlot slot, Vector2 anchor, Vector2 pos)
        {
            ItemData cur = gm.Items.Find(p.EquippedId(slot));
            int si = (int)slot;
            Button b = UIKit.MakeButton(slotsHolder, "", () => { section = Section.Equipment; filter = si; selectedItem = cur != null ? cur.id : ""; Refresh(); });
            UIKit.Place((RectTransform)b.transform, anchor, pos, new Vector2(172f, 186f));
            UIKit.Skin(b, UIStyle.Bp("slot0", BSlot));
            bool slotSel = section == Section.Equipment && filter == si;
            b.GetComponent<Image>().color = slotSel ? Color.white : new Color(0.78f, 0.78f, 0.78f, 1f);
            if (cur == null)
            {
                string hint = slot == ItemSlot.Helmet ? "helmet" : slot == ItemSlot.Armor ? "armor" : slot == ItemSlot.Pants ? "legs" : slot == ItemSlot.Boots ? "boots" : "weapon";
                Sprite hs = UIStyle.Bp("eq_" + hint);
                if (hs != null)
                {
                    Image hi = UIKit.SpriteImage(b.transform, "Hint", hs, new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(96f, 96f));
                    hi.color = new Color(1f, 1f, 1f, 0.5f);
                    hi.raycastTarget = false;
                }
            }
            UIKit.LabelAt(b.transform, ItemCatalog.SlotNames[si], 24, TextAnchor.UpperCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(166f, 30f));
            if (cur != null)
            {
                MakeItemIcon(b.transform, cur, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(96f, 96f));
                // tên món nằm trên dải tối riêng, cách viền dưới của ô
                Image pill = UIKit.Panel(b.transform, "NameBack", new Color(0f, 0f, 0f, 0.6f), false);
                pill.raycastTarget = false;
                // 3.19o: dải tên rộng gần hết ô (166 thay 150) + chữ sáng hơn: "Crimson Leggings" trước co xuống ~13 px, màu xanh tối khó đọc
                pill.color = new Color(0f, 0f, 0f, 0.72f);
                UIKit.Place(pill.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(166f, 28f));
                Text nm = UIKit.LabelAt(b.transform, cur.displayName, 20, TextAnchor.MiddleCenter, Color.Lerp(RarityColor(cur.rarity), Color.white, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(162f, 28f));
                nm.horizontalOverflow = HorizontalWrapMode.Wrap;
                nm.verticalOverflow = VerticalWrapMode.Truncate;
                nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 14; nm.resizeTextMaxSize = 20;
                int flv = p.ForgeLevel(cur.id);
                if (flv > 0)
                {
                    Text fl = UIKit.LabelAt(b.transform, "+" + flv, 22, TextAnchor.MiddleRight, Forge.LevelColor(flv), new Vector2(1f, 1f), new Vector2(-14f, -44f), new Vector2(60f, 26f));
                    fl.fontStyle = FontStyle.Bold;
                    fl.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
                }
            }
            else UIKit.LabelAt(b.transform, "empty", 20, TextAnchor.LowerCenter, Palette.Disabled, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(160f, 30f));
        }

        void BuildSets(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(sets);
            int[] counts = p.SetCounts(gm.Items);
            UIKit.LabelAt(sets, "Sets worn", 24, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(300f, 28f));      // lùi khỏi viền trên
            int line = 0;
            for (int s = 0; s < counts.Length && line < 3; s++)
            {
                if (counts[s] <= 0) continue;
                string active = counts[s] >= 2 ? "  [" + Mathf.Min(4, counts[s] - 1) + "/4 bonuses on]" : "  (wear 2+ for bonus)";
                UIKit.LabelAt(sets, ItemCatalog.SetNames[s] + " " + counts[s] + "/5" + active, 24, TextAnchor.MiddleLeft,
                    counts[s] >= 2 ? Ok : Palette.Text, new Vector2(0f, 1f), new Vector2(12f, -36f - line * 23f), new Vector2(586f, 26f)).fontSize = 21;
                line++;
            }
            if (line == 0) UIKit.LabelAt(sets, "Wear 2 or more pieces of one set for bonuses.", 22, TextAnchor.MiddleLeft, Palette.Disabled, new Vector2(0f, 1f), new Vector2(8f, -36f), new Vector2(580f, 34f));
        }

        // ---------- mục Equipment ----------
        void BuildEquipmentSection(GameManager gm, PlayerProgress p)
        {
            BuildSpellBar(gm, p);
            UIKit.Clear(filters);
            string[] names = { "All", "Weapon", "Helmet", "Armor", "Legs", "Boots" };
            for (int i = 0; i < 6; i++)
            {
                int f = i - 1;
                Button b = UIKit.MakeButton(filters, names[i], () => { filter = f; selectedItem = ""; Refresh(); }, 26);
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 0.5f), new Vector2(i * 157f, 0f), new Vector2(150f, 52f));
                Filt(b, f == filter);
            }

            UIKit.Clear(grid);
            int n = 0;
            const int cols = 8;
            // đồ đang mặc lên đầu, nổi bật hẳn (quầng vàng, viền vàng, nhãn EQUIPPED)
            var owned = new System.Collections.Generic.List<ItemData>();
            foreach (ItemData it in gm.Items.items)
                if (p.Owns(it.id) && (filter < 0 || (int)it.slot == filter)) owned.Add(it);
            owned.Sort((a, c) => (p.IsEquipped(c.id) ? 1 : 0).CompareTo(p.IsEquipped(a.id) ? 1 : 0));
            foreach (ItemData it in owned)
            {
                ItemData item = it;
                bool eq = p.IsEquipped(item.id);
                int cx = n % cols, cy = n / cols;
                Button b = UIKit.MakeButton(grid, "", () => { selectedItem = item.id; Refresh(); });
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(cx * 118f, -cy * 118f), new Vector2(110f, 110f));
                FlatCell(b, item.id == selectedItem);
                if (eq) EquippedGlow(b.transform);
                MakeItemIcon(b.transform, item, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(104f, 104f));
                ForgeBadge(b.transform, p.ForgeLevel(item.id));
                if (eq) EquippedBadge(b.transform);
                n++;
            }
            int rows = (n + cols - 1) / cols;
            SetContentHeight(grid, rows * 118f, GridH);
            if (n == 0) UIKit.LabelAt(grid, "Nothing here yet. Visit the Shop or beat Bosses.", 30, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(900f, 50f));
            BuildItemDetail(gm, p);
        }

        static string Hex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }

        void BuildItemDetail(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(detail);
            ItemData item = gm.Items.Find(selectedItem);
            if (item == null || !p.Owns(item.id))
            {
                selectedItem = "";
                UIKit.LabelAt(detail, "Select an item to see details and set bonuses.", 30, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 60f));
                return;
            }
            bool equipped = p.IsEquipped(item.id);
            const float LeftW = 496f, RightX = 516f;
            float rightW = 876f - RightX;

            // ===== cột trái: món đồ =====
            MakeItemIcon(detail, item, new Vector2(0f, 1f), new Vector2(0f, -2f), new Vector2(100f, 100f));
            int flv = p.ForgeLevel(item.id);
            Text nm = UIKit.LabelAt(detail, item.displayName + (flv > 0 ? "  +" + flv : ""), 34, TextAnchor.MiddleLeft, Color.Lerp(RarityColor(item.rarity), Color.white, 0.35f), new Vector2(0f, 1f), new Vector2(114f, -2f), new Vector2(LeftW - 114f, 42f));
            nm.fontStyle = FontStyle.Bold; UIKit.Fit(nm, 22, 34);
            string sub = item.rarity + " " + ItemCatalog.SlotNames[(int)item.slot] + (item.slot == ItemSlot.Weapon && item.weaponKind != WeaponKind.Boss ? " · " + ItemCatalog.KindLabel(item.weaponKind) : "");
            UIKit.LabelAt(detail, sub, 22, TextAnchor.MiddleLeft, Palette.Disabled, new Vector2(0f, 1f), new Vector2(114f, -44f), new Vector2(LeftW - 114f, 26f));
            Text stat = UIKit.LabelAt(detail, Forge.StatsText(item, flv), 28, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 1f), new Vector2(114f, -70f), new Vector2(LeftW - 114f, 34f));
            stat.fontStyle = FontStyle.Bold;
            if (equipped)
            {
                Image tag = UIKit.Panel(detail, "EqTag", new Color(0.55f, 0.36f, 0.05f, 0.95f), false);
                tag.raycastTarget = false;
                UIKit.Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(6f, -80f), new Vector2(88f, 22f));
                Text tt = UIKit.Label(tag.transform, "EQUIPPED", 14, TextAnchor.MiddleCenter, Color.white);
                UIKit.Stretch(tt.rectTransform); tt.fontStyle = FontStyle.Bold;
            }

            // mô tả + chỉ số vũ khí
            string extra = TraitText(item.trait);
            if (extra == "" && !string.IsNullOrEmpty(item.desc)) extra = item.desc;
            string chips = "";
            if (item.slot == ItemSlot.Weapon)
            {
                WeaponStyle ws = WeaponStyle.For(item.weaponKind);
                if (item.weaponKind != WeaponKind.Boss && item.standalone) extra = (extra == "" ? "" : extra + " ") + ws.blurb + ".";
                chips = "Speed x" + (1f / item.cooldownMult).ToString("0.00") + "   ·   Range x" + item.rangeMult.ToString("0.00") + "   ·   Combo " + ws.comboLen + (ws.hits > 1 ? "   ·   2 hits/move" : "");
            }
            Text ex = UIKit.LabelAt(detail, extra, 21, TextAnchor.UpperLeft, new Color(0.9f, 0.88f, 0.82f, 1f), new Vector2(0f, 1f), new Vector2(0f, -106f), new Vector2(LeftW, 54f));
            ex.horizontalOverflow = HorizontalWrapMode.Wrap;
            ex.verticalOverflow = VerticalWrapMode.Truncate;
            ex.resizeTextForBestFit = true; ex.resizeTextMinSize = 17; ex.resizeTextMaxSize = 21;
            if (chips != "")
            {
                Image cb = UIKit.Panel(detail, "Chips", new Color(0f, 0f, 0f, 0.35f), false);
                cb.raycastTarget = false;
                UIKit.Place(cb.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -162f), new Vector2(LeftW, 30f));
                UIKit.LabelAt(cb.transform, chips, 20, TextAnchor.MiddleCenter, Ok, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LeftW, 30f)).fontStyle = FontStyle.Bold;
            }
            string cmp = equipped ? "" : Compare(item, p, gm.Items);
            if (cmp != "")
            {
                bool better = !cmp.Contains("-");
                UIKit.LabelAt(detail, "vs equipped:  " + cmp, 21, TextAnchor.MiddleLeft, better ? Ok : new Color(1f, 0.55f, 0.5f, 1f), new Vector2(0f, 1f), new Vector2(4f, -196f), new Vector2(LeftW, 28f));
            }

            ItemData captured = item;
            bool eq = equipped;
            Button eqBtn = UIKit.ButtonAt(detail, equipped ? "Unequip" : "Equip", () => OnEquipToggle(captured, eq), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(158f, 66f), 28);
            UIKit.Skin(eqBtn, UIStyle.Bp("btn_equip", BBtn));
            if (!GameManager.I.Training)
            {
                int price = p.SellPrice(item, gm.Config);
                Button sellBtn = UIKit.ButtonAt(detail, "Sell " + price, () => OnSell(captured), new Vector2(0f, 0f), new Vector2(166f, 0f), new Vector2(158f, 66f), 24);
                UIKit.Skin(sellBtn, UIStyle.Bp("btn_sell", BBtn));
                Button fgBtn = UIKit.ButtonAt(detail, flv >= Forge.MaxLevel ? "Forge MAX" : "Forge", () => { if (forge != null) forge.Open(captured.id); }, new Vector2(0f, 0f), new Vector2(332f, 0f), new Vector2(160f, 66f), 28);
                UIKit.Skin(fgBtn, UIStyle.Bp("btn_equip", BBtn));
                fgBtn.GetComponent<Image>().color = new Color(1f, 0.72f, 0.38f, 1f);
            }

            // vạch chia 2 cột
            Image div = UIKit.Panel(detail, "Divider", new Color(0.9f, 0.7f, 0.3f, 0.35f), false);
            div.raycastTarget = false;
            div.rectTransform.anchorMin = new Vector2(0f, 0f); div.rectTransform.anchorMax = new Vector2(0f, 1f);
            div.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            div.rectTransform.sizeDelta = new Vector2(2f, -16f);
            div.rectTransform.anchoredPosition = new Vector2(RightX - 10f, 0f);

            // ===== cột phải: thưởng bộ =====
            Image setBg = UIKit.Panel(detail, "SetBox", new Color(0f, 0f, 0f, 0.4f), false);
            setBg.raycastTarget = false;
            setBg.rectTransform.anchorMin = new Vector2(0f, 0f); setBg.rectTransform.anchorMax = new Vector2(0f, 1f);
            setBg.rectTransform.pivot = new Vector2(0f, 0.5f);
            setBg.rectTransform.sizeDelta = new Vector2(rightW, -4f);
            setBg.rectTransform.anchoredPosition = new Vector2(RightX, 0f);
            Transform sb = setBg.transform;
            if (item.weaponKind != WeaponKind.Boss && !item.standalone)
            {
                int set = Mathf.Clamp(item.SetId, 0, ItemCatalog.SetCount - 1);
                int have = p.SetCounts(gm.Items)[set];
                Text hd = UIKit.LabelAt(sb, ItemCatalog.SetNames[set] + " Set", 27, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(12f, -6f), new Vector2(rightW - 100f, 30f));
                hd.fontStyle = FontStyle.Bold;
                UIKit.LabelAt(sb, have + " / 5", 22, TextAnchor.MiddleRight, have >= 2 ? Ok : Palette.Disabled, new Vector2(1f, 1f), new Vector2(-12f, -6f), new Vector2(90f, 30f));
                UIKit.LabelAt(sb, ItemCatalog.SetThemes[set], 18, TextAnchor.MiddleLeft, Palette.Disabled, new Vector2(0f, 1f), new Vector2(12f, -34f), new Vector2(rightW - 24f, 22f));
                for (int k = 0; k < 4; k++)
                {
                    bool on = have >= ItemCatalog.SetTiers[k];
                    float y = -60f - k * 57f;
                    Image badge = UIKit.Panel(sb, "Tier", on ? new Color(0.25f, 0.6f, 0.3f, 1f) : new Color(0.25f, 0.22f, 0.22f, 1f), false);
                    badge.raycastTarget = false;
                    UIKit.Place(badge.rectTransform, new Vector2(0f, 1f), new Vector2(10f, y - 4f), new Vector2(34f, 34f));
                    UIKit.LabelAt(badge.transform, ItemCatalog.SetTiers[k].ToString(), 20, TextAnchor.MiddleCenter, on ? Color.white : Palette.Disabled, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f)).fontStyle = FontStyle.Bold;
                    Text bt = UIKit.LabelAt(sb, ItemCatalog.SetBonusText[set][k], 20, TextAnchor.MiddleLeft, on ? Ok : Palette.Disabled, new Vector2(0f, 1f), new Vector2(52f, y), new Vector2(rightW - 62f, 50f));
                    bt.horizontalOverflow = HorizontalWrapMode.Wrap; bt.verticalOverflow = VerticalWrapMode.Truncate;
                    bt.resizeTextForBestFit = true; bt.resizeTextMinSize = 16; bt.resizeTextMaxSize = 20;
                }
            }
            else
            {
                Text u = UIKit.LabelAt(sb, item.standalone ? "Unique item" : "Boss weapon", 24, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(12f, -6f), new Vector2(rightW - 24f, 30f));
                u.fontStyle = FontStyle.Bold;
                Text u2 = UIKit.LabelAt(sb, "Not part of a set: no set bonus, but a special trait.", 21, TextAnchor.UpperLeft, Palette.Disabled, new Vector2(0f, 1f), new Vector2(12f, -42f), new Vector2(rightW - 24f, 60f));
                u2.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        static readonly Color EqGold = new Color(1f, 0.82f, 0.3f, 1f);

        /// <summary>Nhãn cấp rèn "+N" ở góc trên trái ô đồ, màu theo cấp.</summary>
        static void ForgeBadge(Transform cell, int lv)
        {
            if (lv <= 0) return;
            Text t = UIKit.LabelAt(cell, "+" + lv, 26, TextAnchor.UpperLeft, Forge.LevelColor(lv), new Vector2(0f, 1f), new Vector2(5f, -1f), new Vector2(60f, 32f));
            t.fontStyle = FontStyle.Bold;
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0f, 0f, 0f, 0.95f); ol.effectDistance = new Vector2(2f, -2f);
        }

        /// <summary>Quầng vàng nhấp nháy nhẹ phía sau ô đồ đang mặc.</summary>
        static void EquippedGlow(Transform cell)
        {
            Image g = UIKit.Panel(cell, "EqGlow", new Color(EqGold.r, EqGold.g, EqGold.b, 0.75f), false);
            g.sprite = UIStyle.Glow;
            g.raycastTarget = false;
            UIKit.Place(g.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 170f));
            g.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            g.rectTransform.anchoredPosition = Vector2.zero;
            g.gameObject.AddComponent<EqPulse>();
        }

        /// <summary>Viền vàng dày + nhãn "EQUIPPED" ở đáy ô.</summary>
        static void EquippedBadge(Transform cell)
        {
            float t = 4f;
            Vector2[,] edges = { { new Vector2(0f, 1f), new Vector2(1f, 1f) }, { new Vector2(0f, 0f), new Vector2(1f, 0f) }, { new Vector2(0f, 0f), new Vector2(0f, 1f) }, { new Vector2(1f, 0f), new Vector2(1f, 1f) } };
            for (int i = 0; i < 4; i++)
            {
                Image ln = UIKit.Panel(cell, "EqEdge", EqGold, false);
                ln.raycastTarget = false;
                RectTransform rt = ln.rectTransform;
                rt.anchorMin = edges[i, 0]; rt.anchorMax = edges[i, 1];
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = i < 2 ? new Vector2(4f, t) : new Vector2(t, 4f);
            }
            Image pill = UIKit.Panel(cell, "EqBadge", new Color(0.55f, 0.36f, 0.05f, 0.95f), false);
            pill.raycastTarget = false;
            UIKit.Place(pill.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -4f), new Vector2(100f, 24f));
            Text tx = UIKit.Label(pill.transform, "EQUIPPED", 16, TextAnchor.MiddleCenter, Color.white);
            UIKit.Stretch(tx.rectTransform);
            tx.fontStyle = FontStyle.Bold;
            var ol = tx.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.8f);
        }

        void OnEquipToggle(ItemData item, bool equipped)
        {
            GameManager gm = GameManager.I;
            if (equipped) gm.UnequipSlot(item.slot); else gm.EquipItem(item);
            Refresh();
            Changed();
        }

        void OnSell(ItemData item)
        {
            if (GameManager.I.SellItem(item)) { selectedItem = ""; Refresh(); Changed(); }
        }

        // ---------- mục Spell Book ----------
        static readonly string[] SchoolNames = { "Attack", "Buff", "Heal", "Control" };
        int spellFilter = -1;

        void BuildSpellSection(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(filters);
            string[] names = { "All", "Attack", "Buff", "Heal", "Control" };
            for (int i = 0; i < 5; i++)
            {
                int f = i - 1;
                Button b = UIKit.MakeButton(filters, names[i], () => { spellFilter = f; selectedSpell = -1; Refresh(); }, 26);
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 0.5f), new Vector2(i * 157f, 0f), new Vector2(150f, 52f));
                Filt(b, f == spellFilter);
            }
            UIKit.Clear(grid);
            int n = 0;
            const int cols = 8;
            foreach (SpellDef d in Spells.Active)
            {
                int id = (int)d.id;
                int rank = p.SpellRank(id), scrolls = p.ScrollCount(id);
                if (rank == 0 && scrolls == 0) continue;
                if (spellFilter >= 0 && (int)d.school != spellFilter) continue;
                int cx = n % cols, cy = n / cols;
                Button b = UIKit.MakeButton(grid, "", () => { selectedSpell = id; Refresh(); });
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(cx * 118f, -cy * 118f), new Vector2(110f, 110f));
                CellSkin(b, d.SchoolColor, id == selectedSpell);
                Image art = UIKit.Panel(b.transform, "Art", rank > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f), false);
                art.raycastTarget = false;
                art.sprite = Icons.Spell(d.id);
                art.preserveAspect = true;
                UIKit.Place(art.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(80f, 80f));
                if (rank > 0) UIKit.LabelAt(b.transform, "R" + rank, 26, TextAnchor.UpperLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(10f, -6f), new Vector2(50f, 30f));
                if (scrolls > 0) UIKit.LabelAt(b.transform, "x" + scrolls, 22, TextAnchor.LowerRight, Palette.Text, new Vector2(1f, 0f), new Vector2(-8f, 6f), new Vector2(60f, 30f));
                n++;
            }
            SetContentHeight(grid, ((n + cols - 1) / cols) * 118f, GridH);
            if (n == 0) UIKit.LabelAt(grid, "No spells yet. Beat Level 3 for a free Heal scroll, then open the Spell Tree.", 28, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(920f, 50f));
            BuildSpellDetail(gm, p);
            BuildSpellBar(gm, p);
        }

        void BuildSpellDetail(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(detail);
            if (selectedSpell < 0 || (!p.Knows(selectedSpell) && p.ScrollCount(selectedSpell) <= 0))
            {
                selectedSpell = -1;
                UIKit.LabelAt(detail, "Select a spell to learn, rank up or equip it.", 30, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 60f));
                return;
            }
            int id = selectedSpell;
            SpellDef d = Spells.Get(id);
            int rank = p.SpellRank(id), scrolls = p.ScrollCount(id);
            Image frame = UIKit.Panel(detail, "Icon", Palette.BarBack, true);
            frame.raycastTarget = false;
            UIKit.Place(frame.rectTransform, new Vector2(0f, 1f), new Vector2(0f, -4f), new Vector2(110f, 110f));
            Image art = UIKit.Panel(frame.transform, "Art", Color.white, false);
            UIKit.Stretch(art.rectTransform);
            art.sprite = Icons.Spell(d.id);
            art.preserveAspect = true;
            art.raycastTarget = false;
            UIKit.LabelAt(detail, d.name, 38, TextAnchor.MiddleLeft, d.SchoolColor, new Vector2(0f, 1f), new Vector2(128f, -2f), new Vector2(520f, 48f));
            UIKit.LabelAt(detail, SchoolNames[(int)d.school] + "  T" + d.tier + "   Mana " + d.mana + "   CD " + d.cooldown + "s", 24, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(128f, -48f), new Vector2(520f, 32f));
            UIKit.LabelAt(detail, rank > 0 ? "Rank " + rank + "/" + Spells.MaxRank + "   Scrolls: " + scrolls : "Not learned   Scrolls: " + scrolls, 26, TextAnchor.MiddleLeft, rank > 0 ? Palette.Gold : Palette.Disabled, new Vector2(0f, 1f), new Vector2(128f, -82f), new Vector2(520f, 34f));
            Text desc = UIKit.LabelAt(detail, d.desc, 22, TextAnchor.UpperLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(0f, -116f), new Vector2(840f, 56f));
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            string req = d.parent >= 0 ? "Requires: " + Spells.Get(d.parent).name + ", level " + d.minLevel : "Root spell";
            bool can = p.CanLearn(id);
            UIKit.LabelAt(detail, req, 22, TextAnchor.MiddleLeft, can || rank > 0 ? Ok : Palette.Red, new Vector2(0f, 1f), new Vector2(0f, -170f), new Vector2(840f, 30f));

            string label = rank == 0 ? "Learn" : (rank < Spells.MaxRank ? "Rank Up" : "Max");
            Button learn = UIKit.ButtonAt(detail, label, () => { if (GameManager.I.UseScroll(id)) { Sfx.Play("ui_levelup", 0.8f); Refresh(); Changed(); } }, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(210f, 76f), 32);
            UIKit.Skin(learn, UIStyle.Bp("btn_equip", BBtn));
            learn.interactable = scrolls > 0 && can && rank < Spells.MaxRank;
            int inSlot = p.SlotOf(id);
            for (int sl = 0; sl < Spells.SlotCount; sl++)
            {
                int slot = sl;
                Button sb = UIKit.ButtonAt(detail, "Slot " + (sl + 1), () => OnSlot(id, slot), new Vector2(0f, 0f), new Vector2(224f + sl * 160f, 0f), new Vector2(148f, 76f), 26);
                sb.interactable = rank > 0 && sl < p.SpellSlotsUnlocked;
                Filt(sb, inSlot == sl);
            }
        }

        void OnSlot(int id, int slot)
        {
            GameManager gm = GameManager.I;
            if (gm.Progress.SlotOf(id) == slot) gm.UnequipSpell(slot); else gm.EquipSpell(id, slot);
            Refresh();
            Changed();
        }

        void BuildSpellBar(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(spellBar);
            for (int i = 0; i < Spells.SlotCount; i++)
            {
                bool open = i < p.SpellSlotsUnlocked;
                int sid = p.spellSlots[i];
                string label = !open ? "Locked" : (sid >= 0 ? (i + 1) + ": " + Spells.Get(sid).name : (i + 1) + ": empty");
                int slot = i;
                Button b = UIKit.MakeButton(spellBar, label, () => { if (p.spellSlots[slot] >= 0) { gm.UnequipSpell(slot); Refresh(); Changed(); } }, 24);
                UIKit.Place((RectTransform)b.transform, new Vector2(0f, 0.5f), new Vector2(i * 240f, 0f), new Vector2(230f, 58f));
                Filt(b, sid >= 0);
                if (!open)
                {
                    Image lk = UIKit.SpriteImage(b.transform, "Lock", UIStyle.Bp("lock"), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(32f, 38f));
                    if (lk != null) lk.raycastTarget = false;
                }
                b.interactable = open && sid >= 0;
            }
        }
    }
}
