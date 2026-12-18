using System;
using System.Collections.Generic;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RiseToGlory.Game
{
    /// <summary>Theme colours and small helpers for building uGUI from code.</summary>
    public static class Ui
    {
        // The current theme's colours (see Core/Themes.cs). Floodlit, the modern game, is the "floodlit matchday"
        // palette from Core/Palette.cs; each Classics era has its own. Screens are rebuilt every time they are shown,
        // so a theme switch takes effect on the next screen.
        sealed class Colours
        {
            public Color bg, panel, panel2, track, accent, text, muted, good, bad, warn, ghost, ink, edge;
        }

        static ThemeDef theme = Themes.Floodlit;
        static Colours c = Parse(Themes.Floodlit);
        static readonly Dictionary<string, Colours> parsed = new Dictionary<string, Colours>();

        static Colours Parse(ThemeDef t) => new Colours
        {
            bg = Hex(t.bg), panel = Hex(t.panel), panel2 = Hex(t.panel2), track = Hex(t.track),
            accent = Hex(t.accent), text = Hex(t.text), muted = Hex(t.muted), good = Hex(t.good), bad = Hex(t.bad),
            warn = Hex(t.warn), ghost = Hex(t.ghost), ink = Hex(t.accentInk), edge = Hex(t.edge),
        };

        /// <summary>The theme the UI is drawn in.</summary>
        public static ThemeDef Theme => theme;

        /// <summary>Draw from now on in <paramref name="t"/> (null: Floodlit). Use GameApp.UseTheme, which also switches fonts, art and sounds.</summary>
        public static void UseTheme(ThemeDef t)
        {
            theme = t ?? Themes.Floodlit;
            if (!parsed.TryGetValue(theme.id, out c)) parsed[theme.id] = c = Parse(theme);
        }

        public static Color Bg => c.bg;
        public static Color PanelColor => c.panel;
        public static Color Panel2 => c.panel2;
        public static Color Panel3 => c.track;
        public static Color Accent => c.accent;
        public static Color Text => c.text;
        public static Color Muted => c.muted;
        public static Color Good => c.good;
        public static Color Bad => c.bad;
        public static Color Warn => c.warn;
        public static Color ButtonColor => c.ghost;
        public static Color ButtonPrimary => c.accent;
        public static Color Ink => c.ink;
        public static Color Edge => c.edge;

        /// <summary>The text colour at <paramref name="alpha"/>: row stripes and faint fills that work on dark and light themes.</summary>
        public static Color Tint(float alpha) => new Color(c.text.r, c.text.g, c.text.b, alpha);

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        /// <summary>The theme's dark or light text, whichever reads on <paramref name="bg"/>.</summary>
        public static Color ReadableOn(Color bg)
        {
            float lum = 0.299f * bg.r + 0.587f * bg.g + 0.114f * bg.b;
            // On a light theme Text is the dark colour; pick by which of the two is darker, not by name.
            float lumText = 0.299f * c.text.r + 0.587f * c.text.g + 0.114f * c.text.b;
            float lumInk = 0.299f * c.ink.r + 0.587f * c.ink.g + 0.114f * c.ink.b;
            Color dark = lumText < lumInk ? c.text : c.ink, light = lumText < lumInk ? c.ink : c.text;
            return lum > 0.6f ? dark : light;
        }

        public static Color StatColour(int v)
        {
            return Hex(theme.StatColour(v));
        }

        public static string ColourTag(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // ---------------------------------------------------------------- structure

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Fill(RectTransform rt, float pad = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
            return rt;
        }

        public static Image Box(Transform parent, Color colour, string name = "Box")
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = colour;
            return img;
        }

        public static VerticalLayoutGroup Column(Component c, float spacing = 8, int pad = 0, TextAnchor align = TextAnchor.UpperLeft)
        {
            var g = c.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = spacing;
            g.padding = new RectOffset(pad, pad, pad, pad);
            g.childAlignment = align;
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = true;
            g.childForceExpandHeight = false;
            return g;
        }

        public static HorizontalLayoutGroup Row(Component c, float spacing = 8, int pad = 0, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var g = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = spacing;
            g.padding = new RectOffset(pad, pad, pad, pad);
            g.childAlignment = align;
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = false;
            g.childForceExpandHeight = false;
            return g;
        }

        public static LayoutElement Size(Component c, float width = -1, float height = -1, float flexW = -1, float flexH = -1)
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
            if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
            return le;
        }

        /// <summary>A content column. By default it's a faint, see-through panel marked by a chalk rule along its top
        /// rather than a boxed card; pass a colour to get a solid fill instead.</summary>
        public static Image Panel(Transform parent, string name = "Panel", Color? colour = null, float spacing = 10, int pad = 18)
        {
            bool cut = theme.shape == "cut";
            var img = Box(parent, colour ?? new Color(PanelColor.r, PanelColor.g, PanelColor.b, cut ? 0.55f : 0.94f), name);
            Column(img, spacing, pad);
            if (!cut)
            {
                // Other themes draw panels as solid cards in their own shape, framed in the edge colour.
                img.sprite = Art.Panel(theme.shape);
                if (img.sprite != null) img.type = Image.Type.Sliced;
                if (colour == null) Frame(img, Art.Panel(theme.shape, true), Edge);
            }
            else if (colour == null)
            {
                var top = Box(img.transform, new Color(Text.r, Text.g, Text.b, 0.22f), "TopRule");
                top.raycastTarget = false;
                Pin(top.rectTransform, top: true, thickness: 1);
            }
            return img;
        }

        /// <summary>A shape's frame (border lines, shadow, gloss) over the whole of <paramref name="host"/>, outside its layout.</summary>
        public static Image Frame(Image host, Sprite sprite, Color colour, string name = "Frame")
        {
            var f = Box(host.transform, colour, name);
            f.raycastTarget = false;
            f.sprite = sprite;
            f.type = Image.Type.Sliced;
            f.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Fill(f.rectTransform);
            if (sprite == null) f.enabled = false;
            return f;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        // ---------------------------------------------------------------- widgets

        public static TextMeshProUGUI Label(Transform parent, string text, float size = 22, Color? colour = null,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var rt = Rect(parent, "Text");
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var face = (style & FontStyles.Bold) != 0 ? Fonts.BodyMedium : Fonts.Body;
            if (face != null) t.font = face;
            t.text = text;
            t.fontSize = size;
            t.color = colour ?? Ui.Text;
            t.fontStyle = style;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.richText = true;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>
        /// A button. Primary buttons (colour == ButtonPrimary) are floodlight yellow with a slanted broadcast edge;
        /// everything else is a dark "ghost" button with a chalk line along the bottom. Short labels use the condensed
        /// display face in capitals; long or multi-line labels keep the body face.
        /// </summary>
        public static Button Button(Transform parent, string label, Action onClick, Color? colour = null, float height = 50, float fontSize = 22, string tooltip = null, Sound? sound = null)
        {
            var fill = colour ?? Ui.ButtonColor;
            var clickSound = sound ?? (fill == ButtonPrimary ? Sound.Confirm : Sound.Click);
            var img = Box(parent, fill, "Button");
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.88f, 0.88f, 0.88f);
            cb.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            AddSounds(btn, clickSound);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            Size(img, -1, height);

            // Floodlit: a chalk line along the bottom of ghost buttons (hidden on primary ones). Other themes: the
            // shape's frame, set by SetPrimary.
            if (theme.shape == "cut")
            {
                var edge = Box(img.transform, new Color(Text.r, Text.g, Text.b, 0.16f), "Edge");
                edge.raycastTarget = false;
                Pin(edge.rectTransform, bottom: true, thickness: 1);
            }
            else Frame(img, null, Edge, "Edge");

            bool display = !label.Contains("\n") && StripTags(label).Length <= 40;
            var t = Label(img.transform, label, fontSize, ReadableOn(fill), FontStyles.Bold, TextAlignmentOptions.Center);
            if (display) UseDisplay(t, fontSize * 1.12f);
            Fill(t.rectTransform, 6);
            t.rectTransform.offsetMin = new Vector2(16, 4);
            t.rectTransform.offsetMax = new Vector2(-16, -4);

            var feel = img.gameObject.AddComponent<ButtonFeel>();
            feel.Init(btn, t);
            SetPrimary(btn, fill == ButtonPrimary, fill);
            if (!string.IsNullOrEmpty(tooltip)) img.gameObject.AddComponent<Tooltip>().text = tooltip;
            return btn;
        }

        /// <summary>Switch a button made by <see cref="Button"/> between the primary (yellow) and ghost style,
        /// keeping its label readable. <paramref name="ghostColour"/> is the fill used when not primary.</summary>
        public static void SetPrimary(Button btn, bool primary, Color? ghostColour = null)
        {
            if (btn == null || !(btn.targetGraphic is Image img)) return;
            var fill = primary ? ButtonPrimary : ghostColour ?? ButtonColor;
            if (!primary && fill == ButtonPrimary) fill = ButtonColor;
            img.color = fill;
            string shape = theme.shape;
            img.sprite = primary ? Art.Primary(shape) : Art.Button(shape);
            img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            var edge = img.transform.Find("Edge");
            if (edge != null && shape == "cut") edge.gameObject.SetActive(!primary);
            else if (edge != null && edge.TryGetComponent<Image>(out var frame))
            {
                frame.sprite = primary ? Art.Primary(shape, true) : Art.Button(shape, true);
                frame.enabled = frame.sprite != null;
                frame.color = primary && shape != "gloss" ? ReadableOn(fill) : Edge;
            }
            var label = img.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.color = ReadableOn(fill);
        }

        static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", "<[^>]*>", "");

        /// <summary>Switch a label to the theme's display face (Floodlit: condensed, in capitals), auto-sizing down so it never overflows.</summary>
        static void UseDisplay(TextMeshProUGUI t, float size)
        {
            if (Fonts.Display != null) t.font = Fonts.Display;
            t.fontStyle &= ~(FontStyles.Bold | FontStyles.UpperCase);
            if (theme.displayUpper) t.fontStyle |= FontStyles.UpperCase;
            t.characterSpacing = theme.displaySpacing;
            size *= theme.displayScale;
            t.fontSize = size;
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            // Barlow Condensed fits at 60%; the eras' display faces are wider, so they may shrink further before cutting off.
            t.fontSizeMin = Mathf.Max(10, size * (theme == Themes.Floodlit ? 0.6f : 0.45f));
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
        }

        /// <summary>Stretch a rect along one edge of its parent, outside the layout.</summary>
        public static void Pin(RectTransform rt, bool bottom = false, bool top = false, bool left = false, bool right = false, float thickness = 2)
        {
            // Reuse any LayoutElement (e.g. from Size): a second one without ignoreLayout would keep it in the layout.
            if (!rt.TryGetComponent<LayoutElement>(out var le)) le = rt.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            if (top || bottom)
            {
                float y = top ? 1 : 0;
                rt.anchorMin = new Vector2(0, y); rt.anchorMax = new Vector2(1, y); rt.pivot = new Vector2(0.5f, y);
                rt.sizeDelta = new Vector2(0, thickness); rt.anchoredPosition = Vector2.zero;
            }
            else
            {
                float x = right ? 1 : 0;
                rt.anchorMin = new Vector2(x, 0); rt.anchorMax = new Vector2(x, 1); rt.pivot = new Vector2(x, 0.5f);
                rt.sizeDelta = new Vector2(thickness, 0); rt.anchoredPosition = Vector2.zero;
            }
        }

        // ---------------------------------------------------------------- floodlit matchday primitives

        /// <summary>Condensed display text (headings, numbers, scores): capitals by default, shrinks to fit rather than overflowing.</summary>
        public static TextMeshProUGUI Display(Transform parent, string text, float size, Color? colour = null,
            TextAlignmentOptions align = TextAlignmentOptions.Left, bool upper = true, bool bold = false)
        {
            var t = Label(parent, text, size, colour, FontStyles.Normal, align);
            UseDisplay(t, size);
            if (bold && Fonts.DisplayBold != null) t.font = Fonts.DisplayBold;
            if (!upper) t.fontStyle &= ~FontStyles.UpperCase;
            t.characterSpacing = upper ? theme.displaySpacing : 0.5f;
            return t;
        }

        /// <summary>A thin chalk line, laid out like any other child.</summary>
        public static Image Rule(Transform parent, float alpha = 0.14f, float thickness = 1)
        {
            var r = Box(parent, new Color(Text.r, Text.g, Text.b, alpha), "Rule");
            r.raycastTarget = false;
            Size(r, -1, thickness);
            return r;
        }

        /// <summary>The club's colour as a visible kit stripe on the night background, with a thin band of the second colour.</summary>
        public static Image KitStripe(Transform parent, ClubData club, float thickness = 6, bool vertical = false)
        {
            string main = club != null ? ColourMath.StripeColour(club.primaryColour, club.secondaryColour, theme.bg) : theme.muted;
            string second = club != null ? ColourMath.StripeColour(club.secondaryColour, club.primaryColour, theme.bg) : main;
            var stripe = Box(parent, Hex(main), "KitStripe");
            stripe.raycastTarget = false;
            if (vertical) Size(stripe, thickness, -1); else Size(stripe, -1, thickness);
            if (second != main)
            {
                var band = Box(stripe.transform, Hex(second), "Band");
                band.raycastTarget = false;
                var r = band.rectTransform;
                if (vertical) { r.anchorMin = new Vector2(0.7f, 0); r.anchorMax = Vector2.one; }
                else { r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(1, 0.3f); }
                r.offsetMin = r.offsetMax = Vector2.zero;
            }
            return stripe;
        }

        /// <summary>A section header: the title on an angled broadcast tab, an optional note beside it, and a chalk rule under both.</summary>
        public static RectTransform Header(Transform parent, string title, string sub = null, Color? cut = null, float size = 20)
        {
            var root = Rect(parent, "Header");
            Column(root, 0);
            var row = Rect(root, "Row");
            Row(row, 12, 0, TextAnchor.LowerLeft);

            var tabColour = cut ?? Accent;
            var tab = Box(row, tabColour, "Tab");
            tab.sprite = Art.Tab(theme.shape);
            tab.type = tab.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            tab.raycastTarget = false;
            var tabRow = Row(tab, 0, 0, TextAnchor.MiddleLeft);
            // Floodlit's tab slants on the right; gloss tabs on both sides; programme and pixel tabs are square.
            tabRow.padding = theme.shape == "cut" ? new RectOffset(12, 26, 3, 3)
                : theme.shape == "gloss" ? new RectOffset(20, 20, 3, 3) : new RectOffset(10, 10, 4, 4);
            // A programme heading sits between two rules on the page, so its title takes the tab colour itself.
            var labelColour = theme.shape == "programme" ? tabColour : ReadableOn(tabColour);
            var label = Display(tab.transform, title, size, labelColour);
            label.enableAutoSizing = false;
            label.fontSize = size * theme.displayScale;

            if (!string.IsNullOrEmpty(sub))
                Size(Label(row, sub, size * 0.85f, Muted), -1, -1, 1);
            Rule(root, 0.22f);
            return root;
        }

        /// <summary>A segmented, scoreboard-style meter that fills its width.</summary>
        public static void Meter(Transform parent, float value01, Color colour, int segments = 20, float height = 10)
        {
            var row = Rect(parent, "Meter");
            var h = Row(row, 2, 0, TextAnchor.MiddleLeft);
            h.childForceExpandWidth = true;
            Size(row, -1, height, 1);
            int lit = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(value01) * segments), 0, segments);
            if (value01 > 0 && lit == 0) lit = 1;
            var off = new Color(Panel3.r, Panel3.g, Panel3.b, 1);
            for (int i = 0; i < segments; i++)
            {
                var seg = Box(row, i < lit ? colour : off, "Seg");
                seg.raycastTarget = false;
                Size(seg, -1, height, 1);
            }
        }

        /// <summary>Hover tick and a click sound for any selectable (buttons, rows, dropdowns).</summary>
        public static void AddSounds(Selectable sel, Sound click)
        {
            sel.gameObject.AddComponent<HoverSound>().target = sel;
            if (sel is Button b) b.onClick.AddListener(() => Sfx.Play(click));
            else if (sel is TMP_Dropdown d) d.onValueChanged.AddListener(_ => Sfx.Play(click));
        }

        public static void Bar(Transform parent, float value01, Color colour, float height = 10) => Meter(parent, value01, colour, 20, height);

        /// <summary>A horizontal slider in the floodlit style (track, yellow fill, chalk handle) that fills its width.</summary>
        public static Slider Slider(Transform parent, float value, float min, float max, bool whole, Action<float> onChange, float height = 30)
        {
            var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            var slider = go.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = whole;
            slider.value = value;
            var bg = go.transform.Find("Background")?.GetComponent<Image>();
            if (bg != null) { bg.color = Panel3; bg.sprite = null; }
            var fill = go.transform.Find("Fill Area/Fill")?.GetComponent<Image>();
            if (fill != null) { fill.color = Accent; fill.sprite = null; }
            var handle = go.transform.Find("Handle Slide Area/Handle")?.GetComponent<Image>();
            if (handle != null)
            {
                handle.color = Text;
                handle.sprite = null;
                handle.rectTransform.sizeDelta = new Vector2(12, 8);
            }
            var cb = slider.colors;
            cb.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
            slider.colors = cb;
            if (onChange != null) slider.onValueChanged.AddListener(v => onChange(v));
            Size(go.GetComponent<RectTransform>(), -1, height, 1);
            return slider;
        }

        /// <summary>A row of options; the chosen one is marked with a raised fill and a chalk underline
        /// (not the yellow, which is kept for actions).</summary>
        public static void Choice(Transform parent, string[] options, int selected, Action<int> onPick, float height = 46, float fontSize = 19)
        {
            var row = Rect(parent, "Choice");
            Row(row, 8).childForceExpandWidth = true;
            Size(row, -1, height);
            for (int i = 0; i < options.Length; i++)
            {
                int idx = i;
                var b = Button(row, options[i], () => onPick(idx), i == selected ? Panel3 : ButtonColor, height, fontSize, null, Sound.Select);
                Size(b, 0, height, 1);
                if (i == selected)
                {
                    var mark = Box(b.transform, Text, "Chosen");
                    mark.raycastTarget = false;
                    Pin(mark.rectTransform, bottom: true, thickness: 3);
                }
            }
        }

        /// <summary>An On/Off switch built from <see cref="Choice"/>.</summary>
        public static void Switch(Transform parent, bool on, Action<bool> onChange, float height = 46) =>
            Choice(parent, new[] { "Off", "On" }, on ? 1 : 0, i => onChange(i == 1), height);

        public static TMP_InputField Input(Transform parent, string placeholder, float height = 50)
        {
            var go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = Panel2;
            var input = go.GetComponent<TMP_InputField>();
            input.textComponent.fontSize = 22;
            input.textComponent.color = Text;
            input.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            var ph = (TextMeshProUGUI)input.placeholder;
            ph.text = placeholder;
            ph.fontSize = 22;
            ph.color = Muted;
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            input.characterLimit = 40;
            Size(go.GetComponent<RectTransform>(), -1, height);
            return input;
        }

        /// <summary>Dropdown; pass sprites (same length as options, entries may be null) to show an icon per option.</summary>
        public static TMP_Dropdown Dropdown(Transform parent, List<string> options, float height = 50, List<Sprite> sprites = null)
        {
            var go = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = Panel2;
            var dd = go.GetComponent<TMP_Dropdown>();
            var template = (RectTransform)go.transform.Find("Template");
            var item = (RectTransform)template.Find("Viewport/Content/Item");

            if (sprites != null)
            {
                // Caption icon on the left of the closed dropdown
                var cap = Box(go.transform, Color.white, "Caption Image");
                cap.preserveAspect = true;
                cap.raycastTarget = false;
                var crt = cap.rectTransform;
                crt.anchorMin = new Vector2(0, 0.5f);
                crt.anchorMax = new Vector2(0, 0.5f);
                crt.pivot = new Vector2(0, 0.5f);
                crt.anchoredPosition = new Vector2(12, 0);
                crt.sizeDelta = new Vector2(42, 28);
                dd.captionImage = cap;
                dd.captionText.rectTransform.offsetMin = new Vector2(64, dd.captionText.rectTransform.offsetMin.y);

                // Item icon in each list entry
                var icon = Box(item, Color.white, "Item Image");
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var irt = icon.rectTransform;
                irt.anchorMin = new Vector2(0, 0.5f);
                irt.anchorMax = new Vector2(0, 0.5f);
                irt.pivot = new Vector2(0, 0.5f);
                irt.anchoredPosition = new Vector2(26, 0);
                irt.sizeDelta = new Vector2(36, 24);
                dd.itemImage = icon;
                dd.itemText.rectTransform.offsetMin = new Vector2(72, dd.itemText.rectTransform.offsetMin.y);
            }

            dd.ClearOptions();
            var data = new List<TMP_Dropdown.OptionData>();
            for (int i = 0; i < options.Count; i++)
                data.Add(new TMP_Dropdown.OptionData(options[i], sprites != null && i < sprites.Count ? sprites[i] : null, Color.white));
            dd.AddOptions(data);
            dd.captionText.fontSize = 22;
            dd.captionText.color = Text;
            dd.itemText.fontSize = 20;
            dd.itemText.color = Text;

            template.sizeDelta = new Vector2(template.sizeDelta.x, 420);
            template.GetComponent<Image>().color = PanelColor;
            item.sizeDelta = new Vector2(item.sizeDelta.x, 36);
            var content = (RectTransform)template.Find("Viewport/Content");
            content.sizeDelta = new Vector2(content.sizeDelta.x, 36);
            var itemBg = item.Find("Item Background")?.GetComponent<Image>();
            if (itemBg != null) itemBg.color = Panel2;
            var toggle = item.GetComponent<Toggle>();
            if (toggle != null)
            {
                var cb = toggle.colors;
                cb.highlightedColor = new Color(0.75f, 0.75f, 0.75f);
                toggle.colors = cb;
            }
            var arrow = go.transform.Find("Arrow")?.GetComponent<Image>();
            if (arrow != null) arrow.color = Muted;

            AddSounds(dd, Sound.Select);
            Size(go.GetComponent<RectTransform>(), -1, height);
            return dd;
        }

        static readonly Dictionary<string, Sprite> flagCache = new Dictionary<string, Sprite>();

        /// <summary>Flag sprite from Resources/Flags/&lt;code&gt;, or null.</summary>
        public static Sprite FlagSprite(string code) => LoadSprite("Flags/" + code, code);

        /// <summary>Trophy icon from Resources/Trophies (rendered from the Blender models). Falls back to the medal.</summary>
        public static Sprite TrophySprite(string icon)
        {
            if (string.IsNullOrEmpty(icon)) icon = "Medal";
            return LoadSprite("Trophies/" + icon, icon) ?? (icon != "Medal" ? LoadSprite("Trophies/Medal", "Medal") : null);
        }

        /// <summary>Loads a sprite from Resources, creating one from the texture if it was imported as a plain texture. Cached.</summary>
        static Sprite LoadSprite(string path, string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (flagCache.TryGetValue(path, out var s)) return s;
            s = Resources.Load<Sprite>(path);
            if (s == null)
            {
                var tex = Resources.Load<Texture2D>(path);
                if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            flagCache[path] = s;
            return s;
        }

        /// <summary>Club crest sprite, or null if the club has none.</summary>
        public static Sprite CrestSprite(ClubData club) =>
            club == null || string.IsNullOrEmpty(club.crest) ? null : LoadSprite("Crests/" + club.crest, club.crest);

        /// <summary>The club crest at the given size, or a colour swatch in the club colours if there is no crest.</summary>
        public static Image Crest(Transform parent, ClubData club, float size)
        {
            var sprite = CrestSprite(club);
            if (sprite != null) return Icon(parent, sprite, size);
            var swatch = Box(parent, club != null ? Hex(club.primaryColour) : Panel3, "Swatch");
            swatch.raycastTarget = false;
            Size(swatch, size * 0.7f, size * 0.85f);
            if (club != null)
            {
                var stripe = Box(swatch.transform, Hex(club.secondaryColour), "Stripe");
                stripe.raycastTarget = false;
                var r = stripe.rectTransform;
                r.anchorMin = new Vector2(0.4f, 0); r.anchorMax = new Vector2(0.6f, 1);
                r.offsetMin = r.offsetMax = Vector2.zero;
            }
            return swatch;
        }

        /// <summary>A square image (trophy icon etc.), aspect preserved.</summary>
        public static Image Icon(Transform parent, Sprite sprite, float size, Color? tint = null)
        {
            var img = Box(parent, tint ?? Color.white, "Icon");
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (sprite == null) img.color = new Color(0, 0, 0, 0);
            Size(img, size, size);
            return img;
        }

        /// <summary>A flag image of the given height, laid out at roughly 3:2.</summary>
        public static Image Flag(Transform parent, Sprite sprite, float height = 28)
        {
            var img = Box(parent, sprite != null ? Color.white : Panel3, "Flag");
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            Size(img, height * 1.5f, height);
            return img;
        }

        /// <summary>A team's badge about `size` wide: the flag for a national team ("nat:xx"), the club crest otherwise.</summary>
        public static Image TeamBadge(Transform parent, string teamId, float size)
        {
            if (NationTeams.IsNation(teamId)) return Flag(parent, FlagSprite(NationTeams.Code(teamId)), size / 1.5f);
            var db = GameApp.Instance != null ? GameApp.Instance.Db : null;
            return Crest(parent, db?.Club(teamId), size);
        }

        /// <summary>Vertical scroll view; returns the content transform (has a vertical layout).</summary>
        public static RectTransform Scroll(Transform parent, float spacing = 6)
        {
            var go = DefaultControls.CreateScrollView(new DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            var sr = go.GetComponent<ScrollRect>();
            sr.horizontal = false;
            sr.scrollSensitivity = 40;
            sr.movementType = ScrollRect.MovementType.Clamped;
            if (sr.horizontalScrollbar != null) UnityEngine.Object.Destroy(sr.horizontalScrollbar.gameObject);
            sr.horizontalScrollbar = null;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            if (sr.verticalScrollbar != null)
            {
                sr.verticalScrollbar.GetComponent<Image>().color = Panel2;
                sr.verticalScrollbar.handleRect.GetComponent<Image>().color = Panel3;
            }

            var content = sr.content;
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var col = Column(content, spacing, 0);
            col.padding.right = 14;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Size(go.GetComponent<RectTransform>(), -1, -1, 1, 1);
            return content;
        }
    }

    /// <summary>Physical-feeling hover on buttons: a slight lift and a floodlight underline. Never blocks input.</summary>
    public class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        Button button;
        Image underline;
        bool over;
        float t;

        public void Init(Button b, TextMeshProUGUI label)
        {
            button = b;
            underline = Ui.Box(transform, Ui.Accent, "Underline");
            underline.raycastTarget = false;
            Ui.Pin(underline.rectTransform, bottom: true, thickness: 3);
            underline.rectTransform.localScale = new Vector3(0, 1, 1);
        }

        public void OnPointerEnter(PointerEventData e) => over = true;
        public void OnPointerExit(PointerEventData e) => over = false;
        void OnDisable() { over = false; t = 0; Apply(); }

        void Update()
        {
            bool on = over && button != null && button.interactable && Prefs.Current.hoverEffects;
            float target = on ? 1 : 0;
            if (Mathf.Approximately(t, target)) return;
            t = Mathf.MoveTowards(t, target, Time.unscaledDeltaTime / 0.12f);
            Apply();
        }

        void Apply()
        {
            float e = 1 - (1 - t) * (1 - t);
            transform.localScale = Vector3.one * (1 + 0.02f * e);
            if (underline != null)
            {
                // On a yellow (primary) button the underline is drawn in ink so it still shows.
                bool primary = button != null && button.targetGraphic is Image img && img.color == Ui.ButtonPrimary;
                underline.color = primary ? Ui.Ink : Ui.Accent;
                underline.rectTransform.localScale = new Vector3(e, 1, 1);
            }
        }
    }

    public class HoverSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public Selectable target;
        public void OnPointerEnter(PointerEventData e)
        {
            if (target == null || target.interactable) Sfx.Play(Sound.Hover);
        }
        public void OnPointerClick(PointerEventData e)
        {
            // Dropdowns open on click; give them the same tactile feedback as buttons
            if (target is TMP_Dropdown && target.interactable) Sfx.Play(Sound.Select);
        }
    }

    /// <summary>Hover tooltip. Add to any raycast-target UI element and set text.</summary>
    public class Tooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [TextArea] public string text;
        public void OnPointerEnter(PointerEventData e) => TooltipLayer.Show(text);
        public void OnPointerExit(PointerEventData e) => TooltipLayer.Hide();
        void OnDisable() => TooltipLayer.Hide();
    }

    public class TooltipLayer : MonoBehaviour
    {
        static TooltipLayer instance;
        RectTransform panel;
        TextMeshProUGUI label;
        RectTransform canvasRect;

        public static void Create(RectTransform canvasRoot)
        {
            var host = Ui.Rect(canvasRoot, "TooltipLayer");
            Ui.Fill(host);
            instance = host.gameObject.AddComponent<TooltipLayer>();
            instance.canvasRect = canvasRoot;

            var bg = Ui.Box(host, new Color(0.03f, 0.06f, 0.045f, 0.97f), "Tooltip");
            bg.raycastTarget = false;
            var edge = Ui.Box(bg.transform, Ui.Accent, "Edge");
            edge.raycastTarget = false;
            Ui.Pin(edge.rectTransform, left: true, thickness: 3);
            instance.panel = bg.rectTransform;
            instance.panel.pivot = new Vector2(0, 1);
            instance.panel.anchorMin = instance.panel.anchorMax = new Vector2(0, 0);
            var col = Ui.Column(bg, 0, 12);
            col.childControlWidth = true;
            var fit = bg.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            instance.label = Ui.Label(bg.transform, "", 19);
            Ui.Size(instance.label, 380);
            bg.gameObject.SetActive(false);
        }

        public static void Show(string text)
        {
            if (instance == null || string.IsNullOrEmpty(text)) return;
            instance.label.text = text;
            instance.panel.gameObject.SetActive(true);
            instance.panel.SetAsLastSibling();
            instance.Follow();
        }

        public static void Hide()
        {
            if (instance != null && instance.panel != null) instance.panel.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (panel.gameObject.activeSelf) Follow();
        }

        void Follow()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, mouse.position.ReadValue(), null, out var local);
            var size = canvasRect.rect.size;
            var p = local + size * 0.5f + new Vector2(18, -18);
            float w = panel.rect.width, h = panel.rect.height;
            if (p.x + w > size.x) p.x = size.x - w - 8;
            if (p.y - h < 0) p.y = h + 8;
            panel.anchoredPosition = p;
        }
    }
}
