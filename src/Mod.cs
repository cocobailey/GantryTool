using System;
using System.Collections.Generic;
using CitiesHarmony.API;
using ColossalFramework.UI;
using GantryTool.Data;
using GantryTool.Render;
using ICities;

namespace GantryTool
{
    public sealed class Mod : IUserMod
    {
        public const string Version = "2.1.0-dev18";

        public string Name => "Gantry and Signs Tool";

        public string Description => "Place overhead gantries with LED lane signals, speed limits and warnings, and printed highway signs you can design.";

        public void OnEnabled()
        {
            Log.Info("Mod enabled (v" + Version + ")");
            // Defers patching until the CitiesHarmony workshop mod has installed Harmony 2.x.
            HarmonyHelper.DoOnHarmonyReady(Patcher.PatchAll);
        }

        public void OnDisabled()
        {
            if (HarmonyHelper.IsHarmonyInstalled)
            {
                Patcher.UnpatchAll();
            }

            Log.Info("Mod disabled");
        }

        // Labels are kept to one short line: the slider/checkbox templates have a fixed-height label slot,
        // and wrapped text overlaps the control. Longer explanations go in tooltips.
        public void OnSettingsUI(UIHelperBase helper)
        {
            try
            {
                Settings s = Settings.Current;

                UIHelperBase openGroup = helper.AddGroup("Opening the tool");
                var keyDrop = (UIDropDown)openGroup.AddDropdown("Keyboard shortcut", GantryTool.Tool.HotkeyListener.Choices,
                    Math.Min((int)s.Hotkey, GantryTool.Tool.HotkeyListener.Choices.Length - 1), index =>
                    {
                        if (index >= 0 && index < GantryTool.Tool.HotkeyListener.Choices.Length)
                        {
                            s.Hotkey = (byte)index;
                            Settings.Current.Save();
                        }
                    });
                GantryTool.UI.DropdownToggle.Attach(keyDrop);
                AddCheckbox(openGroup, "Always show the floating button", s.AlwaysShowButton,
                    "For when its button in Unified UI is hidden or missing.", v =>
                    {
                        s.AlwaysShowButton = v;
                        GantryTool.Tool.ToolButton.Refresh();
                    });

                UIHelperBase newGroup = helper.AddGroup("New gantries");
                AddSlider(newGroup, "Height above road", 2f, 15f, 0.1f, s.HeightAboveRoad, " m",
                    "Beam underside above the road, for new gantries.",
                    v => s.HeightAboveRoad = v, false);
                AddSlider(newGroup, "Truss depth", 1f, 2.5f, 0.1f, s.BeamDepth, " m",
                    "Height of the truss beam, for gantries placed from now on.",
                    v => s.BeamDepth = v, false);
                string[] startNames = { "Ask each time", "Lane signals", "Guide signs" };
                var startDrop = (UIDropDown)newGroup.AddDropdown("New gantries start with", startNames, Math.Min((int)s.NewGantries, startNames.Length - 1), index =>
                {
                    if (index >= 0 && index < startNames.Length)
                    {
                        s.NewGantries = (byte)index;
                        Settings.Current.Save();
                    }
                });
                GantryTool.UI.DropdownToggle.Attach(startDrop);
                AddCheckbox(newGroup, "New gantries have no red Xs on the back of signals", s.NewNoRedXs,
                    "Signal backs show nothing instead of a red X, on new gantries.",
                    v => s.NewNoRedXs = v);
                AddSlider(newGroup, "New guide signs' size", GuideData.MinScale * 100f, GuideData.MaxScale * 100f, 5f,
                    UnityEngine.Mathf.Clamp(s.NewSignSize, GuideData.MinScale, GuideData.MaxScale) * 100f, "%",
                    "Text and symbol size of new guide signs.", v => s.NewSignSize = v / 100f, false);
                AddSlider(newGroup, "Heavy traffic", 10f, 90f, 5f, s.SlowTraffic, "% under the limit",
                    "Speed signals drop when cars drive this far under the limit.", v => s.SlowTraffic = (int)v, false);
                AddCheckbox(newGroup, "Fill in road names on new guide signs", s.AutoFillSigns,
                    "New guide signs start with the nearby road names.",
                    v => s.AutoFillSigns = v);
                AddCheckbox(newGroup, "Keep guide signs up to date when a road is renamed", s.LiveRoadNames,
                    "Road names on signs follow the map, except words you've changed.",
                    v => s.LiveRoadNames = v);
                List<string> countries = GantryTool.Guide.GuideAssets.Ids();
                var countryNames = new string[countries.Count + 1];
                countryNames[0] = "Match the signal style";
                for (int c = 0; c < countries.Count; c++)
                {
                    countryNames[c + 1] = GantryTool.Guide.GuideThemes.Name(countries[c]);
                }

                var countryDrop = (UIDropDown)newGroup.AddDropdown("Guide sign country for new cities", countryNames, countries.IndexOf(s.DefaultSignCountry) + 1, index =>
                {
                    if (index >= 0 && index <= countries.Count)
                    {
                        s.DefaultSignCountry = index == 0 ? "" : countries[index - 1];
                        Settings.Current.Save();
                    }
                });
                GantryTool.UI.DropdownToggle.Attach(countryDrop);
                // Wide enough for "Australia and New Zealand"; the options' dropdowns are sized for short words.
                countryDrop.width = UnityEngine.Mathf.Max(countryDrop.width, 360f);
                countryDrop.listWidth = (int)countryDrop.width;
                var typeDrop = (UIDropDown)newGroup.AddDropdown("New gantry type", GantryShape.Names, GantryShape.Valid(s.NewGantryType), index =>
                {
                    if (index >= 0 && index < GantryShape.Count)
                    {
                        s.NewGantryType = (byte)index;
                        Settings.Current.Save();
                    }
                });
                GantryTool.UI.DropdownToggle.Attach(typeDrop);
                var lookDrop = (UIDropDown)newGroup.AddDropdown("New gantries are built from", GantryShape.LookNames, GantryShape.ValidLook(s.NewGantryLook), index =>
                {
                    if (index >= 0 && index < GantryShape.LookCount)
                    {
                        s.NewGantryLook = (byte)index;
                        Settings.Current.Save();
                    }
                });
                GantryTool.UI.DropdownToggle.Attach(lookDrop);
                newGroup.AddButton("Apply height and depth to all existing gantries", () =>
                {
                    int n = GantryRenderer.Active ? GantryManager.ApplyDefaultsToAll() : 0;
                    Log.Info("Applied defaults to " + n + " gantries");
                });

                UIHelperBase signGroup = helper.AddGroup("Signals");
                SignStyle[] styles = SignStyles.Available;
                var styleNames = new string[styles.Length];
                int styleIndex = 0;
                for (int i = 0; i < styles.Length; i++)
                {
                    styleNames[i] = SignStyles.Name(styles[i]);
                    if ((byte)styles[i] == s.DefaultStyle)
                    {
                        styleIndex = i;
                    }
                }

                var styleDrop = (UIDropDown)signGroup.AddDropdown("Default signal style", styleNames, styleIndex, index =>
                {
                    if (index >= 0 && index < styles.Length)
                    {
                        s.DefaultStyle = (byte)styles[index];
                        Settings.Current.Save();
                        if (GantryRenderer.Active)
                        {
                            GantryManager.MarkAllDirty();
                        }
                    }
                });
                GantryTool.UI.DropdownToggle.Attach(styleDrop);
                styleDrop.tooltip = "Used by every gantry whose style is \"Default\". Each gantry can pick its own in the gantry panel.";

                UIHelperBase allGroup = helper.AddGroup("All gantries");
                AddSlider(allGroup, "Signal size", 0.6f, 2f, 0.05f, s.SignalSize, " m",
                    "Edge length of the LED face.",
                    v => s.SignalSize = v, true);
                AddSlider(allGroup, "Steel brightness", 0.15f, 1f, 0.01f, s.TrussBrightness, "",
                    "Grey level of the truss and posts.", v =>
                    {
                        s.TrussBrightness = v;
                        GantryMaterials.SetTrussBrightness(v);
                    }, false);
                AddSlider(allGroup, "Guide sign glow at night", 0f, 60f, 1f, s.GuideGlow * 100f, "%",
                    "How bright guide signs without lamps look at night. Signs with lamps stay lit.", v =>
                    {
                        s.GuideGlow = v / 100f;
                        GantryMaterials.SetGuideGlow(s.GuideGlow);
                    }, false);
                AddCheckbox(allGroup, "Compress guide sign pictures", s.CompressGuideSigns,
                    "Uses about an eighth of the memory; text edges are a little softer. Signs already drawn change when the city is next loaded.",
                    v => s.CompressGuideSigns = v);

                UIHelperBase tmpeGroup = helper.AddGroup("TM:PE");
                AddCheckbox(tmpeGroup, "Use TM:PE lane restrictions", s.UseTmpeRestrictions,
                    "Lanes with every vehicle banned show a red X on both sides. Bus-only lanes show a diamond " +
                    "where the green arrow would be.", v =>
                    {
                        s.UseTmpeRestrictions = v;
                        if (GantryRenderer.Active)
                        {
                            GantryManager.MarkAllDirty();
                        }
                    });

                UIHelperBase advGroup = helper.AddGroup("Advanced");
                AddSlider(advGroup, "Road search padding", 64f, 512f, 32f, s.GridPadding, " m",
                    "Raise this if lanes on very long (e.g. Network Anarchy) segments are missed.",
                    v => s.GridPadding = v, true);
                AddCheckbox(advGroup, "Debug logging", s.DebugLogging,
                    "Writes per-lane scan details to output_log.txt.", v => s.DebugLogging = v);
            }
            catch (Exception e)
            {
                Log.Error("OnSettingsUI failed", e);
            }
        }

