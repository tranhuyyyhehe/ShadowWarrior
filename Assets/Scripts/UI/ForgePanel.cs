using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>
    /// Lò rèn: chọn 1 món trong Backpack rồi bấm Forge. Hiện cấp hiện tại -> cấp kế, chỉ số trước / sau, tỉ lệ thành công,
    /// hậu quả khi thất bại, giá Gold. Mỗi lần rèn: búa giáng (rung + tia lửa), rồi hiện kết quả màu xanh / đỏ.
    /// </summary>
    public class ForgePanel : HomePanel
    {
        readonly Action onChanged;
        string itemId = "";
        RectTransform content;
        Text result;
        Image anvilGlow;
        bool busy;
        MonoBehaviour runner;

        public ForgePanel(Transform canvasRoot, HomeScreen homeScreen, Action changed)
        {
            home = homeScreen;
            onChanged = changed;
            runner = homeScreen;
            root = UIKit.Overlay(canvasRoot, "ForgePanel", new Vector2(1200f, 860f), out box);
            UIKit.LabelAt(box, "Forge", 60, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(40f, -16f), new Vector2(600f, 80f));
            UIKit.CloseButton(box, Hide, new Vector2(-20f, -18f));
            content = UIKit.NewRect("Content", box);
            UIKit.Place(content, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(1140f, 740f));
            root.SetActive(false);
        }

        public void Open(string id) { itemId = id; busy = false; root.transform.SetAsLastSibling(); Show(); }

        public override void Refresh()
        {
            UIKit.Clear(content);
            GameManager gm = GameManager.I;
            PlayerProgress p = gm.Progress;
            ItemData it = gm.Items.Find(itemId);
            if (it == null || !p.Owns(it.id)) { UIKit.LabelAt(content, "Select an item in the Backpack first.", 32, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 60f)); return; }
            int lv = p.ForgeLevel(it.id);
            bool max = lv >= Forge.MaxLevel;

            // ---- đe rèn: quầng sáng theo cấp + icon món
            anvilGlow = UIKit.Panel(content, "Glow", Forge.LevelColor(lv), false);
            anvilGlow.sprite = UIStyle.Glow; anvilGlow.raycastTarget = false;
            UIKit.Place(anvilGlow.rectTransform, new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(360f, 360f));
            anvilGlow.color = new Color(anvilGlow.color.r, anvilGlow.color.g, anvilGlow.color.b, lv == 0 ? 0.15f : 0.25f + 0.05f * lv);
            Image icon = UIKit.Panel(content, "Icon", Color.white, false);
            icon.sprite = it.icon != null ? it.icon : Icons.Get(it.id); icon.preserveAspect = true; icon.raycastTarget = false;
            UIKit.Place(icon.rectTransform, new Vector2(0f, 1f), new Vector2(80f, -70f), new Vector2(240f, 240f));
            Text lvText = UIKit.LabelAt(content, lv > 0 ? "+" + lv : "+0", 64, TextAnchor.MiddleCenter, Forge.LevelColor(lv), new Vector2(0f, 1f), new Vector2(20f, -310f), new Vector2(360f, 80f));
            lvText.fontStyle = FontStyle.Bold;
            lvText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
            // thanh cấp: 10 ô
            for (int i = 0; i < Forge.MaxLevel; i++)
            {
                Image pip = UIKit.Panel(content, "Pip", i < lv ? Forge.LevelColor(i + 1) : new Color(0.2f, 0.18f, 0.18f, 1f), false);
                pip.raycastTarget = false;
                UIKit.Place(pip.rectTransform, new Vector2(0f, 1f), new Vector2(40f + i * 32f, -396f), new Vector2(26f, 14f));
            }

            // ---- thông tin bên phải
            float x = 420f;
            UIKit.LabelAt(content, it.displayName + (lv > 0 ? "  +" + lv : ""), 40, TextAnchor.MiddleLeft, Color.Lerp(Forge.LevelColor(lv), Color.white, 0.4f), new Vector2(0f, 1f), new Vector2(x, -14f), new Vector2(700f, 54f)).fontStyle = FontStyle.Bold;
            UIKit.LabelAt(content, it.rarity + " " + ItemCatalog.SlotNames[(int)it.slot], 24, TextAnchor.MiddleLeft, Palette.Disabled, new Vector2(0f, 1f), new Vector2(x, -64f), new Vector2(700f, 30f));
            UIKit.LabelAt(content, "Now", 26, TextAnchor.MiddleLeft, Palette.Disabled, new Vector2(0f, 1f), new Vector2(x, -118f), new Vector2(120f, 36f));
            UIKit.LabelAt(content, Forge.StatsText(it, lv), 32, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 1f), new Vector2(x + 120f, -118f), new Vector2(580f, 36f)).fontStyle = FontStyle.Bold;
            if (!max)
            {
                UIKit.LabelAt(content, "Next", 26, TextAnchor.MiddleLeft, Palette.Disabled, new Vector2(0f, 1f), new Vector2(x, -162f), new Vector2(120f, 36f));
                UIKit.LabelAt(content, Forge.StatsText(it, lv + 1) + "   (+" + Mathf.RoundToInt(Forge.PerLevel * 100f) + "%)", 32, TextAnchor.MiddleLeft, new Color32(0xB8, 0xF0, 0xB0, 0xFF), new Vector2(0f, 1f), new Vector2(x + 120f, -162f), new Vector2(580f, 36f)).fontStyle = FontStyle.Bold;
                float ch = Forge.SuccessChance(lv), dr = Forge.DropChance(lv);
                Color cc = ch >= 0.8f ? new Color(0.6f, 1f, 0.6f, 1f) : (ch >= 0.5f ? Palette.Gold : new Color(1f, 0.5f, 0.4f, 1f));
                UIKit.LabelAt(content, "Success " + Mathf.RoundToInt(ch * 100f) + "%", 36, TextAnchor.MiddleLeft, cc, new Vector2(0f, 1f), new Vector2(x, -222f), new Vector2(330f, 44f)).fontStyle = FontStyle.Bold;
                string fail = dr <= 0f ? "On fail: nothing lost but Gold" : (dr >= 1f ? "On fail: drop to +" + (lv - 1) : "On fail: " + Mathf.RoundToInt(dr * 100f) + "% drop to +" + (lv - 1));
                UIKit.LabelAt(content, fail, 24, TextAnchor.MiddleLeft, dr > 0f ? new Color(1f, 0.6f, 0.5f, 1f) : Palette.Disabled, new Vector2(0f, 1f), new Vector2(x + 330f, -222f), new Vector2(400f, 44f));
                int cost = Forge.Cost(it, lv);
                UIKit.LabelAt(content, "Cost  " + cost + " Gold      You have  " + p.gold, 28, TextAnchor.MiddleLeft, p.gold >= cost ? Palette.Gold : Palette.Red, new Vector2(0f, 1f), new Vector2(x, -280f), new Vector2(700f, 40f));
                Button fb = UIKit.ButtonAt(content, "Forge", OnForge, new Vector2(0f, 1f), new Vector2(x, -340f), new Vector2(330f, 92f), 44);
                fb.interactable = p.gold >= cost && !busy && !gm.Training;
                fb.GetComponent<Image>().color = new Color(1f, 0.75f, 0.4f, 1f);
            }
            else UIKit.LabelAt(content, "Maximum level reached", 36, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(x, -230f), new Vector2(700f, 50f));

            // ---- bảng tỉ lệ theo cấp (ghi chú)
            Image tbl = UIKit.Panel(content, "Table", new Color(0f, 0f, 0f, 0.35f), false);
            tbl.raycastTarget = false;
            UIKit.Place(tbl.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(1100f, 212f));
            UIKit.LabelAt(tbl.transform, "Each level: +" + Mathf.RoundToInt(Forge.PerLevel * 100f) + "% of the item's base ATK / DEF / HP.  Selling refunds 30% of the Gold spent on forging.", 21, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(16f, -6f), new Vector2(1070f, 30f));
            for (int i = 0; i < Forge.MaxLevel; i++)
            {
                float cx = 16f + i * 108f;
                Color lc = Forge.LevelColor(i + 1);
                // cột của lần rèn kế tiếp được tô sáng để người chơi thấy ngay mình đang ở đâu
                if (i == lv)
                {
                    Image hl = UIKit.Panel(tbl.transform, "Next", new Color(1f, 0.8f, 0.35f, 0.16f), false);
                    hl.raycastTarget = false;
                    UIKit.Place(hl.rectTransform, new Vector2(0f, 1f), new Vector2(cx, -40f), new Vector2(100f, 166f));
                    UIKit.SetBorder(hl, new Color(1f, 0.8f, 0.35f, 0.8f));
                }
                Text head = UIKit.LabelAt(tbl.transform, "+" + (i + 1), 28, TextAnchor.MiddleCenter, i < lv ? new Color(lc.r, lc.g, lc.b, 0.45f) : lc, new Vector2(0f, 1f), new Vector2(cx, -44f), new Vector2(100f, 36f));
                head.fontStyle = FontStyle.Bold;
                UIKit.LabelAt(tbl.transform, Mathf.RoundToInt(Forge.SuccessChance(i) * 100f) + "%", 26, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0f, 1f), new Vector2(cx, -84f), new Vector2(100f, 32f));
                float dr = Forge.DropChance(i);
                UIKit.LabelAt(tbl.transform, dr <= 0f ? "safe" : (dr >= 1f ? "-1 lv" : Mathf.RoundToInt(dr * 100f) + "% -1"), 22, TextAnchor.MiddleCenter, dr > 0f ? new Color(1f, 0.6f, 0.5f, 1f) : new Color(0.6f, 1f, 0.6f, 1f), new Vector2(0f, 1f), new Vector2(cx, -120f), new Vector2(100f, 30f));
                int c = Forge.Cost(it, i);
                UIKit.LabelAt(tbl.transform, c >= 10000 ? (c / 1000f).ToString("0.#") + "k" : c.ToString(), 22, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0f, 1f), new Vector2(cx, -156f), new Vector2(100f, 30f));
            }
            UIKit.LabelAt(tbl.transform, "level  ·  success  ·  on fail  ·  Gold cost", 18, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(1070f, 22f));            result = UIKit.LabelAt(content, "", 54, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 1f), new Vector2(20f, -440f), new Vector2(1100f, 70f));
            result.fontStyle = FontStyle.Bold;
            result.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
        }

        void OnForge()
        {
            if (busy) return;
            runner.StartCoroutine(DoForge());
        }

        IEnumerator DoForge()
        {
            busy = true;
            GameManager gm = GameManager.I;
            ItemData it = gm.Items.Find(itemId);
            int before = gm.Progress.ForgeLevel(itemId);
            // búa giáng 3 nhát: tiếng kim loại + loé sáng quầng
            for (int k = 0; k < 3; k++)
            {
                Sfx.Play("block", 0.9f, 0.85f + 0.1f * k);
                if (anvilGlow != null) anvilGlow.color = new Color(1f, 0.85f, 0.45f, 0.9f);
                if (box != null) box.GetComponent<RectTransform>().anchoredPosition = new Vector2(UnityEngine.Random.Range(-8f, 8f), UnityEngine.Random.Range(-6f, 6f));
                Sparks();
                yield return new WaitForSecondsRealtime(0.06f);
                if (box != null) box.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                yield return new WaitForSecondsRealtime(0.2f);
            }
            ForgeResult r = gm.ForgeItem(it);
            int after = gm.Progress.ForgeLevel(itemId);
            busy = false;      // phải tắt trước Refresh: Refresh dựng lại nút Forge theo cờ busy
            Refresh();
            switch (r)
            {
                case ForgeResult.Success:
                    result.text = "SUCCESS!  +" + after; result.color = new Color(0.55f, 1f, 0.55f, 1f);
                    Sfx.Play("perfect", 1f); Sfx.Play("ui_levelup", 0.7f);
                    Sparks(); Sparks();
                    break;
                case ForgeResult.FailDrop:
                    result.text = "FAILED  -  dropped to +" + after; result.color = new Color(1f, 0.35f, 0.3f, 1f);
                    Sfx.Play("hit_heavy", 0.9f, 0.7f);
                    break;
                case ForgeResult.Fail:
                    result.text = "FAILED  -  still +" + before; result.color = new Color(1f, 0.65f, 0.4f, 1f);
                    Sfx.Play("ui_error", 0.8f);
                    break;
                case ForgeResult.NoGold: result.text = "Not enough Gold"; result.color = Palette.Red; Sfx.Play("ui_error", 0.8f); break;
                default: result.text = "Maximum level"; result.color = Palette.Gold; break;
            }
            if (result != null) result.gameObject.AddComponent<PopScale>().Play(1.3f);
            if (onChanged != null) onChanged();
            home.RefreshHome();
        }

        /// <summary>Tia lửa bắn ra từ đe (UI): các vạch nhỏ màu cam bay toả rồi tắt.</summary>
        void Sparks()
        {
            if (content == null) return;
            for (int i = 0; i < 14; i++)
            {
                Image s = UIKit.Panel(content, "Spark", new Color(1f, UnityEngine.Random.Range(0.55f, 0.9f), 0.3f, 1f), false);
                s.raycastTarget = false;
                UIKit.Place(s.rectTransform, new Vector2(0f, 1f), new Vector2(190f, -190f), new Vector2(UnityEngine.Random.Range(14f, 28f), 4f));
                s.gameObject.AddComponent<UiSpark>().Init(UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(380f, 820f));
            }
        }
    }

    /// <summary>Tia lửa UI: bay theo hướng, rơi nhẹ, mờ dần (thời gian thật, chạy cả khi game tạm dừng).</summary>
    public class UiSpark : MonoBehaviour
    {
        Vector2 vel;
        float age;
        RectTransform rt;
        Image img;

        public void Init(float angleDeg, float speed)
        {
            rt = (RectTransform)transform;
            img = GetComponent<Image>();
            float a = angleDeg * Mathf.Deg2Rad;
            vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed;
            rt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            age += dt;
            vel.y -= 900f * dt;
            rt.anchoredPosition += vel * dt;
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
            Color c = img.color; c.a = Mathf.Clamp01(1f - age / 0.5f); img.color = c;
            if (age > 0.5f) Destroy(gameObject);
        }
    }
}
