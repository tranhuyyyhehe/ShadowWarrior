using System;
using UnityEngine;

namespace ShadowWarrior
{
    public class ConfirmDialog : HomePanel
    {
        Action onYes;

        public ConfirmDialog(Transform canvasRoot, HomeScreen homeScreen, string message)
        {
            home = homeScreen;
            root = UIKit.Overlay(canvasRoot, "ConfirmDialog", new Vector2(900f, 420f), out box);
            UIKit.LabelAt(box, message, 52, TextAnchor.MiddleCenter, Palette.Text, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(840f, 120f));
            UIKit.ButtonAt(box, "Yes", OnYes, new Vector2(0.5f, 0f), new Vector2(-170f, 60f), new Vector2(280f, 100f), 44);
            UIKit.ButtonAt(box, "No", Hide, new Vector2(0.5f, 0f), new Vector2(170f, 60f), new Vector2(280f, 100f), 44);
            root.SetActive(false);
        }

        public void Open(Action yes) { onYes = yes; Show(); }

        void OnYes()
        {
            Hide();
            if (onYes != null) onYes();
        }

        public override void Refresh() { }
    }
}
