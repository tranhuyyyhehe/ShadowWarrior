using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Bảng Training Mode trong màn chơi: tạo quái/hình nộm/boss, bật tắt bất tử – Mana vô hạn – không hồi chiêu, đo sát thương, mở Balo.</summary>
    public class TrainingPanel : MonoBehaviour
    {
        PlayerController player;
        WaveManager waves;
        GameManager gm;
        BackpackPanel backpack;
        SpellTreePanel tree;
        GameObject panel;
        Button showBtn;
        Text levelText, meterText, eliteLabel, godLabel, manaLabel, cdLabel;
        int enemyLevel = 1;
        bool elite;
        bool paused;
        float meterTick;

        public void Setup(Transform canvasRoot, PlayerController p, WaveManager w)
        {
            player = p; waves = w; gm = GameManager.I;
            DamageMeter.Enabled = true;
            DamageMeter.Reset();
            player.Invincible = true;
            player.InfiniteMana = true;
            player.NoSpellCooldown = false;

            // Dải ngang 920x300 ở giữa phía trên (dưới HUD): không che nhân vật / quái đứng hai bên dưới sân.
            // Chữ to hơn (nút 20 -> 24, đồng hồ sát thương 17 -> 21) cho dễ đọc khi đang đánh.
            const float W = 920f, L = 30f, RowH = 46f, Gap = 8f;      // lề trong rộng hơn: góc khung trang trí không đè lên chữ
            const int Fs = 24;
            Image bg = UIKit.Panel(canvasRoot, "TrainingPanel", new Color(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b, 0.86f), true);
            UIKit.Place(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(W, 300f));
            panel = bg.gameObject;
            Transform b = bg.transform;
            float y0 = -16f, y1 = -66f, y2 = -122f, y3 = -178f, y4 = -234f;
            if (!UIKit.TitleImage(b, "training", new Vector2(L - 10f, y0 + 14f), 62f))
                UIKit.LabelAt(b, "Training Mode", 30, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(L, y0), new Vector2(280f, 40f));
            UIKit.LabelAt(b, "Tab: hide / show", 20, TextAnchor.MiddleRight, new Color(Palette.Text.r, Palette.Text.g, Palette.Text.b, 0.6f), new Vector2(1f, 1f), new Vector2(-L, y0), new Vector2(260f, 40f));

            // hàng 1: cấp quái, Elite, Boss, dọn quái
            UIKit.LabelAt(b, "Enemy level", Fs, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(L, y1), new Vector2(140f, RowH));
            UIKit.ButtonAt(b, "-", () => { enemyLevel = Mathf.Max(1, enemyLevel - 1); UpdateTexts(); }, new Vector2(0f, 1f), new Vector2(168f, y1), new Vector2(48f, RowH), 30);
            levelText = UIKit.LabelAt(b, "1", 28, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0f, 1f), new Vector2(218f, y1), new Vector2(56f, RowH));
            UIKit.ButtonAt(b, "+", () => { enemyLevel = Mathf.Min(50, enemyLevel + 1); UpdateTexts(); }, new Vector2(0f, 1f), new Vector2(276f, y1), new Vector2(48f, RowH), 30);
            Button eb = UIKit.ButtonAt(b, "", () => { elite = !elite; UpdateTexts(); }, new Vector2(0f, 1f), new Vector2(340f, y1), new Vector2(170f, RowH), Fs);
            eliteLabel = eb.GetComponentInChildren<Text>();
            UIKit.ButtonAt(b, "Boss", SpawnBoss, new Vector2(0f, 1f), new Vector2(518f, y1), new Vector2(160f, RowH), Fs);
            UIKit.ButtonAt(b, "Clear", () => waves.ClearTraining(), new Vector2(1f, 1f), new Vector2(-L, y1), new Vector2(200f, RowH), Fs);

            // hàng 2: gọi quái
            string[] names = { "Dummy", "Warrior", "Archer", "Rusher", "Shield", "Caster" };
            EnemyType[] types = { EnemyType.Melee, EnemyType.Melee, EnemyType.Archer, EnemyType.Rusher, EnemyType.Shield, EnemyType.Caster };
            float bw = (W - 2f * L - 5f * Gap) / 6f;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                UIKit.ButtonAt(b, names[i], () => Spawn(types[k], k == 0), new Vector2(0f, 1f), new Vector2(L + i * (bw + Gap), y2), new Vector2(bw, RowH), Fs);
            }

            // hàng 3: bật / tắt
            float tw = (W - 2f * L - 2f * Gap) / 3f;
            Button gb = UIKit.ButtonAt(b, "", () => { player.Invincible = !player.Invincible; UpdateTexts(); }, new Vector2(0f, 1f), new Vector2(L, y3), new Vector2(tw, RowH), Fs);
            godLabel = UIKit.Fit(gb.GetComponentInChildren<Text>(), 18);
            Button mb = UIKit.ButtonAt(b, "", () => { player.InfiniteMana = !player.InfiniteMana; UpdateTexts(); }, new Vector2(0f, 1f), new Vector2(L + tw + Gap, y3), new Vector2(tw, RowH), Fs);
            manaLabel = UIKit.Fit(mb.GetComponentInChildren<Text>(), 18);
            Button cb = UIKit.ButtonAt(b, "", () => { player.NoSpellCooldown = !player.NoSpellCooldown; if (player.NoSpellCooldown) { var sc = FindFirstObjectByType<SpellController>(); if (sc != null) sc.ResetCooldowns(); } UpdateTexts(); }      /* bản 3.19i: bật là hồi ngay các phép đang chờ */, new Vector2(0f, 1f), new Vector2(L + 2f * (tw + Gap), y3), new Vector2(tw, RowH), Fs);
            cdLabel = UIKit.Fit(cb.GetComponentInChildren<Text>(), 18);

            // hàng 4: đồng hồ sát thương + Reset, rồi Balo / Cây phép / Home
            Image mbg = UIKit.Panel(b, "MeterBack", new Color(0f, 0f, 0f, 0.42f), false);
            mbg.raycastTarget = false;
            UIKit.Place(mbg.rectTransform, new Vector2(0f, 1f), new Vector2(L, y4), new Vector2(352f, 54f));
            meterText = UIKit.LabelAt(b, "", 21, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(L + 10f, y4), new Vector2(262f, 54f));
            UIKit.ButtonAt(b, "Reset", () => DamageMeter.Reset(), new Vector2(0f, 1f), new Vector2(L + 274f, y4 - 6f), new Vector2(72f, 42f), 20);
            UIKit.ButtonAt(b, "Backpack", () => OpenPanel(backpack), new Vector2(1f, 1f), new Vector2(-L - 2f * 166f, y4), new Vector2(158f, 50f), Fs);
            UIKit.ButtonAt(b, "Spell Tree", () => OpenPanel(tree), new Vector2(1f, 1f), new Vector2(-L - 166f, y4), new Vector2(158f, 50f), Fs);
            UIKit.ButtonAt(b, "Home", () => gm.GoHome(), new Vector2(1f, 1f), new Vector2(-L, y4), new Vector2(158f, 50f), Fs);
            backpack = new BackpackPanel(canvasRoot, null, () => player.RefreshLoadout());
            tree = new SpellTreePanel(canvasRoot, null, null);
            UpdateTexts();
        }

        void OpenPanel(HomePanel hp) { if (hp != null) hp.Show(); }

        void UpdateTexts()
        {
            levelText.text = enemyLevel.ToString();
            eliteLabel.text = "Elite: " + (elite ? "On" : "Off");
            godLabel.text = "Invincible: " + (player.Invincible ? "On" : "Off");
            manaLabel.text = "Infinite Mana: " + (player.InfiniteMana ? "On" : "Off");
            cdLabel.text = "No spell cooldown: " + (player.NoSpellCooldown ? "On" : "Off");
        }

        LevelData Lv() { return gm.Levels.Get(enemyLevel); }

        void Spawn(EnemyType t, bool dummy) { waves.SpawnTraining(t, elite, dummy, Lv()); }

        void SpawnBoss()
        {
            int chapter = LevelDatabase.ChapterOf(enemyLevel);
            LevelData bossLevel = gm.Levels.Get(chapter * 10);
            waves.ClearTraining();
            waves.SpawnTraining(EnemyType.Boss, false, false, bossLevel);
        }

        public bool AnyPanelOpen { get { return (backpack != null && backpack.IsOpen) || (tree != null && tree.IsOpen); } }

        public void CloseTopPanel()
        {
            if (backpack != null && backpack.IsOpen) backpack.Hide();
            else if (tree != null && tree.IsOpen) tree.Hide();
        }

        void Update()
        {
            if (player == null) return;
            if (Input.GetKeyDown(KeyCode.Tab)) panel.SetActive(!panel.activeSelf);
            // Mở Balo / Cây phép thì tạm dừng trận
            bool open = AnyPanelOpen;
            if (open != paused)
            {
                paused = open;
                Time.timeScale = open ? 0f : GameSettings.Pace;
            }
            meterTick -= Time.unscaledDeltaTime;
            if (panel.activeSelf && meterTick <= 0f)
            {
                meterTick = 0.2f;   // đổi chữ 5 lần/giây là đủ, đỡ tạo rác chuỗi mỗi khung hình
                meterText.text = "Last <color=#FFD27A>" + DamageMeter.Last + "</color>   Hits " + DamageMeter.Hits + "\nTotal <color=#FFD27A>" + DamageMeter.Total + "</color>   DPS <color=#FF9A6A>" + DamageMeter.Dps.ToString("0.0") + "</color>";
            }
        }

        void OnDestroy() { DamageMeter.Enabled = false; Time.timeScale = 1f; }
    }
}
