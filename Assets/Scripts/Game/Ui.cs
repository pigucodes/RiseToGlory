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
        // "Floodlit matchday" palette (see Core/Palette.cs). Accent is the floodlight signal colour.
        public static readonly Color Bg = Hex(Palette.Night);
        public static readonly Color PanelColor = Hex(Palette.Panel);
        public static readonly Color Panel2 = Hex(Palette.Panel2);
        public static readonly Color Panel3 = Hex(Palette.Track);
        public static readonly Color Accent = Hex(Palette.Signal);
        public static readonly Color Text = Hex(Palette.Chalk);
        public static readonly Color Muted = Hex(Palette.ChalkDim);
        public static readonly Color Good = Hex(Palette.Grass);
        public static readonly Color Bad = Hex(Palette.Card);
        public static readonly Color Warn = Hex(Palette.Amber);
        public static readonly Color ButtonColor = Hex(Palette.Ghost);
        public static readonly Color ButtonPrimary = Hex(Palette.Signal);
        public static readonly Color Ink = Hex(Palette.SignalInk);

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        public static Color ReadableOn(Color bg)
        {
            float lum = 0.299f * bg.r + 0.587f * bg.g + 0.114f * bg.b;
            return lum > 0.6f ? Ink : Text;
        }

        public static Color StatColour(int v)
        {
            if (v >= 80) return Good;
            if (v >= 70) return Hex("#A6D96A");
            if (v >= 60) return Accent;
            if (v >= 50) return Warn;
            return Bad;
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

        public static Image Panel(Transform parent, string name = "Panel", Color? colour = null, float spacing = 10, int pad = 18)
        {
            var img = Box(parent, colour ?? Ui.PanelColor, name);
            Column(img, spacing, pad);
            return img;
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

        public static Button Button(Transform parent, string label, Action onClick, Color? colour = null, float height = 50, float fontSize = 22, string tooltip = null, Sound? sound = null)
        {
            var clickSound = sound ?? (colour.HasValue && colour.Value == ButtonPrimary ? Sound.Confirm : Sound.Click);
            var img = Box(parent, colour ?? Ui.ButtonColor, "Button");
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.82f, 0.82f, 0.82f);
            cb.pressedColor = new Color(0.65f, 0.65f, 0.65f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
            btn.colors = cb;
            AddSounds(btn, clickSound);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            Size(img, -1, height);

            var t = Label(img.transform, label, fontSize, ReadableOn(colour ?? Ui.ButtonColor), FontStyles.Bold, TextAlignmentOptions.Center);
            Fill(t.rectTransform, 6);
            if (!string.IsNullOrEmpty(tooltip)) img.gameObject.AddComponent<Tooltip>().text = tooltip;
            return btn;
        }

        /// <summary>Hover tick and a click sound for any selectable (buttons, rows, dropdowns).</summary>
        public static void AddSounds(Selectable sel, Sound click)
        {
            sel.gameObject.AddComponent<HoverSound>().target = sel;
            if (sel is Button b) b.onClick.AddListener(() => Sfx.Play(click));
            else if (sel is TMP_Dropdown d) d.onValueChanged.AddListener(_ => Sfx.Play(click));
        }

        public static void Bar(Transform parent, float value01, Color colour, float height = 10)
        {
            var bg = Box(parent, Panel3, "Bar");
            Size(bg, -1, height, 1);
            var fill = Box(bg.transform, colour, "Fill");
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(value01), 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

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

            var bg = Ui.Box(host, new Color(0.05f, 0.06f, 0.08f, 0.97f), "Tooltip");
            bg.raycastTarget = false;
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
