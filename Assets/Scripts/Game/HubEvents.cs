using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>
    /// Events as full-screen cards: a coloured band and picture for the kind of event, the story, and each choice with a
    /// preview of what it will do. After a choice the same card shows what happened, then Space carries on.
    /// </summary>
    public partial class HubScreen
    {
        bool showEventResult;   // the card is showing what the last choice did
        string resultCategory;  // the category of the event whose result is showing

        bool EventCardUp => showEventResult || (S.phase == Phase.Event && C.PendingEvent() != null);

        static readonly Dictionary<string, (string label, string hex)> Kinds = new Dictionary<string, (string, string)>
        {
            { "training", ("Training", "#3FA34D") },
            { "club", ("Club", "") },                 // the club's own colour
            { "media", ("Media", "#E0A100") },
            { "personal", ("Off the pitch", "#8E6CCF") },
            { "injury", ("Medical", "#D64545") },
            { "rival", ("Your rival", "#E86A1F") },
            { "fans", ("The fans", "#2D9CDB") },
            { "money", ("Business", "#C9A227") },
            { "international", ("International", "#1F6FB2") },
        };

        Color KindColour(string category)
        {
            if (category != null && Kinds.TryGetValue(category, out var k) && k.hex != "") return Ui.Hex(k.hex);
            var club = C.Club;
            return club != null && !string.IsNullOrEmpty(club.primaryColour) ? Ui.Hex(club.primaryColour) : Ui.Accent;
        }

        static string KindLabel(string category) => category != null && Kinds.TryGetValue(category, out var k) ? k.label : "Club";

        void BuildEventCard(RectTransform root)
        {
            var e = C.PendingEvent();
            string category = showEventResult ? resultCategory : e?.category;
            var colour = KindColour(category);

            var page = Ui.Fill(Ui.Rect(root, "EventCard"), 0);
            var backdrop = Ui.Box(page, new Color(0, 0, 0, 0.35f), "Backdrop");
            backdrop.raycastTarget = false;
            Ui.Fill(backdrop.rectTransform);
            backdrop.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
            Ui.Column(page, 0, 0, TextAnchor.MiddleCenter).childForceExpandWidth = false;

            var card = Ui.Panel(page, "Card", null, 0, 0);
            Ui.Size(card, 1240);
            var cardRow = Ui.Row(card, 0, 0, TextAnchor.UpperLeft);
            cardRow.childForceExpandHeight = true;

            // Left: the picture on the event's colour
            var side = Ui.Box(card.transform, colour, "Picture");
            Ui.Size(side, 340, 520);
            Ui.Column(side, 14, 24, TextAnchor.MiddleCenter);
            var kind = Ui.Display(side.transform, KindLabel(category), 22, Ui.ReadableOn(colour), TextAlignmentOptions.Center, true);
            kind.fontStyle |= FontStyles.UpperCase;
            kind.characterSpacing = 6;
            Picture(side.transform, category, 240);

            // Right: the story and the choices (or what happened)
            var body = Ui.Rect(card.transform, "Body");
            var col = Ui.Column(body, 14, 0, TextAnchor.UpperLeft);
            col.padding = new RectOffset(40, 40, 36, 32);
            Ui.Size(body, -1, -1, 1);
            var band = Ui.Box(body, colour, "Band");
            Ui.Size(band, -1, 6);

            if (showEventResult)
            {
                Ui.Display(body, S.lastEventTitle ?? "", 52, Ui.Text, TextAlignmentOptions.Left, true, true);
                if (!string.IsNullOrEmpty(S.lastEventChoice))
                    Ui.Label(body, "You chose: " + S.lastEventChoice, 20, Ui.Muted, FontStyles.Italic);
                string result = S.lastEventResult ?? "";
                int cut = result.LastIndexOf(" (");
                if (cut > 0 && result.EndsWith(")")) result = result.Substring(0, cut);   // the chips show the effects
                Ui.Label(body, result, 26);
                var chips = Ui.Rect(body, "Chips");
                Ui.Row(chips, 10, 0, TextAnchor.MiddleLeft).childForceExpandWidth = false;
                foreach (var chip in S.lastEventChips ?? new List<string>()) Chip(chips, chip, true);
                Motion.Stagger(chips, 0.12f);
                Ui.Size(Ui.Rect(body, "Spacer"), -1, -1, 0, 1);
                Ui.Button(body, "Continue  (Space)", CloseEventCard, Ui.ButtonPrimary, 68, 26, null, Sound.Confirm);
            }
            else if (e != null)
            {
                Ui.Display(body, C.EventText(e.title), 52, Ui.Text, TextAlignmentOptions.Left, true, true);
                Ui.Label(body, C.EventText(e.text), 26);
                Ui.Size(Ui.Rect(body, "Gap"), -1, 8);
                var choices = Ui.Rect(body, "Choices");
                Ui.Column(choices, 10);
                for (int i = 0; i < e.choices.Count; i++)
                {
                    int idx = i;
                    var ch = e.choices[i];
                    var preview = C.EffectChips(ch.effects);
                    string chipLine = preview.Count == 0 ? "No effect"
                        : string.Join("   ", preview.Select(x => $"<color={Ui.ColourTag(ChipColour(x))}>{x}</color>"));
                    var b = Ui.Button(choices, $"<b>{i + 1}</b>    {C.EventText(ch.label)}\n<size=17>{chipLine}</size>", () => DoEvent(idx),
                        Ui.ButtonColor, 78, 23, null, Sound.Select);
                    var t = b.GetComponentInChildren<TextMeshProUGUI>();
                    if (t != null) { t.alignment = TextAlignmentOptions.Left; t.margin = new Vector4(22, 0, 16, 0); }
                }
                Motion.Stagger(choices, 0.06f);
                Ui.Size(Ui.Rect(body, "Spacer"), -1, -1, 0, 1);
                Ui.Label(body, e.choices.Count == 2 ? "Press 1 or 2 to choose" : "Press 1, 2 or 3 to choose", 17, Ui.Muted);
            }
            card.gameObject.AddComponent<SlideIn>().offset = Vector2.zero;
        }

        /// <summary>The player's face for most events, the club's crest for club and business ones, the flag for international ones.</summary>
        void Picture(Transform parent, string category, float size)
        {
            var p = S.player;
            Sprite sprite = null;
            if (category == "club" || category == "money") sprite = Ui.CrestSprite(C.Club);
            else if (category == "international" && App.Db.FlagCode(p.nation) != null) sprite = Ui.FlagSprite(App.Db.FlagCode(p.nation));
            if (sprite != null)
            {
                Ui.Icon(parent, sprite, category == "international" ? size * 0.8f : size);
                return;
            }
            var frame = Ui.Box(parent, new Color(0, 0, 0, 0.18f), "Face");
            Ui.Size(frame, size, size);
            Ui.Fill(Ui.Icon(frame.transform, Art.Portrait(PlayerLook.Of(p), C.Club), size).rectTransform);
        }

        static Color ChipColour(string chip)
        {
            if (chip.Contains("injury") || chip.StartsWith("Out for")) return Ui.Bad;
            if (chip.Contains("Got away")) return Ui.Good;
            if (chip.Contains("+") || chip.EndsWith(" up")) return Ui.Good;
            if (chip.Contains("-") || chip.EndsWith(" down")) return Ui.Bad;
            return Ui.Muted;
        }

        /// <summary>A pill with an effect: green for good, red for bad. The words carry the meaning too.</summary>
        static void Chip(Transform parent, string text, bool big)
        {
            var colour = ChipColour(text);
            var pill = Ui.Box(parent, new Color(colour.r, colour.g, colour.b, 0.18f), "Chip");
            Ui.Row(pill, 0, 0, TextAnchor.MiddleCenter).padding = new RectOffset(16, 16, 8, 8);
            var label = Ui.Label(pill.transform, text, big ? 22 : 17, colour, FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        void CloseEventCard()
        {
            showEventResult = false;
            App.Refresh();
        }
    }
}
