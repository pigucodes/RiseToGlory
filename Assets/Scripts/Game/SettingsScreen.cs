using System;
using System.Collections.Generic;
using System.Linq;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;

namespace RiseToGlory.Game
{
    /// <summary>Settings: Audio, Gameplay and Display tabs. Changes apply and save immediately.</summary>
    public class SettingsScreen : ScreenBase
    {
        readonly Action back;
        int tab;
        static readonly string[] Tabs = { "Audio", "Gameplay", "Display" };

        public SettingsScreen(Action back) { this.back = back; }

        GameSettings S => Prefs.Current;

        public override void Build(RectTransform root)
        {
            var page = Ui.Fill(Ui.Rect(root, "Settings"), 40);
            Ui.Column(page, 18);

            var header = Ui.Rect(page, "Header");
            Ui.Row(header, 20);
            Ui.Size(Ui.Display(header, "Settings", 56, Ui.Accent, TextAlignmentOptions.Left, true, true), -1, -1, 1);
            Ui.Size(Ui.Button(header, "Back  (Esc)", Back, Ui.ButtonColor, 50, 20, null, Sound.Back), 200);

            var tabs = Ui.Rect(Holder(page, false), "Tabs");
            Ui.Size(tabs, 720);
            Ui.Column(tabs, 0);
            Ui.Choice(tabs, Tabs.Select((t, i) => $"{i + 1}  {t}").ToArray(), tab, i => { tab = i; App.Show(this); }, 52, 21);

            var panel = Ui.Panel(Holder(page, true), "Content", null, 14, 28);
            Ui.Size(panel, 1100, -1, 0, 1);
            switch (tab)
            {
                case 0: Audio(panel.transform); break;
                case 1: Gameplay(panel.transform); break;
                default: Display(panel.transform); break;
            }
        }

        /// <summary>A row wrapper so a child keeps its own width (a parent column would stretch it).</summary>
        static Transform Holder(Transform page, bool fillHeight)
        {
            var h = Ui.Rect(page, "Holder");
            var r = Ui.Row(h, 0, 0, TextAnchor.UpperLeft);
            r.childForceExpandHeight = fillHeight;
            if (fillHeight) Ui.Size(h, -1, -1, 1, 1);
            return h;
        }

        // ------------------------------------------------------------------ tabs

        void Audio(Transform p)
        {
            Ui.Header(p, "Volume", "Drag to adjust. Each sound type has its own level.", Ui.Text, 20);
            VolumeRow(p, "Master", S.master, v => { S.master = v; Radio.ApplyVolume(); }, Sound.Confirm);
            VolumeRow(p, "UI clicks", S.ui, v => S.SetCategory(SoundCategory.UI, v), Sound.Click);
            VolumeRow(p, "Whistle", S.whistle, v => S.SetCategory(SoundCategory.Whistle, v), Sound.Whistle);
            VolumeRow(p, "Crowd", S.crowd, v => S.SetCategory(SoundCategory.Crowd, v), Sound.Chance);
            VolumeRow(p, "Moments", S.moments, v => S.SetCategory(SoundCategory.Moments, v), Sound.StatUp,
                "Stat ups, fanfares, events and bad news.");
            VolumeRow(p, "Radio", S.radio, v => { S.SetCategory(SoundCategory.Radio, v); Radio.ApplyVolume(); }, null);

            var failedSongs = Radio.FailedTitles.ToList();
            string radioSub = !Radio.HasSongs ? "No songs yet. Drop .ogg, .mp3 or .wav files in the Radio folder; new songs are picked up within a few seconds."
                : $"{Radio.SongCount} song{(Radio.SongCount == 1 ? "" : "s")} found, played shuffled." +
                  (failedSongs.Count > 0 ? $" Couldn't play: {string.Join(", ", failedSongs.Take(3))}{(failedSongs.Count > 3 ? $" and {failedSongs.Count - 3} more" : "")}." : "");
            Ui.Header(p, "Radio", radioSub, Ui.Text, 20);
            var radioRow = Row(p, "Songs folder", $"Also played: {Radio.ProjectFolder}");
            Ui.Size(Ui.Button(radioRow, "Open folder", () => Application.OpenURL(new System.Uri(Radio.SaveFolder).AbsoluteUri), Ui.ButtonColor, 44, 18, Radio.SaveFolder, Sound.Select), 220);
            Ui.Size(Ui.Button(radioRow, "Look for new songs", () => { Radio.Rescan(); App.Show(this); }, Ui.ButtonColor, 44, 18, null, Sound.Select), 260);
            Ui.Size(Ui.Rect(radioRow, "Fill"), -1, -1, 1);

            Ui.Header(p, "Skipping", null, Ui.Text, 20);
            SwitchRow(p, "Quiet when skipping", S.quietWhenSkipping, on => S.quietWhenSkipping = on,
                "No whistles or crowd when you skip a match, so skipping through weeks stays calm.");
        }

