using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>
    /// Màn hình mở game - logo + đăng nhập (tài khoản cục bộ, Accounts) rồi thanh loading thật
    /// (nạp sẵn tiếng + ảnh hiệu ứng để giữa trận không khựng lần đầu dùng), xong mờ dần vào Home.
    /// Chỉ hiện 1 lần mỗi lần mở game (về Home từ trận đấu không hiện lại).
    /// - Đã nhớ tài khoản: "Signed in as X" + Play / Switch account / Log out.
    /// - Chưa: ô Username / Password + Log in / Create account / Play as Guest.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        static bool shownThisSession;
        public static bool IsOpen { get; private set; }

        /// <summary>HomeScreen gọi khi dựng xong. Chạy test tự động (batchmode) thì bỏ qua, trừ khi SW_TITLE=1.</summary>
        public static void ShowOnLaunch()
        {
            if (shownThisSession) return;
            shownThisSession = true;
            if (Application.isBatchMode && System.Environment.GetEnvironmentVariable("SW_TITLE") != "1") return;
            Open();
        }

        public static TitleScreen Open()
        {
            shownThisSession = true;
            var go = new GameObject("TitleScreen");
            var t = go.AddComponent<TitleScreen>();
            t.Build();
            return t;
        }

        Canvas canvas;
        CanvasGroup all, loginGroup, loadGroup;
        Transform box;
        GameObject signedPanel, formPanel;
        Text signedName, message, loadLabel, loadPct, tipText;
        InputField user, pass;
        RectTransform barFill;
        bool busy;

        static readonly string[] Tips =
        {
            "Purple mark above a boss = a high attack. Crouch under it.",
            "Red mark above a boss = a low attack. Hold S and block (right mouse).",
            "Block right as a hit lands for a Perfect block: no damage and a counter window.",
            "Mana fills when you hit, get hit or block - spells are paid for by fighting.",
            "Cast an Ice spell, then a Fire spell: Steam Burst deals +80% damage.",
            "Each stat point is worth more the higher your level when you earned it.",
            "Wear 2 or more pieces of one set to switch its bonuses on.",
            "Combine 3 gems of the same level into one gem of the next level.",
            "Bosses enrage when their health drops into a new phase.",
            "Point blank + attack toward the opponent = Throw. It cannot be blocked.",
        };

        void Build()
        {
            IsOpen = true;
            UIKit.EnsureEventSystem();
            canvas = UIKit.CreateCanvas("TitleCanvas", 60);
            Transform root = canvas.transform;
            all = canvas.gameObject.AddComponent<CanvasGroup>();

            // nền: ảnh riêng (Backgrounds/title_bg) nếu có, không thì nền Home; chuyển động nhẹ như các menu khác
            Texture2D tex = Resources.Load<Texture2D>("Backgrounds/title_bg");
            if (tex == null) tex = Resources.Load<Texture2D>("Backgrounds/home_bg");
            Image bg = UIKit.Panel(root, "TitleBg", Color.black, false);
            bg.raycastTarget = true;          // chặn bấm xuyên xuống Home phía sau
            UIKit.Stretch(bg.rectTransform);
            if (tex != null) SceneAmbience.Attach(bg.transform, Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f), AmbienceTheme.Home);
            // tối dần về phía đáy để hộp đăng nhập / thanh loading dễ đọc
            Image shade = UIKit.Panel(root, "Shade", new Color(0.03f, 0.02f, 0.05f, 0.82f), false);
            shade.sprite = UIStyle.VerticalFade; shade.raycastTarget = false;
            shade.rectTransform.anchorMin = new Vector2(0f, 0f); shade.rectTransform.anchorMax = new Vector2(1f, 0.62f);
            shade.rectTransform.offsetMin = Vector2.zero; shade.rectTransform.offsetMax = Vector2.zero;

            // logo giữa trên, quầng sáng thở
            Image glow = UIKit.Panel(root, "LogoGlow", new Color(1f, 0.25f, 0.15f, 0.38f), false);
            glow.sprite = UIStyle.Glow; glow.raycastTarget = false;
            UIKit.Place(glow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 30f), new Vector2(900f, 480f));
            glow.gameObject.AddComponent<GlowPulse>();
            if (UIKit.TitleImageAt(root, "logo", new Vector2(0.5f, 1f), new Vector2(0f, -40f), 330f))
                root.GetChild(root.childCount - 1).gameObject.AddComponent<FloatFx>();
            else
            {
                Text t = UIKit.LabelAt(root, "SHADOW WARRIOR", 110, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1400f, 160f));
                t.fontStyle = FontStyle.Bold;
            }

            BuildLogin(root);
            BuildLoading(root);

            UIKit.LabelAt(root, "v3.19  ·  Accounts are saved on this computer", 22, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.45f), new Vector2(0f, 0f), new Vector2(24f, 16f), new Vector2(900f, 30f));
            ShowLoginMode();
            StartCoroutine(FadeIn());
        }

        // ------------------------------------------------------------------ đăng nhập
        void BuildLogin(Transform root)
        {
            var holder = UIKit.NewRect("Login", root);
            UIKit.Stretch(holder);
            loginGroup = holder.gameObject.AddComponent<CanvasGroup>();

            Image b = UIKit.Panel(holder, "LoginBox", new Color(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b, 0.94f), true);
            UIKit.Place(b.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(860f, 600f));
            if (UIStyle.HasKit) UIKit.ApplyFrame(b, UIStyle.FrameLarge, null);
            box = b.transform;

            // --- đã nhớ tài khoản
            var sp = UIKit.NewRect("Signed", box); UIKit.Stretch(sp); signedPanel = sp.gameObject;
            UIKit.LabelAt(sp, "Signed in as", 32, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(700f, 44f));
            signedName = UIKit.LabelAt(sp, "", 62, TextAnchor.MiddleCenter, Palette.Gold, new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(760f, 84f));
            signedName.fontStyle = FontStyle.Bold;
            UIKit.Fit(signedName, 36, 62);
            Button play = GoldButton(sp, "Play", OnPlay, new Vector2(0f, 236f), new Vector2(460f, 112f), 54);
            ButtonFx fx = play.GetComponent<ButtonFx>(); if (fx != null) fx.breathe = true;
            UIKit.ButtonAt(sp, "Switch account", ShowForm, new Vector2(0.5f, 0f), new Vector2(-170f, 108f), new Vector2(320f, 84f), 32);
            UIKit.ButtonAt(sp, "Log out", OnLogout, new Vector2(0.5f, 0f), new Vector2(170f, 108f), new Vector2(320f, 84f), 32);

            // --- ô đăng nhập
            var fp = UIKit.NewRect("Form", box); UIKit.Stretch(fp); formPanel = fp.gameObject;
            UIKit.LabelAt(fp, "Username", 30, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(80f, -48f), new Vector2(300f, 44f));
            user = UIKit.MakeInputField(fp, "3-16 letters or digits", new Vector2(0f, 1f), new Vector2(74f, -92f), new Vector2(712f, 76f));
            user.characterLimit = 16;
            UIKit.LabelAt(fp, "Password", 30, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(80f, -178f), new Vector2(300f, 44f));
            pass = UIKit.MakeInputField(fp, "at least 4 characters", new Vector2(0f, 1f), new Vector2(74f, -222f), new Vector2(712f, 76f));
            pass.contentType = InputField.ContentType.Password;
            pass.characterLimit = 32;
            GoldButton(fp, "Log in", OnLogin, new Vector2(-185f, 132f), new Vector2(340f, 92f), 40);
            UIKit.ButtonAt(fp, "Create account", OnRegister, new Vector2(0.5f, 0f), new Vector2(185f, 132f), new Vector2(340f, 92f), 34);
            UIKit.ButtonAt(fp, "Play as Guest", OnGuest, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(420f, 76f), 30);

            message = UIKit.LabelAt(box, "", 24, TextAnchor.MiddleCenter, Palette.Disabled, new Vector2(0.5f, 1f), new Vector2(0f, -306f), new Vector2(780f, 56f));      // giữa ô nhập và hàng nút
            message.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        static Button GoldButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, Vector2 pos, Vector2 size, int font)
        {
            Button b = UIKit.ButtonAt(parent, label, onClick, new Vector2(0.5f, 0f), pos, size, font);
            UIKit.Skin(b, UIStyle.Bp("btn_equip", new Vector4(36f, 0f, 36f, 0f)));
            Text t = b.GetComponentInChildren<Text>(); if (t != null) t.color = new Color(0.12f, 0.08f, 0.04f, 1f);
            return b;
        }

        void ShowLoginMode()
        {
            bool signed = Accounts.LoggedIn;
            signedPanel.SetActive(signed);
            formPanel.SetActive(!signed);
            if (signed) { signedName.text = Accounts.Current; Say("", true); }
            else Say("New here? Create an account - it takes over your current guest progress.", true, true);
        }

        void ShowForm()
        {
            signedPanel.SetActive(false);
            formPanel.SetActive(true);
            user.text = ""; pass.text = "";
            Say(Accounts.LoggedIn ? "Log in to another account. Creating one starts from the guest save." : "", true, true);
            user.Select(); user.ActivateInputField();
        }

        void Say(string s, bool ok, bool hint = false)
        {
            message.text = s;
            message.color = hint ? Palette.Disabled : (ok ? new Color32(0xB8, 0xF0, 0xB0, 0xFF) : Palette.Red);
            if (!hint && !string.IsNullOrEmpty(s)) Sfx.Play(ok ? "ui_levelup" : "ui_error", 0.6f);
        }

        void OnPlay() { if (!busy) StartCoroutine(Enter()); }

        void OnGuest()
        {
            if (busy) return;
            if (Accounts.LoggedIn) Accounts.Logout();
            StartCoroutine(Enter());
        }

        void OnLogout()
        {
            if (busy) return;
            Accounts.Logout();
            Sfx.Play("ui_close", 0.6f);
            ShowLoginMode();
            Say("Logged out. Playing now uses the guest save.", true, true);
        }

        void OnLogin()
        {
            if (busy) return;
            string msg;
            if (!Accounts.Login(user.text, pass.text, out msg)) { Say(msg, false); return; }
            pass.text = "";
            Say(msg, true);
            StartCoroutine(Enter());
        }

        void OnRegister()
        {
            if (busy) return;
            string msg;
            if (Accounts.LoggedIn) Accounts.Logout();         // tài khoản mới luôn nhận tiến trình Khách (không sao chép tài khoản đang đăng nhập)
            if (!Accounts.Register(user.text, pass.text, out msg)) { Say(msg, false); return; }
            pass.text = "";
            Say(msg, true);
            StartCoroutine(Enter());
        }

        void Update()
        {
            if (busy || loginGroup == null || loginGroup.alpha < 0.99f) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if (signedPanel.activeSelf) OnPlay();
                else if (!string.IsNullOrEmpty(user.text)) OnLogin();
            }
            if (formPanel.activeSelf && Input.GetKeyDown(KeyCode.Tab))
            {
                if (user.isFocused) { pass.Select(); pass.ActivateInputField(); }
                else { user.Select(); user.ActivateInputField(); }
            }
        }

        // ------------------------------------------------------------------ loading
        void BuildLoading(Transform root)
        {
            var holder = UIKit.NewRect("Loading", root);
            UIKit.Stretch(holder);
            loadGroup = holder.gameObject.AddComponent<CanvasGroup>();
            loadGroup.alpha = 0f; loadGroup.blocksRaycasts = false;

            loadLabel = UIKit.LabelAt(holder, "Loading", 34, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0.5f, 0f), new Vector2(-560f, 196f), new Vector2(900f, 48f));
            loadPct = UIKit.LabelAt(holder, "0%", 34, TextAnchor.MiddleRight, Palette.Gold, new Vector2(0.5f, 0f), new Vector2(560f, 196f), new Vector2(240f, 48f));
            loadLabel.rectTransform.pivot = new Vector2(0f, 0.5f); loadPct.rectTransform.pivot = new Vector2(1f, 0.5f);
            Image back;
            barFill = UIKit.MakeBar(holder, Palette.Gold, new Vector2(0.5f, 0f), new Vector2(0f, 136f), new Vector2(1140f, 34f), out back);
            barFill.anchorMax = new Vector2(0f, 1f);
            // vệt sáng chạy dọc thanh
            Image shine = UIKit.Panel(barFill, "Shine", new Color(1f, 0.95f, 0.7f, 0.55f), false);
            shine.sprite = UIStyle.Glow; shine.raycastTarget = false;
            shine.rectTransform.anchorMin = new Vector2(1f, 0f); shine.rectTransform.anchorMax = new Vector2(1f, 1f);
            shine.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            shine.rectTransform.sizeDelta = new Vector2(60f, 30f); shine.rectTransform.anchoredPosition = Vector2.zero;
            tipText = UIKit.LabelAt(holder, "", 28, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.7f, 0.85f), new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(1400f, 44f));
            tipText.fontStyle = FontStyle.Italic;
        }

        void SetProgress(float p, string label)
        {
            p = Mathf.Clamp01(p);
            barFill.anchorMax = new Vector2(p, 1f);
            loadPct.text = Mathf.RoundToInt(p * 100f) + "%";
            if (label != null) loadLabel.text = label;
        }

        IEnumerator Enter()
        {
            busy = true;
            Sfx.Play("gong", 0.45f, 1.1f);
            // hộp đăng nhập mờ đi, thanh loading hiện lên
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
            {
                loginGroup.alpha = 1f - t; loadGroup.alpha = t;
                yield return null;
            }
            loginGroup.alpha = 0f; loginGroup.blocksRaycasts = false; loadGroup.alpha = 1f;

            // các bước nạp: tiến độ thật (theo số mục đã nạp), thanh hiển thị đuổi theo mượt + tối thiểu ~1.6s để kịp đọc mẹo
            var work = Load();
            float shown = 0f, target = 0f, start = Time.realtimeSinceStartup, nextTip = 0f;
            int tip = Random.Range(0, Tips.Length);
            string label = "Loading";
            bool done = false;
            while (!done || shown < 0.999f)
            {
                if (!done)
                {
                    float frameStart = Time.realtimeSinceStartup;
                    // làm việc tối đa ~8 ms mỗi khung hình để thanh và mẹo vẫn chạy mượt
                    while (Time.realtimeSinceStartup - frameStart < 0.008f)
                    {
                        if (!work.MoveNext()) { done = true; break; }
                        Step s = work.Current;
                        target = s.progress;
                        if (s.label != null) label = s.label;
                    }
                }
                if (done) target = 1f;
                float minT = Mathf.Clamp01((Time.realtimeSinceStartup - start) / 1.6f);
                float cap = Mathf.Min(done ? 1f : target, 0.12f + 0.88f * minT);      // không nhanh hơn ~1.6s, không vượt tiến độ thật
                shown = Mathf.MoveTowards(shown, cap, Time.unscaledDeltaTime * 1.5f);
                SetProgress(shown, done && shown > 0.98f ? "Ready" : label);
                if (Time.realtimeSinceStartup >= nextTip) { tipText.text = "Tip: " + Tips[tip % Tips.Length]; tip++; nextTip = Time.realtimeSinceStartup + 3.2f; }
                yield return null;
            }
            SetProgress(1f, "Ready");
            HomeScreen hs = FindFirstObjectByType<HomeScreen>();
            if (hs != null) hs.RefreshHome();          // tài khoản có thể vừa đổi
            yield return new WaitForSecondsRealtime(0.25f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f) { all.alpha = 1f - t; yield return null; }
            IsOpen = false;
            Destroy(canvas.gameObject);
            Destroy(gameObject);
        }

        struct Step { public float progress; public string label; public Step(float p, string l) { progress = p; label = l; } }

        /// <summary>Mỗi lần MoveNext nạp 1 mục. Tiến độ: tiếng 0-45%, ảnh hiệu ứng 45-95%, còn lại 95-100%.</summary>
        IEnumerator<Step> Load()
        {
            yield return new Step(0.02f, "Reading save");
            AudioClip[] clips = Resources.LoadAll<AudioClip>("Audio");
            for (int i = 0; i < clips.Length; i++)
            {
                AudioClip c = clips[i];
                if (c != null && c.loadType != AudioClipLoadType.Streaming && c.loadState != AudioDataLoadState.Loaded) c.LoadAudioData();
                yield return new Step(0.03f + 0.42f * (i + 1) / Mathf.Max(1, clips.Length), "Loading sounds");
            }
            Sfx.Warmup();      // cache tên clip (các clip đã nạp ở trên nên chạy rất nhanh)
            TextAsset list = Resources.Load<TextAsset>("Preload/fx_list");
            if (list != null)
            {
                string[] names = list.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < names.Length; i++)
                {
                    FxArt.Get(names[i].Trim());
                    yield return new Step(0.45f + 0.5f * (i + 1) / Mathf.Max(1, names.Length), "Preparing effects");
                }
            }
            yield return new Step(0.97f, "Entering the dojo");
        }

        IEnumerator FadeIn()
        {
            all.alpha = 0f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f) { all.alpha = t; yield return null; }
            all.alpha = 1f;
            if (formPanel.activeSelf) { user.Select(); user.ActivateInputField(); }
        }
    }
}
