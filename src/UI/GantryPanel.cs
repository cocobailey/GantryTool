using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using GantryTool.Data;
using GantryTool.Tool;
using UnityEngine;

namespace GantryTool.UI
{
    /// <summary>
    /// Per-gantry settings, opened by clicking a gantry's truss or posts with the tool. Built with the game's own
    /// option controls (UIHelper templates) so it looks like the options page. Every change is undoable.
    ///
    /// Height above road and truss depth are per gantry. Signal size follows the global option unless
    /// "Use default" is unticked.
    /// </summary>
    public sealed class GantryPanel : UIPanel
    {
        private const float PanelWidth = 420f;
        private const float Margin = 12f;

        public GantryPlaceTool Tool;

        private UILabel _title;
        private UILabel _info;
        private UIPanel _content;
        private int _gantryId;
        private bool _building;
        private readonly List<int> _listed = new List<int>();   // the guide signs and extra signals there were when this was built
        private readonly List<int> _present = new List<int>();
        private UILabel _reach;
        private float _nextReach;
        private readonly List<uint> _reachLanes = new List<uint>();

        /// <summary>The lanes to highlight: the road the open gantry's real limits cover. Empty when that isn't on show.</summary>
        public List<uint> ReachLanes => isVisible && _reach != null ? _reachLanes : NoLanes;

        private static readonly List<uint> NoLanes = new List<uint>();

        public static GantryPanel Create()
        {
            return (GantryPanel)UIView.GetAView().AddUIComponent(typeof(GantryPanel));
        }

        public override void Awake()
        {
            base.Awake();
            FrameTicker.Attach(this, Tick);
            name = "GantryToolGantryPanel";
            backgroundSprite = "MenuPanel2";
            width = PanelWidth;
            height = 400f;
            isVisible = false;

            _title = UIUtils.CreateLabel(this, "Gantry", 1.0f);
            _title.relativePosition = new Vector3(Margin, 10f);

            var drag = AddUIComponent<UIDragHandle>();
            drag.width = PanelWidth - 40f;
            drag.height = 36f;
            drag.relativePosition = Vector3.zero;
            drag.target = this;

            var close = AddUIComponent<UIButton>();
            close.normalBgSprite = "buttonclose";
            close.hoveredBgSprite = "buttonclosehover";
            close.pressedBgSprite = "buttonclosepressed";
            close.size = new Vector2(32f, 32f);
            close.relativePosition = new Vector3(PanelWidth - 36f, 4f);
            close.eventClick += (c, p) =>
            {
                Hide();
                if (Tool != null)
                {
                    Tool.Deselect();
                }
            };

            _info = UIUtils.CreateLabel(this, "", 0.8f);
            _info.relativePosition = new Vector3(Margin, 44f);

            _content = AddUIComponent<UIPanel>();
            _content.relativePosition = new Vector3(Margin, 68f);
            _content.width = PanelWidth - 2f * Margin;
        }

        public override void Start()
        {
            base.Start();
            relativePosition = new Vector3(120f, 140f);
        }

        public int GantryId => isVisible ? _gantryId : 0;

        /// <summary>Opens (or rebuilds) the panel for a gantry.</summary>
        private void Tick()
        {
            UIUtils.KeepTooltipHidden(this);
            if (!isVisible)
            {
                return;
            }

            // The sign and signal editors can delete one while this is open behind them.
            Gantry shown = GantryManager.Find(_gantryId);
            if (shown != null && SignsChanged(shown))
            {
                Rebuild();
                return;
            }

            if (_reach == null || Time.realtimeSinceStartup < _nextReach)
            {
                return;
            }

            _nextReach = Time.realtimeSinceStartup + 0.3f;
            Gantry g = GantryManager.Find(_gantryId);
            if (g != null)
            {
                _reach.text = GantryTool.Detect.SpeedZones.Describe(g, _reachLanes);
            }
        }

