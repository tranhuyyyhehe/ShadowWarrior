using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShadowWarrior
{
    /// <summary>Hàm dựng uGUI bằng code (font tích hợp, không TextMeshPro).</summary>
    public static class UIKit
    {
        static Font font;

        public static Font DefaultFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Đặt kích thước cố định; pivot trùng điểm neo.</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            FitFrame(rt, size);
        }

        /// <summary>Đổi kiểu khung (viền) của một Panel đã dựng bằng Panel(..., true).</summary>
        public static void ApplyFrame(Image panel, Sprite frame, Sprite fill)
        {
            Transform f = panel.transform.Find("Frame");
            if (f != null && frame != null) { var fi = f.GetComponent<Image>(); if (fi != null) fi.sprite = frame; }
            if (fill != null) { panel.sprite = fill; panel.type = Image.Type.Sliced; }
        }

        static void FitFrame(RectTransform rt, Vector2 size)
        {
            Transform f = rt.Find("Frame");
            if (f == null) return;
            var fi = f.GetComponent<Image>();
            if (fi == null || fi.sprite == null) return;
            if (rt.GetComponent<Button>() != null && fi.sprite.border.y <= 0f && size.x < size.y * 2.6f)
            {
                var me = rt.GetComponent<Image>();
                if (me != null) ApplyFrame(me, UIStyle.FrameSlot, UIStyle.Fill);
                if (me != null) me.type = Image.Type.Simple;
            }
            Vector4 bd = fi.sprite.border;
            float mult = 1f;
            if (bd.y <= 0f)      // khung nút: hai đầu nhọn cao bằng ~70% chiều cao nút
                mult = Mathf.Max(1f, bd.x / Mathf.Max(8f, size.y * 0.7f));
            else
                mult = Mathf.Max(1f, bd.x / Mathf.Max(10f, Mathf.Min(size.x, size.y) * 0.22f));
            fi.pixelsPerUnitMultiplier = mult;
            var self = rt.GetComponent<Image>();
            if (self != null && self.type == Image.Type.Sliced) self.pixelsPerUnitMultiplier = mult;
        }

        public static Image Panel(Transform parent, string name, Color color, bool border)
        {
            RectTransform rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (border)
            {
                img.sprite = UIStyle.Fill;
                RectTransform fr = NewRect("Frame", rt);
                Stretch(fr);
                var fi = fr.gameObject.AddComponent<Image>();
                fi.sprite = UIStyle.HasKit ? UIStyle.FrameSlot : UIStyle.Frame;
                fi.type = Image.Type.Sliced;
                fi.color = UIStyle.HasKit ? Color.white : Palette.Border;
                fi.raycastTarget = false;
            }
            return img;
        }

        /// <summary>Đổi màu viền khung của một Panel/Button dựng bằng UIKit.Panel.</summary>
        public static void SetBorder(Graphic g, Color c)
        {
            Transform f = g.transform.Find("Frame");
            if (f == null) return;
            var fi = f.GetComponent<Image>();
            if (fi == null) return;
            if (!UIStyle.HasKit) { fi.color = c; return; }
            fi.color = c == Palette.Border ? Color.white : Color.Lerp(Color.white, c, 0.7f);
        }

        public static Image UIKitGemIcon(Transform parent, GemId id)
        {
            Image im = SpriteImage(parent, "GemIcon", Icons.Gem(id), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(70f, 70f));
            return im;
        }

        public static Button CloseButton(Transform parent, UnityAction onClick, Vector2 pos)
        {
            Button b = IconButton(parent, Icons.Get("btn_close"), onClick, new Vector2(1f, 1f), pos, new Vector2(80f, 80f));
            b.onClick.AddListener(() => Sfx.Play("ui_click", 0.6f));
            return b;
        }

        public static Text Label(Transform parent, string text, int size, TextAnchor anchor, Color color)
        {
            RectTransform rt = NewRect("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.7f);
            sh.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        public static Button MakeButton(Transform parent, string label, UnityAction onClick, int fontSize = 40)
        {
            Image img = Panel(parent, "Button_" + label, Palette.Panel, true);
            if (UIStyle.HasKit) ApplyFrame(img, UIStyle.FrameBtn, UIStyle.HexFill);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.35f, 1.25f, 1.15f, 1f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 1f);
            btn.colors = cb;
            Text t = Label(img.transform, label, fontSize, TextAnchor.MiddleCenter, Palette.Text);
            Stretch(t.rectTransform);
            if (onClick != null) btn.onClick.AddListener(onClick);
            btn.onClick.AddListener(() => Sfx.Play("ui_click", 0.6f));
            img.gameObject.AddComponent<ButtonFx>();
            return btn;
        }

        /// <summary>Thay nền nút bằng ảnh (9-slice); bỏ khung code vẽ.</summary>
        public static void Skin(Button b, Sprite s)
        {
            if (b == null || s == null) return;
            Transform f = b.transform.Find("Frame");
            if (f != null) { f.gameObject.SetActive(false); f.name = "FrameOff"; }
            var img = b.GetComponent<Image>();
            img.sprite = s;
            img.type = s.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = Color.white;
        }

        public static Text LabelAt(Transform parent, string text, int size, TextAnchor ta, Color color, Vector2 anchor, Vector2 pos, Vector2 sz)
        {
            Text t = Label(parent, text, size, ta, color);
            Place(t.rectTransform, anchor, pos, sz);
            return t;
        }

        /// <summary>Số vàng có dấu phẩy ngăn cách hàng nghìn (999,999,999).</summary>
        public static string Gold(int v) { return v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture); }

        /// <summary>
        /// Ô vàng dùng chung cho mọi màn hình (Home, Shop, Gems, Character): khung tối viền vàng, đồng xu vẽ tay bên trái, số bên phải.
        /// Trả về Text để cập nhật; chữ tự co khi số quá dài.
        /// </summary>
        public static Text GoldBadge(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, float rightPad = 16f, bool framed = true)
        {
            Image bg = Panel(parent, "GoldBadge", framed ? new Color(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b, 0.88f) : new Color(0f, 0f, 0f, 0f), framed);
            bg.raycastTarget = false;
            Place(bg.rectTransform, anchor, pos, size);
            float ic = size.y * 0.78f;
            Sprite coin = UIStyle.Icon("coin");
            if (coin != null) SpriteImage(bg.transform, "Coin", coin, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(ic, ic)).raycastTarget = false;
            Text t = Label(bg.transform, "0", fontSize, TextAnchor.MiddleLeft, Palette.Gold);
            t.fontStyle = FontStyle.Bold;
            RectTransform tr = t.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.pivot = new Vector2(0.5f, 0.5f);
            tr.offsetMin = new Vector2(18f + ic, 4f); tr.offsetMax = new Vector2(-rightPad, -4f);
            Fit(t, Mathf.Max(14, fontSize / 2), fontSize);
            return t;
        }

        /// <summary>
        /// Chữ tự co cho vừa khung. Best Fit của uGUI chỉ có tác dụng khi chữ được xuống dòng + cắt dọc;
        /// Label() mặc định để tràn nên bật Best Fit thôi thì chữ dài vẫn lòi ra ngoài.
        /// Khung chỉ cao một dòng thì chữ dài sẽ co nhỏ lại thay vì xuống dòng.
        /// </summary>
        public static Text Fit(Text t, int min, int max = -1)
        {
            if (t == null) return t;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = max > 0 ? max : t.fontSize;
            return t;
        }

        public static Button ButtonAt(Transform parent, string label, UnityAction onClick, Vector2 anchor, Vector2 pos, Vector2 sz, int fontSize = 40)
        {
            Button b = MakeButton(parent, label, onClick, fontSize);
            Place((RectTransform)b.transform, anchor, pos, sz);
            return b;
        }

        public static void SetButtonLabel(Button b, string label)
        {
            Text t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = label;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject c = t.GetChild(i).gameObject;
                c.SetActive(false);
                Object.Destroy(c);
            }
        }

        /// <summary>Overlay tối phủ toàn màn hình + hộp giữa màn hình.</summary>
        public static GameObject Overlay(Transform parent, string name, Vector2 boxSize, out Transform box)
        {
            Image dim = Panel(parent, name, new Color(0f, 0f, 0f, 0.7f), false);
            Stretch(dim.rectTransform);
            Image b = Panel(dim.transform, "Box", new Color(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b, 0.97f), true);
            Place(b.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, boxSize);
            box = b.transform;
            if (UIStyle.HasKit) ApplyFrame(b, UIStyle.FrameLarge, null);
            if (boxSize.y >= 600f) Decorate(b.transform);
            AddPop(dim.gameObject, b.transform);
            return dim.gameObject;
        }

        static Sprite bgSprite;
        static bool bgTried;

        static Sprite SceneBg()
        {
            if (bgTried) return bgSprite;
            bgTried = true;
            Texture2D tex = Resources.Load<Texture2D>("Backgrounds/panel_bg");
            if (tex != null) bgSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return bgSprite;
        }

        /// <summary>Biến bảng thành màn hình đầy đủ: nền cảnh đêm toàn màn hình, khung hộp trong suốt (như concept).</summary>
        public static void MakeScene(GameObject root, Transform box) { MakeScene(root, box, AmbienceTheme.Character); }

        /// <summary>Như trên, mỗi tab một nền riêng (Backgrounds/tab_xxx) + lớp chuyển động theo chủ đề.</summary>
        public static void MakeScene(GameObject root, Transform box, AmbienceTheme theme)
        {
            Sprite bg = SceneAmbience.LoadBg("tab_" + theme.ToString().ToLower());
            if (bg == null) bg = SceneBg();
            var dim = root.GetComponent<Image>();
            if (dim != null && bg != null)
            {
                dim.sprite = null; dim.color = Color.black;          // nền thật nằm trong lớp Ambience (trôi chậm)
                SceneAmbience.Attach(root.transform, bg, theme);
            }
            var bi = box.GetComponent<Image>();
            if (bi != null) bi.color = new Color(0f, 0f, 0f, 0f);
            string[] kill = { "Frame", "BottomGlow", "TitleSlash", "TitleLine" };
            foreach (string n in kill)
            {
                Transform t = box.Find(n);
                if (t != null) t.gameObject.SetActive(false);
            }
        }

        /// <summary>Nền tối mờ có khung viền, nằm sau nội dung (dùng trên màn hình nền cảnh).</summary>
        public static Image Backing(Transform box, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            Image p = Panel(box, "Backing", new Color(0.03f, 0.02f, 0.05f, 0.78f), true);
            p.raycastTarget = false;
            Place(p.rectTransform, anchor, pos, size);
            p.transform.SetAsFirstSibling();
            return p;
        }

        /// <summary>Gắn icon huy hiệu vào bên trái nút và dịch chữ sang phải.</summary>
        public static Button ButtonIcon(Button b, string icon, float size)
        {
            Sprite sp = UIStyle.Icon(icon);
            if (sp == null) return b;
            RectTransform rt = (RectTransform)b.transform;
            float pad = Mathf.Max(8f, (rt.sizeDelta.y - size) * 0.5f);
            SpriteImage(b.transform, "Icon", sp, new Vector2(0f, 0.5f), new Vector2(pad + 4f, 0f), new Vector2(size, size));
            Text t = b.GetComponentInChildren<Text>();
            if (t != null) { RectTransform tr = t.rectTransform; tr.offsetMin = new Vector2(pad + size + 8f, tr.offsetMin.y); }
            return b;
        }

        /// <summary>Tiêu đề ảnh đặt theo neo tuỳ ý (logo giữa trên màn hình chính).</summary>
        public static bool TitleImageAt(Transform parent, string key, Vector2 anchor, Vector2 pos, float height)
        {
            Texture2D tex = Resources.Load<Texture2D>("UI/title_" + key);
            if (tex == null) return false;
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            SpriteImage(parent, "Title", sp, anchor, pos, new Vector2(height * tex.width / tex.height, height));
            return true;
        }

        /// <summary>Tiêu đề bằng ảnh chữ cọ (title_xxx). Trả về false nếu thiếu ảnh, khi đó dùng chữ thường.</summary>
        public static bool TitleImage(Transform parent, string key, Vector2 pos, float height)
        {
            Texture2D tex = Resources.Load<Texture2D>("UI/title_" + key);
            if (tex == null) return false;
            var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            float w = height * tex.width / tex.height;
            SpriteImage(parent, "Title", sp, new Vector2(0f, 1f), pos, new Vector2(w, height));
            return true;
        }

        /// <summary>Trang trí bảng: ánh lửa đỏ ở đáy, vệt đỏ sau tiêu đề, đường vàng dưới tiêu đề.</summary>
        static void Decorate(Transform box)
        {
            Image glow = Panel(box, "BottomGlow", new Color(0.35f, 0.45f, 0.62f, 0.22f), false);      // ánh thép xanh nhạt thay quầng đỏ
            glow.sprite = UIStyle.VerticalFade;
            glow.raycastTarget = false;
            glow.rectTransform.anchorMin = new Vector2(0f, 0f);
            glow.rectTransform.anchorMax = new Vector2(1f, 0f);
            glow.rectTransform.pivot = new Vector2(0.5f, 0f);
            glow.rectTransform.offsetMin = new Vector2(6f, 6f);
            glow.rectTransform.offsetMax = new Vector2(-6f, 260f);
            glow.transform.SetSiblingIndex(1);

            Image slash = Panel(box, "TitleSlash", new Color(0.62f, 0.1f, 0.08f, 0.95f), false);
            slash.sprite = UIStyle.Banner != null ? UIStyle.Banner : UIStyle.HorizontalFade;
            slash.raycastTarget = false;
            if (UIStyle.Banner != null)
            {
                slash.color = Color.white;
                Place(slash.rectTransform, new Vector2(0f, 1f), new Vector2(20f, -8f), new Vector2(520f, 130f));
            }
            else
            {
                slash.rectTransform.anchorMin = new Vector2(0f, 1f);
                slash.rectTransform.anchorMax = new Vector2(0.7f, 1f);
                slash.rectTransform.pivot = new Vector2(0f, 1f);
                slash.rectTransform.offsetMin = new Vector2(6f, -104f);
                slash.rectTransform.offsetMax = new Vector2(0f, -6f);
            }
            slash.transform.SetSiblingIndex(2);

            Image line = Panel(box, "TitleLine", Palette.Border, false);
            line.raycastTarget = false;
            line.rectTransform.anchorMin = new Vector2(0f, 1f);
            line.rectTransform.anchorMax = new Vector2(1f, 1f);
            line.rectTransform.pivot = new Vector2(0.5f, 1f);
            if (UIStyle.Divider != null)
            {
                line.sprite = UIStyle.Divider;
                line.color = Color.white;
                line.rectTransform.offsetMin = new Vector2(30f, -126f);
                line.rectTransform.offsetMax = new Vector2(-30f, -102f);
            }
            else
            {
                line.sprite = UIStyle.HorizontalFade;
                line.rectTransform.offsetMin = new Vector2(20f, -106f);
                line.rectTransform.offsetMax = new Vector2(-20f, -103f);
            }
            line.transform.SetSiblingIndex(3);
        }

        /// <summary>Gắn hiệu ứng hiện/đóng bảng (mờ dần + phóng nhẹ phần target).</summary>
        public static PanelPop AddPop(GameObject root, Transform scaleTarget)
        {
            if (root.GetComponent<CanvasGroup>() == null) root.AddComponent<CanvasGroup>();
            var pop = root.AddComponent<PanelPop>();
            pop.target = scaleTarget;
            return pop;
        }

        public static Image SpriteImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            RectTransform rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            Place(rt, anchor, pos, size);
            return img;
        }

        /// <summary>Nút chỉ có ảnh (không nền, không chữ).</summary>
        public static Button IconButton(Transform parent, Sprite sprite, UnityAction onClick, Vector2 anchor, Vector2 pos, Vector2 size, float hoverRotate = 0f)
        {
            Image img = SpriteImage(parent, "IconButton", sprite, anchor, pos, size);
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.2f, 1.15f, 1.1f, 1f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            cb.selectedColor = Color.white;
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(onClick);
            var fx = img.gameObject.AddComponent<ButtonFx>();
            fx.hoverRotate = hoverRotate;
            return btn;
        }

        public static Slider MakeSlider(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float value, UnityAction<float> onChange)
        {
            RectTransform root = NewRect("Slider", parent);
            Place(root, anchor, pos, size);
            var slider = root.gameObject.AddComponent<Slider>();

            Image back = Panel(root, "Background", Palette.BarBack, true);
            back.rectTransform.anchorMin = new Vector2(0f, 0.3f);
            back.rectTransform.anchorMax = new Vector2(1f, 0.7f);
            back.rectTransform.offsetMin = Vector2.zero;
            back.rectTransform.offsetMax = Vector2.zero;

            RectTransform fillArea = NewRect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.3f);
            fillArea.anchorMax = new Vector2(1f, 0.7f);
            fillArea.offsetMin = new Vector2(4f, 4f);
            fillArea.offsetMax = new Vector2(-4f, -4f);
            Image fill = Panel(fillArea, "Fill", Palette.Red, false);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            RectTransform handleArea = NewRect("Handle Slide Area", root);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(18f, 0f);
            handleArea.offsetMax = new Vector2(-18f, 0f);
            Image handle = Panel(handleArea, "Handle", Palette.Gold, true);
            handle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            handle.rectTransform.sizeDelta = new Vector2(34f, 34f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            if (onChange != null) slider.onValueChanged.AddListener(onChange);
            return slider;
        }

        public static InputField MakeInputField(Transform parent, string placeholder, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            Image bg = Panel(parent, "InputField", Palette.BarBack, true);
            Place(bg.rectTransform, anchor, pos, size);
            var input = bg.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;

            Text text = Label(bg.transform, "", 36, TextAnchor.MiddleLeft, Palette.Text);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(18f, 4f);
            text.rectTransform.offsetMax = new Vector2(-18f, -4f);
            text.supportRichText = false;

            Text ph = Label(bg.transform, placeholder, 36, TextAnchor.MiddleLeft, new Color(0.55f, 0.5f, 0.45f, 1f));
            Stretch(ph.rectTransform);
            ph.rectTransform.offsetMin = new Vector2(18f, 4f);
            ph.rectTransform.offsetMax = new Vector2(-18f, -4f);
            ph.fontStyle = FontStyle.Italic;

            input.textComponent = text;
            input.placeholder = ph;
            input.characterLimit = 24;
            return input;
        }

        /// <summary>Thanh có nền tối; trả về RectTransform của phần fill.</summary>
        public static RectTransform MakeBar(Transform parent, Color fillColor, Vector2 anchor, Vector2 pos, Vector2 size, out Image background)
        {
            background = Panel(parent, "Bar", Palette.BarBack, true);
            Place(background.rectTransform, anchor, pos, size);
            RectTransform area = NewRect("FillArea", background.transform);
            Stretch(area);
            area.offsetMin = new Vector2(5f, 5f);
            area.offsetMax = new Vector2(-5f, -5f);
            Image fill = Panel(area, "Fill", fillColor, false);
            fill.raycastTarget = false;
            Stretch(fill.rectTransform);
            return fill.rectTransform;
        }

        public static void SetBar(RectTransform fill, float ratio)
        {
            if (fill == null) return;
            float r = Mathf.Clamp01(ratio);
            if (fill.anchorMin == Vector2.zero && Mathf.Approximately(fill.anchorMax.x, r) && fill.anchorMax.y == 1f) return;   // không đổi thì không làm bẩn Canvas
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(r, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
        }
    }
}
