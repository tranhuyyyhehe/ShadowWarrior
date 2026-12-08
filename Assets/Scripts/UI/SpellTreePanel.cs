using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Cây phép dạng rễ: mở phép gốc (Heal) rồi lan ra các nhánh. Học bằng cuộn, cần phép cha và đủ cấp.</summary>
    public class SpellTreePanel : HomePanel
    {
        readonly Action onChanged;
        RectTransform treeArea, detail;
        int selected = (int)SpellId.Heal;

        const float NodeSize = 108f;
        /// <summary>Khoảng cách cột co theo số cột của cây (thêm cột 10 = nhánh Nước) để cây vừa khung 1780 px.</summary>
        static float ColW
        {
            get
            {
                float maxCol = 0f;
                foreach (SpellDef d in Spells.Active) maxCol = Mathf.Max(maxCol, d.treeX);
                return Mathf.Min(178f, (1780f - 80f - NodeSize) / Mathf.Max(1f, maxCol));
            }
        }
        /// <summary>Khoảng cách hàng co theo số hàng của cây để cây vừa khung 700 px (6 hàng từ bản 2.8).</summary>
        static float RowH
        {
            get
            {
                float maxRow = 0f;
                foreach (SpellDef d in Spells.Active) maxRow = Mathf.Max(maxRow, d.treeY);
                return Mathf.Min(140f, (700f - 40f - NodeSize) / Mathf.Max(1f, maxRow));
            }
        }
        static readonly Color Ok = new Color32(0xB8, 0xF0, 0xB0, 0xFF);

        public SpellTreePanel(Transform canvasRoot, HomeScreen homeScreen, Action changed)
        {
            home = homeScreen;
            quiet = true;
            onChanged = changed;
            root = UIKit.Overlay(canvasRoot, "SpellTreePanel", new Vector2(1860f, 1010f), out box);
            if (!UIKit.TitleImage(box, "spelltree", new Vector2(30f, -4f), 104f)) UIKit.LabelAt(box, "Spell Tree", 60, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(40f, -16f), new Vector2(600f, 80f));
            UIKit.CloseButton(box, Hide, new Vector2(-20f, -16f));
            UIKit.MakeScene(root, box, AmbienceTheme.SpellTree);
            treeArea = UIKit.NewRect("Tree", box);
            UIKit.Place(treeArea, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1780f, 700f));
            detail = UIKit.NewRect("Detail", box);
            UIKit.Place(detail, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(1780f, 172f));
            Button notesBtn = UIKit.ButtonAt(box, "Combo Notes", ToggleNotes, new Vector2(1f, 1f), new Vector2(-120f, -34f), new Vector2(280f, 62f), 28);
            // trước tô nền vàng nhạt -> chữ trắng gần như biến mất. Giữ nút thép như các nút khác, chữ vàng để vẫn nổi bật.
            Text notesTx = notesBtn.GetComponentInChildren<Text>();
            if (notesTx != null) { notesTx.color = Palette.Gold; notesTx.fontStyle = FontStyle.Bold; }
            notes = UIKit.NewRect("ComboNotes", box);
            UIKit.Place(notes, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(1780f, 880f));
            notes.gameObject.SetActive(false);
            root.SetActive(false);
        }

        static Vector2 NodePos(SpellDef d)
        {
            return new Vector2(40f + NodeSize * 0.5f + d.treeX * ColW, -(NodeSize * 0.5f + 20f + d.treeY * RowH));
        }

        RectTransform notes;

        void ToggleNotes()
        {
            bool on = !notes.gameObject.activeSelf;
            notes.gameObject.SetActive(on);
            treeArea.gameObject.SetActive(!on);
            detail.gameObject.SetActive(!on);
            if (on) { notes.SetAsLastSibling(); BuildNotes(); }
        }

        /// <summary>Sổ ghi chú combo dạng icon: nguyên tố -> các phép thuộc nguyên tố; mỗi combo = icon A (nối) icon B = icon combo + tên + hiệu ứng ngắn.</summary>
        void BuildNotes()
        {
            UIKit.Clear(notes);
            PlayerProgress p = GameManager.I.Progress;
            Image bg = UIKit.Panel(notes, "Bg", new Color(0.06f, 0.04f, 0.05f, 0.95f), true);
            UIKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            int found = 0;
            foreach (ComboDef c in SpellCombos.All) if (p.combosFound.Contains((int)c.id)) found++;
            UIKit.LabelAt(notes, "Combo Notes   " + found + " / " + SpellCombos.All.Length, 36, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(30f, -8f), new Vector2(700f, 50f));
            UIKit.LabelAt(notes, "mark lasts " + SpellCombos.MarkSeconds + "s     first time +" + SpellCombos.DiscoverGold + " Gold", 20, TextAnchor.MiddleRight, new Color(0.8f, 0.75f, 0.65f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -14f), new Vector2(700f, 40f));
            // ---- nguyên tố: icon to + hàng icon phép nhỏ
            SpellElement[] els = { SpellElement.Lightning, SpellElement.Fire, SpellElement.Ice, SpellElement.Shadow, SpellElement.Holy, SpellElement.Force, SpellElement.Water };
            for (int i = 0; i < els.Length; i++)
            {
                Color ec = SpellCombos.ElementColor(els[i]);
                Image chip = UIKit.Panel(notes, "El", new Color(ec.r * 0.18f, ec.g * 0.18f, ec.b * 0.18f, 0.95f), false);
                chip.raycastTarget = false;
                UIKit.Place(chip.rectTransform, new Vector2(0f, 1f), new Vector2(24f + i * 249f, -62f), new Vector2(241f, 112f));
                Icon(chip.transform, SpellCombos.ElementIcon(els[i]), new Vector2(8f, -8f), 76f);
                UIKit.LabelAt(chip.transform, SpellCombos.ElementName(els[i]), 18, TextAnchor.UpperCenter, ec, new Vector2(0f, 1f), new Vector2(0f, -84f), new Vector2(92f, 26f));
                int k = 0;
                foreach (SpellDef d in Spells.Active)
                {
                    if (SpellCombos.ElementOf(d.id) != els[i]) continue;
                    float x = 94f + (k % 3) * 46f, y = -8f - (k / 3) * 50f;
                    Image si = Icon(chip.transform, "spell_" + d.id.ToString().ToLower(), new Vector2(x, y), 44f);
                    if (!p.Knows((int)d.id)) si.color = new Color(1f, 1f, 1f, 0.35f);
                    k++;
                }
            }
            // ---- combo: 2 cột
            const float RowH = 82f, ColW = 865f;
            for (int i = 0; i < SpellCombos.All.Length; i++)
            {
                ComboDef c = SpellCombos.All[i];
                bool seen = p.combosFound.Contains((int)c.id);
                int col = i < 8 ? 0 : 1, row = i < 8 ? i : i - 8;
                Image r = UIKit.Panel(notes, "Row", new Color(c.color.r, c.color.g, c.color.b, seen ? 0.1f : 0.04f), false);
                r.raycastTarget = false;
                UIKit.Place(r.rectTransform, new Vector2(0f, 1f), new Vector2(24f + col * (ColW + 10f), -186f - row * RowH), new Vector2(ColW, RowH - 6f));
                Icon(r.transform, c.iconA, new Vector2(10f, -6f), 64f);
                UIKit.LabelAt(r.transform, c.joint == "+" ? "+" : (c.joint == "@" ? "on" : "▶"), c.joint == "@" ? 22 : 34, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0f, 1f), new Vector2(76f, -6f), new Vector2(40f, 64f));
                Image ib = Icon(r.transform, c.iconB, new Vector2(118f, -6f), 64f);
                if (c.id == ComboId.Empower) ib.color = new Color(1f, 1f, 1f, 0.8f);
                UIKit.LabelAt(r.transform, "=", 34, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0f, 1f), new Vector2(184f, -6f), new Vector2(40f, 64f));
                Image ci = Icon(r.transform, c.Icon, new Vector2(226f, -2f), 72f);
                if (!seen) ci.color = new Color(0.45f, 0.45f, 0.45f, 1f);
                UIKit.LabelAt(r.transform, (seen ? "" : "? ") + c.name, 26, TextAnchor.UpperLeft, seen ? c.color : new Color(0.6f, 0.6f, 0.6f, 1f), new Vector2(0f, 1f), new Vector2(310f, -8f), new Vector2(540f, 34f));
                UIKit.LabelAt(r.transform, c.shortFx, 21, TextAnchor.UpperLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(310f, -42f), new Vector2(540f, 30f));
            }
        }

        static Image Icon(Transform parent, string key, Vector2 topLeft, float size)
        {
            Image im = UIKit.Panel(parent, "Icon", Color.white, false);
            im.raycastTarget = false;
            im.sprite = Icons.Get(key);
            im.preserveAspect = true;
            UIKit.Place(im.rectTransform, new Vector2(0f, 1f), topLeft, new Vector2(size, size));
            return im;
        }
        public override void Refresh()
        {
            GameManager gm = GameManager.I;
            PlayerProgress p = gm.Progress;
            UIKit.Clear(treeArea);

            // đường nối (vẽ trước để nằm dưới ô)
            foreach (SpellDef d in Spells.Active)
            {
                if (d.parent < 0) continue;
                SpellDef par = Spells.Get(d.parent);
                bool lit = p.Knows((int)d.id);
                bool open = p.Knows(d.parent);
                DrawLink(NodePos(par), NodePos(d), lit ? Palette.Gold : (open ? new Color32(0x9A, 0x84, 0x5A, 0xFF) : new Color32(0x4A, 0x40, 0x38, 0xFF)), lit ? 9f : 6f);
            }
            foreach (SpellDef d in Spells.Active) MakeNode(d, p);
            BuildDetail(gm, p);
        }

        void DrawLink(Vector2 a, Vector2 b, Color c, float thick)
        {
            Image line = UIKit.Panel(treeArea, "Link", c, false);
            line.raycastTarget = false;
            RectTransform rt = line.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            Vector2 mid = (a + b) * 0.5f;
            float dist = Vector2.Distance(a, b);
            rt.sizeDelta = new Vector2(dist, thick);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = mid;
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }

        void MakeNode(SpellDef d, PlayerProgress p)
        {
            int id = (int)d.id;
            int rank = p.SpellRank(id);
            bool learned = rank > 0;
            bool parentOk = d.parent < 0 || p.Knows(d.parent);
            bool levelOk = p.level >= d.minLevel;
            int scrolls = p.ScrollCount(id);
            bool ready = !learned && parentOk && levelOk && scrolls > 0;

            Button b = UIKit.MakeButton(treeArea, "", () => { selected = id; Refresh(); });
            UIKit.Place((RectTransform)b.transform, new Vector2(0f, 1f), NodePos(d) + new Vector2(NodeSize * -0.5f, NodeSize * 0.5f), new Vector2(NodeSize, NodeSize));
            Image bg = b.GetComponent<Image>();
            Sprite cs = UIStyle.Bp("cell0", new Vector4(34f, 34f, 34f, 34f));
            if (cs != null)
            {
                UIKit.Skin(b, cs);
                Color t = learned ? Color.Lerp(Color.white, d.SchoolColor, 0.55f) : (ready ? new Color(1f, 0.9f, 0.6f) : new Color(0.55f, 0.55f, 0.55f));
                if (id == selected) t = Color.Lerp(t, Color.white, 0.5f);
                bg.color = t;
            }
            else
            {
                bg.color = id == selected ? new Color32(0x6A, 0x24, 0x1C, 0xFF) : (learned ? new Color32(0x2C, 0x24, 0x1E, 0xFF) : new Color32(0x18, 0x13, 0x10, 0xFF));
                UIKit.SetBorder(bg, learned ? d.SchoolColor : (ready ? Palette.Gold : (parentOk && levelOk ? Palette.Disabled : new Color32(0x44, 0x3C, 0x36, 0xFF))));
            }
            Image art = UIKit.Panel(b.transform, "Art", learned ? Color.white : new Color(1f, 1f, 1f, parentOk && levelOk ? 0.55f : 0.22f), false);
            art.raycastTarget = false;
            art.sprite = Icons.Spell(d.id);
            art.preserveAspect = true;
            UIKit.Place(art.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 7f), new Vector2(78f, 78f));
            if (d.tier >= 5)
            {
                // phép tối thượng: viền vàng sáng nhấp nháy để dễ nhận ra
                Image ult = UIKit.Panel(b.transform, "Ultimate", new Color(1f, 0.8f, 0.3f, learned ? 0.9f : 0.45f), false);
                ult.raycastTarget = false;
                ult.sprite = Vfx.Ring;
                UIKit.Place(ult.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(104f, 104f));
                ult.transform.SetSiblingIndex(1);
                ult.gameObject.AddComponent<GlowPulse>();
            }
            if (learned) UIKit.LabelAt(b.transform, "R" + rank, 24, TextAnchor.UpperRight, Palette.Gold, new Vector2(1f, 1f), new Vector2(-6f, -3f), new Vector2(60f, 30f));
            // tên phép / cấp yêu cầu nằm trên dải tối riêng ở đáy ô
            // chữ được rộng hơn ô (cột cách nhau ~159 px nên còn chỗ; "Chain Lightning" trước co xuống 11 px).
            // Dải tối vẫn nằm gọn trong ô, phần chữ tràn ra ngoài đọc được nhờ viền chữ đen.
            Image pill = UIKit.Panel(b.transform, "NameBack", new Color(0f, 0f, 0f, 0.8f), false);
            pill.raycastTarget = false;
            UIKit.Place(pill.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 7f), new Vector2(NodeSize - 12f, 26f));
            bool lvLock = !learned && !levelOk;
            Color nameCol = lvLock ? new Color32(0xFF, 0x8A, 0x70, 0xFF)
                : (learned ? Color.Lerp(d.SchoolColor, Color.white, 0.45f) : (parentOk ? new Color(0.88f, 0.85f, 0.8f, 1f) : new Color(0.66f, 0.64f, 0.62f, 1f)));
            Text nl = UIKit.LabelAt(b.transform, lvLock ? "Lv " + d.minLevel : d.name, lvLock ? 20 : 18, TextAnchor.MiddleCenter, nameCol, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(NodeSize + 28f, 26f));
            UIKit.Fit(nl, 13, lvLock ? 20 : 18);
            nl.fontStyle = FontStyle.Bold;
            var nlo = nl.gameObject.AddComponent<Outline>();
            nlo.effectColor = new Color(0f, 0f, 0f, 0.95f); nlo.effectDistance = new Vector2(1.5f, -1.5f);
            if (scrolls > 0) UIKit.LabelAt(b.transform, "x" + scrolls, 22, TextAnchor.UpperLeft, ready ? Palette.Gold : Palette.Text, new Vector2(0f, 1f), new Vector2(6f, -3f), new Vector2(50f, 30f));
        }

        void BuildDetail(GameManager gm, PlayerProgress p)
        {
            UIKit.Clear(detail);
            Image bg = UIKit.Panel(detail, "Bg", new Color(0.12f, 0.09f, 0.08f, 1f), true);
            UIKit.Stretch(bg.rectTransform);
            bg.raycastTarget = false;
            Sprite ds = UIStyle.Bp("detail", new Vector4(40f, 40f, 40f, 40f));
            if (ds != null)
            {
                Transform fr = bg.transform.Find("Frame");
                if (fr != null) { fr.gameObject.SetActive(false); fr.name = "FrameOff"; }
                bg.sprite = ds; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 1f; bg.color = Color.white;
            }
            SpellDef d = Spells.Get(selected);
            int id = (int)d.id;
            int rank = p.SpellRank(id), scrolls = p.ScrollCount(id);
            bool parentOk = d.parent < 0 || p.Knows(d.parent);
            bool levelOk = p.level >= d.minLevel;

            Image frame = UIKit.Panel(detail, "Icon", Palette.BarBack, true);
            frame.raycastTarget = false;
            UIKit.Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(120f, 120f));
            Image art = UIKit.Panel(frame.transform, "Art", Color.white, false);
            UIKit.Stretch(art.rectTransform);
            art.sprite = Icons.Spell(d.id);
            art.preserveAspect = true;
            art.raycastTarget = false;
            SpellElement el = SpellCombos.ElementOf(d.id);
            UIKit.LabelAt(detail, d.name + "   (T" + d.tier + ", " + d.school + (el != SpellElement.None ? ", " + SpellCombos.ElementName(el) : "") + ")", 34, TextAnchor.MiddleLeft, d.SchoolColor, new Vector2(0f, 1f), new Vector2(180f, -6f), new Vector2(760f, 42f));
            UIKit.LabelAt(detail, (rank > 0 ? "Rank " + rank + "/" + Spells.MaxRank : "Not learned") + "    Scrolls: " + scrolls, 26, TextAnchor.MiddleLeft, rank > 0 ? Palette.Gold : Palette.Disabled, new Vector2(0f, 1f), new Vector2(950f, -6f), new Vector2(500f, 42f));
            Text desc = UIKit.LabelAt(detail, d.desc, 22, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(180f, -44f), new Vector2(1240f, 26f));
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            // chỉ số rank hiện tại -> rank kế tiếp
            int cur = Mathf.Max(1, rank);
            string now = RankStats(d, cur);
            string line = (rank > 0 ? "Now (R" + cur + "): " : "At R1: ") + now;
            if (rank > 0 && rank < Spells.MaxRank) line += "     Next (R" + (rank + 1) + "): " + RankStats(d, rank + 1);
            UIKit.LabelAt(detail, line, 21, TextAnchor.MiddleLeft, new Color32(0xB8, 0xD8, 0xFF, 0xFF), new Vector2(0f, 1f), new Vector2(180f, -70f), new Vector2(1240f, 26f));
            bool mastered = rank >= Spells.MaxRank;
            UIKit.LabelAt(detail, Spells.Mastery(d) + (mastered ? "  (active)" : "  (unlocks at Rank " + Spells.MaxRank + ", Mana -15%)"), 21, TextAnchor.MiddleLeft, mastered ? Palette.Gold : Palette.Disabled, new Vector2(0f, 1f), new Vector2(180f, -95f), new Vector2(1240f, 26f));
            string req = d.parent < 0 ? "Root spell - the start of every branch."
                : "Needs: " + Spells.Get(d.parent).name + (parentOk ? " (learned)" : " (not learned)") + "   |   Level " + d.minLevel + (levelOk ? " (ok)" : " (you are Lv " + p.level + ")");
            UIKit.LabelAt(detail, req, 21, TextAnchor.MiddleLeft, parentOk && levelOk ? Ok : Palette.Red, new Vector2(0f, 1f), new Vector2(180f, -120f), new Vector2(1240f, 26f));

            bool can = p.CanLearn(id);
            string label = rank == 0 ? "Learn" : (rank < Spells.MaxRank ? "Rank Up" : "Max rank");
            Button learn = UIKit.ButtonAt(detail, label, () => { if (gm.UseScroll(id)) { Sfx.Play("ui_levelup", 0.8f); Refresh(); Changed(); } }, new Vector2(1f, 0.5f), new Vector2(-44f, 40f), new Vector2(300f, 66f), 32);
            UIKit.Skin(learn, UIStyle.Bp("btn_equip", new Vector4(36f, 0f, 36f, 0f)));
            learn.interactable = scrolls > 0 && can && rank < Spells.MaxRank;
            if (d.shopPrice > 0)
            {
                Button buy = UIKit.ButtonAt(detail, "Buy scroll (" + d.shopPrice + ")", () => { if (gm.BuyScroll(id)) { Refresh(); Changed(); } }, new Vector2(1f, 0.5f), new Vector2(-44f, -34f), new Vector2(300f, 60f), 28);
                UIKit.Skin(buy, UIStyle.Bp("btn_sell", new Vector4(36f, 0f, 36f, 0f)));
                buy.interactable = p.gold >= d.shopPrice && !GameManager.I.Training;
            }
            else UIKit.LabelAt(detail, "Boss scroll only", 24, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(1f, 0.5f), new Vector2(-44f, -34f), new Vector2(300f, 50f));
        }

        /// <summary>"Power x1.30 · Mana 30 · CD 10.6s" cho một rank.</summary>
        static string RankStats(SpellDef d, int rank)
        {
            return "Power x" + Spells.RankEffect(rank).ToString("0.00") + "  ·  Mana " + Mathf.RoundToInt(d.mana * Spells.RankMana(rank))
                 + "  ·  CD " + (d.cooldown * Spells.RankCooldown(rank)).ToString("0.#") + "s";
        }

        void Changed() { if (onChanged != null) onChanged(); }
    }
}
