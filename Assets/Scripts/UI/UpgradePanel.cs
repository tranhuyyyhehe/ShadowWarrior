using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    public class UpgradePanel : HomePanel
    {
        Text pointsText, levelText, goldText;
        readonly Text[] values = new Text[4];
        readonly Text[] perPoint = new Text[4];
        readonly Button[] plus = new Button[4];
        Button reset;
        RectTransform statsHolder;
        Image portrait;
        static readonly string[] Names = { "HP", "ATK", "DEF", "Mana" };
        static readonly Vector4 BFrameL = new Vector4(70f, 60f, 70f, 75f), BFrameR = new Vector4(60f, 55f, 60f, 70f),
            BDetail = new Vector4(40f, 40f, 40f, 40f), BBtn = new Vector4(36f, 0f, 36f, 0f);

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

        public UpgradePanel(Transform canvasRoot, HomeScreen homeScreen)
        {
            home = homeScreen;
            quiet = true;
            root = UIKit.Overlay(canvasRoot, "UpgradePanel", new Vector2(1800f, 1000f), out box);
            if (!UIKit.TitleImage(box, "character", new Vector2(30f, -4f), 104f))
                UIKit.LabelAt(box, "Character", 60, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(40f, -18f), new Vector2(600f, 80f));
            UIKit.CloseButton(box, Hide, new Vector2(-20f, -18f));
            UIKit.MakeScene(root, box, AmbienceTheme.Character);

            // ----- trái: nhân vật -----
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
            Image back = UIKit.Panel(stage.transform, "Backlight", new Color(1f, 0.5f, 0.3f, 0.30f), false);
            back.sprite = UIStyle.Glow;
            back.raycastTarget = false;
            UIKit.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(460f, 460f));
            portrait = UIKit.Panel(stage.transform, "Portrait", Color.white, false);
            portrait.raycastTarget = false;
            portrait.preserveAspect = true;
            UIKit.Place(portrait.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(370f, 370f));      // chân giữa mặt bục, nhỏ lại chút để bục lộ quanh chân
            SpriteRenderer src = null;
            bool painted = PortraitSync.TryPainted(portrait);
            if (!painted && PlayerController.Instance != null && PlayerController.Instance.visual != null)
                src = PlayerController.Instance.visual.GetComponent<SpriteRenderer>();
            if (src == null && !painted)
            {
                GameObject ch = GameObject.Find("Character");
                if (ch != null) { Transform v = ch.transform.Find("Visual"); if (v != null) src = v.GetComponent<SpriteRenderer>(); }
            }
            if (painted) { }
            else if (src == null) portrait.enabled = false;
            else { var sync = portrait.gameObject.AddComponent<PortraitSync>(); sync.source = src; sync.target = portrait; }
            Image frameL = UIKit.Panel(stage.transform, "FrameL", Color.white, false);
            frameL.raycastTarget = false;
            UIKit.Stretch(frameL.rectTransform);
            SkinPanel(frameL, UIStyle.Bp("frame_l", BFrameL));

            Image info = UIKit.Panel(box, "InfoBack", Palette.BarBack, true);
            info.raycastTarget = false;
            UIKit.Place(info.rectTransform, new Vector2(0f, 0f), new Vector2(40f, 176f), new Vector2(700f, 114f));
            SkinPanel(info, UIStyle.Bp("detail", BDetail));
            levelText = UIKit.LabelAt(box, "", 44, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 0f), new Vector2(90f, 196f), new Vector2(330f, 74f));
            goldText = UIKit.GoldBadge(box, new Vector2(0f, 0f), new Vector2(400f, 196f), new Vector2(300f, 74f), 38, 12f, false);

            StatStripBack(box);
            statsHolder = UIKit.NewRect("Stats", box);
            UIKit.Place(statsHolder, new Vector2(0f, 0f), new Vector2(40f, 4f), new Vector2(700f, 140f));

            // ----- phải: chỉ số -----
            Image backR = UIKit.Panel(box, "BackR", Palette.BarBack, true);
            backR.raycastTarget = false;
            UIKit.Place(backR.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -110f), new Vector2(980f, 882f));
            SkinPanel(backR, UIStyle.Bp("frame_r", BFrameR));

            Image head = UIKit.Panel(box, "Head", Palette.BarBack, true);
            head.raycastTarget = false;
            UIKit.Place(head.rectTransform, new Vector2(1f, 1f), new Vector2(-62f, -140f), new Vector2(936f, 96f));
            SkinPanel(head, UIStyle.Bp("detail", BDetail));
            pointsText = UIKit.LabelAt(head.transform, "", 44, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 80f));

            string[] ic = { "heart", "st_atk", "st_def", "st_mana" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Image row = UIKit.Panel(box, "Row" + i, Palette.BarBack, true);
                row.raycastTarget = false;
                UIKit.Place(row.rectTransform, new Vector2(1f, 1f), new Vector2(-62f, -256f - i * 140f), new Vector2(936f, 124f));
                SkinPanel(row, UIStyle.Bp("detail", BDetail));
                Sprite sp = i == 0 ? UIStyle.Icon(ic[i]) : UIStyle.Bp(ic[i]);
                if (sp != null) UIKit.SpriteImage(row.transform, "Ico", sp, new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(84f, 84f));
                UIKit.LabelAt(row.transform, Names[i], 46, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 0.5f), new Vector2(150f, 16f), new Vector2(260f, 62f));
                perPoint[i] = UIKit.LabelAt(row.transform, "", 28, TextAnchor.MiddleLeft, new Color(0.85f, 0.78f, 0.62f, 0.85f), new Vector2(0f, 0.5f), new Vector2(150f, -30f), new Vector2(420f, 40f));      // giá trị 1 điểm theo cấp
                values[i] = UIKit.LabelAt(row.transform, "0", 52, TextAnchor.MiddleRight, Palette.Gold, new Vector2(1f, 0.5f), new Vector2(-190f, 0f), new Vector2(260f, 80f));
                plus[i] = UIKit.MakeButton(row.transform, "+", () => OnPlus((StatKind)idx), 56);
                UIKit.Place((RectTransform)plus[i].transform, new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(120f, 80f));
                UIKit.Skin(plus[i], UIStyle.Bp("btn_equip", BBtn));
            }

            reset = UIKit.MakeButton(box, "Reset Stats", OnReset, 34);
            UIKit.Place((RectTransform)reset.transform, new Vector2(1f, 0f), new Vector2(-62f, 36f), new Vector2(560f, 80f));
            UIKit.Skin(reset, UIStyle.Bp("btn_sell", BBtn));
            root.SetActive(false);
        }

        void OnPlus(StatKind k)
        {
            if (GameManager.I.UpgradeStat(k)) { Refresh(); home.RefreshHome(); }
        }

        void OnReset()
        {
            if (GameManager.I.ResetStats()) { Refresh(); home.RefreshHome(); }
        }

        public override void Refresh()
        {
            GameManager gm = GameManager.I;
            PlayerProgress p = gm.Progress;
            GameConfig c = gm.Config;
            if (portrait != null && portrait.GetComponent<PortraitSync>() == null) PortraitSync.TryPainted(portrait);
            pointsText.text = "Stat Points: " + p.statPoints;
            levelText.text = "Lv " + p.level + " / " + PlayerProgress.LevelCap;
            goldText.text = UIKit.Gold(p.gold);
            values[0].text = p.MaxHP(c, gm.Items).ToString();
            values[1].text = p.Atk(c, gm.Items).ToString();
            values[2].text = p.Def(c, gm.Items).ToString();
            values[3].text = p.MaxMana(c, gm.Items).ToString();
            int np = p.NextPointLevel;      // giá trị điểm kế tiếp = theo cấp nhận được điểm đó
            float[] pp = { Balance.HpPerPoint(c, np), Balance.AtkPerPoint(c, np), Balance.DefPerPoint(c, np), Balance.ManaPerPoint(c, np) };
            int nextTierLv = Balance.PointTier(np) >= 5 ? 0 : (Balance.PointTier(np) + 1) * 10 + 1;      // điểm cộng theo thứ tự nhận: điểm từ cấp này trở đi có giá trị cao hơn
            for (int i = 0; i < 4; i++)
                perPoint[i].text = "+" + pp[i].ToString("0.#") + " per point";
            if (nextTierLv > 0) pointsText.text += "   (Lv " + nextTierLv + "+ points give more)";
            for (int i = 0; i < 4; i++) plus[i].interactable = p.statPoints > 0;
            reset.interactable = p.PointsSpent > 0 && p.gold >= c.resetStatsCost;
            UIKit.SetButtonLabel(reset, "Reset Stats  (" + c.resetStatsCost + " Gold)");

            BuildStatStrip(statsHolder, new[] { "HP " + values[0].text, "ATK " + values[1].text, "DEF " + values[2].text, "Mana " + values[3].text,
                "Gain x" + p.ManaGainMult(c, gm.Items).ToString("0.00") });
        }
    }
}