        void Gameplay(Transform p)
        {
            Ui.Header(p, "Matches", null, Ui.Text, 20);
            ChoiceRow(p, "Ticker speed", new[] { "Normal", "Fast", "Very fast" }, S.tickerSpeed, i => S.tickerSpeed = i,
                "How fast the live match ticker plays. You can still change it during a match with 1-3.");
            SwitchRow(p, "Skip match ticker", S.skipTicker, on => S.skipTicker = on,
                "Go straight to the result instead of watching the live ticker.");
            Ui.Header(p, "Career", null, Ui.Text, 20);
            ChoiceRow(p, "Events", new[] { "Off", "Rare", "Normal", "Often" }, S.events, i => S.events = i,
                "How often something happens between training and the match: a choice to make, on its own card.");
            Ui.Header(p, "Saving", null, Ui.Text, 20);
            SwitchRow(p, "Autosave", S.autosave, on => S.autosave = on,
                "Save after every week. When off, your career is only saved with Save & Menu.");
        }

        void Display(Transform p)
        {
            Ui.Header(p, "Window", null, Ui.Text, 20);
            ChoiceRow(p, "Mode", new[] { "Fullscreen", "Borderless", "Windowed" }, (int)S.windowMode, i =>
            {
                S.windowMode = (WindowMode)i;
                Prefs.ApplyDisplay();
            }, "Borderless windowed fills the screen but lets you alt-tab instantly.");

            var res = Resolutions();
            int current = res.FindIndex(r => r.x == S.width && r.y == S.height);
            var labels = res.Select(r => r.x == 0 ? "Native" : $"{r.x}x{r.y}").ToArray();
            ChoiceRow(p, "Resolution", labels, Mathf.Max(0, current), i =>
            {
                S.width = res[i].x;
                S.height = res[i].y;
                Prefs.ApplyDisplay();
            });

            Ui.Header(p, "Interface", null, Ui.Text, 20);
            SwitchRow(p, "Hover effects", S.hoverEffects, on => S.hoverEffects = on,
                "Buttons lift and underline when the mouse is over them.");
        }

        /// <summary>"Native" plus up to five common 16:9-ish sizes the monitor supports, largest first.</summary>
        static List<Vector2Int> Resolutions()
        {
            var list = new List<Vector2Int> { Vector2Int.zero };
            var seen = new HashSet<Vector2Int>();
            foreach (var r in Screen.resolutions.OrderByDescending(r => r.width * r.height))
            {
                var v = new Vector2Int(r.width, r.height);
                if (v.x < 1280 || !seen.Add(v)) continue;
                float aspect = v.x / (float)v.y;
                if (aspect < 1.5f || aspect > 1.8f) continue;
                list.Add(v);
                if (list.Count >= 6) break;
            }
            return list;
        }

        // ------------------------------------------------------------------ rows

        Transform Row(Transform p, string name, string tip)
        {
            var row = Ui.Rect(p, name);
            Ui.Row(row, 18);
            Ui.Size(row, -1, 48);
            var label = Ui.Label(row, name, 21);
            Ui.Size(label, 280);
            if (!string.IsNullOrEmpty(tip))
            {
                label.raycastTarget = true;
                label.gameObject.AddComponent<Tooltip>().text = tip;
            }
            return row;
        }

        void VolumeRow(Transform p, string name, float value, Action<float> set, Sound? test, string tip = null)
        {
            var row = Row(p, name, tip);
            var pct = Ui.Display(row, Pct(value), 22, Ui.Text, TextAlignmentOptions.Right, true, true);
            Ui.Slider(row, value, 0, 1, false, v =>
            {
                set(v);
                pct.text = Pct(v);
                Prefs.Save();
            });
            Ui.Size(pct, 70);
            pct.transform.SetAsLastSibling();
            if (test.HasValue)
            {
                var s = test.Value;
                Ui.Size(Ui.Button(row, "Test", () => Sfx.Play(s), Ui.ButtonColor, 40, 17, null, Sound.Select), 90);
            }
            else Ui.Size(Ui.Rect(row, "NoTest"), 90, 40);
        }

        static string Pct(float v) => $"{Mathf.RoundToInt(v * 100)}%";

        void SwitchRow(Transform p, string name, bool on, Action<bool> set, string tip = null)
        {
            var row = Row(p, name, tip);
            var holder = Ui.Rect(row, "Switch");
            Ui.Column(holder, 0);
            Ui.Size(holder, 260);
            Ui.Switch(holder, on, v => { set(v); Prefs.Save(); App.Show(this); });
            Ui.Size(Ui.Rect(row, "Fill"), -1, -1, 1);
        }

        void ChoiceRow(Transform p, string name, string[] options, int selected, Action<int> pick, string tip = null)
        {
            var row = Row(p, name, tip);
            var holder = Ui.Rect(row, "Options");
            Ui.Column(holder, 0);
            Ui.Size(holder, -1, -1, 1);
            Ui.Choice(holder, options, selected, i => { pick(i); Prefs.Save(); App.Show(this); });
        }

        // ------------------------------------------------------------------ keys

        void Back()
        {
            Prefs.Save();
            back?.Invoke();
        }

        public override bool OnBack() { Back(); return true; }

        public override bool OnNumber(int n)
        {
            if (n < 1 || n > Tabs.Length) return false;
            tab = n - 1;
            App.Show(this);
            return true;
        }
    }
}
