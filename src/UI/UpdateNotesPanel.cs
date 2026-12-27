using System;
using System.Collections.Generic;
using ColossalFramework.PlatformServices;
using ColossalFramework.UI;
using GantryTool.Data;
using UnityEngine;

namespace GantryTool.UI
{
    /// <summary>
    /// "What's new" popup, shown once on the first city load after an update. Players who already used the mod
    /// (a settings file, or gantries in the city) see it; brand-new players don't. Never blocks loading.
    /// </summary>
    public sealed class UpdateNotesPanel : UIPanel
    {
        /// <summary>The release these notes describe; bump it with new notes.</summary>
        public const string NotesVersion = "2.1.1";

        /// <summary>The release before it: whoever closed its notes only sees what's new since.</summary>
        private const string PreviousVersion = "2.1";

        private const string ChangeNotesUrl = "https://steamcommunity.com/sharedfiles/filedetails/changelog/3814479293";
        private const float PanelWidth = 460f;
        private const float Margin = 16f;

        private static readonly string[][] Notes =
        {
            new[] { "Full-width exit numbers", "right across the top of a sign, as in Washington State. Click the exit number and choose Full width." },
            new[] { "Washington signs", "a ready-made exit sign, and the state route shield for any US sign." },
            new[] { "Fixes", "road names across the signs stay sharp from far away and can go on both sides, and signs for two roads put the exit on the side it's really on." }
        };

        private static readonly string[][] PreviousNotes =
        {
            new[] { "More countries", "Spanish, South Korean and Chinese guide signs, and Chinese, Japanese and Korean text on any country's." },
            new[] { "Variable speed limits", "cars can now obey the lower speeds in heavy traffic (needs TM:PE). Turn it on in a gantry's Signals tab." },
            new[] { "More for your signs", "pictures on top for graffiti or wear, a colour wheel, left exit tabs, and flashing lamps on signals." },
            new[] { "At night", "guide signs are dimmer and their lamps come on by themselves. Set the glow in the options." },
            new[] { "Can't find the button?", "the options can change the shortcut and always show the floating button." }
        };

        /// <summary>What to tell a player who last closed the notes of this release ("" for none).</summary>
        public static List<string[]> NotesFor(string lastSeen)
        {
            var notes = new List<string[]>(Notes);
            if (lastSeen != PreviousVersion)
            {
                notes.AddRange(PreviousNotes);
            }

            return notes;
        }

        /// <summary>Shows the notes if this player hasn't seen them yet. Call after the city has loaded.</summary>
        public static void ShowIfNew()
        {
            try
            {
                Settings s = Settings.Current;
                if (s.LastSeenNotes == NotesVersion)
                {
                    return;
                }

                if (!Settings.FileExisted && GantryManager.Count == 0)
                {
                    return; // looks like a new player: nothing "new" to tell them yet (asked again next load)
                }

                UIView.GetAView().AddUIComponent(typeof(UpdateNotesPanel));
                Log.Info("Showing what's new in " + NotesVersion);
            }
            catch (Exception e)
            {
                Log.Error("What's new popup failed", e);
            }
        }

        public override void Awake()
        {
            base.Awake();
            name = "GantryToolWhatsNew";
            backgroundSprite = "MenuPanel2";
            width = PanelWidth;

            var title = UIUtils.CreateLabel(this, "Gantry and Signs Tool " + NotesVersion, 1.1f);
            title.relativePosition = new Vector3(Margin, 12f);

            var drag = AddUIComponent<UIDragHandle>();
            drag.size = new Vector2(PanelWidth, 40f);
            drag.relativePosition = Vector3.zero;
            drag.target = this;

            float y = 52f;
            foreach (string[] note in NotesFor(Settings.Current.LastSeenNotes))
            {
                var label = UIUtils.CreateLabel(this, "", 0.8f);
                label.processMarkup = true;
                label.autoSize = false;
                label.wordWrap = true;
                label.width = PanelWidth - 2f * Margin;
                label.autoHeight = true;
                label.text = "<color #ffcc66>" + note[0] + ":</color> " + note[1];
                label.relativePosition = new Vector3(Margin, y);
                // At least the lines the text needs at about 60 characters each, in case it isn't measured yet.
                int lines = (note[0].Length + note[1].Length + 2 + 59) / 60;
                y += Mathf.Max(label.height, lines * 16f) + 8f;
            }

            y += 8f;
            float buttonWidth = (PanelWidth - 2f * Margin - 8f) / 2f;
            var notes = CreateButton("Full change notes", buttonWidth, OpenChangeNotes);
            notes.relativePosition = new Vector3(Margin, y);
            var ok = CreateButton("Got it", buttonWidth, Close);
            ok.relativePosition = new Vector3(Margin + buttonWidth + 8f, y);

            height = y + 28f + Margin;
        }

        public override void Start()
        {
            base.Start();
            UIView view = GetUIView();
            relativePosition = new Vector3(Mathf.Round((view.fixedWidth - width) / 2f), Mathf.Round((view.fixedHeight - height) / 2f));
            BringToFront();
        }

        private UIButton CreateButton(string text, float w, Action onClick)
        {
            var b = AddUIComponent<UIButton>();
            b.text = text;
            b.textScale = 0.85f;
            b.normalBgSprite = "ButtonMenu";
            b.hoveredBgSprite = "ButtonMenuHovered";
            b.pressedBgSprite = "ButtonMenuPressed";
            b.size = new Vector2(w, 32f);
            b.eventClick += (c, p) => onClick();
            return b;
        }

        private void OpenChangeNotes()
        {
            try
            {
                if (PlatformService.platformType == PlatformType.Steam && PlatformService.IsOverlayEnabled())
                {
                    PlatformService.ActivateGameOverlayToWebPage(ChangeNotesUrl);
                }
                else
                {
                    Application.OpenURL(ChangeNotesUrl);
                }
            }
            catch (Exception e)
            {
                Log.Error("Opening the change notes failed", e);
            }

            Close();
        }

        private void Close()
        {
            try
            {
                Settings.Current.LastSeenNotes = NotesVersion;
                Settings.Current.Save();
            }
            catch (Exception e)
            {
                Log.Error("Saving what's new state failed", e);
            }

            Destroy(gameObject);
        }
    }
}