        /// <summary>Slider whose label shows the current value; saves settings and optionally rebuilds gantries.</summary>
        private static void AddSlider(UIHelperBase group, string text, float min, float max, float step, float value,
            string unit, string tooltip, Action<float> apply, bool rebuildAll)
        {
            UILabel label = null;
            string fmt = step >= 1f ? "0" : step >= 0.1f ? "0.0" : "0.00";
            var slider = (UISlider)group.AddSlider(text, min, max, step, value, v =>
            {
                apply(v);
                Settings.Current.Save();
                if (label != null)
                {
                    label.text = text + ": " + v.ToString(fmt) + unit;
                }

                if (rebuildAll && GantryRenderer.Active)
                {
                    GantryManager.MarkAllDirty();
                }
            });

            slider.tooltip = tooltip;

            // UIHelper puts the slider in a template panel next to a UILabel named "Label" (UIHelper.cs:49-51).
            label = slider.parent.Find<UILabel>("Label");
            if (label != null)
            {
                label.wordWrap = false;
                label.autoSize = true;
                label.text = text + ": " + value.ToString(fmt) + unit;
                label.tooltip = tooltip;
            }
        }

        private static void AddCheckbox(UIHelperBase group, string text, bool value, string tooltip, Action<bool> apply)
        {
            var box = (UICheckBox)group.AddCheckbox(text, value, v =>
            {
                apply(v);
                Settings.Current.Save();
            });
            box.tooltip = tooltip;
        }
    }
}