        private bool SignsChanged(Gantry g)
        {
            ListSigns(g, _present);
            if (_present.Count != _listed.Count)
            {
                return true;
            }

            for (int i = 0; i < _listed.Count; i++)
            {
                if (_present[i] != _listed[i])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Head numbers of the gantry's guide signs and extra signals.</summary>
        private static void ListSigns(Gantry g, List<int> into)
        {
            into.Clear();
            lock (GantryManager.Lock)
            {
                for (int i = 0; i < g.GuideSigns.Count; i++)
                {
                    into.Add(HeadRef.OfGuide(g.GuideSigns[i].Id));
                }

                for (int i = 0; i < g.ExtraHeads.Count; i++)
                {
                    into.Add(HeadRef.Of(g.ExtraHeads[i].Id));
                }
            }
        }

        public void ShowFor(Gantry g)
        {
            if (g == null)
            {
                Hide();
                return;
            }

            try
            {
                UIUtils.ClearTooltips(_content);
                _building = true;
                _gantryId = g.Id;
                ListSigns(g, _listed);
                _reach = null;
                _reachLanes.Clear();
                _title.text = "Gantry #" + g.Id;
                _info.text = "Span " + g.Span.ToString("F1") + " m, " + g.Lanes.Count + " lanes. Drag the handles to move it.";

                // Detach before destroying: Destroy only happens at the end of the frame, and the rows are measured below.
                for (int i = _content.components.Count - 1; i >= 0; i--)
                {
                    UIComponent old = _content.components[i];
                    _content.RemoveUIComponent(old);
                    UnityEngine.Object.Destroy(old.gameObject);
                }

                var helper = new UIHelper(_content);
                Settings s = Settings.Current;

                bool bare;
                lock (GantryManager.Lock)
                {
                    bare = g.IsBare;
                }

                if (!bare)
                {
                    TabButtons();
                }

                if (bare || _tab == StructureTab)
                {
                    StructureControls(helper, g);
                }

                if (bare)
                {
                    Chooser(g);
                }
                else if (_tab == SignalsTab)
                {
                    SignalControls(helper, g);
                }
                else if (_tab == GuideTab)
                {
                    GuideControls(helper, g);
                }

                var row = _content.AddUIComponent<UIPanel>();
                row.size = new Vector2(_content.width, 34f);
                float half = (_content.width - 6f) / 2f;
                RowButton(row, 0, half, "Undo", "Undo (Ctrl+Z)", () =>
                {
                    if (Tool != null)
                    {
                        Tool.UndoLast();
                    }
                });
                RowButton(row, 1, half, "Delete gantry", "Delete this gantry", () =>
                {
                    if (Tool != null)
                    {
                        Tool.DeleteGantry(_gantryId);
                    }
                });

                // Stack the rows ourselves so the panel's height never depends on when auto layout runs.
                float bottom = 0f;
                foreach (UIComponent child in _content.components)
                {
                    child.relativePosition = new Vector3(0f, bottom);
                    bottom += child.height + 4f;
                }

                _content.height = bottom;
                height = _content.relativePosition.y + bottom + 12f;
                Show();
                BringToFront();
            }
            catch (Exception e)
            {
                Log.Error("GantryPanel.ShowFor failed", e);
            }
            finally
            {
                _building = false;
            }
        }

        /// <summary>A little picture of each kind of gantry to pick from.</summary>
        private void TypeButtons(Gantry g)
        {
            const float Height = 56f, Gap = 4f;
            var row = _content.AddUIComponent<UIPanel>();
            row.size = new Vector2(_content.width, Height + 2f);
            float w = (_content.width - Gap * (GantryShape.Count - 1)) / GantryShape.Count;
            for (byte type = 0; type < GantryShape.Count; type++)
            {
                byte chosen = type;
                var b = row.AddUIComponent<UIButton>();
                b.size = new Vector2(w, Height);
                b.relativePosition = new Vector3(type * (w + Gap), 0f);
                b.normalBgSprite = g.Type == type ? "ButtonMenuPressed" : "ButtonMenu";
                b.hoveredBgSprite = "ButtonMenuHovered";
                b.pressedBgSprite = "ButtonMenuPressed";
                b.tooltip = GantryShape.Names[type];
                b.eventClick += (c, p) =>
                {
                    Change(g, "gantry type", () => g.Type = chosen);
                    Rebuild();
                };

                // Beam across, posts below it, seen as drivers see it.
                float x0 = 12f, x1 = w - 12f, beamY = 10f, ground = 40f;
                TypeBlock(b, x0, beamY, x1 - x0, 5f);
                if (GantryShape.PostAtStart(type))
                {
                    TypeBlock(b, x0, beamY, 4f, ground - beamY);
                }

                if (GantryShape.PostAtEnd(type))
                {
                    TypeBlock(b, x1 - 4f, beamY, 4f, ground - beamY);
                }

                if (type == GantryShape.MedianT)
                {
                    TypeBlock(b, (x0 + x1) * 0.5f - 2f, beamY, 4f, ground - beamY);
                }

                UILabel label = UIUtils.CreateLabel(b, type == GantryShape.CantileverEnd ? "Cantilever 2" : type == GantryShape.OnBridge ? "On bridge" : GantryShape.Names[type], 0.6f);
                label.isInteractive = false;
                label.relativePosition = new Vector3(5f, Height - 14f);
            }
        }

        /// <summary>What colour the steel is.</summary>
        private void PaintButtons(Gantry g)
        {
            const float Gap = 4f;
            var row = _content.AddUIComponent<UIPanel>();
            row.size = new Vector2(_content.width, 30f);
            int count = GantryShape.PaintNames.Length;
            float w = (_content.width - Gap * (count - 1)) / count;
            for (byte paint = 0; paint < count; paint++)
            {
                byte chosen = paint;
                var b = row.AddUIComponent<UIButton>();
                b.text = GantryShape.PaintShort[paint];
                b.textScale = 0.65f;
                b.size = new Vector2(w, 28f);
                b.relativePosition = new Vector3(paint * (w + Gap), 0f);
                b.normalBgSprite = g.Paint == paint ? "ButtonMenuPressed" : "ButtonMenu";
                b.hoveredBgSprite = "ButtonMenuHovered";
                b.pressedBgSprite = "ButtonMenuPressed";
                b.tooltip = GantryShape.PaintNames[paint];
                b.eventClick += (c, p) =>
                {
                    Change(g, "gantry colour", () => g.Paint = chosen);
                    GantryTool.Render.GantryRenderer.PreviewUntil = Time.realtimeSinceStartup + 2.5f; // a moment without the blue, to see it
                    Rebuild();
                };
            }
        }

        /// <summary>What the structure is built from.</summary>
        private void LookButtons(Gantry g)
        {
            const float Gap = 4f;
            var row = _content.AddUIComponent<UIPanel>();
            row.size = new Vector2(_content.width, 30f);
            float w = (_content.width - Gap * (GantryShape.LookCount - 1)) / GantryShape.LookCount;
            for (byte look = 0; look < GantryShape.LookCount; look++)
            {
                byte chosen = look;
                var b = row.AddUIComponent<UIButton>();
                b.text = GantryShape.LookShort[look];
                b.tooltip = GantryShape.LookNames[look];
                b.textScale = 0.65f;
                b.size = new Vector2(w, 28f);
                b.relativePosition = new Vector3(look * (w + Gap), 0f);
                b.normalBgSprite = g.Look == look ? "ButtonMenuPressed" : "ButtonMenu";
                b.hoveredBgSprite = "ButtonMenuHovered";
                b.pressedBgSprite = "ButtonMenuPressed";
                b.eventClick += (c, p) =>
                {
                    Change(g, "gantry look", () => g.Look = chosen);
                    GantryTool.Render.GantryRenderer.PreviewUntil = Time.realtimeSinceStartup + 2.5f;
                    Rebuild();
                };
            }
        }

        private static void TypeBlock(UIComponent parent, float x, float y, float w, float h)
        {
            var s = parent.AddUIComponent<UISprite>();
            s.spriteName = "EmptySprite";
            s.color = new Color32(225, 225, 215, 255);
            s.isInteractive = false;
            s.size = new Vector2(w, h);
            s.relativePosition = new Vector3(x, y);
        }

        /// <summary>What goes on a gantry that has nothing on it yet. Both can go on later, from the normal controls.</summary>
        private void Chooser(Gantry g)
        {
            var box = _content.AddUIComponent<UIPanel>();
            box.size = new Vector2(_content.width, 92f);
            UIUtils.CreateLabel(box, "What goes on this gantry?", 0.9f).relativePosition = Vector3.zero;
            float half = (_content.width - 6f) / 2f;
            ChoiceButton(box, 0f, half, "Lane signals", "Signals over each lane, set up automatically from the road", () =>
            {
                Change(g, "lane signals", () => g.LaneHeads = true);
                Rebuild();
            });
            ChoiceButton(box, half + 6f, half, "Guide signs", "A big highway sign, which you design", () => AddGuideSign(g));
            UILabel hint = UIUtils.CreateLabel(box, "You can add the other later, or leave it empty for now.", 0.65f);
            hint.relativePosition = new Vector3(0f, 74f);
            PasteRow(g, true);
        }

        /// <summary>Puts the sign that was copied on this gantry as a new one, if there is one and there's room.</summary>
        private void PasteRow(Gantry g, bool canAdd)
        {
            if (!GantryTool.Guide.GuideClipboard.HasSign)
            {
                return;
            }

            var row = _content.AddUIComponent<UIPanel>();
            row.size = new Vector2(_content.width, 34f);
            RowButton(row, 0, _content.width, "Paste guide sign",
                canAdd ? "Add the sign you copied to this gantry" : "This gantry has the most guide signs allowed", () =>
                {
                    Gantry cur = GantryManager.Find(_gantryId);
                    if (cur != null)
                    {
                        AddGuideSign(cur, true);
                    }
                });
            row.components[0].isEnabled = canAdd;
        }

        private static void ChoiceButton(UIPanel box, float x, float w, string text, string tooltip, Action onClick)
        {
            var b = box.AddUIComponent<UIButton>();
            b.text = text;
            b.tooltip = tooltip;
            b.textScale = 1f;
            b.normalBgSprite = "ButtonMenu";
            b.hoveredBgSprite = "ButtonMenuHovered";
            b.pressedBgSprite = "ButtonMenuPressed";
            b.size = new Vector2(w, 46f);
            b.relativePosition = new Vector3(x, 24f);
            b.eventClick += (c, p) => onClick();
        }

        /// <summary>Puts a new guide sign on a gantry, over the lanes still free on the side the camera sees, and opens it.</summary>
        public void AddGuideSign(Gantry g, bool pasted = false)
        {
            if (Tool == null || !GantryManager.CanAddGuideSign(g))
            {
                return;
            }

            sbyte facing = SignalPanel.CameraSeesMinusFace(g) ? (sbyte)-1 : (sbyte)1;
            byte first, last;
            lock (GantryManager.Lock)
            {
                GantryTool.Guide.GuideFit.DefaultRange(g.Lanes, g.GuideSigns, facing, out first, out last);
            }

            if (pasted)
            {
                var copy = GantryTool.Guide.GuideClipboard.PasteOnto(new GuideHead());
                int added = GantryManager.AddGuideSign(g, g.Span * 0.5f, facing, copy.Design, first, last);
                if (added >= 0)
                {
                    GantryManager.UpdateGuideSign(g, added, null, GantryTool.Guide.GuideClipboard.PasteOnto);
                    UIUtils.ClearTooltips(_content);
                    Tool.EditHead(g, added);
                }

                return;
            }

            Dictionary<string, object> template = GantryTool.Guide.GuideAssets.Template(GantryTool.Guide.GuideThemes.Current, GantryTool.Guide.GuideThemes.DefaultTemplate(GantryTool.Guide.GuideThemes.Current));
            if (Settings.Current.AutoFillSigns)
            {
                var placing = new GuideHead { Along = g.Span * 0.5f, Side = facing, FitFirst = first, FitLast = last };
                bool partly;
                GantryTool.Detect.RoadFinder.Fill(g, placing, template, out partly);
            }

            string design = GantryTool.Guide.Json.Write(template);
            int head = GantryManager.AddGuideSign(g, g.Span * 0.5f, facing, design, first, last);
            if (head >= 0)
            {
                UIUtils.ClearTooltips(_content);
                Tool.EditHead(g, head);
            }
        }

        /// <summary>What guide signs the gantry has, to open or delete one, and the strip that carries a road's name over them.</summary>
        private void GuideSignList(Gantry g, bool canAdd)
        {
            var signs = new List<GuideHead>();
            lock (GantryManager.Lock)
            {
                signs.AddRange(g.GuideSigns);
            }

            if (signs.Count == 0)
            {
                return;
            }

            foreach (GuideHead sign in signs)
            {
                GuideHead h = sign;
                Dictionary<string, object> doc = null;
                try
                {
                    doc = GantryTool.Guide.Json.Parse(h.Design) as Dictionary<string, object>;
                }
                catch (FormatException)
                {
                    // it still gets a row, to delete it by
                }

                string name = doc != null ? GantryTool.Guide.Json.Str(doc, "name", "Guide sign") : "Guide sign";
                var row = _content.AddUIComponent<UIPanel>();
                row.size = new Vector2(_content.width, 34f);
                Texture2D thumb = doc != null ? GantryTool.Render.GuideCache.Thumbnail("list:" + h.Design.GetHashCode(), () => doc) : null;
                if (thumb != null)
                {
                    var picture = row.AddUIComponent<UITextureSprite>();
                    picture.isInteractive = false;
                    picture.texture = thumb;
                    float scale = Mathf.Min(60f / thumb.width, 30f / thumb.height);
                    picture.size = new Vector2(thumb.width * scale, thumb.height * scale);
                    picture.relativePosition = new Vector3((60f - picture.width) * 0.5f, 2f + (30f - picture.height) * 0.5f);
                }

                Vector2 heading = GantryTool.Detect.RoadFinder.Heading(g, h.Side);
                string where = GantryTool.Detect.LaneScanner.Compass(heading) + "-bound" + (h.FitFirst > 0 ? ", lanes " + h.FitFirst + "-" + h.FitLast : "");
                float w = 62f;
                // The name, and which way it faces under it, in the room left of the buttons.
                float room = _content.width - 2f * w - 6f - 70f;
                int fits = Mathf.Max(8, (int)(room / 6.2f));
                UILabel label = UIUtils.CreateLabel(row, (name.Length > fits ? name.Substring(0, fits - 1) + "..." : name) + "\n" + where, 0.6f);
                label.wordWrap = false;
                label.relativePosition = new Vector3(66f, 3f);
                RowButton(row, 0, w, "Open", "Edit this sign", () =>
                {
                    Gantry cur = GantryManager.Find(_gantryId);
                    if (cur != null && Tool != null)
                    {
                        UIUtils.ClearTooltips(_content);
                        Tool.EditHead(cur, HeadRef.OfGuide(h.Id));
                    }
                });
                row.components[row.components.Count - 1].relativePosition = new Vector3(_content.width - 2f * w - 6f, 3f);
                row.components[row.components.Count - 1].width = w;
                RowButton(row, 0, w, "Delete", "Delete this sign", () =>
                {
                    Gantry cur = GantryManager.Find(_gantryId);
                    if (cur != null)
                    {
                        GantryManager.RemoveGuideSign(cur, HeadRef.OfGuide(h.Id));
                        Rebuild();
                    }
                });
                row.components[row.components.Count - 1].relativePosition = new Vector3(_content.width - w, 3f);
                row.components[row.components.Count - 1].width = w;
            }

            if (GantryTool.Guide.GuideFit.BannerSide(g.Lanes, signs, 1) != 0)
            {
                var row = _content.AddUIComponent<UIPanel>();
                row.size = new Vector2(_content.width, 34f);
                RowButton(row, 0, _content.width, "Add a road name across the signs", "A strip with the road's name above the signs", () =>
                {
                    Gantry cur = GantryManager.Find(_gantryId);
                    if (cur != null)
                    {
                        AddBanner(cur);
                    }
                });
                row.components[0].width = _content.width;
                row.components[0].isEnabled = canAdd;
            }
        }

        private void AddBanner(Gantry g)
        {
            if (Tool == null || !GantryManager.CanAddGuideSign(g))
            {
                return;
            }

            sbyte facing = SignalPanel.CameraSeesMinusFace(g) ? (sbyte)-1 : (sbyte)1;
            int lanes;
            lock (GantryManager.Lock)
            {
                facing = GantryTool.Guide.GuideFit.BannerSide(g.Lanes, g.GuideSigns, facing);
                if (facing == 0)
                {
                    return;
                }

                lanes = Mathf.Min(GantryTool.Guide.GuideFit.FaceLanes(g.Lanes, facing).Count, 255);
            }

            Dictionary<string, object> banner = GantryTool.Guide.GuideFit.NewBanner(GantryTool.Guide.GuideThemes.Current);
            byte first = (byte)(lanes > 0 ? 1 : 0), last = (byte)lanes;
            var placing = new GuideHead { Along = g.Span * 0.5f, Side = facing, FitFirst = first, FitLast = last };
            bool partly;
            GantryTool.Detect.RoadFinder.Fill(g, placing, banner, out partly);
            int head = GantryManager.AddGuideSign(g, g.Span * 0.5f, facing, GantryTool.Guide.Json.Write(banner), first, last);
            if (head >= 0)
            {
                UIUtils.ClearTooltips(_content);
                Tool.EditHead(g, head);
            }
        }

        private const int StructureTab = 0, SignalsTab = 1, GuideTab = 2;
        private static readonly string[] TabNames = { "Structure", "Signals", "Guide signs" };
        private static int _tab; // stays the same from one gantry to the next

        private void TabButtons()
        {
            const float Gap = 4f;
            var row = _content.AddUIComponent<UIPanel>();
            row.size = new Vector2(_content.width, 40f);
            float w = (_content.width - Gap * (TabNames.Length - 1)) / TabNames.Length;
            for (int i = 0; i < TabNames.Length; i++)
            {
                int tab = i;
                var b = row.AddUIComponent<UIButton>();
                b.text = TabNames[i];
                b.textScale = 0.85f;
                b.size = new Vector2(w, 32f);
                b.relativePosition = new Vector3(i * (w + Gap), 0f);
                b.normalBgSprite = _tab == i ? "ButtonMenuPressed" : "ButtonMenu";
                b.hoveredBgSprite = "ButtonMenuHovered";
                b.pressedBgSprite = "ButtonMenuPressed";
                b.eventClick += (c, p) =>
                {
                    _tab = tab;
                    Rebuild();
                };
            }
        }

        private void StructureControls(UIHelper helper, Gantry g)
        {
            Settings s = Settings.Current;
            TypeButtons(g);
            LookButtons(g);
            PaintButtons(g);
            if (g.Type == GantryShape.MedianT)
            {
                float post = GantryShape.PostPosition(g.PostAlong, g.Lanes, g.Span);
                Slider(helper, "Post position", 0f, Mathf.Max(0.5f, g.Span), 0.1f, post, " m", true, v => Change(g, "post position", () => g.PostAlong = v));
            }

            string heightLabel = float.IsNaN(g.RoadTopY) ? "Height above ground" : "Height above road";
            float aboveRoad = float.IsNaN(g.HeightAboveRoad) ? s.HeightAboveRoad : g.HeightAboveRoad;
            Slider(helper, heightLabel, 2f, 15f, 0.1f, aboveRoad, " m", true, v => Change(g, "height", () => g.HeightAboveRoad = v));
            Slider(helper, "Truss depth", 1f, 2.5f, 0.1f, g.BeamDepth, " m", true, v => Change(g, "truss depth", () => g.BeamDepth = v));
            Checkbox(helper, "Catwalk along the beam", g.Catwalk, on => Change(g, "catwalk", () => g.Catwalk = on));

            var row = _content.AddUIComponent<UIPanel>();
            row.size = new Vector2(_content.width, 34f);
            RowButton(row, 0, _content.width, "Reset height and depth",
                "Height above road " + s.HeightAboveRoad.ToString("0.0") + " m and truss depth " + s.BeamDepth.ToString("0.0") + " m", () =>
                {
                    Change(g, "height and depth", () =>
                    {
                        g.HeightAboveRoad = s.HeightAboveRoad;
                        g.BeamDepth = s.BeamDepth;
                    });
                    Rebuild();
                });
        }

        /// <summary>The signals. Options that would do nothing now aren't shown.</summary>
        private void SignalControls(UIHelper helper, Gantry g)
        {
            Settings s = Settings.Current;
            int extras;
            lock (GantryManager.Lock)
            {
                extras = g.ExtraHeads.Count;
            }

            Checkbox(helper, "Signals over the lanes", g.LaneHeads, on =>
            {
                Change(g, "lane signals", () => g.LaneHeads = on);
                Rebuild(); // with nothing left on it, the gantry goes back to the chooser
            });
            if (g.LaneHeads || extras > 0)
            {
                Checkbox(helper, "No red Xs on the back", g.BlankBacks, on => Change(g, "signal backs", () => g.BlankBacks = on));
                Checkbox(helper, "Flashing lamps", g.Flashers, on => Change(g, "signal flashers", () => g.Flashers = on));
                Checkbox(helper, "Lower speeds in heavy traffic", g.LiveSpeed, on =>
                {
                    Change(g, "live speed", () =>
                    {
                        g.LiveSpeed = on;
                        g.LiveSteps.Clear();
                    });
                    Rebuild();
                });
                if (g.LiveSpeed)
                {
                    bool can = GantryTool.Integration.Tmpe.CanLower;
                    var obey = (UIComponent)helper.AddCheckbox(can ? "Cars obey the lower speeds" : "Cars obey them (needs TM:PE)", g.RealLimits, on =>
                    {
                        Change(g, "real limits", () => g.RealLimits = on);
                        Rebuild();
                    });
                    obey.tooltip = "A few minutes at a time, along the highlighted road";
                    obey.isEnabled = can;
                    obey.opacity = can ? 1f : 0.4f;
                    if (can && g.RealLimits)
                    {
                        Slider(helper, "Length of road", GantryTool.Detect.SpeedZones.ShortestReach, GantryTool.Detect.SpeedZones.LongestReach, 50f, g.Reach, " m", true, v =>
                        {
                            Change(g, "limit length", () => g.Reach = v);
                            _nextReach = 0f;
                        });
                        var box = _content.AddUIComponent<UIPanel>();
                        string text = GantryTool.Detect.SpeedZones.Describe(g, _reachLanes);
                        box.size = new Vector2(_content.width, 6f + 14f * text.Split('\n').Length);
                        _reach = UIUtils.CreateLabel(box, text, 0.7f);
                        _reach.relativePosition = Vector3.zero;
                    }
                }

                StyleDropdown(helper, g);
                bool sizeDefault = float.IsNaN(g.SignalSizeOverride);
                Checkbox(helper, "Default box size (" + s.SignalSize.ToString("0.00") + " m)", sizeDefault, on =>
                {
                    Change(g, "signal size", () => g.SignalSizeOverride = on ? float.NaN : s.SignalSize);
                    Rebuild();
                });
                if (!sizeDefault)
                {
                    Slider(helper, "Box size", 0.6f, 2f, 0.05f, g.SignalSize, " m", true, v => Change(g, "signal size", () => g.SignalSizeOverride = v));
                }
            }

            var row = _content.AddUIComponent<UIPanel>();
            row.size = new Vector2(_content.width, 34f);
            bool canAdd = extras < HeadRef.MaxExtraHeads;
            RowButton(row, 0, _content.width, "Add signal (" + extras + " of " + HeadRef.MaxExtraHeads + ")",
                canAdd ? "Add a signal; drag it along the beam or link it to a lane"
                       : "This gantry has the most added signals allowed", () =>
                {
                    Gantry cur = GantryManager.Find(_gantryId);
                    if (cur == null || Tool == null)
                    {
                        return;
                    }

                    int head = GantryManager.AddExtraHead(cur, cur.Span * 0.5f);
                    if (head >= 0)
                    {
                        Tool.EditHead(cur, head);
                    }
                });
            row.components[0].isEnabled = canAdd;
        }

        private void GuideControls(UIHelper helper, Gantry g)
        {
            int guides;
            lock (GantryManager.Lock)
            {
                guides = g.GuideSigns.Count;
            }

            bool canGuide = guides < GuideData.MaxSigns;
            GuideSignList(g, canGuide);
            var row = _content.AddUIComponent<UIPanel>();
            row.size = new Vector2(_content.width, 34f);
            RowButton(row, 0, _content.width, "Add guide sign (" + guides + " of " + GuideData.MaxSigns + ")",
                canGuide ? "Add a big printed highway sign to this gantry" : "This gantry has the most guide signs allowed", () =>
                {
                    Gantry cur = GantryManager.Find(_gantryId);
                    if (cur != null)
                    {
                        AddGuideSign(cur);
                    }
                });
            row.components[0].isEnabled = canGuide;
            PasteRow(g, canGuide);
            if (guides > 0)
            {
                Checkbox(helper, "Lamps on guide signs", g.SignLights, on => Change(g, "sign lamps", () => g.SignLights = on));
            }
        }

        /// <summary>Re-reads the gantry (after undo or a move). Hides the panel if the gantry is gone.</summary>
        public void Rebuild()
        {
            if (!isVisible)
            {
                return;
            }

            Gantry g = GantryManager.Find(_gantryId);
            if (g == null)
            {
                Hide();
                return;
            }

            ShowFor(g);
        }

        /// <summary>Applies a change with an undo step; slider drags collapse into one step per setting.</summary>
        private void Change(Gantry g, string what, Action apply)
        {
            if (_building)
            {
                return;
            }

            try
            {
                UndoStack.PushModified(g, what);
                lock (GantryManager.Lock)
                {
                    apply();
                    g.MeshDirty = true;
                }
            }
            catch (Exception e)
            {
                Log.Error("Gantry setting change failed", e);
            }
        }

        private UISlider Slider(UIHelper helper, string text, float min, float max, float step, float value, string unit,
            bool enabled, Action<float> onChange)
        {
            return UIUtils.StyledSlider(helper, _content.width, text, min, max, step, value, unit, null, enabled, onChange);
        }

        /// <summary>"Default (Europe)" plus every available style; changing it is undoable.</summary>
        private void StyleDropdown(UIHelper helper, Gantry g)
        {
            SignStyle[] styles = SignStyles.Available;
            var items = new string[styles.Length + 1];
            items[0] = "Default: " + SignStyles.Name(SignStyles.Resolve((byte)SignStyle.Default));
            int selected = 0;
            for (int i = 0; i < styles.Length; i++)
            {
                items[i + 1] = SignStyles.Name(styles[i]);
                if ((byte)styles[i] == g.Style)
                {
                    selected = i + 1;
                }
            }

            var drop = (UIDropDown)helper.AddDropdown("Signal style", items, selected, index =>
            {
                byte style = index <= 0 || index > styles.Length ? (byte)SignStyle.Default : (byte)styles[index - 1];
                Change(g, "signal style", () =>
                {
                    g.Style = style;
                    g.SignalsDirty = true;
                });
                Log.Info("Gantry #" + g.Id + " sign style: " + SignStyles.Name((SignStyle)style));
            });
            UIComponent row = drop.parent;
            row.width = _content.width;
            drop.width = _content.width - 16f;
            DropdownToggle.Attach(drop);
        }

        private static void Checkbox(UIHelper helper, string text, bool value, Action<bool> onChange)
        {
            helper.AddCheckbox(text, value, v => onChange(v));
        }

        private static void RowButton(UIPanel row, int index, float w, string text, string tooltip, Action onClick)
        {
            var b = row.AddUIComponent<UIButton>();
            b.text = text;
            b.tooltip = tooltip;
            b.textScale = 0.75f;
            b.normalBgSprite = "ButtonMenu";
            b.hoveredBgSprite = "ButtonMenuHovered";
            b.pressedBgSprite = "ButtonMenuPressed";
            b.size = new Vector2(w, 28f);
            b.relativePosition = new Vector3(index * (w + 6f), 4f);
            b.eventClick += (c, p) => onClick();
        }
    }
}
