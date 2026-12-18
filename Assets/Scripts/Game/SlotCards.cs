using System;
using RiseToGlory.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RiseToGlory.Game
{
    /// <summary>Save-slot cards for the main menu and the secrets menu: crest, player, overall, club and season,
    /// or "New career" for an empty slot. Delete asks for a second click.</summary>
    public static class SlotCards
    {
        /// <param name="pendingDelete">The slot waiting for its delete confirmation, or -1.</param>
        public static void Build(Transform parent, int firstSlot, int count, int pendingDelete, Color edge,
            Action<int> onOpen, Action<int> onDelete)
        {
            var db = GameApp.Instance.Db;
            for (int i = 0; i < count; i++)
            {
                int slot = firstSlot + i;
                var save = SaveSystem.Peek(slot);
                bool damaged = save == null && SaveSystem.HasSave(slot);   // file there but unreadable
                var card = Ui.Box(parent, save != null ? Ui.Panel2 : Ui.Tint(0.03f), $"Slot{slot}");
                Ui.Row(card, 18, 0, TextAnchor.MiddleLeft).padding = new RectOffset(26, 16, 10, 10);
                Ui.Size(card, -1, 112);
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                var cb = btn.colors;
                cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
                btn.colors = cb;
                Ui.AddSounds(btn, save != null ? Sound.Confirm : Sound.Select);
                btn.onClick.AddListener(() => onOpen(slot));
                var stripe = Ui.Box(card.transform, save != null ? edge : new Color(edge.r, edge.g, edge.b, 0.25f), "Edge");
                stripe.raycastTarget = false;
                Ui.Pin(stripe.rectTransform, left: true, thickness: 5);

                Ui.Size(Ui.Display(card.transform, $"{i + 1}", 40, Ui.Muted, TextAlignmentOptions.Center, true, true), 36);

                if (damaged)
                {
                    var bad = Ui.Rect(card.transform, "Damaged");
                    Ui.Column(bad, 0, 0, TextAnchor.MiddleLeft);
                    Ui.Size(bad, -1, -1, 1);
                    Ui.Display(bad, "Damaged save", 30, Ui.Bad);
                    Ui.Label(bad, "This file couldn't be read. Delete it to use the slot again.", 17, Ui.Muted);
                    DeleteButton(card.transform, slot, pendingDelete, onDelete);
                    continue;
                }

                if (save == null)
                {
                    var empty = Ui.Rect(card.transform, "Empty");
                    Ui.Column(empty, 0, 0, TextAnchor.MiddleLeft);
                    Ui.Size(empty, -1, -1, 1);
                    Ui.Display(empty, "New career", 30, Ui.Text);
                    Ui.Label(empty, "Empty slot", 17, Ui.Muted);
                    continue;
                }

                var saveDb = GameApp.Instance.DatabaseFor(save.eraId) ?? db;
                var club = saveDb.Club(save.clubId);
                if (club != null) Ui.Crest(card.transform, club, 72);
                var info = Ui.Rect(card.transform, "Info");
                Ui.Column(info, 2, 0, TextAnchor.MiddleLeft);
                Ui.Size(info, -1, -1, 1);
                Ui.Display(info, save.player.name, 30, Ui.Text, TextAlignmentOptions.Left, true, true);
                string status = save.status == CareerStatus.Retired ? "Retired"
                    : save.managerMode ? (save.manager.unemployed ? "Manager  ·  out of work" : $"Manager  ·  age {save.player.age}")
                    : $"Age {save.player.age}  ·  {save.player.position}";
                if (!string.IsNullOrEmpty(save.eraId) && saveDb.Era != null) status = saveDb.Era.name + "  ·  " + status;
                Ui.Label(info, status, 18, Ui.Muted);
                Ui.Label(info, $"{club?.name ?? save.clubId}  ·  {save.seasonYear}/{(save.seasonYear + 1) % 100:00}", 18, Ui.Muted);

                int ovr = save.managerMode ? save.manager.reputation : Ratings.Overall(save.player.attributes, save.player.position);
                var ovrCol = Ui.Rect(card.transform, "Ovr");
                Ui.Column(ovrCol, 0, 0, TextAnchor.MiddleCenter);
                Ui.Size(ovrCol, 90);
                Ui.Display(ovrCol, $"{ovr}", 48, Ui.Text, TextAlignmentOptions.Center, true, true);
                Ui.Display(ovrCol, save.managerMode ? "REP" : "OVR", 15, Ui.Muted, TextAlignmentOptions.Center);

                DeleteButton(card.transform, slot, pendingDelete, onDelete);
            }
        }

        static void DeleteButton(Transform card, int slot, int pendingDelete, Action<int> onDelete)
        {
            bool confirming = pendingDelete == slot;
            var del = Ui.Button(card, confirming ? "Sure?" : "Delete", () => onDelete(slot),
                confirming ? Ui.Bad : Ui.ButtonColor, 40, 16, confirming ? "Click again to delete this career for good." : "Delete this career", Sound.Back);
            Ui.Size(del, 100, 40);
        }
    }
}
