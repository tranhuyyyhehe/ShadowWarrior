using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>
    /// Settings: 2 tab.
    /// General: âm lượng, mã quà, cảnh báo đòn, mù màu, nhân vật ở Home, tốc độ trận, tài khoản, Exit Game.
    /// Graphics: mức chất lượng (Low / Medium / High đặt sẵn các mục dưới), độ phân giải, toàn màn hình, giới hạn FPS, VSync,
    /// mật độ hiệu ứng, nền chuyển động, rung màn hình, chớp màn hình. Đổi là áp ngay (GameSettings.ApplyGraphics).
    /// </summary>
    public class SettingsPanel : HomePanel
    {
        Text musicValue, soundValue, redeemMessage;
        Slider music, sound;
        InputField code;
        Text warnLabel, cbLabel, idleLabel, speedLabel;
        ConfirmDialog confirm;
        RectTransform general, graphics;
        Button tabGeneral, tabGraphics;
        Text gfxHint;
        readonly Text[] gfxValue = new Text[9];
        bool showGraphics;

        static readonly Vector4 BTab = new Vector4(45f, 0f, 45f, 0f);

        public SettingsPanel(Transform canvasRoot, HomeScreen homeScreen)
        {
            home = homeScreen;
            root = UIKit.Overlay(canvasRoot, "SettingsPanel", new Vector2(1040f, 940f), out box);
            if (!UIKit.TitleImage(box, "settings", new Vector2(30f, -4f), 104f)) UIKit.LabelAt(box, "Settings", 60, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(40f, -20f), new Vector2(500f, 80f));
            UIKit.CloseButton(box, Hide, new Vector2(-20f, -20f));

            // tab chọn trang
            tabGeneral = UIKit.ButtonAt(box, "General", () => ShowTab(false), new Vector2(1f, 1f), new Vector2(-370f, -26f), new Vector2(200f, 66f), 30);
            tabGraphics = UIKit.ButtonAt(box, "Graphics", () => ShowTab(true), new Vector2(1f, 1f), new Vector2(-150f, -26f), new Vector2(200f, 66f), 30);

            general = UIKit.NewRect("General", box); UIKit.Stretch(general);
            graphics = UIKit.NewRect("Graphics", box); UIKit.Stretch(graphics);
            BuildGeneral(general);
            BuildGraphics(graphics);
            root.SetActive(false);
            exitConfirm = new ConfirmDialog(canvasRoot, homeScreen, "Exit the game?");      // tạo sau bảng Settings nên nằm trên nó
            ShowTab(false);
            UpdateTexts();
        }

        // ------------------------------------------------------------ General
        void BuildGeneral(Transform g)
        {
            UIKit.LabelAt(g, "Music", 42, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(72f, -160f), new Vector2(200f, 70f));
            music = UIKit.MakeSlider(g, new Vector2(0f, 1f), new Vector2(260f, -160f), new Vector2(520f, 70f), GameSettings.Music, v => OnMusic(v));
            musicValue = UIKit.LabelAt(g, "", 40, TextAnchor.MiddleRight, Palette.Gold, new Vector2(1f, 1f), new Vector2(-78f, -160f), new Vector2(140f, 70f));

            UIKit.LabelAt(g, "Sound", 42, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(72f, -250f), new Vector2(200f, 70f));
            sound = UIKit.MakeSlider(g, new Vector2(0f, 1f), new Vector2(260f, -250f), new Vector2(520f, 70f), GameSettings.Sound, v => OnSound(v));
            soundValue = UIKit.LabelAt(g, "", 40, TextAnchor.MiddleRight, Palette.Gold, new Vector2(1f, 1f), new Vector2(-78f, -250f), new Vector2(140f, 70f));

            UIKit.LabelAt(g, "Redeem Code", 42, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(72f, -365f), new Vector2(600f, 70f));
            code = UIKit.MakeInputField(g, "Enter code here...", new Vector2(0f, 1f), new Vector2(66f, -445f), new Vector2(620f, 80f));
            UIKit.ButtonAt(g, "Claim", OnClaim, new Vector2(1f, 1f), new Vector2(-66f, -445f), new Vector2(250f, 80f), 38);
            redeemMessage = UIKit.LabelAt(g, "", 30, TextAnchor.MiddleLeft, Palette.Red, new Vector2(0f, 1f), new Vector2(72f, -530f), new Vector2(900f, 44f));

            Button warnBtn = UIKit.ButtonAt(g, "", OnWarn, new Vector2(0f, 1f), new Vector2(66f, -600f), new Vector2(440f, 80f), 30);
            warnLabel = warnBtn.GetComponentInChildren<Text>();
            Button cbBtn = UIKit.ButtonAt(g, "", OnColorBlind, new Vector2(1f, 1f), new Vector2(-66f, -600f), new Vector2(440f, 80f), 30);
            cbLabel = cbBtn.GetComponentInChildren<Text>();
            Button idleBtn = UIKit.ButtonAt(g, "", OnIdle, new Vector2(0f, 1f), new Vector2(66f, -695f), new Vector2(440f, 80f), 26);
            idleLabel = idleBtn.GetComponentInChildren<Text>();
            Button speedBtn = UIKit.ButtonAt(g, "", OnSpeed, new Vector2(1f, 1f), new Vector2(-66f, -695f), new Vector2(440f, 80f), 26);
            speedLabel = speedBtn.GetComponentInChildren<Text>();
            // bỏ New Game, thay bằng tài khoản (Log in / Log out); New Game vẫn còn trong code cho công cụ chơi thử
            // hàng cuối: trạng thái tài khoản | Log in/Log out | Exit Game
            accStatus = UIKit.LabelAt(g, "", 26, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 0f), new Vector2(72f, 60f), new Vector2(330f, 90f));
            accStatus.horizontalOverflow = HorizontalWrapMode.Wrap;
            accButton = UIKit.ButtonAt(g, "Log in", OnAccount, new Vector2(1f, 0f), new Vector2(-336f, 50f), new Vector2(270f, 100f), 36);
            Button exitBtn = UIKit.ButtonAt(g, "Exit Game", OnExit, new Vector2(1f, 0f), new Vector2(-50f, 50f), new Vector2(270f, 100f), 36);
            UIKit.Skin(exitBtn, UIStyle.Bp("btn_sell", new Vector4(36f, 0f, 36f, 0f)));
            Text et = exitBtn.GetComponentInChildren<Text>(); if (et != null) et.color = Color.white;
        }

        ConfirmDialog exitConfirm;

        void OnExit()
        {
            if (exitConfirm != null) exitConfirm.Open(QuitGame);
            else QuitGame();
        }

        static void QuitGame()
        {
            GameSettings.Save();
            if (GameManager.I != null) GameManager.I.SaveNow();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        Text accStatus;
        Button accButton;
        LoginDialog login;

        public void SetLogin(LoginDialog d) { login = d; }

        void UpdateAccount()
        {
            if (accStatus == null) return;
            bool on = Accounts.LoggedIn;
            accStatus.text = on ? "Signed in as  <b>" + Accounts.Current + "</b>" : "Playing as <b>Guest</b>\n<size=22>Log in to keep separate saves.</size>";
            accStatus.supportRichText = true;
            UIKit.SetButtonLabel(accButton, on ? "Log out" : "Log in");
            UIKit.Skin(accButton, UIStyle.Bp(on ? "btn_sell" : "btn_equip", new Vector4(36f, 0f, 36f, 0f)));
            Text t = accButton.GetComponentInChildren<Text>();
            if (t != null) t.color = on ? Color.white : new Color(0.12f, 0.08f, 0.04f, 1f);
        }

        void OnAccount()
        {
            if (Accounts.LoggedIn)
            {
                if (confirm != null) confirm.Open(() => { Accounts.Logout(); home.OnAccountChanged(); UpdateAccount(); });
                else { Accounts.Logout(); home.OnAccountChanged(); UpdateAccount(); }
                return;
            }
            if (login != null) login.Open(() => { home.OnAccountChanged(); UpdateAccount(); });
        }

        // ------------------------------------------------------------ Graphics
        static readonly string[] GfxLabels = { "Quality preset", "Resolution", "Display", "Frame limit", "VSync", "Effects", "Background motion", "Screen shake", "Screen flash" };

        void BuildGraphics(Transform g)
        {
            UnityEngine.Events.UnityAction[] acts =
            {
                () => { GameSettings.ApplyPreset((GameSettings.Quality + 1) % 3); AfterGfx(); },
                () => { GameSettings.Resolution = (GameSettings.Resolution + 1) % 3; AfterGfx(); },
                () => { GameSettings.Fullscreen = !GameSettings.Fullscreen; AfterGfx(); },
                // đang VSync: bấm lần đầu chỉ tắt VSync để giới hạn đang hiện có tác dụng; sau đó mới đổi mức
                () => { if (GameSettings.VSync) GameSettings.VSync = false; else GameSettings.FpsCap = (GameSettings.FpsCap + 1) % 4; AfterGfx(); },
                () => { GameSettings.VSync = !GameSettings.VSync; AfterGfx(); },
                () => { GameSettings.Effects = (GameSettings.Effects + 1) % 3; AfterGfx(); },
                () => { GameSettings.BgMotion = !GameSettings.BgMotion; AfterGfx(); },
                () => { GameSettings.ScreenShake = !GameSettings.ScreenShake; AfterGfx(); },
                () => { GameSettings.ScreenFlash = !GameSettings.ScreenFlash; AfterGfx(); },
            };
            const float top = -140f, step = 74f, rowH = 64f;
            for (int i = 0; i < GfxLabels.Length; i++)
            {
                float y = top - i * step;
                if (i % 2 == 0)
                {
                    Image stripe = UIKit.Panel(g, "Stripe", new Color(1f, 1f, 1f, 0.04f), false);
                    stripe.raycastTarget = false;
                    UIKit.Place(stripe.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y + 4f), new Vector2(950f, rowH + 8f));
                }
                Text lb = UIKit.LabelAt(g, GfxLabels[i], 34, TextAnchor.MiddleLeft, i == 0 ? Palette.Gold : Palette.Text, new Vector2(0f, 1f), new Vector2(60f, y), new Vector2(460f, rowH));
                lb.raycastTarget = false;
                Button b = UIKit.ButtonAt(g, "", acts[i], new Vector2(1f, 1f), new Vector2(-60f, y), new Vector2(380f, rowH), 30);
                gfxValue[i] = b.GetComponentInChildren<Text>();
            }
            gfxHint = UIKit.LabelAt(g, "", 24, TextAnchor.MiddleCenter, new Color(0.85f, 0.82f, 0.78f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(960f, 70f));
            gfxHint.raycastTarget = false;
        }

        void AfterGfx()
        {
            GameSettings.ApplyGraphics();
            GameSettings.Save();
            UpdateTexts();
        }

        void ShowTab(bool gfx)
        {
            showGraphics = gfx;
            general.gameObject.SetActive(!gfx);
            graphics.gameObject.SetActive(gfx);
            UIKit.Skin(tabGeneral, UIStyle.Bp(gfx ? "tab_off" : "tab_on", BTab));
            UIKit.Skin(tabGraphics, UIStyle.Bp(gfx ? "tab_on" : "tab_off", BTab));
        }

        public void SetConfirm(ConfirmDialog c) { confirm = c; }

        void OnMusic(float v) { GameSettings.Music = v; Sfx.RefreshVolume(); UpdateTexts(); }
        void OnSound(float v) { GameSettings.Sound = v; UpdateTexts(); Sfx.Play("ui_click", 0.6f); }

        static string OnOff(bool b) { return b ? "On" : "Off"; }

        void UpdateTexts()
        {
            if (musicValue != null) musicValue.text = Mathf.RoundToInt(GameSettings.Music * 100f) + "%";
            string[] modes = { "Boss warnings: Icons + Zones", "Boss warnings: Icons", "Boss warnings: Zones" };
            if (warnLabel != null) warnLabel.text = modes[GameSettings.WarningMode];
            string[] idle = { "Home character: Full motion", "Home character: Subtle", "Home character: Still" };
            if (idleLabel != null) idleLabel.text = idle[GameSettings.HomeIdle];
            string[] speeds = { "Game speed: Calm (75%)", "Game speed: Normal (85%)", "Game speed: Fast (100%)" };
            if (speedLabel != null) speedLabel.text = speeds[GameSettings.GameSpeed];
            if (cbLabel != null) cbLabel.text = "Color-blind: " + (GameSettings.ColorBlind ? "On" : "Off");
            if (soundValue != null) soundValue.text = Mathf.RoundToInt(GameSettings.Sound * 100f) + "%";

            if (gfxValue[0] == null) return;
            gfxValue[0].text = GameSettings.QualityNames[GameSettings.Quality];
            gfxValue[1].text = GameSettings.ResolutionNames[GameSettings.Resolution];
            gfxValue[2].text = GameSettings.Fullscreen ? "Fullscreen" : "Windowed";
            gfxValue[3].text = GameSettings.VSync ? "VSync (monitor)" : GameSettings.FpsNames[GameSettings.FpsCap] + (GameSettings.FpsCap < 3 ? " FPS" : "");
            gfxValue[4].text = OnOff(GameSettings.VSync);
            gfxValue[5].text = GameSettings.EffectNames[GameSettings.Effects];
            gfxValue[6].text = OnOff(GameSettings.BgMotion);
            gfxValue[7].text = OnOff(GameSettings.ScreenShake);
            gfxValue[8].text = OnOff(GameSettings.ScreenFlash);
            string[] hint =
            {
                "Low: 1280 x 720, few particles, still background. Still laggy? VSync Off + 30 FPS.",
                "Medium: 1600 x 900, half the particles, background still moves.",
                "High: full screen resolution, full effects, anti-aliasing."
            };
            gfxHint.text = hint[GameSettings.Quality] + "\nResolution: built game only. Frame limit: needs VSync Off. Background: next screen.";
        }

        void OnWarn() { GameSettings.WarningMode = (GameSettings.WarningMode + 1) % 3; UpdateTexts(); }
        void OnIdle() { GameSettings.HomeIdle = (GameSettings.HomeIdle + 1) % 3; UpdateTexts(); HomeCharacter.ApplyAll(); }
        void OnSpeed() { GameSettings.GameSpeed = (GameSettings.GameSpeed + 1) % 3; UpdateTexts(); }
        void OnColorBlind() { GameSettings.ColorBlind = !GameSettings.ColorBlind; UpdateTexts(); }

        void OnClaim()
        {
            // Chưa có mã hợp lệ nào (nội dung mã chưa được cung cấp).
            redeemMessage.text = string.IsNullOrEmpty(code.text.Trim()) ? "Enter a code first." : "Invalid code.";
        }


        public override void Refresh()
        {
            music.value = GameSettings.Music;
            sound.value = GameSettings.Sound;
            redeemMessage.text = "";
            UpdateAccount();
            ShowTab(showGraphics);
            UpdateTexts();
        }

        public new void Hide()
        {
            if (exitConfirm != null && exitConfirm.IsOpen) { exitConfirm.Hide(); return; }      // Esc: đóng hộp hỏi thoát trước
            GameSettings.Save();
            base.Hide();
        }
    }
}
