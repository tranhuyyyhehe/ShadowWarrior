using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>HUD đấu 1v1: thanh máu đối thủ (bên phải, chạy ngược), đồng hồ hiệp, ô hiệp thắng, banner ROUND/FIGHT/K.O., chớp màn hình, tên đòn.</summary>
    public class DuelHud : MonoBehaviour
    {
        public const float BarW = 520f, BarH = 40f, EnemyBarX = 176f, MedalSize = 196f;   // đối xứng avatar người chơi (196 px, thanh máu bắt đầu từ 176)
        GameObject medal;
        Image medalImg;
        public static readonly Color HpColor = new Color(0.95f, 0.2f, 0.16f, 1f);
        Text enemyNums;
        int lastCur = -1, lastMax = -1;

        RectTransform enemyFill;
        TrailBar enemyBar;
        Text enemyName, timerText, bannerText, toastText;
        Image flashImg;
        PopScale bannerPop, timerPop;
        Image[] playerPips = new Image[0], enemyPips = new Image[0];
        RectTransform pipRoot;
        float bannerUntil, toastUntil, flashA;
        int lastTimer = -1;
        EnemyController enemy;
        float playerBarRight;

        public void Build(Transform root, float playerBarX)
        {
            playerBarRight = playerBarX + BarW;

            // Thanh máu đối thủ: dựng như thanh của Player rồi lật gương sang phải
            RectTransform trail;
            Text lbl;
            enemyFill = HudBars.Build(root, "EnemyHpBar", Vector2.zero, new Vector2(BarW, BarH), HpColor, true, out trail, out lbl);
            RectTransform frame = (RectTransform)lbl.transform.parent;
            frame.anchorMin = frame.anchorMax = new Vector2(1f, 1f);
            frame.pivot = new Vector2(0f, 1f);
            frame.anchoredPosition = new Vector2(-EnemyBarX, -36f);
            frame.localScale = new Vector3(-1f, 1f, 1f);
            lbl.text = "";
            lbl.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            lbl.alignment = TextAnchor.MiddleLeft;       // sau khi lật gương: số nằm phía trong, sát tâm màn hình
            enemyNums = lbl;
            enemyBar = frame.gameObject.AddComponent<TrailBar>();
            enemyBar.main = enemyFill;
            enemyBar.trail = trail;
            enemyBar.Set(1f);

            // huy hiệu chân dung đối thủ ở góc phải (đối xứng avatar người chơi bên trái)
            medal = EnemyPortraits.Medallion(root, new Vector2(1f, 1f), new Vector2(-4f, -4f), MedalSize, out medalImg);
            enemyName = UIKit.LabelAt(root, "", 30, TextAnchor.MiddleRight, Palette.Text, new Vector2(1f, 1f), new Vector2(-EnemyBarX - 30f, -84f), new Vector2(440f, 34f));      // lùi khỏi vòng huy hiệu (tên dài từng chui dưới vòng)
            enemyName.fontStyle = FontStyle.Bold;
            UIKit.Fit(enemyName, 20, 30);
            AddOutline(enemyName);

            // Đồng hồ giữa
            Image pill = UIKit.Panel(root, "TimerPill", new Color(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b, 0.9f), true);
            pill.raycastTarget = false;
            UIKit.Place(pill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(150f, 96f));
            timerText = UIKit.Label(pill.transform, "2:30", 60, TextAnchor.MiddleCenter, Palette.Text);
            UIKit.Stretch(timerText.rectTransform);
            timerText.fontStyle = FontStyle.Bold;
            timerPop = timerText.gameObject.AddComponent<PopScale>();

            pipRoot = UIKit.NewRect("RoundPips", root);
            UIKit.Stretch(pipRoot);

            // Banner giữa màn hình
            bannerText = UIKit.LabelAt(root, "", 120, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1600f, 180f));
            bannerText.fontStyle = FontStyle.Bold;
            AddOutline(bannerText, 4f);
            bannerPop = bannerText.gameObject.AddComponent<PopScale>();
            bannerPop.duration = 0.3f;
            bannerText.enabled = false;

            toastText = UIKit.LabelAt(root, "", 30, TextAnchor.MiddleCenter, new Color(0.75f, 0.95f, 1f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(1500f, 44f));
            AddOutline(toastText);
            toastText.enabled = false;

            flashImg = UIKit.Panel(root, "KoFlash", new Color(1f, 1f, 1f, 0f), false);
            flashImg.raycastTarget = false;
            UIKit.Stretch(flashImg.rectTransform);
        }

        static void AddOutline(Text t, float d = 2f)
        {
            var ol = t.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.95f);
            ol.effectDistance = new Vector2(d, -d);
        }

        Text comboText;
        PopScale comboPop;
        int combo;
        float lastHit;

        public void Track(EnemyController e)
        {
            if (enemy != null) enemy.Damaged -= OnEnemyDamaged;
            enemy = e;
            if (enemy != null) enemy.Damaged += OnEnemyDamaged;
            if (comboText == null && bannerText != null)
            {
                comboText = UIKit.LabelAt(bannerText.transform.parent, "", 64, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 0.5f), new Vector2(60f, 160f), new Vector2(520f, 90f));
                comboText.fontStyle = FontStyle.BoldAndItalic;
                AddOutline(comboText, 3f);
                comboPop = comboText.gameObject.AddComponent<PopScale>();
                comboText.enabled = false;
            }
        }

        void OnDestroy() { if (enemy != null) enemy.Damaged -= OnEnemyDamaged; }

        void OnEnemyDamaged(EnemyController e)
        {
            if (comboText == null) return;
            float now = Time.unscaledTime;
            combo = now - lastHit <= 1.15f ? combo + 1 : 1;
            lastHit = now;
            if (combo >= 2)
            {
                comboText.text = combo + " HITS";
                comboText.color = combo >= 5 ? new Color(1f, 0.55f, 0.25f, 1f) : Palette.Gold;
                comboText.enabled = true;
                comboPop.Play(1.35f);
            }
        }

        public void SetOpponent(string name, bool boss, Color? eliteTint)
        {
            Color c = boss ? new Color32(0xFF, 0x7A, 0x5A, 0xFF) : (eliteTint.HasValue ? Color.Lerp(Palette.Text, new Color(eliteTint.Value.r, eliteTint.Value.g, eliteTint.Value.b, 1f), 0.7f) : Palette.Text);
            enemyName.text = (boss ? "BOSS  " : "") + name;
            enemyName.color = c;
        }

        /// <summary>Gán chân dung vẽ tay vào huy hiệu góc phải (null = ẩn huy hiệu, thanh máu giữ nguyên chỗ).</summary>
        public void SetPortrait(Sprite sp, Color ring)
        {
            if (medal == null) return;
            medal.SetActive(sp != null);
            if (sp == null || medalImg == null) return;
            EnemyPortraits.FitBust(medalImg, sp, MedalSize * EnemyPortraits.HoleD);
            // chân dung vẽ quay mặt sang phải; huy hiệu nằm góc phải nên lật gương cho đối thủ nhìn vào giữa màn (về phía người chơi)
            RectTransform mr = medalImg.rectTransform;
            mr.localScale = new Vector3(-1f, 1f, 1f);
            mr.anchoredPosition = new Vector2(-mr.anchoredPosition.x, mr.anchoredPosition.y);
            medalImg.color = Color.Lerp(ring, Color.white, 0.35f);   // bóng đen, viền sáng

            // nền đĩa sáng màu đối thủ (giống avatar người chơi: bóng đen trên nền hoàng hôn)
            Transform d = medal.transform.Find("Hole/Disc");
            // nền hoàng hôn cam như avatar người chơi, pha một chút màu đối thủ để boss / mini-boss vẫn phân biệt được
            Color sunset = Color.Lerp(new Color(0.93f, 0.42f, 0.2f, 1f), new Color(ring.r, ring.g, ring.b, 1f), 0.35f);
            if (d != null) d.GetComponent<Image>().color = sunset;
            // nền trời vẽ tay: ám nhẹ màu đối thủ để vẫn phân biệt boss / mini-boss
            Transform sk = medal.transform.Find("Hole/Mask/Sky");
            if (sk != null) sk.GetComponent<Image>().color = Color.Lerp(Color.white, new Color(ring.r, ring.g, ring.b, 1f), 0.3f);
        }

        /// <summary>Màn "VS" đầu trận: chân dung nhân vật trái, đối thủ phải, chữ VS bật ở giữa (~1.8 giây).</summary>
        public void ShowVersus(Sprite foe, string foeName, Color foeColor, string sub)
        {
            if (bannerText == null) return;
            VersusIntro.Play(bannerText.transform.parent, foe, foeName, foeColor, sub);
        }

        public void SetRounds(int pWins, int eWins, int toWin)
        {
            if (playerPips.Length != toWin)
            {
                UIKit.Clear(pipRoot);
                playerPips = new Image[toWin];
                enemyPips = new Image[toWin];
                for (int i = 0; i < toWin; i++)
                {
                    playerPips[i] = Pip(new Vector2(0f, 1f), new Vector2(playerBarRight - 22f - i * 40f, -112f));
                    enemyPips[i] = Pip(new Vector2(1f, 1f), new Vector2(-EnemyBarX - BarW + 22f + i * 40f, -112f));
                }
            }
            for (int i = 0; i < toWin; i++)
            {
                playerPips[i].color = i < pWins ? Palette.Gold : new Color(0.12f, 0.1f, 0.12f, 0.9f);
                enemyPips[i].color = i < eWins ? new Color(1f, 0.35f, 0.3f, 1f) : new Color(0.12f, 0.1f, 0.12f, 0.9f);
            }
        }

        Image Pip(Vector2 anchor, Vector2 pos)
        {
            Image back = UIKit.Panel(pipRoot, "PipBack", new Color(0.9f, 0.72f, 0.32f, 1f), false);
            back.raycastTarget = false;
            UIKit.Place(back.rectTransform, anchor, pos, new Vector2(26f, 26f));
            back.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            back.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image fill = UIKit.Panel(back.transform, "Pip", Color.black, false);
            fill.raycastTarget = false;
            UIKit.Stretch(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(4f, 4f);
            fill.rectTransform.offsetMax = new Vector2(-4f, -4f);
            return fill;
        }

        public void SetTimer(int seconds)
        {
            if (seconds == lastTimer) return;
            lastTimer = seconds;
            // hiệp dài (2 phút 30): hiện phút:giây, 10 giây cuối hiện số to cho dễ đếm
            timerText.text = seconds >= 60 ? (seconds / 60) + ":" + (seconds % 60).ToString("00") : seconds.ToString();
            timerText.fontSize = seconds >= 60 ? 44 : 60;
            bool low = seconds <= 10;
            timerText.color = low ? new Color(1f, 0.4f, 0.3f, 1f) : Palette.Text;
            if (low && seconds > 0) timerPop.Play(1.25f);
        }

        public void Banner(string text, Color c, float seconds)
        {
            bannerText.text = text;
            bannerText.color = c;
            bannerText.enabled = true;
            bannerPop.Play(1.8f);
            bannerUntil = Time.unscaledTime + seconds;
        }

        Text hintText;
        float hintUntil;

        /// <summary>Dòng gợi ý dài (skill Elite) ở trên, dưới đồng hồ — không che nhân vật.</summary>
        public void Hint(string text, float seconds)
        {
            if (hintText == null)
            {
                hintText = UIKit.LabelAt(bannerText.transform.parent, "", 28, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -182f), new Vector2(1300f, 40f));      // dưới hàng ô trạng thái
                hintText.fontStyle = FontStyle.Bold;
                AddOutline(hintText, 2f);
            }
            hintText.text = text;
            hintText.enabled = true;
            hintUntil = Time.unscaledTime + seconds;
        }

        /// <summary>Hết hiệp thì tắt dần gợi ý skill Elite.</summary>
        public void ClearHint()
        {
            if (hintText != null && hintText.enabled) hintUntil = Mathf.Min(hintUntil, Time.unscaledTime + 0.3f);
        }

        public void Toast(string text) { Toast(text, 0.8f); }

        public void Toast(string text, float seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (toastText.enabled && toastUntil - Time.unscaledTime > seconds) return;     // không đè gợi ý dài bằng tên đòn
            toastText.text = text;
            toastText.enabled = true;
            toastUntil = Time.unscaledTime + seconds;
        }

        public void Flash() { if (GameSettings.ScreenFlash) flashA = 0.75f; }

        void Update()
        {
            if (enemy != null && enemy.Health != null)
            {
                enemyBar.Set(enemy.HpRatio);
                int cur = enemy.Health.Current, max = enemy.Health.Max;
                if (cur != lastCur || max != lastMax) { lastCur = cur; lastMax = max; enemyNums.text = HudBars.Numbers(cur, max); }
            }
            if (bannerText.enabled)
            {
                float left = bannerUntil - Time.unscaledTime;
                Color c = bannerText.color;
                c.a = Mathf.Clamp01(left / 0.25f);
                bannerText.color = c;
                if (left <= 0f) bannerText.enabled = false;
            }
            if (toastText.enabled)
            {
                float left = toastUntil - Time.unscaledTime;
                Color c = toastText.color;
                c.a = Mathf.Clamp01(left / 0.3f);
                toastText.color = c;
                if (left <= 0f) toastText.enabled = false;
            }
            if (hintText != null && hintText.enabled)
            {
                float left = hintUntil - Time.unscaledTime;
                Color c = hintText.color; c.a = Mathf.Clamp01(left / 0.5f); hintText.color = c;
                if (left <= 0f) hintText.enabled = false;
            }
            if (comboText != null && comboText.enabled)
            {
                float since = Time.unscaledTime - lastHit;
                Color c = comboText.color;
                c.a = Mathf.Clamp01((1.6f - since) / 0.4f);
                comboText.color = c;
                if (since > 1.6f) { comboText.enabled = false; combo = 0; }
            }
            if (flashA > 0f)
            {
                flashA = Mathf.MoveTowards(flashA, 0f, Time.unscaledDeltaTime * 1.6f);
                flashImg.color = new Color(1f, 1f, 1f, flashA);
            }
        }
    }
}
