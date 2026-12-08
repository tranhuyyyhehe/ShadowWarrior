using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>
    /// Hộp Log in / Create account (mở từ Settings). Tài khoản lưu trên máy (Accounts), mỗi tài khoản một save.
    /// Tạo tài khoản khi đang là Khách: tiến trình hiện tại chuyển sang tài khoản mới.
    /// </summary>
    public class LoginDialog : HomePanel
    {
        readonly InputField user, pass;
        readonly Text message;
        Action onDone;

        public LoginDialog(Transform canvasRoot, HomeScreen homeScreen)
        {
            home = homeScreen;
            root = UIKit.Overlay(canvasRoot, "LoginDialog", new Vector2(960f, 640f), out box);
            Text title = UIKit.LabelAt(box, "Log in", 58, TextAnchor.MiddleLeft, Palette.Gold, new Vector2(0f, 1f), new Vector2(60f, -26f), new Vector2(600f, 80f));
            title.fontStyle = FontStyle.Bold;
            UIKit.CloseButton(box, Hide, new Vector2(-20f, -18f));

            UIKit.LabelAt(box, "Username", 34, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(70f, -130f), new Vector2(300f, 50f));
            user = UIKit.MakeInputField(box, "3-16 letters or digits", new Vector2(0f, 1f), new Vector2(64f, -186f), new Vector2(832f, 80f));
            user.characterLimit = 16;
            UIKit.LabelAt(box, "Password", 34, TextAnchor.MiddleLeft, Palette.Text, new Vector2(0f, 1f), new Vector2(70f, -282f), new Vector2(300f, 50f));
            pass = UIKit.MakeInputField(box, "at least 4 characters", new Vector2(0f, 1f), new Vector2(64f, -338f), new Vector2(832f, 80f));
            pass.contentType = InputField.ContentType.Password;
            pass.characterLimit = 32;

            message = UIKit.LabelAt(box, "", 26, TextAnchor.MiddleCenter, Palette.Red, new Vector2(0.5f, 1f), new Vector2(0f, -432f), new Vector2(880f, 60f));
            message.horizontalOverflow = HorizontalWrapMode.Wrap;

            Button login = UIKit.ButtonAt(box, "Log in", OnLogin, new Vector2(0.5f, 0f), new Vector2(-200f, 50f), new Vector2(360f, 96f), 40);
            UIKit.Skin(login, UIStyle.Bp("btn_equip", new Vector4(36f, 0f, 36f, 0f)));
            Text lt = login.GetComponentInChildren<Text>(); if (lt != null) lt.color = new Color(0.12f, 0.08f, 0.04f, 1f);
            UIKit.ButtonAt(box, "Create account", OnRegister, new Vector2(0.5f, 0f), new Vector2(200f, 50f), new Vector2(360f, 96f), 36);
            root.SetActive(false);
        }

        public void Open(Action done)
        {
            onDone = done;
            user.text = ""; pass.text = "";
            message.text = "Accounts are stored on this computer. A new account takes over your current progress.";
            message.color = Palette.Disabled;
            Show();
        }

        void OnLogin()
        {
            string msg;
            if (!Accounts.Login(user.text, pass.text, out msg)) { Say(msg, false); return; }
            Finish(msg);
        }

        void OnRegister()
        {
            string msg;
            if (!Accounts.Register(user.text, pass.text, out msg)) { Say(msg, false); return; }
            Finish(msg);
        }

        void Say(string s, bool ok) { message.text = s; message.color = ok ? new Color32(0xB8, 0xF0, 0xB0, 0xFF) : Palette.Red; Sfx.Play(ok ? "ui_levelup" : "ui_close", 0.6f); }

        void Finish(string msg)
        {
            Say(msg, true);
            pass.text = "";
            Hide();
            if (onDone != null) onDone();
        }

        public override void Refresh() { }
    }
}
