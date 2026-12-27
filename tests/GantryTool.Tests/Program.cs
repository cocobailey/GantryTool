using System;
using System.Collections.Generic;
using System.IO;
using GantryTool.Data;
using GantryTool.Detect;
using UnityEngine;

namespace GantryTool.Tests
{
    /// <summary>
    /// Save-compatibility checks. The most important ones:
    /// - saves written by 1.0 still load the same;
    /// - the legacy block written now is byte-identical to what 1.0 writes for the same gantries;
    /// - 1.0's own loading code (copied verbatim below from tag v1.0.0) reads saves written now.
    /// </summary>
    internal static class Program
    {
        private static int _failed;
        private static int _passed;

        private static int Main()
        {
            Run("v1 save (no overrides) loads", V1Loads);
            Run("the mod DLL: FPS Booster can rewrite it without TM:PE", DllRewrites);
            Run("the mod DLL: panels leave the UI's Update alone", DllLeavesUiUpdateAlone);
            Run("the mod DLL: everything it uses is in the Windows and Mac game", DllMatchesBothGames);
            Run("guide signs: dropping a part above a picture", GuideDropAbovePicture);
            Run("guide signs: imported pictures", GuideImportedPictures);
            Run("guide signs: pictures on top of a sign", GuideOverlays);
            Run("guide signs: exit tabs on either side, and the LEFT plate", GuideTabSides);
            Run("guide signs: Korean letters on any country's sign", GuideAsianLetters);
            Run("guide signs: smart motorway hazards", GuideHazards);
            Run("opening the tool: shortcuts", Shortcuts);
            Run("undo and redo", UndoAndRedo);
            Run("undo and redo: changes made together", UndoGroups);
            Run("guide signs: HOV signs for the US and Canada", GuideHov);
            Run("gantries: a curved tube on one post makes a Y", CurvedY);
            Run("guide signs: colours on a real sign, and gaps between lines", GuideRealColoursAndGaps);
            Run("live signs: what counts as heavy traffic can be set", HeavyTrafficSetting);
            Run("guide signs: pictures claiming to be huge, and unreadable designs", GuideBadInput);
            Run("guide signs: a message sign changes between its messages", GuideMessagePages);
            Run("guide signs: a message sign's text colour reaches every message", GuideMessageColour);
            Run("guide signs: clear of big signal boxes, and raised by hand", GuideClearOfBigSignals);
            Run("guide signs: lamps on at night, off by day", GuideLampSchedule);
            Run("guide signs: LED messages glow, printed signs don't, lamps light in pools", GuideGlowMaps);
            Run("guide signs: variable message signs in every country", GuideMessageSigns);
            Run("guide signs: packs of saved signs", GuideSignPacks);
            Run("guide signs: the country follows the signal style", GuideCountryFromStyle);
            Run("live signs: speed in traffic and changing messages", LiveSignsWork);
            Run("real limits: no feedback loop, and which road they follow", RealLimits);
            Run("lowered limits: which signs see them, and pasting text", LoweredFacing);
            Run("traffic: only ahead of the gantry, and not cars pulling away", TrafficAhead);
            Run("gantries: paint, catwalk, lamps, and the new shapes", GantryExtras);
            Run("guide signs: following renamed roads", GuideLiveRoads);
            Run("guide signs: a road name across the signs", GuideBanner);
            Run("guide signs: advance signs", GuideAdvance);
            Run("guide signs: duplicating a part, and colours", GuideDuplicateAndColours);
            Run("guide signs: lining up a line", GuideLineUp);
            Run("guide signs: a picture covering the sign", GuideCoverPicture);
            Run("guide signs: two roads on one sign", GuideTwoRoads);
            Run("guide signs: the BC through-and-exit sign comes with lane arrows", GuideCombinedLaneArrows);
            Run("guide signs: each side of a divider is centred", GuideDividerCentres);
            Run("guide signs: copy and paste", GuideCopyPaste);
            Run("guide signs: other countries", GuideCountries);
            Run("guide signs: on the truss unless a signal is in the way", GuideClearOfSignals);
            Run("guide signs: filled in from the road", GuideAutoFillParts);
            Run("guide signs: names over English ones fill in together", GuideNativeNames);
            Run("guide signs: finding the next exit", GuideNextExit);
            Run("guide signs: arrows for an exit on the left", GuideLeftExitArrows);
            Run("guide signs: default size, matching heights and the player's own size", GuideSizes);
            Run("guide signs: can be drawn on several threads at once", GuideThreads);
            Run("v2 save (overrides without direction) loads", V2Loads);
            Run("v3 save written by 1.0 loads identically", V3From10Loads);
            Run("legacy block is byte-identical to 1.0's", LegacyBytesIdenticalTo10);
            Run("1.0's loader reads saves written now", Loader10ReadsNewSaves);
            Run("newer symbols are written as Auto in the legacy block", NewerSymbolsWrittenAsAuto);
            Run("extension settings round-trip", ExtRoundTrip);
            Run("gantries without extension data keep defaults", NoExtKeepsDefaults);
            Run("stale extension data (gantry moved/recreated in 1.0) is ignored", StaleExtIgnored);
            Run("unknown future extension version is ignored", FutureExtIgnored);
            Run("corrupt / truncated data never throws and keeps what was read", CorruptDataIsSafe);
            Run("out-of-range extension values fall back to defaults", InsaneExtValuesIgnored);
            Run("height above road round-trips (extension v2)", HeightRoundTrip);
            Run("extension v1 (1.1 dev builds) still loads", ExtV1Loads);
            Run("converting a 1.0 gantry never moves its beam", ConversionKeepsBeam);
            Run("posts never shorter than the minimum", MinimumPost);
            Run("equivalent post height redraws the same beam in 1.0", EquivalentPostHeightMatches10);
            Run("head position and size round-trip (extension v3)", HeadLayoutRoundTrip);
            Run("1.0 reads heads with only a position/size (Auto signs)", Loader10ReadsLayoutOnlyHeads);
            Run("head layout without a matching sign entry is dropped", UnmatchedLayoutDropped);
            Run("out-of-range head layout falls back to default", InsaneLayoutIgnored);
            Run("speed limit faces round-trip (extension v4)", SpeedFacesRoundTrip);
            Run("1.0 reads speed limit faces as Auto", Loader10ReadsSpeedAsAuto);
            Run("a face changed in 1.0 keeps that change", FaceChangedIn10Wins);
            Run("a plain face reset in 1.0 is not undone", PlainFaceResetIn10Kept);
            Run("unknown future signs load as Auto", UnknownExtSymbolIsAuto);
            Run("warning and restriction signs round-trip; 1.0 sees Auto", WarningsRoundTrip);
            Run("ramp metering signs keep their meter node; 1.0 sees Auto; 1.1.0 can still read the block", RampSignRoundTrip);
            Run("every style: each sign has its own tile, missing ones fall back", AtlasTiles);
            Run("custom signs: library round-trips; only used signs are saved", CustomRoundTrip);
            Run("custom signs: faces keep their sign; 1.0 sees Auto", CustomFaces);
            Run("custom signs: bad or cut-short data never throws", CustomCorrupt);
            Run("custom signs: text is cleaned; duplicates reused; library capped", CustomLibraryRules);
            Run("custom signs: a full library still fits every style's texture", CustomAtlasFits);
            Run("custom text: three lines round-trip; saves stay v1 without a third line", CustomThreeLines);
            Run("custom text: 10 wide letters fit the fine grid", CustomTextFits);
            Run("exit arrows: saved, have tiles, 1.0 sees Auto", ExitArrows);
            Run("guide signs: JSON reads and writes back", GuideJson);
            Run("guide signs: every template renders", GuideTemplates);
            Run("guide signs: layout grows with its content", GuideLayout);
            Run("guide signs: bad designs never throw", GuideBadDesigns);
            Run("guide signs: save data round-trips; old blocks unchanged; bad data is safe", GuideSaveData);
            Run("guide signs: dev saves without lane fitting still load", GuideOldSave);
            Run("guide signs: lanes are ordered as each face's drivers see them", GuideFaceLanes);
            Run("guide signs: a fitted sign spans its lanes with an arrow over each", GuideFitSpan);
            Run("guide signs: a sign too wide for its lanes shrinks; bad designs stay safe", GuideFitLimits);
            Run("guide signs: new signs take the lanes still free", GuideDefaultRange);
            Run("guide signs: signal backs can go blank; the setting is saved", GuideBlankBacks);
            Run("guide signs: every part can be found by where it was drawn", GuideParts);
            Run("guide signs: your own saved signs", GuideMySigns);
            Run("bare gantries: only new ones; old saves keep their signals", BareGantries);
            Run("arrangement view: lanes as drivers see them, and where a dragged sign lands", GuideArrangement);
            Run("guide signs: blank, lane closed and lane ending", GuideSimpleSigns);
            Run("guide signs: exit only sections cover their lanes", GuideExitSections);
            Run("guide signs: divider and exit only plate", GuideDividerAndPlate);
            Run("gantry types: posts, the median post, and saving", GantryTypes);
            Run("guide signs: dragging a part snaps it into place", GuideDragging);
            Run("guide signs: only the marked row becomes lane arrows", GuideLaneRow);
            Run("extra heads: round-trip under their own key", ExtraHeadsRoundTrip);
            Run("extra heads: stale, damaged or excess data is dropped safely", ExtraHeadsBadData);
            Run("extra heads: old save blocks are unchanged by them", ExtraHeadsLeaveOldBlocksAlone);
            Run("extra heads: unlinked shows only its own signs; linked reads its lane", ExtraHeadsResolve);
            Run("extra heads: position and size", ExtraHeadsLayout);
            Run("extra heads: their custom signs are saved", ExtraHeadsKeepCustomSigns);
            Run("what's new: only what this player hasn't seen", WhatsNew);

            Console.WriteLine();
            Console.WriteLine(_passed + " passed, " + _failed + " failed");
            return _failed == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------------------------ tests

        private static void V1Loads()
        {
            byte[] bytes = Bytes(w =>
            {
                w.Write(1);
                w.Write(2);
                WriteGantryCore(w, 3, new Vector3(1, 2, 3), new Vector3(30, 2, 3), 7.5f, 1.5f);
                WriteGantryCore(w, 9, new Vector3(-5, 0, 7), new Vector3(-5, 0, 47), 8f, 1.2f);
            });
            int v;
            string err;
            List<Gantry> g = GantryData.ReadLegacy(bytes, out v, out err);
            Check(err == null, "no error: " + err);
            Check(v == 1 && g.Count == 2, "version 1, 2 gantries");
            Check(g[1].Id == 9 && g[1].End == new Vector3(-5, 0, 47) && g[1].PostHeight == 8f && g[1].BeamDepth == 1.2f, "fields");
            Check(g[0].Overrides.Count == 0, "no overrides");
        }

        private static void V2Loads()
        {
            byte[] bytes = Bytes(w =>
            {
                w.Write(2);
                w.Write(1);
                WriteGantryCore(w, 4, Vector3.zero, new Vector3(20, 0, 0), 7.5f, 1.5f);
                w.Write(1);
                w.Write(6.32f);
                w.Write((byte)SignalSymbol.MergeRight);
                w.Write((byte)SignalSymbol.Auto);
            });
            int v;
            string err;
            List<Gantry> g = GantryData.ReadLegacy(bytes, out v, out err);
            Check(err == null && g.Count == 1, "loads");
            SignalOverride o = g[0].Overrides[0];
            Check(o.Offset == 6.32f && o.Minus == SignalSymbol.MergeRight && o.Plus == SignalSymbol.Auto, "override");
            Check(o.Sign == SignalOverride.UnknownSign, "direction unknown for v2");
        }

        private static void V3From10Loads()
        {
            List<Gantry> original = Sample();
            byte[] bytes = Old10.Write(original);
            int v;
            string err;
            List<Gantry> loaded = GantryData.ReadLegacy(bytes, out v, out err);
            Check(err == null && v == 3, "v3, no error");
            AssertSameCore(original, loaded);
        }

        private static void LegacyBytesIdenticalTo10()
        {
            List<Gantry> gantries = Sample();
            byte[] old = Old10.Write(gantries);
            byte[] now = GantryData.WriteLegacy(gantries, new object());
            Check(old.Length == now.Length, "same length (" + old.Length + " vs " + now.Length + ")");
            for (int i = 0; i < Math.Min(old.Length, now.Length); i++)
            {
                if (old[i] != now[i])
                {
                    Check(false, "first difference at byte " + i);
                    return;
                }
            }
        }

        private static void Loader10ReadsNewSaves()
        {
            List<Gantry> gantries = Sample();
            gantries[0].ClearanceOverride = 7f;          // new settings must not disturb the legacy block
            gantries[1].SignalSizeOverride = 1.8f;
            gantries[1].Style = 3;
            byte[] legacy = GantryData.WriteLegacy(gantries, new object());
            string err;
            List<Gantry> loadedBy10 = Old10.Read(legacy, out err);
            Check(err == null, "1.0 reports no error: " + err);
            AssertSameCore(gantries, loadedBy10);
        }

        private static void NewerSymbolsWrittenAsAuto()
        {
            List<Gantry> gantries = Sample();
            gantries[0].Overrides[0] = new SignalOverride { Offset = 3f, Minus = (SignalSymbol)42, Plus = SignalSymbol.Cross, Sign = 1 };
            byte[] legacy = GantryData.WriteLegacy(gantries, new object());
            string err;
            List<Gantry> loadedBy10 = Old10.Read(legacy, out err);
            Check(loadedBy10[0].Overrides[0].Minus == SignalSymbol.Auto, "unknown-to-1.0 symbol becomes Auto");
            Check(loadedBy10[0].Overrides[0].Plus == SignalSymbol.Cross, "known symbol kept");
        }

        private static void ExtRoundTrip()
        {
            List<Gantry> gantries = Sample();
            gantries[0].ClearanceOverride = 7f;
            gantries[1].SignalSizeOverride = 1.8f;
            gantries[1].Style = 3;
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            Check(loaded[0].ClearanceOverride == 7f && float.IsNaN(loaded[0].SignalSizeOverride) && loaded[0].Style == 0, "gantry 1");
            Check(float.IsNaN(loaded[1].ClearanceOverride) && loaded[1].SignalSizeOverride == 1.8f && loaded[1].Style == 3, "gantry 2");
        }

        private static void NoExtKeepsDefaults()
        {
            List<Gantry> loaded = SaveAndLoad(Sample(), false);
            foreach (Gantry g in loaded)
            {
                Check(float.IsNaN(g.ClearanceOverride) && float.IsNaN(g.SignalSizeOverride) && g.Style == 0, "defaults for #" + g.Id);
            }
        }

        private static void StaleExtIgnored()
        {
            List<Gantry> gantries = Sample();
            gantries[0].ClearanceOverride = 7f;
            byte[] ext = GantryData.WriteExt(gantries);

            // Player goes back to 1.0, deletes gantry #3 and places a new one that reuses id 3 elsewhere.
            List<Gantry> after10 = Sample();
            after10[0].Start = new Vector3(500, 10, 500);
            byte[] legacy = Old10.Write(after10);

            int v;
            string err;
            List<Gantry> loaded = GantryData.ReadLegacy(legacy, out v, out err);
            string extErr;
            int applied = GantryData.ApplyExt(ext, loaded, out extErr);
            Check(float.IsNaN(loaded[0].ClearanceOverride), "moved gantry did not inherit the old setting");
            Check(applied == loaded.Count - 1, "unchanged gantries still get their settings (" + applied + ")");
        }

        private static void FutureExtIgnored()
        {
            List<Gantry> gantries = Sample();
            byte[] ext = Bytes(w =>
            {
                w.Write(99);
                w.Write(1);
                w.Write(3);
                w.Write(123.0f);
            });
            string err;
            int applied = GantryData.ApplyExt(ext, gantries, out err);
            Check(applied == 0 && err != null, "skipped with a message");
            Check(float.IsNaN(gantries[0].ClearanceOverride), "defaults kept");
        }

        private static void CorruptDataIsSafe()
        {
            byte[] full = Old10.Write(Sample());
            for (int cut = 0; cut < full.Length; cut += 3)
            {
                var part = new byte[cut];
                Array.Copy(full, part, cut);
                int v;
                string err;
                List<Gantry> g = GantryData.ReadLegacy(part, out v, out err);
                Check(g != null, "never null");
            }

            int ver;
            string e2;
            List<Gantry> partial = GantryData.ReadLegacy(Truncate(full, full.Length - 5), out ver, out e2);
            Check(e2 != null && partial.Count >= 1, "truncated save keeps complete gantries (" + partial.Count + ") and reports an error");

            byte[] ext = GantryData.WriteExt(Sample());
            for (int cut = 0; cut < ext.Length; cut += 2)
            {
                List<Gantry> target = Sample();
                string err;
                GantryData.ApplyExt(Truncate(ext, cut), target, out err);
            }

            string garbageErr;
            GantryData.ApplyExt(new byte[] { 1, 2, 3, 4, 5, 6, 7 }, Sample(), out garbageErr);
            int gv;
            string gErr;
            GantryData.ReadLegacy(new byte[] { 255, 255, 255, 127, 1 }, out gv, out gErr);
            Check(gErr != null, "garbage legacy data reported, not thrown");
        }

        private static void InsaneExtValuesIgnored()
        {
            List<Gantry> gantries = Sample();
            gantries[0].ClearanceOverride = 5000f;
            gantries[1].SignalSizeOverride = -2f;
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            Check(float.IsNaN(loaded[0].ClearanceOverride) && float.IsNaN(loaded[1].SignalSizeOverride), "fall back to default");
        }

        private static void HeightRoundTrip()
        {
            List<Gantry> gantries = Sample();
            gantries[0].HeightAboveRoad = 6.25f;
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            Check(loaded[0].HeightAboveRoad == 6.25f, "height kept");
            Check(float.IsNaN(loaded[1].HeightAboveRoad), "unset stays NaN (converted on load)");
        }

        private static void ExtV1Loads()
        {
            List<Gantry> gantries = Sample();
            byte[] ext = Bytes(w =>
            {
                w.Write(1);
                w.Write(1);
                Gantry g = gantries[1];
                w.Write(g.Id);
                w.Write(g.Start.x); w.Write(g.Start.y); w.Write(g.Start.z);
                w.Write(g.End.x); w.Write(g.End.y); w.Write(g.End.z);
                w.Write(7f);
                w.Write(1.5f);
                w.Write((byte)2);
            });
            string err;
            int applied = GantryData.ApplyExt(ext, gantries, out err);
            Check(err == null && applied == 1, "applied: " + err);
            Check(gantries[1].ClearanceOverride == 7f && gantries[1].SignalSizeOverride == 1.5f && gantries[1].Style == 2, "v1 fields");
            Check(float.IsNaN(gantries[1].HeightAboveRoad), "height not set by v1 (converted later)");
        }

        private static void ConversionKeepsBeam()
        {
            float[] grounds = { 0f, 60f, 117.6f, -3f };
            float[] posts = { 4f, 7.5f, 9f, 15f };
            float[] clearances = { 4f, 5.5f, 9f };
            // Road below, level with, slightly above and far above the posts (elevated), plus no road at all.
            float[] roadOffsets = { float.NaN, -12f, -0.3f, 0f, 1.5f, 7f, 20f };
            int cases = 0;
            foreach (float g in grounds)
            foreach (float post in posts)
            foreach (float clr in clearances)
            foreach (float off in roadOffsets)
            {
                float road = float.IsNaN(off) ? float.NaN : g + off;
                float legacy = GantryHeight.LegacyBeamBottom(g, post, road, clr);
                float h = GantryHeight.Convert(g, post, road, clr);
                float now = GantryHeight.BeamBottom(g, road, h);
                cases++;
                if (Mathf.Abs(now - legacy) > 0.001f)
                {
                    Check(false, "beam moved: ground " + g + " post " + post + " clr " + clr + " road " + road + ": " + legacy + " -> " + now);
                    return;
                }
            }

            Check(cases > 0, cases + " cases");
        }

        private static void MinimumPost()
        {
            float bottom = GantryHeight.BeamBottom(100f, 80f, 7.5f); // road in a deep cutting
            Check(bottom >= 100f + GantryHeight.MinPost, "floor applied: " + bottom);
        }

        private static void EquivalentPostHeightMatches10()
        {
            float g = 117.6f, road = 130f, h = 5f;
            float bottom = GantryHeight.BeamBottom(g, road, h);
            float post = GantryHeight.EquivalentPostHeight(g, bottom);
            float in10 = GantryHeight.LegacyBeamBottom(g, post, road, 5.5f);
            Check(Mathf.Abs(in10 - Mathf.Max(bottom, road + 5.5f)) < 0.001f, "1.0 draws the same beam (or its own clearance minimum)");
        }

        private static void HeadLayoutRoundTrip()
        {
            List<Gantry> gantries = Sample();
            SignalOverride o = gantries[0].Overrides[0];
            o.Nudge = 0.75f;
            o.Size = 1.6f;
            gantries[0].Overrides[0] = o;
            gantries[1].Overrides.Add(new SignalOverride { Offset = 4f, Minus = SignalSymbol.Auto, Plus = SignalSymbol.Auto, Sign = 1, Nudge = -1.25f });
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            Check(loaded[0].Overrides[0].Nudge == 0.75f && loaded[0].Overrides[0].Size == 1.6f, "gantry 1 head");
            Check(loaded[0].Overrides[1].Nudge == 0f && loaded[0].Overrides[1].Size == 0f, "untouched head stays default");
            Check(loaded[1].Overrides.Count == 1 && loaded[1].Overrides[0].Nudge == -1.25f, "layout-only head kept");
        }

        private static void Loader10ReadsLayoutOnlyHeads()
        {
            List<Gantry> gantries = Sample();
            gantries[1].Overrides.Add(new SignalOverride { Offset = 4f, Minus = SignalSymbol.Auto, Plus = SignalSymbol.Auto, Sign = 1, Nudge = 2f, Size = 1f });
            byte[] legacy = GantryData.WriteLegacy(gantries, new object());
            string err;
            List<Gantry> by10 = Old10.Read(legacy, out err);
            Check(err == null, "1.0 reads it: " + err);
            Check(by10[1].Overrides.Count == 1 && by10[1].Overrides[0].Minus == SignalSymbol.Auto && by10[1].Overrides[0].Plus == SignalSymbol.Auto,
                  "1.0 sees a harmless Auto/Auto entry");
        }

        private static void UnmatchedLayoutDropped()
        {
            List<Gantry> gantries = Sample();
            SignalOverride o = gantries[0].Overrides[0];
            o.Nudge = 1f;
            gantries[0].Overrides[0] = o;
            byte[] ext = GantryData.WriteExt(gantries);

            // Same gantry, but its sign entry is gone (e.g. reset in 1.0 before saving).
            List<Gantry> target = Sample();
            target[0].Overrides.RemoveAt(0);
            string err;
            GantryData.ApplyExt(ext, target, out err);
            Check(err == null, "no error: " + err);
            foreach (SignalOverride x in target[0].Overrides)
            {
                Check(x.Nudge == 0f && x.Size == 0f, "no layout attached to another head");
            }
        }

        private static void InsaneLayoutIgnored()
        {
            List<Gantry> gantries = Sample();
            SignalOverride o = gantries[0].Overrides[0];
            o.Nudge = 500f;
            o.Size = 99f;
            gantries[0].Overrides[0] = o;
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            Check(loaded[0].Overrides[0].Nudge == 0f && loaded[0].Overrides[0].Size == 0f, "fell back to default");
        }

        private static List<Gantry> SpeedSample()
        {
            List<Gantry> gantries = Sample();
            SignalOverride o = gantries[0].Overrides[0];
            o.Minus = SignalSymbol.SpeedLimit;
            o.MinusValue = 80;
            o.Plus = SignalSymbol.Cross;
            gantries[0].Overrides[0] = o;
            gantries[1].Overrides.Add(new SignalOverride { Offset = 4f, Minus = SignalSymbol.Arrow, Plus = SignalSymbol.SpeedAuto, Sign = 1 });
            return gantries;
        }

        private static void SpeedFacesRoundTrip()
        {
            List<Gantry> loaded = SaveAndLoad(SpeedSample(), true);
            SignalOverride a = loaded[0].Overrides[0], b = loaded[1].Overrides[0];
            Check(a.Minus == SignalSymbol.SpeedLimit && a.MinusValue == 80 && a.Plus == SignalSymbol.Cross, "speed limit 80 + Cross");
            Check(b.Minus == SignalSymbol.Arrow && b.Plus == SignalSymbol.SpeedAuto, "road speed face");
            Check(loaded[0].Overrides[1].Minus == SignalSymbol.Hidden, "other heads untouched");
        }

        private static void Loader10ReadsSpeedAsAuto()
        {
            byte[] legacy = GantryData.WriteLegacy(SpeedSample(), new object());
            string err;
            List<Gantry> by10 = Old10.Read(legacy, out err);
            Check(err == null, "1.0 reads it: " + err);
            Check(by10[0].Overrides[0].Minus == SignalSymbol.Auto && by10[0].Overrides[0].Plus == SignalSymbol.Cross, "speed face is Auto, Cross kept");
            Check(by10[1].Overrides[0].Minus == SignalSymbol.Arrow && by10[1].Overrides[0].Plus == SignalSymbol.Auto, "road speed is Auto");
        }

        private static List<Gantry> ReloadAfter10(List<Gantry> saved, Action<List<Gantry>> changeIn10)
        {
            byte[] ext = GantryData.WriteExt(saved);
            int v;
            string err;
            List<Gantry> in10 = GantryData.ReadLegacy(GantryData.WriteLegacy(saved, new object()), out v, out err);
            changeIn10(in10);
            // 1.0 keeps the extension key untouched; the next 1.1 load sees 1.0's legacy block plus the old ext block.
            List<Gantry> loaded = GantryData.ReadLegacy(GantryData.WriteLegacy(in10, new object()), out v, out err);
            GantryData.ApplyExt(ext, loaded, out err);
            Check(err == null, "ext read ok: " + err);
            return loaded;
        }

        private static void FaceChangedIn10Wins()
        {
            List<Gantry> loaded = ReloadAfter10(SpeedSample(), g =>
            {
                SignalOverride o = g[0].Overrides[0];
                o.Minus = SignalSymbol.MergeLeft;
                g[0].Overrides[0] = o;
            });
            Check(loaded[0].Overrides[0].Minus == SignalSymbol.MergeLeft && loaded[0].Overrides[0].MinusValue == 0, "1.0's MergeLeft kept");
            Check(loaded[1].Overrides[0].Plus == SignalSymbol.SpeedAuto, "untouched speed face restored");
        }

        private static void PlainFaceResetIn10Kept()
        {
            List<Gantry> loaded = ReloadAfter10(SpeedSample(), g =>
            {
                SignalOverride o = g[0].Overrides[0];
                o.Plus = SignalSymbol.Auto;
                g[0].Overrides[0] = o;
            });
            Check(loaded[0].Overrides[0].Plus == SignalSymbol.Auto, "Cross reset to Auto in 1.0 stays Auto");
            Check(loaded[0].Overrides[0].Minus == SignalSymbol.SpeedLimit && loaded[0].Overrides[0].MinusValue == 80, "speed face restored");
        }

        private static void UnknownExtSymbolIsAuto()
        {
            List<Gantry> gantries = Sample();
            SignalOverride o = gantries[0].Overrides[0];
            o.Plus = (SignalSymbol)300;
            o.PlusValue = 5;
            gantries[0].Overrides[0] = o;
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            Check(loaded[0].Overrides[0].Plus == SignalSymbol.Auto, "future sign shows Auto");
            Check(loaded[0].Overrides[0].Minus == SignalSymbol.MergeRight, "known face kept");
        }

        private static void WarningsRoundTrip()
        {
            List<Gantry> gantries = Sample();
            gantries[1].Overrides.Add(new SignalOverride { Offset = 4f, Minus = SignalSymbol.Roadworks, Plus = SignalSymbol.EndRestrictions, Sign = 1 });
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            Check(loaded[1].Overrides[0].Minus == SignalSymbol.Roadworks && loaded[1].Overrides[0].Plus == SignalSymbol.EndRestrictions, "kept");
            string err;
            List<Gantry> by10 = Old10.Read(GantryData.WriteLegacy(gantries, new object()), out err);
            Check(err == null && by10[1].Overrides[0].Minus == SignalSymbol.Auto && by10[1].Overrides[0].Plus == SignalSymbol.Auto, "1.0 sees Auto");
        }

        private static void RampSignRoundTrip()
        {
            List<Gantry> gantries = Sample();
            gantries[1].Overrides.Add(new SignalOverride
            {
                Offset = 4f, Minus = SignalSymbol.RampMetered, MinusValue = 4321, Plus = SignalSymbol.Cross, Sign = 1
            });
            gantries[1].Overrides.Add(new SignalOverride { Offset = 8f, Minus = SignalSymbol.RampMetered, Plus = SignalSymbol.Auto, Sign = -1 });
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            SignalOverride a = loaded[1].Overrides[0], b = loaded[1].Overrides[1];
            Check(a.Minus == SignalSymbol.RampMetered && a.MinusValue == 4321, "linked sign keeps its node");
            Check(a.Plus == SignalSymbol.Cross, "other face kept");
            Check(b.Minus == SignalSymbol.RampMetered && b.MinusValue == 0, "unlinked sign stays unlinked");
            AssertSameCore(gantries, loaded);

            string err;
            List<Gantry> by10 = Old10.Read(GantryData.WriteLegacy(gantries, new object()), out err);
            Check(err == null && by10[1].Overrides[0].Minus == SignalSymbol.Auto && by10[1].Overrides[0].Plus == SignalSymbol.Cross,
                "1.0 sees Auto beside the Cross");

            // 1.1.0 reads extension versions up to 4 and turns symbols it doesn't know into Auto, so the block must stay v4.
            byte[] ext = GantryData.WriteExt(gantries);
            Check(BitConverter.ToInt32(ext, 0) == 4, "extension block still version 4");
        }

        private static void AtlasTiles()
        {
            foreach (SignStyle style in SignStyles.Available)
            {
                GantryTool.Render.SignAtlas atlas = GantryTool.Render.SignAtlas.For(style);
                var seen = new HashSet<int>();
                foreach (SignDef def in SignCatalog.All)
                {
                    int t = atlas.TileOf(new FaceSign(def.Symbol, 0));
                    if (SignCatalog.IsAvailable(style, def.Symbol))
                    {
                        Check(def.Symbol == SignalSymbol.Blank || t != 5, style + ": " + def.Symbol + " has a tile");
                        Check(seen.Add(t), style + ": " + def.Symbol + " tile is unique");
                    }
                    else
                    {
                        int expected = atlas.TileOf(new FaceSign(SignCatalog.Fallback(style, def.Symbol), 0));
                        Check(t == expected, style + ": missing " + def.Symbol + " shows its fallback");
                    }
                }

                foreach (int v in SpeedUnits.Values(SignStyles.UsesMph(style)))
                {
                    int t = atlas.TileOf(new FaceSign(SignalSymbol.SpeedLimit, SpeedUnits.ToKmh(v, SignStyles.UsesMph(style))));
                    Check(t != 5 && seen.Add(t), style + ": speed " + v + " has its own tile");
                }

                Check(atlas.TileOf(new FaceSign((SignalSymbol)300, 0)) == 5, style + ": unknown sign draws blank");
                Check(atlas.Height <= 2048, style + ": atlas fits (" + atlas.Height + " px)");
            }

            GantryTool.Render.SignAtlas eu = GantryTool.Render.SignAtlas.For(SignStyle.Europe);
            for (int s = 1; s <= 6; s++)
            {
                Check(eu.TileOf(new FaceSign((SignalSymbol)s, 0)) == s - 1, "1.0 tile layout unchanged for " + (SignalSymbol)s);
            }

            SignalSymbol am, ap;
            SignalRules.Auto(1, GantryTool.Detect.LaneRestriction.None, out am, out ap, SignStyle.UnitedKingdom);
            Check(am == SignalSymbol.Blank && ap == SignalSymbol.Cross, "UK: open lanes blank on Auto");
            Check(SignCatalog.IsAvailable(SignStyle.UnitedKingdom, SignalSymbol.Arrow), "UK: green arrow can be picked");
            SignalRules.Auto(1, GantryTool.Detect.LaneRestriction.None, out am, out ap, SignStyle.Europe);
            Check(am == SignalSymbol.Arrow, "Europe: Auto unchanged");
            Check(SignCatalog.Fallback(SignStyle.Europe, SignalSymbol.YellowCross) == SignalSymbol.Cross, "yellow X -> red X");
            Check(SignCatalog.Fallback(SignStyle.Netherlands, SignalSymbol.Roadworks) == SignalSymbol.Blank, "NL: no warnings");
        }

        private static void CustomRoundTrip()
        {
            CustomSigns.Clear();
            ushort a = CustomSigns.AddText("stau", "5 km", 1);
            ushort b = CustomSigns.AddImage("logo.png", new byte[] { 1, 2, 3, 4 }, true);
            ushort unused = CustomSigns.AddText("unused", "", 0);
            List<Gantry> gantries = Sample();
            gantries[1].Overrides.Add(new SignalOverride { Offset = 4f, Minus = SignalSymbol.Custom, MinusValue = a, Plus = SignalSymbol.Custom, PlusValue = b, Sign = 1 });

            byte[] bytes = CustomSigns.Write(CustomSigns.All(), CustomSigns.UsedIds(gantries, new object()));
            string err;
            List<CustomSign> read = CustomSigns.Read(bytes, out err);
            Check(err == null, "no error: " + err);
            Check(read.Count == 2, "unused sign dropped (" + read.Count + ")");
            CustomSign t = read.Find(x => x.Id == a), i = read.Find(x => x.Id == b);
            Check(t != null && t.Kind == CustomKind.Text && t.Line1 == "STAU" && t.Line2 == "5 KM" && t.Colour == 1, "text sign");
            Check(i != null && i.Kind == CustomKind.Image && i.LedLook && i.FileName == "logo.png" && i.Image.Length == 4 && i.Image[3] == 4, "image sign");
            Check(read.Find(x => x.Id == unused) == null, "unused not saved");
            CustomSigns.Clear();
        }

        private static void CustomFaces()
        {
            List<Gantry> gantries = Sample();
            gantries[1].Overrides.Add(new SignalOverride { Offset = 4f, Minus = SignalSymbol.Custom, MinusValue = 7, Plus = SignalSymbol.Arrow, Sign = 1 });
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            Check(loaded[1].Overrides[0].Minus == SignalSymbol.Custom && loaded[1].Overrides[0].MinusValue == 7, "custom face and id kept");
            string err;
            List<Gantry> by10 = Old10.Read(GantryData.WriteLegacy(gantries, new object()), out err);
            Check(err == null && by10[1].Overrides[0].Minus == SignalSymbol.Auto && by10[1].Overrides[0].Plus == SignalSymbol.Arrow, "1.0 sees Auto");
            GantryTool.Render.SignAtlas atlas = GantryTool.Render.SignAtlas.For(SignStyle.Europe);
            Check(atlas.TileOf(new FaceSign(SignalSymbol.Custom, 999)) == 5, "a missing custom sign draws blank");
        }

        private static void CustomCorrupt()
        {
            CustomSigns.Clear();
            CustomSigns.AddText("A", "B", 0);
            CustomSigns.AddImage("x.png", new byte[300], false);
            byte[] good = CustomSigns.Write(CustomSigns.All(), null);
            string err;
            for (int cut = 0; cut < good.Length; cut += 7)
            {
                var part = new byte[cut];
                Array.Copy(good, part, cut);
                List<CustomSign> r = CustomSigns.Read(part, out err);
                Check(r != null, "never null");
            }

            var garbage = new byte[64];
            new System.Random(5).NextBytes(garbage);
            Check(CustomSigns.Read(garbage, out err) != null && err != null, "garbage reported, not thrown");
            CustomSigns.Clear();
        }

        private static void CustomLibraryRules()
        {
            CustomSigns.Clear();
            Check(CustomSigns.CleanLine("hello worlds") == "HELLO WORL", "upper-case, 10 characters");
            Check(CustomSigns.CleanLine("a{b}c") == "ABC", "unknown characters dropped");
            Check(CustomSigns.AddText("", "  ", 0) == 0, "empty text refused");
            ushort x = CustomSigns.AddText("exit", "12", 2);
            Check(x != 0 && CustomSigns.AddText("EXIT", "12", 2) == x, "duplicate reused");
            Check(CustomSigns.AddText("exit", "12", 3) != x, "different colour is a new sign");
            Check(CustomSigns.AddImage("big.png", new byte[CustomSigns.MaxImageBytes + 1], false) == 0, "oversized picture refused");
            for (int i = 0; i < CustomSigns.MaxSigns + 5; i++)
            {
                CustomSigns.AddText("S" + i, "", 0);
            }

            Check(CustomSigns.Count == CustomSigns.MaxSigns, "library capped at " + CustomSigns.MaxSigns);
            Check(CustomSigns.AddText("MORE", "", 0) == 0, "full library refuses new signs");
            CustomSigns.Clear();
        }

        private static void CustomAtlasFits()
        {
            CustomSigns.Clear();
            for (int i = 0; i < CustomSigns.MaxSigns; i++)
            {
                CustomSigns.AddText("T" + i, "", 0);
            }

            foreach (SignStyle style in SignStyles.Available)
            {
                GantryTool.Render.SignAtlas atlas = GantryTool.Render.SignAtlas.For(style);
                Check(atlas.Height <= 2048, style + ": " + atlas.Height + " px");
                Check(atlas.TileOf(new FaceSign(SignalSymbol.Arrow, 0)) == 0, style + ": row 1 unchanged");
                var seen = new HashSet<int>();
                foreach (CustomSign c in CustomSigns.All())
                {
                    Check(seen.Add(atlas.TileOf(new FaceSign(SignalSymbol.Custom, c.Id))), style + ": custom tiles unique");
                }
            }

            CustomSigns.Clear();
        }

        private static void CustomThreeLines()
        {
            CustomSigns.Clear();
            ushort two = CustomSigns.AddText("left lane", "closed", 1);
            byte[] v1 = CustomSigns.Write(CustomSigns.All(), null);
            Check(BitConverter.ToInt32(v1, 0) == 1, "no third line: still v1, so 1.1 can read it");
            string err;
            List<CustomSign> read = CustomSigns.Read(v1, out err);
            Check(err == null && read[0].Line1 == "LEFT LANE" && read[0].Line2 == "CLOSED" && read[0].Line3 == "", "v1 reads back");

            ushort three = CustomSigns.AddText("accident", "ahead", 2, "slow down");
            byte[] v2 = CustomSigns.Write(CustomSigns.All(), null);
            Check(BitConverter.ToInt32(v2, 0) == 2, "third line: v2");
            read = CustomSigns.Read(v2, out err);
            CustomSign t = read.Find(x => x.Id == three);
            Check(err == null && read.Count == 2 && t.Line1 == "ACCIDENT" && t.Line2 == "AHEAD" && t.Line3 == "SLOW DOWN" && t.Colour == 2, "v2 reads back");
            Check(read.Find(x => x.Id == two).Line3 == "", "other signs unaffected");
            Check(t.Lines.Length == 3 && t.Label == "ACCIDENT AHEAD SLOW DOWN", "lines and label");

            Check(CustomSigns.AddText("accident", "ahead", 2, "slow down") == three, "duplicate reused");
            ushort gap = CustomSigns.AddText("", "only", 0, "this");
            CustomSign g = CustomSigns.Get(gap);
            Check(g.Line1 == "ONLY" && g.Line2 == "THIS" && g.Line3 == "", "empty lines close up");
            CustomSigns.Clear();
        }

        private static void CustomTextFits()
        {
            int wide = GantryTool.Render.LedFont.Width("WWWWWWWWWW");
            Check(wide <= 62, "10 wide letters are " + wide + " dots on a 64-dot grid");
            Check(3 * GantryTool.Render.LedFont.Height + 2 * 3 <= 38, "3 lines fit the normal grid's height");
        }

        private static void ExitArrows()
        {
            List<Gantry> gantries = Sample();
            gantries[1].Overrides.Add(new SignalOverride { Offset = 4f, Minus = SignalSymbol.ExitLeft, Plus = SignalSymbol.ExitRight, Sign = 1 });
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            Check(loaded[1].Overrides[0].Minus == SignalSymbol.ExitLeft && loaded[1].Overrides[0].Plus == SignalSymbol.ExitRight, "round-trip");
            string err;
            List<Gantry> by10 = Old10.Read(GantryData.WriteLegacy(gantries, new object()), out err);
            Check(err == null && by10[1].Overrides[0].Minus == SignalSymbol.Auto && by10[1].Overrides[0].Plus == SignalSymbol.Auto, "1.0 sees Auto");
            foreach (SignStyle style in SignStyles.Available)
            {
                GantryTool.Render.SignAtlas atlas = GantryTool.Render.SignAtlas.For(style);
                int l = atlas.TileOf(new FaceSign(SignalSymbol.ExitLeft, 0)), r = atlas.TileOf(new FaceSign(SignalSymbol.ExitRight, 0));
                Check(l != 5 && r != 5 && l != r, style + ": own tiles");
                Check(atlas.TileOf(new FaceSign(SignalSymbol.Arrow, 0)) == 0, style + ": row 1 unchanged");
            }
        }

        private static void GuideJson()
        {
            string text = "{\"a\":[1,2.5,-3e2,true,false,null],\"b\":{\"c\":\"x\\n\\\"y\\u00e9\"},\"d\":[]}";
            var o = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(text);
            var a = (List<object>)o["a"];
            Check((double)a[1] == 2.5 && (double)a[2] == -300.0 && (bool)a[3] && a[5] == null, "values");
            Check(GantryTool.Guide.Json.Str((Dictionary<string, object>)o["b"], "c") == "x\n\"y\u00e9", "escapes");
            var again = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.Json.Write(o));
            Check(GantryTool.Guide.Json.Write(again) == GantryTool.Guide.Json.Write(o), "round-trip");
            foreach (string bad in new[] { "", "{", "[1,", "{\"a\"}", "tru", "\"x", "[1 2]", "{}x" })
            {
                bool threw = false;
                try
                {
                    GantryTool.Guide.Json.Parse(bad);
                }
                catch (FormatException)
                {
                    threw = true;
                }

                Check(threw, "rejects: " + bad);
            }
        }

        private static void GuideTemplates()
        {
            List<string> names = GantryTool.Guide.GuideAssets.TemplateNames("us");
            Check(names.Count >= 13, names.Count + " templates");
            foreach (string name in names)
            {
                GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(GantryTool.Guide.GuideAssets.Template("us", name));
                Check(s.Width > 10f && s.Height > 10f, name + " has a size");
                Check(s.PixelWidth <= 1024 && s.PixelHeight <= 1024, name + " fits the texture limit");
                int solid = 0;
                foreach (Color32 c in s.Pixels)
                {
                    solid += c.a == 255 ? 1 : 0;
                }

                Check(solid > s.Pixels.Length / 2, name + " is mostly solid");
            }
        }

        private static Dictionary<string, object> GuideText(string text)
        {
            var item = new Dictionary<string, object> { { "type", "text" }, { "text", text } };
            return new Dictionary<string, object> { { "theme", "us" }, { "items", new List<object> { item } } };
        }

        private static void GuideLayout()
        {
            GantryTool.Guide.GuideSign small = GantryTool.Guide.GuideRenderer.Render(GuideText("Bo"));
            GantryTool.Guide.GuideSign big = GantryTool.Guide.GuideRenderer.Render(GuideText("Boston Downtown"));
            Check(big.Width > small.Width * 2f && big.Height == small.Height, "longer text is wider, not taller");
            Dictionary<string, object> doc = GuideText("Boston");
            doc["minWidth"] = 400.0;
            Check(GantryTool.Guide.GuideRenderer.Render(doc).Width == 400f, "minimum width");
            var tab = new Dictionary<string, object> { { "type", "tab" }, { "items", new List<object> { new Dictionary<string, object> { { "type", "text" }, { "text", "EXIT 1" }, { "height", 10.0 } } } } };
            Dictionary<string, object> withTab = GuideText("Boston");
            ((List<object>)withTab["items"]).Insert(0, tab);
            GantryTool.Guide.GuideSign t = GantryTool.Guide.GuideRenderer.Render(withTab);
            Check(t.TabHeight > 0f && t.Height > small.Height, "a tab adds height on top");
            Check(t.Pixels[0].a == 0, "the corner beside a right tab is transparent");
        }

        private static void GuideBadDesigns()
        {
            var r = new System.Random(3);
            var designs = new List<Dictionary<string, object>>
            {
                new Dictionary<string, object>(),
                new Dictionary<string, object> { { "theme", "nosuchtheme" }, { "items", new List<object> { 5.0, null, "x" } } },
                new Dictionary<string, object> { { "items", new List<object> { new Dictionary<string, object> { { "type", "shield" }, { "network", "NOPE" }, { "number", 12.0 } } } } },
                new Dictionary<string, object> { { "items", new List<object> { new Dictionary<string, object> { { "type", "arrow" }, { "direction", "sideways" }, { "height", 0.0 } } } } },
                new Dictionary<string, object> { { "items", new List<object> { new Dictionary<string, object> { { "type", "text" }, { "text", "\u2603\u00e9" }, { "font", "NoSuchFont" } } } } },
                new Dictionary<string, object> { { "items", new List<object> { new Dictionary<string, object> { { "type", "panel" } }, new Dictionary<string, object> { { "type", "row" }, { "items", 7.0 } }, new Dictionary<string, object> { { "type", "diagram" } } } } },
                new Dictionary<string, object> { { "minWidth", 99999.0 }, { "height", 99999.0 }, { "items", new List<object>() } },
                new Dictionary<string, object> { { "minWidth", -5.0 }, { "border", -3.0 }, { "cornerRadius", -2.0 }, { "margin", -9.0 } }
            };
            foreach (Dictionary<string, object> d in designs)
            {
                GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(d, 256);
                Check(s.PixelWidth >= 1 && s.PixelHeight >= 1 && s.PixelWidth <= 256 && s.PixelHeight <= 256, "bad design still draws inside the limit");
            }
        }

        private static List<GantryTool.Detect.GantryLane> GuideLanes()
        {
            var lanes = new List<GantryTool.Detect.GantryLane>();
            for (int i = 0; i < 4; i++)
            {
                lanes.Add(new GantryTool.Detect.GantryLane { Offset = 5f + i * 3f, Width = 3f, TravelSign = i < 3 ? 1 : -1 });
            }

            return lanes;
        }

        private static void GuideOldSave()
        {
            byte[] bytes = Bytes(w =>
            {
                List<Gantry> g = Sample();
                w.Write(1);
                w.Write(1);
                w.Write(g[1].Id);
                foreach (float v in new[] { g[1].Start.x, g[1].Start.y, g[1].Start.z, g[1].End.x, g[1].End.y, g[1].End.z })
                {
                    w.Write(v);
                }

                w.Write(true);
                w.Write(1);
                w.Write((byte)1);
                w.Write(2f);
                w.Write(1f);
                w.Write((sbyte)-1);
                w.Write("{}");
            });
            List<Gantry> loaded = Sample();
            string err;
            GuideData.Apply(bytes, loaded, out err);
            Check(err == null, "no error: " + err);
            Check(loaded[1].GuideSigns.Count == 1 && loaded[1].GuideSigns[0].FitFirst == 0 && !loaded[1].GuideSigns[0].LaneArrows, "loads as a hand-placed sign");

            loaded[1].GuideSigns[0] = new GuideHead { Id = 1, Along = 2f, Scale = 1f, Side = 1, Design = "{}", FitFirst = 2, FitLast = 3, LaneArrows = true };
            List<Gantry> again = Sample();
            GuideData.Apply(GuideData.Write(loaded, new object()), again, out err);
            GuideHead h = again[1].GuideSigns[0];
            Check(err == null && h.FitFirst == 2 && h.FitLast == 3 && h.LaneArrows, "lane fitting is saved");
        }

        private static void GuideFaceLanes()
        {
            List<GantryTool.Detect.GantryLane> minus = GantryTool.Guide.GuideFit.FaceLanes(GuideLanes(), -1);
            Check(minus.Count == 3 && minus[0].Offset == 5f && minus[2].Offset == 11f, "-side face: along the beam");
            List<GantryTool.Detect.GantryLane> plus = GantryTool.Guide.GuideFit.FaceLanes(GuideLanes(), 1);
            Check(plus.Count == 1 && plus[0].Offset == 14f, "+side face: the other direction");
            var two = new List<GantryTool.Detect.GantryLane> { new GantryTool.Detect.GantryLane { Offset = 1f }, new GantryTool.Detect.GantryLane { Offset = 2f } };
            Check(GantryTool.Guide.GuideFit.FaceLanes(two, 1)[0].Offset == 2f, "two-way lanes show on both; +side face runs back along the beam");
        }

        /// <summary>Middles of the arrows in a row of pixels through a rendered sign, in sign units from its centre.</summary>
        private static List<float> ArrowCentres(GantryTool.Guide.GuideSign s, int y)
        {
            var found = new List<float>();
            float ppu = s.PixelWidth / s.Width;
            int margin = Mathf.CeilToInt(8f * ppu), start = -1;
            for (int x = margin; x < s.PixelWidth - margin; x++)
            {
                bool light = s.Pixels[y * s.PixelWidth + x].r > 128;
                if (light && start < 0)
                {
                    start = x;
                }
                else if (!light && start >= 0)
                {
                    found.Add(((start + x) * 0.5f) / ppu - s.Width * 0.5f);
                    start = -1;
                }
            }

            return found;
        }

        private static void GuideFitSpan()
        {
            string design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template("us", "pull-through"));
            var h = new GuideHead { Id = 1, Along = 1f, Scale = 1f, Side = -1, Design = design, FitFirst = 1, FitLast = 3, LaneArrows = true };
            GantryTool.Guide.GuidePlacement p = GantryTool.Guide.GuideFit.Resolve(h, GuideLanes());
            Check(p.Fitted && Mathf.Abs(p.Along - 8f) < 0.01f, "centred over the lanes (" + p.Along + ")");
            var doc = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(p.Design);
            GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(doc, 2048, 3f);
            float metres = s.Width * GantryTool.Guide.GuideFit.MetresPerUnit * p.Scale;
            Check(Mathf.Abs(metres - 8.6f) < 0.05f, "as wide as the lanes, less a small gap (" + metres + ")");

            int y = s.PixelHeight - Mathf.CeilToInt(28f * s.PixelHeight / s.Height); // through the arrows: 16 of border and margin, then 24 tall
            List<float> arrows = ArrowCentres(s, y);
            float unit = 3f / (GantryTool.Guide.GuideFit.MetresPerUnit * p.Scale);
            Check(arrows.Count == 3, "one arrow per lane (" + arrows.Count + ")");
            for (int i = 0; i < 3 && i < arrows.Count; i++)
            {
                Check(Mathf.Abs(arrows[i] - (i - 1) * unit) < 4f, "arrow " + i + " over its lane (" + arrows[i] + " vs " + (i - 1) * unit + ")");
            }

            h.FitFirst = h.FitLast = 2;
            p = GantryTool.Guide.GuideFit.Resolve(h, GuideLanes());
            Check(Mathf.Abs(p.Along - 8f) < 0.01f, "one lane: over that lane");
            h.FitFirst = 9;
            h.FitLast = 9;
            Check(Mathf.Abs(GantryTool.Guide.GuideFit.Resolve(h, GuideLanes()).Along - 11f) < 0.01f, "lanes taken away: falls back to the last one");
            h.FitFirst = 1;
            h.FitLast = 3;
            h.LaneArrows = false;
            string plain = GantryTool.Guide.GuideFit.Resolve(h, GuideLanes()).Design;
            Check(plain.Contains("\"arrow\"") && !plain.Contains("laneArrows"), "without lane arrows the design's own stay");
            h.FitFirst = 0;
            Check(GantryTool.Guide.GuideFit.Resolve(h, GuideLanes()).Design == design, "not fitted: untouched");
        }

        private static void GuideFitLimits()
        {
            string wide = GantryTool.Guide.Json.Write(GuideText("A very long place name indeed, far too long for one lane"));
            var h = new GuideHead { Id = 1, Scale = 1f, Side = -1, Design = wide, FitFirst = 1, FitLast = 1 };
            GantryTool.Guide.GuidePlacement p = GantryTool.Guide.GuideFit.Resolve(h, GuideLanes());
            Check(p.Scale < 1f && p.Scale >= GuideData.MinScale, "legend shrinks (" + p.Scale + ")");
            foreach (string bad in new[] { "", "not json", "[1,2]", "{\"items\":7}", "{\"items\":[{\"type\":\"row\",\"items\":[]}]}" })
            {
                h.Design = bad;
                h.LaneArrows = true;
                GantryTool.Guide.GuideFit.Resolve(h, GuideLanes()); // must not throw
            }

            h.Design = wide;
            Check(!GantryTool.Guide.GuideFit.Resolve(h, new List<GantryTool.Detect.GantryLane>()).Fitted, "no lanes: placed by hand");
            var odd = new Dictionary<string, object> { { "items", new List<object> { new Dictionary<string, object> { { "type", "laneArrows" }, { "at", new List<object> { "x", null, 1e9, -1e9 } } } } } };
            GantryTool.Guide.GuideRenderer.Render(odd, 256);
            GantryTool.Guide.GuideSign big = GantryTool.Guide.GuideRenderer.Render(new Dictionary<string, object> { { "minWidth", 2000.0 }, { "height", 800.0 } }, 2048, 3f);
            Check(big.PixelWidth * big.PixelHeight <= 1100000, "area stays limited (" + big.PixelWidth + " x " + big.PixelHeight + ")");
        }

        private static void GuideDefaultRange()
        {
            byte first, last;
            var signs = new List<GuideHead>();
            GantryTool.Guide.GuideFit.DefaultRange(GuideLanes(), signs, -1, out first, out last);
            Check(first == 1 && last == 3, "all lanes of that face");
            signs.Add(new GuideHead { Id = 1, Side = -1, FitFirst = 1, FitLast = 2 });
            GantryTool.Guide.GuideFit.DefaultRange(GuideLanes(), signs, -1, out first, out last);
            Check(first == 3 && last == 3, "what is still free");
            GantryTool.Guide.GuideFit.DefaultRange(GuideLanes(), signs, 1, out first, out last);
            Check(first == 1 && last == 1, "the other face is separate");
            signs.Add(new GuideHead { Id = 2, Side = -1, FitFirst = 3, FitLast = 3 });
            GantryTool.Guide.GuideFit.DefaultRange(GuideLanes(), signs, -1, out first, out last);
            Check(first == 1 && last == 3, "none free: all of them");
            GantryTool.Guide.GuideFit.DefaultRange(new List<GantryTool.Detect.GantryLane>(), signs, -1, out first, out last);
            Check(first == 0 && last == 0, "no lanes: placed by hand");
        }

        private static void GuideLaneRow()
        {
            Func<string, Dictionary<string, object>> row = dir => new Dictionary<string, object>
            {
                { "type", "row" },
                { "items", new List<object> { new Dictionary<string, object> { { "type", "arrow" }, { "direction", dir } } } }
            };
            Dictionary<string, object> first = row("up-right"), second = row("up");
            var doc = new Dictionary<string, object> { { "theme", "us" }, { "items", new List<object> { first, second } } };
            Check(GantryTool.Guide.GuideFit.LaneRowIndex(doc) == 0, "no mark: the first row of arrows");
            second[GantryTool.Guide.GuideFit.PerLaneKey] = true;
            Check(GantryTool.Guide.GuideFit.LaneRowIndex(doc) == 1, "the marked row wins");

            var h = new GuideHead { Id = 1, Scale = 1f, Side = -1, Design = GantryTool.Guide.Json.Write(doc), FitFirst = 1, FitLast = 3, LaneArrows = true };
            var fitted = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.GuideFit.Resolve(h, GuideLanes()).Design);
            List<object> items = GantryTool.Guide.Json.Arr(fitted, "items");
            var lanes = (Dictionary<string, object>)items[1];
            Check(GantryTool.Guide.Json.Str((Dictionary<string, object>)items[0], "type") == "row", "the single arrow stays");
            Check(GantryTool.Guide.Json.Str(lanes, "type") == "laneArrows", "the marked row takes the lanes");
            Check(GantryTool.Guide.Json.Arr(lanes, "at").Count == 3 && GantryTool.Guide.Json.Arr(lanes, "items").Count == 3, "one per lane");
            Check(GantryTool.Guide.Json.Str((Dictionary<string, object>)GantryTool.Guide.Json.Arr(lanes, "items")[2], "direction") == "up", "new lanes copy the arrow before them");

            // Each lane has its own arrow: an exit lane can split while the others go straight.
            Dictionary<string, object> split = row("up");
            GantryTool.Guide.Json.Arr(split, "items").Add(new Dictionary<string, object> { { "type", "arrow" }, { "direction", "none" } });
            GantryTool.Guide.Json.Arr(split, "items").Add(new Dictionary<string, object> { { "type", "arrow" }, { "direction", "split-right" } });
            split[GantryTool.Guide.GuideFit.PerLaneKey] = true;
            h.Design = GantryTool.Guide.Json.Write(new Dictionary<string, object> { { "theme", "us" }, { "items", new List<object> { split } } });
            fitted = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.GuideFit.Resolve(h, GuideLanes()).Design);
            var found = new Dictionary<string, GantryTool.Guide.GuidePart>();
            foreach (GantryTool.Guide.GuidePart p in GantryTool.Guide.GuideRenderer.Render(fitted).Parts)
            {
                found[p.Path] = p;
            }

            Check(found.ContainsKey("0/0") && found.ContainsKey("0/1") && found.ContainsKey("0/2"), "each lane's arrow can be clicked, even with none drawn");
            Check(found["0/0"].X < found["0/1"].X && found["0/1"].X < found["0/2"].X, "in lane order");
            Check(found["0"].Type == "laneArrows" && found["0"].W > found["0/0"].W, "the whole row is there too");

            // Arrows mixed with other parts come out into their own row, the other parts staying.
            var chip = new Dictionary<string, object> { { "type", "chip" }, { "items", new List<object> { new Dictionary<string, object> { { "type", "text" }, { "text", "50" } } } } };
            var mixed = new Dictionary<string, object>
            {
                { "type", "row" },
                { "items", new List<object> { new Dictionary<string, object> { { "type", "arrow" }, { "direction", "turn-left" } }, chip, new Dictionary<string, object> { { "type", "arrow" }, { "direction", "up" } } } }
            };
            var mixedDoc = new Dictionary<string, object> { { "items", new List<object> { mixed } } };
            Dictionary<string, object> made = GantryTool.Guide.GuideFit.MakeLaneRow(mixedDoc);
            Check(GantryTool.Guide.Json.Arr(mixed, "items").Count == 1 && GantryTool.Guide.Json.Arr(mixed, "items")[0] == chip, "the plate stays where it was");
            Check(GantryTool.Guide.Json.Arr(made, "items").Count == 2 && GantryTool.Guide.Json.Str((Dictionary<string, object>)GantryTool.Guide.Json.Arr(made, "items")[0], "direction") == "turn-left", "the arrows move, in order");
            Check(GantryTool.Guide.GuideFit.LaneRowIndex(mixedDoc) == 1, "and become the lane row");
            Check(GantryTool.Guide.GuideFit.MakeLaneRow(mixedDoc) == made, "doing it again changes nothing");
            Check(GantryTool.Guide.GuideFit.LaneRowIndex(new Dictionary<string, object> { { "items", new List<object>() } }) == -1, "no arrows at all");
        }

        private static GuideHead SizedSign(byte id, string template, Action<Dictionary<string, object>> change = null)
        {
            Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("us", template);
            if (change != null)
            {
                change(doc);
            }

            return new GuideHead { Id = id, Along = 10f, Side = -1, Scale = 1f, Design = GantryTool.Guide.Json.Write(doc) };
        }

        private static void GuideSizes()
        {
            var none = new List<GantryTool.Detect.GantryLane>();
            var signs = new List<GuideHead> { SizedSign(1, "lane-ending"), SizedSign(2, "pull-through"), SizedSign(3, "guide-exit-only"), SizedSign(4, "lane-closed"), SizedSign(5, "gore-exit") };
            Dictionary<byte, GantryTool.Guide.GuidePlacement> placed = GantryTool.Guide.GuideFit.Arrange(signs, none);
            float tall = placed[3].PanelMetres;
            Check(tall >= GantryTool.Guide.GuideFit.DefaultHeight, "no sign starts below the default height");
            foreach (GuideHead h in signs)
            {
                Check(Mathf.Abs(placed[h.Id].PanelMetres - tall) < 0.03f, "signs side by side match in height: " + h.Id);
            }

            Check(Mathf.Abs(placed[1].WidthMetres - placed[1].HeightMetres) < 0.03f, "the lane ending sign stays square");
            Check(Mathf.Abs(placed[4].WidthMetres - placed[4].HeightMetres) < 0.03f, "the lane closed sign stays square");
            Check(placed[5].WidthMetres >= GantryTool.Guide.GuideFit.DefaultWidth - 0.03f, "no plain sign starts below the default width");

            signs[1] = SizedSign(2, "pull-through", d =>
            {
                d[GantryTool.Guide.GuideFit.WidthKey] = 8.0;
                d[GantryTool.Guide.GuideFit.HeightKey] = 4.0;
            });
            placed = GantryTool.Guide.GuideFit.Arrange(signs, none);
            Check(Mathf.Abs(placed[2].WidthMetres - 8f) < 0.03f && Mathf.Abs(placed[2].PanelMetres - 4f) < 0.03f, "the player's own size is used");
            Check(Mathf.Abs(placed[3].PanelMetres - tall) < 0.03f, "a sign with its own height doesn't change the others");

            signs[1] = SizedSign(2, "pull-through", d => d[GantryTool.Guide.GuideFit.HeightKey] = 1.2);
            placed = GantryTool.Guide.GuideFit.Arrange(signs, none);
            Check(Mathf.Abs(placed[2].PanelMetres - 1.2f) < 0.03f, "a short sign shrinks its legend to fit");

            GuideHead other = SizedSign(3, "guide-long");
            other.Side = 1;
            GuideHead pull = SizedSign(2, "pull-through");
            placed = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { pull, other }, none);
            Check(placed[2].PanelMetres < placed[3].PanelMetres - 0.01f, "signs facing the other way don't count");
        }

        private static void GuideThreads()
        {
            string design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template("us", "guide-exit-only"));
            GantryTool.Guide.GuideSign alone = GantryTool.Guide.GuideRenderer.Render((Dictionary<string, object>)GantryTool.Guide.Json.Parse(design), 2048, 3f);
            var results = new GantryTool.Guide.GuideSign[6];
            var threads = new System.Threading.Thread[results.Length];
            for (int i = 0; i < threads.Length; i++)
            {
                int n = i;
                threads[i] = new System.Threading.Thread(() => results[n] = GantryTool.Guide.GuideRenderer.Render((Dictionary<string, object>)GantryTool.Guide.Json.Parse(design), 2048, 3f));
                threads[i].Start();
            }

            foreach (System.Threading.Thread t in threads)
            {
                t.Join();
            }

            foreach (GantryTool.Guide.GuideSign r in results)
            {
                bool same = r != null && r.Parts.Count == alone.Parts.Count && r.Pixels.Length == alone.Pixels.Length;
                for (int i = 0; same && i < r.Pixels.Length; i++)
                {
                    same = r.Pixels[i].r == alone.Pixels[i].r && r.Pixels[i].g == alone.Pixels[i].g && r.Pixels[i].b == alone.Pixels[i].b && r.Pixels[i].a == alone.Pixels[i].a;
                }

                Check(same, "a sign drawn alongside others comes out the same");
            }
        }

        private static string TemplateText(Dictionary<string, object> doc)
        {
            return GantryTool.Guide.Json.Write(doc);
        }

        private static void GuideNativeNames()
        {
            foreach (string theme in new[] { "zh", "ko" })
            {
                Func<string, string> filled = name =>
                {
                    Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template(theme, "expressway");
                    Check(GantryTool.Guide.GuideAutoFill.Fill(doc, Road(name)), theme + " fills in");
                    return TemplateText(doc);
                };
                string sample = TemplateText(GantryTool.Guide.GuideAssets.Template(theme, "expressway"));
                string own = theme == "zh" ? "\u6df1\u5733" : "\ubd80\uc0b0";
                string first = theme == "zh" ? "\u5929\u6d25" : "\uc11c\uc6b8", second = theme == "zh" ? "\u6d4e\u5357" : "\uc218\uc6d0";
                string one = filled("Meadow Highway");
                Check(one.Contains("Meadow Highway") && (second == null || (sample.Contains(second) && one.Contains(first) && !one.Contains(second))), theme + ": one road leaves no half of a second: " + one);
                string native = filled(own);
                Check(native.Contains(own) && native.IndexOf(own) == native.LastIndexOf(own) && (first == null || !native.Contains(first)), theme + ": a name in its own letters is the big one, once: " + native);
            }
        }

        private static void GuideAutoFillParts()
        {
            Func<string, Dictionary<string, object>> t = n => GantryTool.Guide.GuideAssets.Template("us", n);
            Dictionary<string, object> doc = t("pull-through");
            Check(GantryTool.Guide.GuideAutoFill.Fill(doc, new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "Highway 47", Heading = new Vector2(0f, 1f) } }), "a numbered road fills in");
            string s = TemplateText(doc);
            Check(s.Contains("\"47\"") && s.Contains("NORTH") && !s.Contains("Albany") && !s.Contains("Highway"), "the number goes on the shield, and the sample town goes");

            doc = t("pull-through");
            GantryTool.Guide.GuideAutoFill.Fill(doc, new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "Oak Street", Heading = new Vector2(-1f, 0.2f) } });
            s = TemplateText(doc);
            Check(s.Contains("Oak Street") && s.Contains("WEST") && !s.Contains("shield"), "a road with no number has its name and no shield");
            Check(GantryTool.Guide.GuideRenderer.Render(doc, 1024, 1f).Parts.Count > 0, "it still draws");

            doc = t("guide-exit-tab");
            GantryTool.Guide.GuideAutoFill.Fill(doc, new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "12th Street", Heading = Vector2.zero }, new GantryTool.Guide.RoadFacts { Name = "Elm Avenue", Heading = new Vector2(1f, 0f) } });
            s = TemplateText(doc);
            Check(s.Contains("12th Street") && s.Contains("Elm Avenue") && !s.Contains("Portsmouth") && !s.Contains("NORTH"), "two destinations; no direction when it goes both ways");

            doc = t("guide-exit-tab");
            string before = TemplateText(doc);
            Check(!GantryTool.Guide.GuideAutoFill.Fill(doc, new List<GantryTool.Guide.RoadFacts>()) && TemplateText(doc) == before, "nothing found leaves the sign alone");
            Check(!GantryTool.Guide.GuideAutoFill.Fill(doc, null) && TemplateText(doc) == before, "nor does no answer at all");
            Check(!GantryTool.Guide.GuideAutoFill.Fill(doc, new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "\u041c\u0438\u0440\u0430" } }) && TemplateText(doc) == before, "letters the sign can't draw leave it alone");

            Dictionary<string, object> plain = t("junction");
            Check(!GantryTool.Guide.GuideAutoFill.Fill(plain, new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "Highway 1" } }), "a sign with nothing marked isn't touched");
            foreach (string name in GantryTool.Guide.GuideAssets.TemplateNames("us"))
            {
                Check(GantryTool.Guide.GuideRenderer.Render(t(name), 1024, 1f) != null, name);
            }
        }

        private sealed class FakeRoads : GantryTool.Guide.IRoadNetwork
        {
            public readonly Dictionary<ushort, Vector3> Nodes = new Dictionary<ushort, Vector3>();
            private readonly Dictionary<ushort, ushort[]> _segments = new Dictionary<ushort, ushort[]>();
            private readonly Dictionary<ushort, string> _names = new Dictionary<ushort, string>();
            private readonly HashSet<ushort> _ramps = new HashSet<ushort>();

            public void Road(ushort seg, ushort a, ushort b, string name, bool ramp = false)
            {
                _segments[seg] = new[] { a, b };
                _names[seg] = name;
                if (ramp)
                {
                    _ramps.Add(seg);
                }
            }

            public List<ushort> Out(ushort node)
            {
                var list = new List<ushort>();
                foreach (KeyValuePair<ushort, ushort[]> s in _segments)
                {
                    if (s.Value[0] == node)
                    {
                        list.Add(s.Key);
                    }
                }

                return list;
            }

            public ushort OtherNode(ushort segment, ushort node)
            {
                return _segments[segment][0] == node ? _segments[segment][1] : _segments[segment][0];
            }

            public Vector3 Position(ushort node) { return Nodes[node]; }
            public string Name(ushort segment) { return _names[segment]; }
            public bool SameName(ushort a, ushort b) { return _names[a] == _names[b]; }
            public bool IsRamp(ushort segment) { return _ramps.Contains(segment); }
        }

        private static void GuideNextExit()
        {
            // A highway running north: an on-ramp joins at node 2 (no way out there), then at node 3 an off-ramp leaves,
            // and splits at node 5 onto a street going both ways and a second road.
            var net = new FakeRoads();
            net.Nodes[1] = new Vector3(0f, 0f, 0f);
            net.Nodes[2] = new Vector3(0f, 0f, 300f);
            net.Nodes[3] = new Vector3(0f, 0f, 600f);
            net.Nodes[4] = new Vector3(0f, 0f, 900f);
            net.Nodes[5] = new Vector3(100f, 0f, 700f);
            net.Nodes[6] = new Vector3(300f, 0f, 700f);
            net.Nodes[7] = new Vector3(-300f, 0f, 700f);
            net.Nodes[8] = new Vector3(100f, 0f, 1000f);
            net.Road(1, 1, 2, "Highway 90");
            net.Road(2, 2, 3, "Highway 90");
            net.Road(3, 3, 4, "Highway 90");
            net.Road(4, 3, 5, "Ramp", true);
            net.Road(5, 5, 6, "Oak Street");
            net.Road(6, 5, 7, "Oak Street");
            net.Road(7, 5, 8, "Route 12");
            List<GantryTool.Guide.RoadFacts> found = GantryTool.Guide.RoadWalk.NextExit(net, 1, 2);
            Check(found.Count == 2, "the ramp's split gives both roads: " + found.Count);
            GantryTool.Guide.RoadFacts oak = found.Find(r => r.Name == "Oak Street"), route = found.Find(r => r.Name == "Route 12");
            Check(oak != null && oak.Heading == Vector2.zero, "a road going both ways from the ramp has no one direction");
            Check(route != null && GantryTool.Guide.GuideAutoFill.Cardinal(route.Heading) == "NORTH" && route.Number == "12", "the other has its direction and number");

            int exitSide;
            GantryTool.Guide.RoadWalk.NextExit(net, 1, 2, out exitSide);
            Check(exitSide == 1, "it leaves on the right: " + exitSide);
            net.Nodes[5] = new Vector3(-100f, 0f, 700f);
            GantryTool.Guide.RoadWalk.NextExit(net, 1, 2, out exitSide);
            Check(exitSide == -1, "it leaves on the left: " + exitSide);

            // Nothing leaves it before the road ends, or within reach.
            var plain = new FakeRoads();
            plain.Nodes[1] = new Vector3(0f, 0f, 0f);
            plain.Nodes[2] = new Vector3(0f, 0f, 300f);
            plain.Nodes[3] = new Vector3(0f, 0f, 600f);
            plain.Road(1, 1, 2, "Highway 90");
            plain.Road(2, 2, 3, "Highway 90");
            Check(GantryTool.Guide.RoadWalk.NextExit(plain, 1, 2).Count == 0, "no exit on a road that just ends");

            // A loop must not trap it.
            var loop = new FakeRoads();
            loop.Nodes[1] = new Vector3(0f, 0f, 0f);
            loop.Nodes[2] = new Vector3(0f, 0f, 10f);
            loop.Road(1, 1, 2, "Ring");
            loop.Road(2, 2, 1, "Ring");
            Check(GantryTool.Guide.RoadWalk.NextExit(loop, 1, 2).Count == 0, "a loop with no exit ends");

            Check(new GantryTool.Guide.RoadFacts { Name = "12th Street" }.Number == null, "12th Street has no route number");
            Check(new GantryTool.Guide.RoadFacts { Name = "M25" }.Number == "25" && new GantryTool.Guide.RoadFacts { Name = "A580 Road" }.Number == "580", "a UK road's letter stays off its number");
            Check(new GantryTool.Guide.RoadFacts { Name = "Highway 47" }.Number == "47", "Highway 47 has");
            Check(GantryTool.Guide.GuideAutoFill.Cardinal(new Vector2(0f, -1f)) == "SOUTH" && GantryTool.Guide.GuideAutoFill.Cardinal(new Vector2(1f, 0.1f)) == "EAST", "compass");
        }

        private static void GuideClearOfSignals()
        {
            var g = new Gantry { Start = new Vector3(0f, 0f, 0f), End = new Vector3(30f, 0f, 0f), BeamBottomY = 8f, BeamDepth = 1.5f };
            g.Lanes.Add(new GantryTool.Detect.GantryLane { Offset = 5f, Width = 3.6f, TravelSign = 1 });
            g.Lanes.Add(new GantryTool.Detect.GantryLane { Offset = 25f, Width = 3.6f, TravelSign = 1 });
            GuideHead sign = SizedSign(1, "pull-through");
            sign.Along = 5f;
            g.GuideSigns.Add(sign);
            float over = GantryTool.Render.GuideMeshBuilder.MidY(g, sign);

            g.Overrides.Add(new SignalOverride { Offset = 5f, Minus = SignalSymbol.Hidden, Plus = SignalSymbol.Hidden, Sign = 1 });
            float clear = GantryTool.Render.GuideMeshBuilder.MidY(g, sign);
            Check(clear < over - 0.5f, "with the signal under it deleted, a sign comes down onto the truss");

            sign.Along = 25f;
            g.GuideSigns[0] = sign;
            Check(Mathf.Abs(GantryTool.Render.GuideMeshBuilder.MidY(g, sign) - over) < 0.01f, "over the other signal, it stands on top");

            GuideHead second = SizedSign(2, "pull-through");
            second.Along = 5f;
            g.GuideSigns.Add(second);
            Check(Mathf.Abs(GantryTool.Render.GuideMeshBuilder.MidY(g, second) - over) < 0.01f, "signs facing the same way stay in line");

            second.Side = 1;
            g.GuideSigns[1] = second;
            Check(GantryTool.Render.GuideMeshBuilder.MidY(g, second) < over - 0.5f, "signs facing the other way don't count");
        }

        private static void GuideClearOfBigSignals()
        {
            // A shallow truss with big boxes: the boxes stick up above the truss, and a sign standing on it covered them.
            // (The gantry-wide box size is kept to the truss; a box resized on its own isn't.)
            var g = new Gantry { Start = new Vector3(0f, 0f, 0f), End = new Vector3(30f, 0f, 0f), BeamBottomY = 8f, BeamDepth = 1.0f };
            g.Lanes.Add(new GantryTool.Detect.GantryLane { Offset = 5f, Width = 3.6f, TravelSign = 1 });
            g.Overrides.Add(new SignalOverride { Offset = 5f, Minus = SignalSymbol.Auto, Plus = SignalSymbol.Auto, Sign = 1, Size = 1.5f });
            float along, size;
            GantryTool.Render.SignalMeshBuilder.HeadLayout(g.Lanes, g.Overrides, g.ExtraHeads, 0, g.SignalSize, g.BeamDepth, g.Span, out along, out size);
            GuideHead sign = SizedSign(1, "pull-through");
            sign.Along = 5f;
            g.GuideSigns.Add(sign);
            float boxTop = GantryTool.Render.SignalMeshBuilder.HeadCentreY(g.BeamBottomY, g.BeamDepth, size) + size * 0.5f;
            GantryTool.Guide.GuidePlacement p = GantryTool.Render.GuideMeshBuilder.Place(g, sign);
            float bottom = GantryTool.Render.GuideMeshBuilder.MidY(g, sign) - p.HeightMetres * 0.5f;
            Check(boxTop > g.BeamBottomY + g.BeamDepth && bottom >= boxTop, "a sign over a box taller than the truss stands above the box (box top " + boxTop + ", sign bottom " + bottom + ")");

            // Raised by hand.
            float before = GantryTool.Render.GuideMeshBuilder.MidY(g, sign);
            Dictionary<string, object> doc = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(sign.Design);
            doc[GantryTool.Guide.GuideFit.LiftKey] = 0.75;
            sign.Design = GantryTool.Guide.Json.Write(doc);
            g.GuideSigns[0] = sign;
            g.GuidePlacements.Clear();
            Check(Mathf.Abs(GantryTool.Render.GuideMeshBuilder.MidY(g, sign) - before - 0.75f) < 0.01f, "raising a sign lifts it by that much");
            Check(GantryTool.Guide.GuideFit.Lift("{\"lift\": 9}") == GantryTool.Guide.GuideFit.MaxLift && GantryTool.Guide.GuideFit.Lift("{}") == 0f && GantryTool.Guide.GuideFit.Lift("{\"lift\":1.25,\"x\":2}") == 1.25f, "lift is read from a design, within limits");
        }

        private static void GuideGlowMaps()
        {
            foreach (string country in new[] { "us", "ca", "uk", "nl", "de", "au" })
            {
                Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template(country, "message");
                GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(doc, 512, 4f);
                var upright = new Color32[s.Pixels.Length];
                for (int y = 0; y < s.PixelHeight; y++)
                {
                    Array.Copy(s.Pixels, y * s.PixelWidth, upright, (s.PixelHeight - 1 - y) * s.PixelWidth, s.PixelWidth);
                }

                Color32[] glow = GantryTool.Render.GuideCache.LedGlow(doc, s, upright);
                int lit = 0, total = glow != null ? glow.Length : 1;
                if (glow != null)
                {
                    foreach (Color32 c in glow)
                    {
                        lit += c.b > 200 ? 1 : 0;
                    }
                }

                Check(glow != null && lit > 50 && lit < total / 3, country + " message sign: its lit dots glow, the rest doesn't (" + lit + " of " + total + ")");
            }

            Dictionary<string, object> printed = GantryTool.Guide.GuideAssets.Template("us", "pull-through");
            GantryTool.Guide.GuideSign p = GantryTool.Guide.GuideRenderer.Render(printed, 256, 4f);
            Check(GantryTool.Render.GuideCache.LedGlow(printed, p, p.Pixels) == null, "a printed sign has no LED glow");

            float overLamp = GantryTool.Render.GantryMaterials.LampLight(1f / 6f, 0f, 3), between = GantryTool.Render.GantryMaterials.LampLight(1f / 3f, 0.95f, 3);
            Check(overLamp > between + 0.25f, "lamps: bright just above a lamp, dimmer up the sign between lamps (" + overLamp + " vs " + between + ")");
            Check(GantryTool.Render.GantryMaterials.LampLight(0.5f, 0f, 1) > GantryTool.Render.GantryMaterials.LampLight(0.5f, 1f, 1), "and brighter at the bottom than the top");
        }

        private static void GuideLampSchedule()
        {
            Func<float, float> at = h => GantryTool.Render.GantryMaterials.LampLevel(true, h, 5f, 20f);
            Check(at(12f) == 0f && at(2f) == 1f && at(22f) == 1f, "off at noon, on in the night");
            Check(at(19.75f) > 0f && at(19.75f) < 1f && at(5.25f) > 0f && at(5.25f) < 1f, "fading at dusk and dawn");
            Check(at(19f) == 0f && at(6f) == 0f, "off well before dusk and after dawn");
            Check(GantryTool.Render.GantryMaterials.LampLevel(false, 22f, 5f, 20f) == 0f, "with day and night turned off it's always day");
        }

        private static void GuideCountries()
        {
            List<string> ids = GantryTool.Guide.GuideAssets.Ids();
            foreach (string country in new[] { "us", "ca", "uk", "nl", "de", "au" })
            {
                Check(ids.Contains(country), country + " is there");
            }

            Check(GantryTool.Guide.GuideAssets.Font("de", "DIN1451") != null && GantryTool.Guide.GuideAssets.Font("de", "DIN1451").Has('\u00fc'), "German signs have their font, with umlauts");
            Check(GantryTool.Guide.GuideAssets.Image("de", "autobahn") != null && GantryTool.Guide.GuideAssets.Image("au", "nz-highway") != null, "and the shields are there");
            Dictionary<string, object> autobahn = GantryTool.Guide.GuideAssets.Template("de", "wegweiser");
            GantryTool.Guide.GuideAutoFill.Fill(autobahn, new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "A3", Heading = new Vector2(1f, 0f) } });
            Check(GantryTool.Guide.Json.Write(autobahn).Contains("\"3\""), "an Autobahn's number fills in");
            foreach (string id in ids)
            {
                Check(GantryTool.Guide.GuideThemes.DefaultTemplate(id) != null, id + " has a sign to start from");
                foreach (string name in GantryTool.Guide.GuideAssets.TemplateNames(id))
                {
                    Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template(id, name);
                    Check(GantryTool.Guide.Json.Str(doc, "theme") == id, id + "/" + name + " says it's from there");
                    GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(doc, 512, 1f);
                    Check(s != null && s.Width > 0f, id + "/" + name + " draws");
                }
            }

            GantryTool.Guide.GlyphFont shared = GantryTool.Guide.GuideAssets.Font("ca", "RG2014EM");
            Check(shared != null && shared.Has('\u00e9') && shared.Has('A'), "Canada uses the shared fonts, with accents");
            Check(GantryTool.Guide.GuideAssets.Image("ca", "lane-ends-right") != null && GantryTool.Guide.GuideAssets.Image("ca", "bc") != null, "and the shared symbols, with its own shields");

            Dictionary<string, object> auto = GantryTool.Guide.GuideAssets.Template("ca", "autoroute");
            Check(GantryTool.Guide.GuideAutoFill.Fill(auto, new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "Rue Montr\u00e9al", Heading = new Vector2(0f, -1f) } }), "accents fill in");
            string text = GantryTool.Guide.Json.Write(auto);
            Check(text.Contains("Sud") && !text.Contains("SOUTH"), "directions in the sign's own words");

            Dictionary<string, object> bc = GantryTool.Guide.GuideAssets.Template("ca", "pull-through");
            Check(GantryTool.Guide.Json.Str(GantryTool.Guide.GuideFit.NewArrow(bc), "direction") == "up", "new arrows on a B.C. sign point up");
            Check(GantryTool.Guide.Json.Str(GantryTool.Guide.GuideFit.NewArrow(GantryTool.Guide.GuideAssets.Template("ca", "exit-guide")), "direction") == "down", "and on others down");
            Check(GantryTool.Guide.Json.Str(GantryTool.Guide.GuideFit.NewArrow(bc), "style") == "slim", "and share their shape");
            var slimArrow = new Dictionary<string, object> { { "type", "arrow" }, { "direction", "up" }, { "style", "slim" }, { "height", 40.0 } };
            var wideArrow = new Dictionary<string, object> { { "type", "arrow" }, { "direction", "up" }, { "height", 40.0 } };
            float slimWidth = GantryTool.Guide.GuideRenderer.Render(new Dictionary<string, object> { { "theme", "ca" }, { "margin", 0.0 }, { "border", 0.0 }, { "items", new List<object> { slimArrow } } }, 1024, 1f, true).Width;
            float wideWidth = GantryTool.Guide.GuideRenderer.Render(new Dictionary<string, object> { { "theme", "ca" }, { "margin", 0.0 }, { "border", 0.0 }, { "items", new List<object> { wideArrow } } }, 1024, 1f, true).Width;
            Check(slimWidth < wideWidth, "a slim arrow is narrower than the standard one");
            var lanes = new List<GantryTool.Detect.GantryLane>();
            for (int i = 0; i < 4; i++)
            {
                lanes.Add(new GantryTool.Detect.GantryLane { Offset = 2f + i * 3.6f, Width = 3.6f, TravelSign = 1 });
            }

            var fitted = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 1, FitLast = 4, LaneArrows = true, Design = GantryTool.Guide.Json.Write(bc) };
            string drawn = GantryTool.Guide.GuideFit.Resolve(fitted, lanes).Design;
            Check(drawn.Contains("laneArrows") && !drawn.Contains("\"down\""), "spanning four lanes, every arrow still points up");

            Dictionary<string, object> motorway = GantryTool.Guide.GuideAssets.Template("uk", "motorway-ahead");
            GantryTool.Guide.GuideAutoFill.Fill(motorway, new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "M25", Heading = new Vector2(0f, 1f) } });
            string motorwayText = GantryTool.Guide.Json.Write(motorway);
            Check(motorwayText.Contains("\"25\"") && motorwayText.Contains("The NORTH"), "a UK motorway fills in");
            Check(GantryTool.Guide.GuideAssets.Font("uk", "Motorway") != null && GantryTool.Guide.GuideAssets.Font("uk", "TransportMedium").Has('a'), "the UK has its own fonts");
            Check(GantryTool.Guide.GuideFit.AddExitPlate(GantryTool.Guide.GuideAssets.Template("uk", "motorway-ahead")) != null, "a UK sign's exit plate");
            var plate = new GuideHead { Id = 1, Side = -1, Scale = 1f, Along = 5f, Design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template("uk", "junction-plate")) };
            var beside = new GuideHead { Id = 2, Side = -1, Scale = 1f, Along = 15f, Design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template("uk", "motorway-exit")) };
            var noLanes = new List<GantryTool.Detect.GantryLane>();
            var wideLanes = new List<GantryTool.Detect.GantryLane>();
            for (int i = 0; i < 4; i++)
            {
                wideLanes.Add(new GantryTool.Detect.GantryLane { Offset = 2f + i * 3.6f, Width = 3.6f, TravelSign = 1 });
            }

            var splitting = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 1, FitLast = 4, LaneArrows = true, Design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template("uk", "motorway-lanes")) };
            GantryTool.Guide.GuidePlacement split = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { splitting }, wideLanes)[1];
            GantryTool.Guide.GuideSign splitSign = GantryTool.Guide.GuideRenderer.Render((Dictionary<string, object>)GantryTool.Guide.Json.Parse(split.Design), 2048, 3f);
            Check(splitSign.Pixels.Length > 0, "a split sign over lanes draws");
            var tourist = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 1, FitLast = 4, LaneArrows = true, Design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template("uk", "tourist")) };
            Check(!GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { tourist }, wideLanes)[1].Design.Contains("laneArrows"), "a sign that keeps its own width doesn't get lane arrows");
            var map = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 1, FitLast = 4, Design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template("uk", "roundabout")) };
            var maps = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { map }, wideLanes);
            Check(maps[1].WidthMetres < 7f && maps[1].Fitted && Mathf.Abs(maps[1].Along - (2f + 1.5f * 3.6f)) < 0.01f, "a map sign stays its own width, centred over its lanes: " + maps[1].WidthMetres);
            Check(maps[1].Design.Contains("roundabout"), "and keeps its picture");
            Dictionary<byte, GantryTool.Guide.GuidePlacement> mixed = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { plate, beside }, noLanes);
            Check(mixed[1].PanelMetres < 1.5f && mixed[2].PanelMetres >= GantryTool.Guide.GuideFit.DefaultHeight, "a junction plate stays small, and its size doesn't affect the sign beside it");
            Check(GantryTool.Guide.GuideThemes.Word("uk", GantryTool.Guide.GuideFit.ExitOnlyWord, "x") == "EXIT" && GantryTool.Guide.GuideThemes.Word("us", GantryTool.Guide.GuideFit.ExitOnlyWord, "x") == "x", "and its own words");

            GantryTool.Guide.GuideThemes.Read(null);
            string before = GantryTool.Guide.GuideThemes.Current;
            GantryTool.Guide.GuideThemes.Current = "ca";
            byte[] saved = GantryTool.Guide.GuideThemes.Write();
            GantryTool.Guide.GuideThemes.Read(null);
            Check(GantryTool.Guide.GuideThemes.Current == before, "a city with no choice uses the setting");
            GantryTool.Guide.GuideThemes.Read(saved);
            Check(GantryTool.Guide.GuideThemes.Current == "ca", "a city keeps its choice");
            GantryTool.Guide.GuideThemes.Read(new byte[] { 9, 200, 1 });
            Check(GantryTool.Guide.GuideThemes.Current == before, "unreadable data is ignored");
            GantryTool.Guide.GuideThemes.Read(new byte[] { 1, 200, 1 });
            Check(GantryTool.Guide.GuideThemes.Current == before, "and so is a cut-off block");
            GantryTool.Guide.GuideThemes.Current = "atlantis";
            Check(GantryTool.Guide.GuideThemes.Current == before, "and a country the mod doesn't have");
            GantryTool.Guide.GuideThemes.Read(null);
        }

        private static void GuideCopyPaste()
        {
            GantryTool.Guide.GuideClipboard.Clear();
            var there = new GuideHead { Id = 2, Along = 20f, Side = 1, Scale = 1f, Design = "{}", FitFirst = 2, FitLast = 3 };
            GuideHead same = GantryTool.Guide.GuideClipboard.PasteOnto(there);
            Check(!GantryTool.Guide.GuideClipboard.HasSign && same.Design == "{}", "nothing copied changes nothing");

            GantryTool.Guide.GuideClipboard.Copy(new GuideHead { Id = 1, Along = 5f, Side = -1, Scale = 1.5f, Design = "{\"items\":[]}", FitFirst = 1, FitLast = 1, LaneArrows = true });
            GuideHead pasted = GantryTool.Guide.GuideClipboard.PasteOnto(there);
            Check(pasted.Design == "{\"items\":[]}" && pasted.Scale == 1.5f && pasted.LaneArrows, "what it says and its size come across");
            Check(pasted.Id == 2 && pasted.Along == 20f && pasted.Side == 1 && pasted.FitFirst == 2 && pasted.FitLast == 3, "where it is stays");
            GantryTool.Guide.GuideClipboard.Clear();
        }

        private static Dictionary<string, object> PartWithText(List<object> items, string text)
        {
            foreach (object o in items)
            {
                var item = (Dictionary<string, object>)o;
                if (GantryTool.Guide.Json.Str(item, "text") == text)
                {
                    return item;
                }

                List<object> inner = GantryTool.Guide.Json.Arr(item, "items");
                Dictionary<string, object> found = inner != null ? PartWithText(inner, text) : null;
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static void GuideDividerCentres()
        {
            var lanes = new List<GantryTool.Detect.GantryLane>();
            for (int i = 0; i < 4; i++)
            {
                lanes.Add(new GantryTool.Detect.GantryLane { Offset = 2.5f + i * 3.75f, Width = 3.75f, TravelSign = 1 });
            }

            foreach (string[] sign in new[] { new[] { "ca", "combined-bc" }, new[] { "uk", "motorway-lanes" }, new[] { "de", "autobahn-lanes" } })
            {
                var head = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 1, FitLast = 4, LaneArrows = true, Design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template(sign[0], sign[1])) };
                GantryTool.Guide.GuidePlacement placed = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { head }, lanes)[1];
                GantryTool.Guide.GuideSign drawn = GantryTool.Guide.GuideRenderer.Render((Dictionary<string, object>)GantryTool.Guide.Json.Parse(placed.Design), 2048, 3f);
                float half = drawn.Width * 0.5f;
                float l0 = float.MaxValue, l1 = float.MinValue, r0 = float.MaxValue, r1 = float.MinValue;
                foreach (GantryTool.Guide.GuidePart p in drawn.Parts)
                {
                    if ((p.Type != "text" && p.Type != "shield" && p.Type != "symbol") || p.Y < drawn.TabHeight)
                    {
                        continue;
                    }

                    if (p.X + p.W * 0.5f < half)
                    {
                        l0 = Math.Min(l0, p.X);
                        l1 = Math.Max(l1, p.X + p.W);
                    }
                    else
                    {
                        r0 = Math.Min(r0, p.X);
                        r1 = Math.Max(r1, p.X + p.W);
                    }
                }

                Check(Math.Abs((l0 + l1) * 0.5f - drawn.Width * 0.25f) < drawn.Width * 0.03f, sign[1] + ": left side at " + ((l0 + l1) * 0.5f / drawn.Width));
                Check(Math.Abs((r0 + r1) * 0.5f - drawn.Width * 0.75f) < drawn.Width * 0.03f, sign[1] + ": right side at " + ((r0 + r1) * 0.5f / drawn.Width));
            }
        }

        private static void GuideCombinedLaneArrows()
        {
            Dictionary<string, object> template = GantryTool.Guide.GuideAssets.Template("ca", "combined-bc");
            Check(GantryTool.Guide.GuideFit.HasArrowRow(template) && !GantryTool.Guide.GuideFit.HasBuiltInArrows(template), "its arrows are a row of their own");
            Check(GantryTool.Guide.GuideFit.HasBuiltInArrows(GantryTool.Guide.GuideAssets.Template("de", "autobahn-overhead")), "the German overhead sign's are built in");

            foreach (int count in new[] { 3, 4, 6 })
            {
                var lanes = new List<GantryTool.Detect.GantryLane>();
                for (int i = 0; i < count; i++)
                {
                    lanes.Add(new GantryTool.Detect.GantryLane { Offset = 2.5f + i * 3.75f, Width = 3.75f, TravelSign = 1 });
                }

                var head = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 1, FitLast = (byte)count, LaneArrows = true, Design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template("ca", "combined-bc")) };
                string design = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { head }, lanes)[1].Design;
                var doc = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(design);
                int rows = 0, arrows = 0;
                foreach (object o in GantryTool.Guide.Json.Arr(doc, "items"))
                {
                    var item = (Dictionary<string, object>)o;
                    if (GantryTool.Guide.Json.Str(item, "type") == "laneArrows")
                    {
                        rows++;
                        arrows = GantryTool.Guide.Json.Arr(item, "items").Count;
                        var last = (Dictionary<string, object>)GantryTool.Guide.Json.Arr(item, "items")[arrows - 1];
                        Check(GantryTool.Guide.Json.Str(last, "direction") == "turn-right", count + " lanes: the last lane exits");
                    }
                }

                Check(rows == 1 && arrows == count, count + " lanes: one arrow each, got " + arrows + " in " + rows + " rows");
                Check(design.Split(new[] { "\"arrow\"" }, StringSplitOptions.None).Length - 1 == count, count + " lanes: no other arrows on the sign");
            }
        }

        private static void GuideTwoRoads()
        {
            var here = new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "Coco Highway", Heading = new Vector2(1f, 0f) } };
            var exit = new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "Oak Street" }, new GantryTool.Guide.RoadFacts { Name = "Elm Avenue" } };
            int missing;

            Dictionary<string, object> bc = GantryTool.Guide.GuideAssets.Template("ca", "combined-bc");
            Check(GantryTool.Guide.GuideAutoFill.FillSections(bc, here, exit, out missing) && missing == 0, "both sides fill in");
            string words = TemplateText(bc);
            Check(words.Contains("Coco Highway") && words.Contains("Oak Street") && words.Contains("Elm Avenue"), "with both roads: " + words);
            Check(!words.Contains("Hope") && !words.Contains("152 St") && !words.Contains("Surrey") && !words.Contains("CENTRE"), "and no sample words: " + words);
            Check(GantryTool.Guide.GuideRenderer.Render(bc, 1024, 3f).Pixels.Length > 0, "and it draws");

            // The mainline goes on its own side, the exit on the other.
            List<object> sides = null;
            foreach (object o in GantryTool.Guide.Json.Arr(bc, "items"))
            {
                var row = (Dictionary<string, object>)o;
                List<object> inner = GantryTool.Guide.Json.Arr(row, "items");
                if (inner != null && inner.Count == 3 && GantryTool.Guide.Json.Str((Dictionary<string, object>)inner[1], "type") == "divider")
                {
                    sides = inner;
                }
            }

            Check(TemplateText((Dictionary<string, object>)sides[0]).Contains("Coco Highway") && TemplateText((Dictionary<string, object>)sides[2]).Contains("Oak Street"), "each on its own side");

            // No exit ahead: that side stays as it was, and it's counted.
            Dictionary<string, object> partly = GantryTool.Guide.GuideAssets.Template("ca", "combined-bc");
            Check(GantryTool.Guide.GuideAutoFill.FillSections(partly, here, new List<GantryTool.Guide.RoadFacts>(), out missing) && missing == 1, "one side can fill in alone");
            Check(TemplateText(partly).Contains("Coco Highway") && TemplateText(partly).Contains("152 St"), "leaving the other");

            // Nothing at all changes nothing, and the one-road way doesn't touch a two-road sign.
            Dictionary<string, object> none = GantryTool.Guide.GuideAssets.Template("ca", "combined-bc");
            string before = GantryTool.Guide.Json.Write(none);
            Check(!GantryTool.Guide.GuideAutoFill.FillSections(none, null, null, out missing) && missing == 2 && GantryTool.Guide.Json.Write(none) == before, "nothing found changes nothing");
            Check(!GantryTool.Guide.GuideAutoFill.Fill(none, here) && GantryTool.Guide.Json.Write(none) == before, "one road doesn't fill a two-road sign");

            // A numbered road goes on its side's shield only.
            foreach (string[] sign in new[]
            {
                new[] { "ca", "combined-bc" }, new[] { "us", "split-lane-arrows" }, new[] { "uk", "motorway-lanes" }, new[] { "uk", "primary-lanes" },
                new[] { "de", "autobahn-lanes" }, new[] { "nl", "lanes" }, new[] { "au", "lanes" }
            })
            {
                Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template(sign[0], sign[1]);
                Check(GantryTool.Guide.GuideAutoFill.FillSections(doc, new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = "Highway 47", Heading = new Vector2(0f, 1f) } }, exit, out missing) && missing == 0, sign[1] + " fills both sides");
                string json = GantryTool.Guide.Json.Write(doc);
                Check(json.Contains("\"47\"") && json.Contains("Oak Street"), sign[1] + ": " + json);
                Check(GantryTool.Guide.GuideRenderer.Render(doc, 1024, 3f).Pixels.Length > 0, sign[1] + " draws");

                // The exit's half goes to the side the exit is on, and back again leaves the sign as it was.
                string unsided = GantryTool.Guide.Json.Write(doc);
                Check(!GantryTool.Guide.GuideAutoFill.PutExitOn(doc, 0), sign[1] + ": side not known, left alone");
                GantryTool.Guide.GuideAutoFill.PutExitOn(doc, 1);
                string onRight = GantryTool.Guide.Json.Write(doc);
                Check(onRight.IndexOf("Oak Street", StringComparison.Ordinal) > onRight.IndexOf("\"47\"", StringComparison.Ordinal), sign[1] + ": after the road itself");
                Check(!onRight.Contains("turn-left") && !onRight.Contains("split-left"), sign[1] + ": arrows point right");
                Check(!GantryTool.Guide.GuideAutoFill.PutExitOn(doc, 1), sign[1] + ": already there, left alone");
                Check(GantryTool.Guide.GuideAutoFill.PutExitOn(doc, -1), sign[1] + ": to the left");
                string onLeft = GantryTool.Guide.Json.Write(doc);
                Check(onLeft.IndexOf("Oak Street", StringComparison.Ordinal) < onLeft.IndexOf("\"47\"", StringComparison.Ordinal), sign[1] + ": before the road itself");
                Check(!onLeft.Contains("turn-right") && !onLeft.Contains("split-right"), sign[1] + ": arrows point left");
                GantryTool.Guide.GuideAutoFill.PutExitOn(doc, 1);
                Check(unsided == onLeft || unsided == GantryTool.Guide.Json.Write(doc), sign[1] + ": nothing lost on the way");
            }
        }

        private static void GuideLeftExitArrows()
        {
            // However many lanes there are, a left exit's sign keeps a lane going straight on, at the right-hand end.
            foreach (int count in new[] { 2, 3, 4, 5, 6 })
            {
                var lanes = new List<GantryTool.Detect.GantryLane>();
                for (int i = 0; i < count; i++)
                {
                    lanes.Add(new GantryTool.Detect.GantryLane { Offset = 2.5f + i * 3.75f, Width = 3.75f, TravelSign = 1 });
                }

                Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("ca", "combined-bc");
                Check(GantryTool.Guide.GuideAutoFill.PutExitOn(doc, -1, count), count + " lanes: turned round");
                var head = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 1, FitLast = (byte)count, LaneArrows = true, Design = GantryTool.Guide.Json.Write(doc) };
                var placed = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { head }, lanes)[1].Design);
                string row = null;
                foreach (object o in GantryTool.Guide.Json.Arr(placed, "items"))
                {
                    var item = (Dictionary<string, object>)o;
                    if (GantryTool.Guide.Json.Str(item, "type") == "laneArrows")
                    {
                        row = string.Join(" ", GantryTool.Guide.Json.Arr(item, "items").ConvertAll(a => GantryTool.Guide.Json.Str((Dictionary<string, object>)a, "direction")).ToArray());
                    }
                }

                Check(row != null && row.Split(' ').Length == count && row.EndsWith("up", StringComparison.Ordinal) && !row.Contains("right"), count + " lanes: " + row);
                Console.WriteLine("       left exit, " + count + " lanes: " + row);
            }
        }

        private static void GuideCoverPicture()
        {
            GantryTool.Guide.GuidePictures.Decoder = b => new GantryTool.Guide.GuideImage
            {
                Width = 2, Height = 1, Pixels = new[] { new Color32(255, 0, 0, 255), new Color32(0, 0, 255, 255) }
            };
            GantryTool.Guide.GuidePictures.Clear();
            try
            {
                string id = GantryTool.Guide.GuidePictures.Add(new byte[] { 3, 1, 4 });
                Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("us", "guide-exit-tab");
                GantryTool.Guide.GuidePictures.Cover(doc, id);
                Check(GantryTool.Guide.Json.Arr(doc, "items").Count == 0, "it replaces what's on the sign");

                // Exactly the picture's shape: nothing of the sign shows around it.
                doc["width"] = 400.0;
                doc["height"] = 200.0;
                GantryTool.Guide.GuideSign drawn = GantryTool.Guide.GuideRenderer.Render(doc, 1024, 2f);
                Color32 topLeft = drawn.Pixels[drawn.PixelHeight / 2 * drawn.PixelWidth + 2];
                Color32 topRight = drawn.Pixels[drawn.PixelHeight / 2 * drawn.PixelWidth + drawn.PixelWidth - 3];
                Check(topLeft.r > 240 && topLeft.b < 15, "left is the picture's left: " + topLeft);
                Check(topRight.b > 240 && topRight.r < 15, "right is the picture's right: " + topRight);
                Color32 middle = drawn.Pixels[drawn.PixelHeight / 2 * drawn.PixelWidth + drawn.PixelWidth / 2];
                Check(middle.r > 90 && middle.b > 90, "and it blends in between, not blocks: " + middle);

                // Survives placing, and counts as in use.
                var head = new GuideHead { Id = 1, Scale = 1f, Side = -1, Design = GantryTool.Guide.Json.Write(doc) };
                GantryTool.Guide.GuidePlacement placed = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { head }, new List<GantryTool.Detect.GantryLane>())[1];
                Check(placed.Design.Contains(id), "placing keeps it");
                var ids = new HashSet<string>();
                GantryTool.Guide.GuidePictures.IdsIn(head.Design, ids);
                Check(ids.Contains(id), "and saving keeps it");

                // Taller than the picture's shape: it stays in shape, centred, with the sign around it.
                doc["width"] = 200.0;
                doc["height"] = 200.0;
                GantryTool.Guide.GuideSign tall = GantryTool.Guide.GuideRenderer.Render(doc, 1024, 2f);
                Color32 above = tall.Pixels[tall.PixelHeight / 8 * tall.PixelWidth + tall.PixelWidth / 8];
                Check(above.r < 200 || above.b > 15, "the sign shows around it: " + above);

                // Gone: the sign still draws.
                GantryTool.Guide.GuidePictures.Clear();
                Check(GantryTool.Guide.GuideRenderer.Render(doc, 1024, 2f).Pixels.Length > 0, "a missing picture still draws");
            }
            finally
            {
                GantryTool.Guide.GuidePictures.Clear();
                GantryTool.Guide.GuidePictures.Decoder = null;
            }
        }

        private static void UndoAndRedo()
        {
            float now = 100f;
            UndoStack.Clock = () => now;
            UndoStack.Clear();
            Action<Gantry> cleaner = GantryManager.MeshCleaner;
            GantryManager.MeshCleaner = x => { };
            GantryManager.ReplaceAll(new List<Gantry>());
            try
            {
                Gantry g = GantryManager.Add(new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), 8f, 1f);
                int id = g.Id;
                UndoStack.PushAdded(g);
                UndoStack.PushModified(g, "height");
                g.HeightAboveRoad = 7f;

                Check(UndoStack.Undo() != null && g.HeightAboveRoad != 7f, "undo changes it back");
                Check(UndoStack.RedoCount == 1 && UndoStack.Redo() != null && g.HeightAboveRoad == 7f, "redo puts it back");
                Check(UndoStack.RedoCount == 0 && UndoStack.Count == 2, "and it can be undone again");

                // All the way back, and forward: the gantry itself goes and returns, with what it had.
                UndoStack.Undo();
                UndoStack.Undo();
                Check(GantryManager.Find(id) == null, "undoing the placing removes it");
                Check(UndoStack.Undo() == null, "nothing more to undo");
                UndoStack.Redo();
                UndoStack.Redo();
                Gantry back = GantryManager.Find(id);
                Check(back != null && back.HeightAboveRoad == 7f, "redo brings it back as it was");
                Check(UndoStack.Redo() == null, "nothing more to redo");

                // Deleting, both ways.
                UndoStack.PushDeleted(back);
                GantryManager.Remove(id);
                UndoStack.Undo();
                Check(GantryManager.Find(id) != null, "undo brings a deleted one back");
                UndoStack.Redo();
                Check(GantryManager.Find(id) == null, "redo deletes it again");
                UndoStack.Undo();
                back = GantryManager.Find(id);

                // Something new ends what could be redone...
                UndoStack.PushModified(back, "height");
                back.HeightAboveRoad = 9f;
                UndoStack.Undo();
                Check(UndoStack.RedoCount == 1, "ready to redo");
                UndoStack.PushModified(back, "other");
                back.HeightAboveRoad = 3f;
                Check(UndoStack.RedoCount == 0, "a new change ends it");

                // ...unless it turned out to change nothing.
                UndoStack.Undo();
                int redos = UndoStack.RedoCount;
                UndoStack.PushModified(back, "other", coalesce: false);
                UndoStack.DiscardIfUnchanged(back);
                Check(UndoStack.RedoCount == redos && redos == 1, "a change of nothing doesn't");

                // Quick changes after an undo are their own step, not part of the one before.
                UndoStack.Clear();
                UndoStack.PushModified(back, "height");
                float first = back.HeightAboveRoad;
                back.HeightAboveRoad = 1f;
                UndoStack.PushModified(back, "height");
                back.HeightAboveRoad = 2f;
                Check(UndoStack.Count == 1, "dragging is one step");
                UndoStack.Undo();
                Check(back.HeightAboveRoad == first, "undone in one");
                UndoStack.PushModified(back, "height");
                back.HeightAboveRoad = 4f;
                UndoStack.PushModified(back, "height");
                Check(UndoStack.Count == 1, "a new drag is one step");
            }
            finally
            {
                UndoStack.Clear();
                GantryManager.ReplaceAll(new List<Gantry>());
                UndoStack.Clock = () => UnityEngine.Time.realtimeSinceStartup;
                GantryManager.MeshCleaner = cleaner;
            }
        }

        private static void GantryExtras()
        {
            // Saved, and only when they aren't the defaults.
            var g = new Gantry { Id = 5, Start = new Vector3(1f, 2f, 3f), End = new Vector3(20f, 2f, 3f), Paint = 3, Catwalk = true, SignLights = true, Flashers = true, Look = GantryShape.TriChord, Type = GantryShape.OnBridge };
            byte[] data = GuideData.Write(new List<Gantry> { g }, new object());
            var back = new Gantry { Id = 5, Start = g.Start, End = g.End };
            string error;
            GuideData.Apply(data, new List<Gantry> { back }, out error);
            Check(error == null && back.Paint == 3 && back.Catwalk && back.SignLights && back.Flashers && back.Look == GantryShape.TriChord && back.Type == GantryShape.OnBridge, "they round-trip: " + error);

            var plain = new Gantry { Id = 5, Start = g.Start, End = g.End };
            Check(GuideData.Write(new List<Gantry> { plain }, new object()).Length <= 8, "a plain gantry adds nothing");
            foreach (Action<Gantry> set in new Action<Gantry>[] { x => x.Paint = 1, x => x.Catwalk = true, x => x.SignLights = true, x => x.Flashers = true })
            {
                var one = new Gantry { Id = 5, Start = g.Start, End = g.End };
                set(one);
                Check(GuideData.Write(new List<Gantry> { one }, new object()).Length > 8, "each is kept alone");
            }

            // Undo keeps them.
            GantryState state = GantryState.Capture(g);
            Check(state.SameAs(g), "captured");
            g.Paint = 1;
            Check(!state.SameAs(g), "paint counts as a change");
            state.ApplyTo(g);
            Check(g.Paint == 3 && state.SameAs(g), "and comes back");
            g.Catwalk = false;
            Check(!state.SameAs(g), "catwalk counts");
            g.Catwalk = true;
            g.SignLights = false;
            Check(!state.SameAs(g), "lamps count");

            // Bad values are safe.
            Check(GantryShape.ValidPaint(200) == 0 && GantryShape.PaintTint(200) == Color.white, "unknown paint");
            Check(GantryShape.Valid(GantryShape.OnBridge) == GantryShape.OnBridge && !GantryShape.PostAtStart(GantryShape.OnBridge) && !GantryShape.PostAtEnd(GantryShape.OnBridge), "on a bridge there are no posts");
            Check(GantryShape.ValidLook(GantryShape.TriChord) == GantryShape.TriChord && GantryShape.LookNames.Length == GantryShape.LookCount && GantryShape.Names.Length == GantryShape.Count, "names for all");

            // Only slimmer on the slim ones, so nothing that's already placed changes.
            Check(GantryShape.SignalDepth(GantryShape.BoxTruss, 1.2f) == 1.2f && GantryShape.SignalDepth(GantryShape.TriChord, 1.2f) == 1.2f, "trusses keep their boxes");
            Check(GantryShape.SignalDepth(GantryShape.SingleTube, 1.2f) < 1.2f && GantryShape.SignalDepth(GantryShape.DoubleTube, 1.2f) < 1.2f && GantryShape.SignalDepth(GantryShape.FlatTruss, 1.2f) < 1.2f, "slim ones are slimmer");
        }

        private static void LiveSignsWork()
        {
            Check(LiveSigns.StepFor(0) == 0 && LiveSigns.StepFor(29) == 0 && LiveSigns.StepFor(30) == 1 && LiveSigns.StepFor(50) == 2 && LiveSigns.StepFor(65) == 3 && LiveSigns.StepFor(100) == 3, "traffic steps");
            Check(LiveSigns.Lowered(100, 0) == 100 && LiveSigns.Lowered(100, 1) == 80 && LiveSigns.Lowered(100, 3) == 40, "lowered");
            Check(LiveSigns.Lowered(50, 3) == 30 && LiveSigns.Lowered(30, 3) == 30 && LiveSigns.Lowered(20, 1) == 20, "never below the lowest sign, or raised");

            var g = new Gantry { Id = 9, Start = new Vector3(1f, 2f, 3f), End = new Vector3(20f, 2f, 3f) };
            var speed = new FaceSign(SignalSymbol.SpeedLimit, 100);
            var arrow = new FaceSign(SignalSymbol.Arrow, 0);
            Check(LiveSigns.NothingLive(g), "nothing live, nothing to do");
            Check(LiveSigns.Show(g, 0, true, speed, 2, 0f).Value == 100, "off: the sign's own speed");
            g.LiveSpeed = true;
            Check(LiveSigns.Show(g, 0, true, speed, 0, 0f).Value == 100, "quiet road: its own speed");
            Check(LiveSigns.Show(g, 0, true, speed, 2, 0f).Value == 60, "heavy traffic: lower");
            Check(LiveSigns.Show(g, 0, true, arrow, 2, 0f).Symbol == SignalSymbol.Arrow, "other signs stay");

            var m = new FaceMessages { Head = 0, Minus = true, Seconds = 10 };
            m.Ids.Add(5);
            m.Ids.Add(6);
            g.Messages.Add(m);
            Check(LiveSigns.Show(g, 0, true, arrow, 0, 0f).Value == 5 && LiveSigns.Show(g, 0, true, arrow, 0, 0f).Symbol == SignalSymbol.Custom, "first message");
            Check(LiveSigns.Show(g, 0, true, arrow, 0, 12f).Value == 6, "then the next");
            Check(LiveSigns.Show(g, 0, true, arrow, 0, 21f).Value == 5, "and round again");
            Check(LiveSigns.Show(g, 0, false, arrow, 0, 0f).Symbol == SignalSymbol.Arrow, "the other face doesn't change");
            Check(LiveSigns.Show(g, 1, true, arrow, 0, 0f).Symbol == SignalSymbol.Arrow, "nor another signal");
            m.OnlyHeavy = true;
            Check(LiveSigns.Show(g, 0, true, arrow, 0, 0f).Symbol == SignalSymbol.Arrow, "only in traffic: quiet, its own sign");
            Check(LiveSigns.Show(g, 0, true, arrow, 1, 0f).Symbol == SignalSymbol.Custom, "only in traffic: busy, the message");

            // Saved under their own key, for the right gantry only.
            byte[] data = LiveSigns.Write(new List<Gantry> { g }, new object());
            var back = new Gantry { Id = 9, Start = g.Start, End = g.End };
            var moved = new Gantry { Id = 9, Start = g.Start, End = new Vector3(99f, 2f, 3f) };
            string error;
            Check(LiveSigns.Apply(data, new List<Gantry> { back }, out error) == 1 && error == null && back.LiveSpeed, "reads back: " + error);
            Check(back.Messages.Count == 1 && back.Messages[0].Same(m), "with its messages");
            Check(LiveSigns.Apply(data, new List<Gantry> { moved }, out error) == 0 && !moved.LiveSpeed && moved.Messages.Count == 0, "not onto a gantry that's moved");
            Check(LiveSigns.Apply(null, new List<Gantry>(), out error) == 0 && error == null, "old saves have none");
            Check(LiveSigns.Apply(new byte[] { 99 }, new List<Gantry>(), out error) == 0 && error != null, "unknown version");
            var cut = new byte[data.Length - 3];
            Array.Copy(data, cut, cut.Length);
            var part = new Gantry { Id = 9, Start = g.Start, End = g.End };
            LiveSigns.Apply(cut, new List<Gantry> { part }, out error);
            Check(error != null && part.LiveSpeed, "cut short: keeps what it read");
            var rnd = new System.Random(3);
            for (int i = 0; i < 300; i++)
            {
                var junk = new byte[rnd.Next(80)];
                rnd.NextBytes(junk);
                if (junk.Length > 0)
                {
                    junk[0] = 1;
                }

                LiveSigns.Apply(junk, new List<Gantry>(), out error);
            }

            // Their messages stay in the save even if no face is showing them right now.
            HashSet<ushort> used = CustomSigns.UsedIds(new List<Gantry> { g }, new object());
            Check(used.Contains(5) && used.Contains(6), "messages are kept");

            // Undo keeps them.
            GantryState state = GantryState.Capture(g);
            Check(state.SameAs(g), "captured");
            m.Seconds = 60;
            Check(!state.SameAs(g), "a change counts");
            state.ApplyTo(g);
            Check(g.Messages[0].Seconds == 10 && g.Messages[0] != m, "and comes back");
            g.LiveSpeed = false;
            Check(!state.SameAs(g), "turning it off counts");
        }

        private static void GuideCountryFromStyle()
        {
            foreach (SignStyle style in new[] { SignStyle.Europe, SignStyle.Netherlands, SignStyle.UnitedKingdom, SignStyle.UnitedStates, SignStyle.Canada, SignStyle.AustraliaNz })
            {
                Check(GantryTool.Guide.GuideThemes.IsKnown(GantryTool.Guide.GuideThemes.CountryForStyle(style)), style + " has signs");
            }

            Check(GantryTool.Guide.GuideThemes.CountryForStyle(SignStyle.Canada) == "ca" && GantryTool.Guide.GuideThemes.CountryForStyle(SignStyle.Europe) == "de", "the right ones");
            string chosen = Settings.Current.DefaultSignCountry;
            byte style2 = Settings.Current.DefaultStyle;
            try
            {
                GantryTool.Guide.GuideThemes.Current = null;
                Settings.Current.DefaultSignCountry = "";
                Settings.Current.DefaultStyle = (byte)SignStyle.UnitedKingdom;
                Check(GantryTool.Guide.GuideThemes.Current == "uk", "nothing chosen: the signals' country");
                Settings.Current.DefaultSignCountry = "nl";
                Check(GantryTool.Guide.GuideThemes.Current == "nl", "chosen in settings: that");
                GantryTool.Guide.GuideThemes.Current = "au";
                Check(GantryTool.Guide.GuideThemes.Current == "au", "chosen for the city: that");
            }
            finally
            {
                GantryTool.Guide.GuideThemes.Current = null;
                Settings.Current.DefaultSignCountry = chosen;
                Settings.Current.DefaultStyle = style2;
            }
        }

        private static void GuideSignPacks()
        {
            GantryTool.Guide.GuidePictures.Decoder = b => new GantryTool.Guide.GuideImage { Width = 1, Height = 1, Pixels = new[] { new Color32(1, 2, 3, 255) } };
            GantryTool.Guide.GuidePictures.Clear();
            string from = Path.Combine(Path.GetTempPath(), "GantryPackA" + Guid.NewGuid().ToString("N"));
            string to = Path.Combine(Path.GetTempPath(), "GantryPackB" + Guid.NewGuid().ToString("N"));
            try
            {
                Check(GantryTool.Guide.MySigns.ExportPack(from) == null, "nothing to export");
                string picture = GantryTool.Guide.GuidePictures.Add(new byte[] { 4, 5, 6 });
                Dictionary<string, object> withPicture = GantryTool.Guide.GuideAssets.Template("us", "blank-green");
                GantryTool.Guide.Json.Arr(withPicture, "items").Add(GantryTool.Guide.GuidePictures.NewPart(picture));
                Check(GantryTool.Guide.MySigns.Save(from, "With picture", withPicture), "saved one");
                Check(GantryTool.Guide.MySigns.Save(from, "Plain", GantryTool.Guide.GuideAssets.Template("us", "pull-through")), "saved another");
                string pack = GantryTool.Guide.MySigns.ExportPack(from);
                Check(pack != null && File.Exists(pack) && pack.EndsWith(GantryTool.Guide.MySigns.PackExtension), "one file");

                // Elsewhere: signs and pictures arrive.
                Directory.CreateDirectory(to);
                File.Copy(pack, Path.Combine(to, Path.GetFileName(pack)));
                GantryTool.Guide.GuidePictures.Clear();
                Check(GantryTool.Guide.MySigns.ImportPacks(to) == 2, "both added");
                List<GantryTool.Guide.MySign> got = GantryTool.Guide.MySigns.List(to);
                Check(got.Count == 2 && GantryTool.Guide.GuidePictures.Image(picture) != null, "with the picture");

                // Again: nothing new. A different sign of the same name is kept as well.
                Check(GantryTool.Guide.MySigns.ImportPacks(to) == 0 && GantryTool.Guide.MySigns.List(to).Count == 2, "importing twice adds nothing");
                GantryTool.Guide.MySigns.Delete(to, "Plain");
                GantryTool.Guide.MySigns.Save(to, "Plain", GantryTool.Guide.GuideAssets.Template("uk", "tourist"));
                Check(GantryTool.Guide.MySigns.ImportPacks(to) == 1, "a different one with that name");
                Check(GantryTool.Guide.MySigns.List(to).Exists(s => s.Name == "Plain 2"), "gets a number");

                // Bad packs do no harm.
                File.WriteAllText(Path.Combine(to, "bad" + GantryTool.Guide.MySigns.PackExtension), "{ not a pack");
                File.WriteAllText(Path.Combine(to, "odd" + GantryTool.Guide.MySigns.PackExtension), "{\"signs\":[1,\"x\",{\"name\":\"\"}]}");
                Check(GantryTool.Guide.MySigns.ImportPacks(to) == 0, "damaged packs add nothing");
                Check(GantryTool.Guide.MySigns.ImportPacks(Path.Combine(to, "nowhere")) == 0, "no folder, no problem");
            }
            finally
            {
                foreach (string folder in new[] { from, to })
                {
                    if (Directory.Exists(folder))
                    {
                        Directory.Delete(folder, true);
                    }
                }

                GantryTool.Guide.GuidePictures.Clear();
                GantryTool.Guide.GuidePictures.Decoder = null;
            }
        }

        private static void GuideMessageSigns()
        {
            foreach (string theme in GantryTool.Guide.GuideAssets.Ids())
            {
                Check(GantryTool.Guide.GuideAssets.TemplateNames(theme).Contains("message"), theme + " has one");
                GantryTool.Guide.GuideSign sign = GantryTool.Guide.GuideRenderer.Render(GantryTool.Guide.GuideAssets.Template(theme, "message"), 2048, 3f);
                Check(Array.Exists(sign.Pixels, p => p.r == 0xff && p.g == 0xb0 && p.b == 0x00), theme + ": yellow dots");
                Check(sign.Pixels[sign.PixelHeight / 2 * sign.PixelWidth + 12].r < 0x50, theme + ": on a black sign");
                Check(sign.Parts.FindAll(p => p.Type == "text").Count >= 2, theme + ": its lines can be clicked");
                Check(sign.Width < 400f, theme + ": a sensible width: " + sign.Width);
            }

            // Small letters come out as capitals, and it can't be broken by what's typed.
            Func<string, GantryTool.Guide.GuideSign> draw = text => GantryTool.Guide.GuideRenderer.Render(new Dictionary<string, object>
            {
                { "theme", "us" },
                { "items", new List<object> { new Dictionary<string, object> { { "type", "text" }, { "text", text }, { "led", true }, { "color", "#ffb000" } } } }
            }, 1024, 2f);
            Check(draw("exit").Width == draw("EXIT").Width, "capitals");
            foreach (string odd in new[] { "", " ", "\u00e9\u00e9", "\u041c\u0438\u0440", "#$%^&*()" })
            {
                Check(draw(odd).Pixels.Length > 0, "odd text draws: " + odd);
            }
        }

        private static List<string> Lines(string design)
        {
            var words = new List<string>();
            foreach (object o in GantryTool.Guide.Json.Arr((Dictionary<string, object>)GantryTool.Guide.Json.Parse(design), "items"))
            {
                words.Add(GantryTool.Guide.Json.Str((Dictionary<string, object>)o, "text"));
            }

            return words;
        }

        private static void GuideMessageColour()
        {
            foreach (string country in new[] { "us", "ca", "uk", "nl", "de", "au" })
            {
                Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template(country, "message");
                GantryTool.Guide.GuidePages.Add(doc)["text"] = "TWO";
                GantryTool.Guide.GuidePages.RecolourLed(doc, "#00ff00");
                doc = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.Json.Write(doc));
                foreach (int page in new[] { 0, 1 })
                {
                    GantryTool.Guide.GuidePages.SwitchTo(doc, page);
                    GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(doc);
                    int green = 0, amber = 0;
                    foreach (Color32 c in s.Pixels)
                    {
                        if (c.g > 200 && c.r < 60 && c.b < 60)
                        {
                            green++;
                        }

                        if (c.r > 200 && c.g > 120 && c.g < 200 && c.b < 40)
                        {
                            amber++;
                        }
                    }

                    Check(green > 50 && amber == 0, country + " message " + (page + 1) + " drawn in the new colour (" + green + " green, " + amber + " amber dots)");
                }
            }
        }

        private static void GuideMessagePages()
        {
            Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("uk", "message");
            string plain = GantryTool.Guide.Json.Write(doc);
            Check(!GantryTool.Guide.GuidePages.Changes(plain) && GantryTool.Guide.GuidePages.Shown(plain, 5f, 0, false) == plain, "one message never changes");
            Check(GantryTool.Guide.GuidePages.Count(doc) == 1, "one to start with");

            // Up to five.
            Dictionary<string, object> second = GantryTool.Guide.GuidePages.Add(doc);
            second["text"] = "TWO";
            Check(GantryTool.Guide.GuidePages.Count(doc) == 2 && GantryTool.Guide.GuidePages.Current(doc) == 1, "added, and editing it");
            Check(GantryTool.Guide.Json.Has(second, "led") && GantryTool.Guide.Json.Str(second, "color") == "#ffb000", "in the same lettering");
            for (int i = 3; i <= 5; i++)
            {
                GantryTool.Guide.GuidePages.Add(doc)["text"] = "MSG " + i;
            }

            Check(GantryTool.Guide.GuidePages.Add(doc) == null && GantryTool.Guide.GuidePages.Count(doc) == 5, "five is the most");

            // Editing one doesn't touch the others, whichever way it's reached.
            GantryTool.Guide.GuidePages.SwitchTo(doc, 1);
            Check(GantryTool.Guide.Json.Str((Dictionary<string, object>)GantryTool.Guide.Json.Arr(doc, "items")[0], "text") == "TWO", "back to the second");
            ((Dictionary<string, object>)GantryTool.Guide.Json.Arr(doc, "items")[0])["text"] = "TWO EDITED";
            GantryTool.Guide.GuidePages.SwitchTo(doc, 0);
            Check(Lines(GantryTool.Guide.Json.Write(doc))[0] == "QUEUE AHEAD", "the first as it was");
            GantryTool.Guide.GuidePages.SwitchTo(doc, 1);
            Check(Lines(GantryTool.Guide.Json.Write(doc))[0] == "TWO EDITED", "the edit stayed");
            doc = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.Json.Write(doc));
            Check(GantryTool.Guide.GuidePages.Count(doc) == 5 && GantryTool.Guide.GuidePages.Current(doc) == 1, "survives being written out");

            // Takes turns at the set speed, including the one being edited.
            doc[GantryTool.Guide.GuidePages.SecondsKey] = 10.0;
            string design = GantryTool.Guide.Json.Write(doc);
            Check(GantryTool.Guide.GuidePages.Changes(design), "this one changes");
            Check(Lines(GantryTool.Guide.GuidePages.Shown(design, 0f, 0, false))[0] == "QUEUE AHEAD", "first");
            Check(Lines(GantryTool.Guide.GuidePages.Shown(design, 11f, 0, false))[0] == "TWO EDITED", "second");
            Check(Lines(GantryTool.Guide.GuidePages.Shown(design, 25f, 0, false))[0] == "MSG 3", "third");
            Check(Lines(GantryTool.Guide.GuidePages.Shown(design, 51f, 0, false))[0] == "QUEUE AHEAD", "round again");
            Check(Lines(GantryTool.Guide.GuidePages.Shown(design, 25f, 0, true))[0] == "TWO EDITED", "being edited: stays on that one");
            Check(!GantryTool.Guide.GuidePages.Changes(GantryTool.Guide.GuidePages.Shown(design, 0f, 0, false)), "what's shown holds just the one");

            // Only in heavy traffic.
            doc[GantryTool.Guide.GuidePages.WhenKey] = GantryTool.Guide.GuidePages.WhenBusy;
            string busy = GantryTool.Guide.Json.Write(doc);
            Check(Lines(GantryTool.Guide.GuidePages.Shown(busy, 0f, 0, false)).Count == 0, "quiet road: blank");
            Check(Lines(GantryTool.Guide.GuidePages.Shown(busy, 0f, 100, false))[0] == "QUEUE AHEAD", "heavy traffic: the messages");
            Check(GantryTool.Guide.GuidePages.AllShown(busy).Count == 6 && GantryTool.Guide.GuidePages.AllShown(design).Count == 5, "every look is known");
            doc[GantryTool.Guide.GuidePages.WhenKey] = GantryTool.Guide.GuidePages.WhenLowered;
            string limits = GantryTool.Guide.Json.Write(doc);
            Check(Lines(GantryTool.Guide.GuidePages.Shown(limits, 0f, 100, false)).Count == 0, "limits not lowered: blank, however heavy the traffic");
            Check(Lines(GantryTool.Guide.GuidePages.Shown(limits, 0f, 0, false, true))[0] == "QUEUE AHEAD", "limits lowered: the messages");
            Check(GantryTool.Guide.GuidePages.AllShown(limits).Count == 6 && GantryTool.Guide.GuidePages.Changes(limits), "every look of that is known too");
            doc.Remove(GantryTool.Guide.GuidePages.WhenKey);

            // Every message the same size, however long, and it stays that size on a gantry.
            GantryTool.Guide.GuidePages.Add((Dictionary<string, object>)GantryTool.Guide.Json.Parse(design));
            GantryTool.Guide.GuidePages.SwitchTo(doc, 2);
            ((Dictionary<string, object>)GantryTool.Guide.Json.Arr(doc, "items")[0])["text"] = "A MUCH MUCH LONGER LINE THAN THE OTHERS";
            var head = new GuideHead { Id = 1, Side = -1, Scale = 1f, Design = GantryTool.Guide.Json.Write(doc) };
            string placed = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { head }, new List<GantryTool.Detect.GantryLane>())[1].Design;
            var sizes = new HashSet<string>();
            foreach (string look in GantryTool.Guide.GuidePages.AllShown(placed))
            {
                GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render((Dictionary<string, object>)GantryTool.Guide.Json.Parse(look), 2048, 3f);
                sizes.Add(s.Width.ToString("0.0") + "x" + s.Height.ToString("0.0"));
            }

            Check(sizes.Count == 1, "all one size: " + string.Join(", ", new List<string>(sizes).ToArray()));

            // Back down to one, and it's an ordinary sign again.
            for (int i = 0; i < 4; i++)
            {
                GantryTool.Guide.GuidePages.RemoveCurrent(doc);
            }

            GantryTool.Guide.GuidePages.RemoveCurrent(doc);
            Check(GantryTool.Guide.GuidePages.Count(doc) == 1 && !GantryTool.Guide.GuidePages.Changes(GantryTool.Guide.Json.Write(doc)), "one left, nothing changes");
            Check(GantryTool.Guide.Json.Arr(doc, "items").Count > 0, "and it still has its words");

            // Pictures on any message are kept with the city.
            GantryTool.Guide.GuidePictures.Decoder = b => new GantryTool.Guide.GuideImage { Width = 1, Height = 1, Pixels = new[] { new Color32(1, 2, 3, 255) } };
            GantryTool.Guide.GuidePictures.Clear();
            try
            {
                string id = GantryTool.Guide.GuidePictures.Add(new byte[] { 7, 8 });
                Dictionary<string, object> withPicture = GantryTool.Guide.GuideAssets.Template("us", "message");
                GantryTool.Guide.Json.Arr(withPicture, "items").Add(GantryTool.Guide.GuidePictures.NewPart(id));
                GantryTool.Guide.GuidePages.Add(withPicture);
                var ids = new HashSet<string>();
                GantryTool.Guide.GuidePictures.IdsIn(withPicture, ids);
                Check(ids.Contains(id), "a picture on another message counts");
            }
            finally
            {
                GantryTool.Guide.GuidePictures.Clear();
                GantryTool.Guide.GuidePictures.Decoder = null;
            }
        }

        private static void GuideBadInput()
        {
            Func<int, int, byte[]> png = (w, h) =>
            {
                var b = new byte[40];
                b[0] = 0x89;
                b[1] = (byte)'P';
                b[2] = (byte)'N';
                b[3] = (byte)'G';
                b[18] = (byte)(w >> 8);
                b[19] = (byte)w;
                b[22] = (byte)(h >> 8);
                b[23] = (byte)h;
                return b;
            };
            Func<int, int, byte[]> jpg = (w, h) => new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 0, 0, 0xFF, 0xC0, 0, 17, 8, (byte)(h >> 8), (byte)h, (byte)(w >> 8), (byte)w, 3, 0, 0, 0 };
            Check(!GantryTool.Guide.GuidePictures.TooBig(png(1024, 512)) && !GantryTool.Guide.GuidePictures.TooBig(jpg(1024, 512)), "ordinary sizes are fine");
            Check(GantryTool.Guide.GuidePictures.TooBig(png(30000, 30000)), "a huge PNG is refused");
            Check(GantryTool.Guide.GuidePictures.TooBig(jpg(30000, 30000)), "a huge JPG is refused");
            Check(GantryTool.Guide.GuidePictures.TooBig(png(0, 10)), "and a PNG with no size");
            Check(!GantryTool.Guide.GuidePictures.TooBig(new byte[] { 1, 2, 3 }), "anything else is left to fail safely");

            int decoded = 0;
            GantryTool.Guide.GuidePictures.Decoder = b =>
            {
                decoded++;
                throw new InvalidOperationException("boom");
            };
            GantryTool.Guide.GuidePictures.Clear();
            try
            {
                string big = GantryTool.Guide.GuidePictures.Add(png(30000, 30000));
                Check(big != null && decoded == 0 && GantryTool.Guide.GuidePictures.Image(big) == null, "it's never read");
                string broken = GantryTool.Guide.GuidePictures.Add(new byte[] { 1, 2, 3 });
                Check(broken != null && decoded == 1 && GantryTool.Guide.GuidePictures.Image(broken) == null, "a picture that fails to read doesn't stop anything");
                GantryTool.Guide.GuidePictures.DecodePending();
                Check(decoded == 1, "and isn't tried over and over");
            }
            finally
            {
                GantryTool.Guide.GuidePictures.Clear();
                GantryTool.Guide.GuidePictures.Decoder = null;
            }

            // A design that can't be read comes back as it is, wherever it's looked at.
            foreach (string bad in new[] { "{\"pages\":[", "\"pages\"", "{\"pageWhen\"", "[\"pages\"]" })
            {
                Check(GantryTool.Guide.GuidePages.Shown(bad, 1f, 0, false) == bad, "shown: " + bad);
                Check(GantryTool.Guide.GuidePages.Equalize(bad) == bad, "sized: " + bad);
                Check(GantryTool.Guide.GuidePages.AllShown(bad).Count == 0, "listed: " + bad);
            }

            // Odd messages in a good design.
            var odd = (Dictionary<string, object>)GantryTool.Guide.Json.Parse("{\"theme\":\"us\",\"page\":99,\"pageSeconds\":0,\"pages\":[1,\"x\",[]],\"items\":[]}");
            string oddDesign = GantryTool.Guide.Json.Write(odd);
            Check(GantryTool.Guide.GuidePages.Count(odd) == 3 && GantryTool.Guide.GuidePages.Current(odd) == 2, "out of range is brought back");
            Check(GantryTool.Guide.GuideRenderer.Render((Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.GuidePages.Shown(oddDesign, 100f, 0, false)), 512, 1f).Pixels.Length > 0, "and it still draws");
            Check(GantryTool.Guide.GuidePages.Equalize(oddDesign) != null, "and sizes");
        }

        private static void CurvedY()
        {
            float stem;
            List<List<Vector2>> arms = GantryShape.CurvedArms(30f, 12f, 10f, 0f, 3.2f, out stem);
            Check(arms.Count == 2, "two arms");
            Check(Math.Abs(stem - 6.8f) < 0.01f, "the stem stops below the beam: " + stem);
            foreach (List<Vector2> arm in arms)
            {
                Check(arm[0] == new Vector2(12f, stem), "each starts at the top of the stem");
                Check(Math.Abs(arm[arm.Count - 1].y - 10f) < 0.01f, "and ends up at the beam");
                for (int i = 1; i < arm.Count; i++)
                {
                    Check(arm[i].y >= arm[i - 1].y - 0.001f, "always going up or level");
                }
            }

            Check(Math.Abs(arms[0][arms[0].Count - 1].x) < 0.01f && Math.Abs(arms[1][arms[1].Count - 1].x - 30f) < 0.01f, "out to both ends of the beam");

            // The post near one end, at it, or a low beam: still sensible.
            foreach (float post in new[] { 0f, 0.02f, 1f, 29f, 30f, 45f, -3f })
            {
                foreach (float beam in new[] { 10f, 1f, 0.2f })
                {
                    float top;
                    foreach (List<Vector2> arm in GantryShape.CurvedArms(30f, post, beam, 0f, 3.2f, out top))
                    {
                        foreach (Vector2 p in arm)
                        {
                            Check(!float.IsNaN(p.x) && !float.IsNaN(p.y) && p.x >= -0.01f && p.x <= 30.01f, "stays on the beam at " + post + ": " + p);
                        }
                    }
                }
            }
        }

        private static void GuideRealColoursAndGaps()
        {
            // The sign's colours, on signs with their own scheme, through placing them as well.
            foreach (string theme in GantryTool.Guide.GuideAssets.Ids())
            {
                Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template(theme, GantryTool.Guide.GuideThemes.DefaultTemplate(theme));
                doc["background"] = "#c8102e";
                doc["foreground"] = "#ffb000";
                var head = new GuideHead { Id = 1, Side = -1, Scale = 1f, Design = GantryTool.Guide.Json.Write(doc) };
                string placed = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { head }, new List<GantryTool.Detect.GantryLane>())[1].Design;
                GantryTool.Guide.GuideSign sign = GantryTool.Guide.GuideRenderer.Render((Dictionary<string, object>)GantryTool.Guide.Json.Parse(placed), 2048, 3f);
                Check(Array.Exists(sign.Pixels, p => p.r == 0xc8 && p.g == 0x10 && p.b == 0x2e), theme + ": the sign's colour");
                Check(Array.Exists(sign.Pixels, p => p.r == 0xff && p.g == 0xb0 && p.b == 0x00), theme + ": the text and border colour");
            }

            // One line's colour, on a line that follows the road.
            Dictionary<string, object> filled = GantryTool.Guide.GuideAssets.Template("ca", "exit-two-bc");
            GantryTool.Guide.GuideAutoFill.Fill(filled, Road("Pine Highway", "Elm Avenue"));
            FindAuto(filled, "name")["color"] = "#ff00ff";
            GantryTool.Guide.GuideSign one = GantryTool.Guide.GuideRenderer.Render(filled, 2048, 3f);
            Check(Array.Exists(one.Pixels, p => p.r == 0xff && p.g == 0x00 && p.b == 0xff), "a line of its own colour");

            // The gap above a line moves it.
            Func<double, float> lineAt = gap =>
            {
                var doc = new Dictionary<string, object>
                {
                    { "theme", "us" },
                    { "items", new List<object>
                        {
                            new Dictionary<string, object> { { "type", "text" }, { "text", "A" } },
                            new Dictionary<string, object> { { "type", "text" }, { "text", "B" }, { "gapBefore", gap } }
                        }
                    }
                };
                List<GantryTool.Guide.GuidePart> parts = GantryTool.Guide.GuideRenderer.Render(doc, 1024, 2f).Parts.FindAll(p => p.Type == "text");
                return parts[1].Y - parts[0].Y;
            };
            Check(lineAt(40.0) > lineAt(0.0) + 30f, "a bigger gap moves the line: " + lineAt(0.0) + " and " + lineAt(40.0));
        }

        private static void LoweredFacing()
        {
            var g = new Gantry { Start = Vector3.zero, End = new Vector3(20f, 0f, 0f), LaneHeads = true, LiveSpeed = true };
            g.Lanes.Add(new GantryLane { LaneId = 1, Segment = 5, Offset = 4f, Width = 4f, TravelSign = 1 });
            g.Lanes.Add(new GantryLane { LaneId = 2, Segment = 5, Offset = 12f, Width = 4f, TravelSign = -1 });
            Check(!LiveSigns.HasLimitsFacing(g, -1) && !LiveSigns.HasLimitsFacing(g, 1), "no speed limits on it");
            g.Overrides.Add(new SignalOverride { Offset = 4f, Sign = 1, Minus = SignalSymbol.SpeedLimit, MinusValue = 100, Plus = SignalSymbol.Cross });
            Check(LiveSigns.HasLimitsFacing(g, -1) && !LiveSigns.HasLimitsFacing(g, 1), "only the side that reads it");
            Check(!LiveSigns.LoweredFacing(g, -1), "not lowered yet");
            g.LiveSteps[TrafficMeter.Key(5, 1)] = 1;
            Check(LiveSigns.LoweredFacing(g, -1) && !LiveSigns.LoweredFacing(g, 1), "lowered, for the side that reads it");
            g.LiveSpeed = false;
            Check(!LiveSigns.HasLimitsFacing(g, -1) && !LiveSigns.LoweredFacing(g, -1), "limits that don't change don't count");

            int after;
            Check(GantryTool.UI.TextKeys.Put("Hello", 0, 5, 0, "\u6df1\u5733", 60, out after) == "\u6df1\u5733" && after == 2, "pasted over what's selected");
            Check(GantryTool.UI.TextKeys.Put("ab", 0, 0, 1, "XY", 60, out after) == "aXYb" && after == 3, "pasted at the cursor");
            Check(GantryTool.UI.TextKeys.Put("abc", 0, 0, 3, "defg", 5, out after) == "abcde" && after == 5, "no longer than fits");
            Check(GantryTool.UI.TextKeys.Clean("\u6771\u4eac\r\n\t!") == "\u6771\u4eac!", "on one line");
        }

        private static void TrafficAhead()
        {
            var g = new Gantry { Start = new Vector3(0f, 0f, 0f), End = new Vector3(20f, 0f, 0f) };
            Vector2 way = RoadFinder.Heading(g, -1); // the way traffic with travel sign +1 goes
            Func<float, Vector3> car = d => new Vector3(10f + way.x * d, 0f, way.y * d);
            Check(TrafficMeter.Reached(g, 1, car(30f)) && TrafficMeter.Reached(g, 1, car(0f)) && !TrafficMeter.Reached(g, 1, car(-30f)), "cars at or past it count");
            Check(TrafficMeter.Reached(g, -1, car(-30f)) && !TrafficMeter.Reached(g, -1, car(30f)), "the other way round for the other direction");
            GantryLane lane = new GantryLane { TravelSign = 1 };
            Check(Vector2.Dot(way, new Vector2(0f, 1f)) * LaneSide(g) > 0f && lane.TravelSign == 1, "+1 is towards the gantry's +side");

            Check(TrafficMeter.SpeedingUp(8f, 7.8f, 7.6f, 0.2f, 16f), "pulling away");
            Check(!TrafficMeter.SpeedingUp(8f, 8f, 8f, 0.2f, 16f), "keeping its speed isn't");
            Check(!TrafficMeter.SpeedingUp(8f, 8.4f, 8.8f, 0.2f, 16f), "nor braking");
            Check(!TrafficMeter.SpeedingUp(1f, 0.8f, 0.6f, 0.2f, 16f), "nor creeping along in a queue");
        }

        /// <summary>Which way (+z or -z) the +side of a gantry along x is, by the scanner's own definition.</summary>
        private static float LaneSide(Gantry g)
        {
            Vector2 d = new Vector2(g.End.x - g.Start.x, g.End.z - g.Start.z).normalized;
            return new Vector2(-d.y, d.x).y;
        }

        private static void RealLimits()
        {
            // Pretend roads. Each gives the cars' speed for a limit and a time; the road's own limit is 100.
            // Comes back with the steps of the signs and of the real limit, every 5 seconds.
            Func<double, Func<int, double, float>, List<int>[]> run = (hours, road) =>
            {
                var c = new SpeedControl();
                var both = new[] { new List<int>(), new List<int>() };
                for (double t = 0; t < hours * 3600; t += 5)
                {
                    int limit = LiveSigns.Lowered(100, c.Step);
                    float speed = Math.Min(limit, road(limit, t));
                    c.Update(Mathf.RoundToInt(100f * (1f - speed / limit)), 30, t, SpeedZones.StepsFor(100, speed));
                    both[0].Add(c.Sign);
                    both[1].Add(c.Step);
                }

                return both;
            };
            Func<List<int>, int, int, float> lowered = (steps, from, to) => steps.GetRange(from, to - from).FindAll(x => x > 0).Count / (float)(to - from);

            List<int>[] cleared = run(0.5, (limit, t) => t >= 60 && t < 120 ? 15f : 200f);
            Check(cleared[0][5] == 0 && cleared[0].Contains(2) && cleared[1].Contains(2), "a queue lowers the signs and the limit, a clear road doesn't");
            Check(cleared[0].GetRange(45, cleared[0].Count - 45).TrueForAll(x => x == 0), "back to normal within two minutes of it clearing");
            for (int i = 1; i < cleared[0].Count; i++)
            {
                Check(Math.Abs(cleared[0][i] - cleared[0][i - 1]) <= 1, "signs go one step at a time");
            }

            // The feedback loop: one short queue, then only the lowered limit keeps it going.
            List<int>[] loop = run(1, (limit, t) => t < 90 || limit < 100 ? 15f : 200f);
            Check(loop[0].Contains(1) && loop[0].GetRange(60, loop[0].Count - 60).TrueForAll(x => x == 0), "a queue the limit itself causes ends with it, signs too");

            // Two hours of queue that nothing helps.
            List<int>[] stuck = run(3, (limit, t) => t < 7200 ? 15f : 200f);
            Check(stuck[0].GetRange(5, 1435).TrueForAll(x => x == 2), "the signs stay lowered as long as there's a queue");
            Check(stuck[0].GetRange(1455, 600).TrueForAll(x => x == 0), "and clear when it does");
            Check(lowered(stuck[1], 0, 720) < 0.45f && lowered(stuck[1], 720, 1440) < 0.15f, "the limit is left alone more and more: " + lowered(stuck[1], 0, 720) + ", then " + lowered(stuck[1], 720, 1440));
            int longest = 0, length = 0;
            for (int i = 0; i < stuck[1].Count; i++)
            {
                length = stuck[1][i] > 0 ? length + 1 : 0;
                longest = Math.Max(longest, length);
                Check(stuck[1][i] == 0 || stuck[1][i] == stuck[0][i], "never a limit that isn't on the signs");
            }

            Check(longest * 5 <= 125, "never lowered for long: " + longest * 5 + " s");

            var paused = new SpeedControl();
            for (int i = 0; i < 100; i++)
            {
                paused.Update(90, 30, 500);
            }

            Check(paused.Sign == 1, "nothing builds up while the game is paused");

            Check(SpeedZones.StepsFor(100) == 2 && SpeedZones.StepsFor(50) == 1 && SpeedZones.StepsFor(80) == 1 && SpeedZones.StepsFor(30) == 0, "not far below the road's own");
            Check(SpeedZones.StepsFor(100, 70f) == 1 && SpeedZones.StepsFor(100, 90f) == 0 && SpeedZones.StepsFor(100, 20f) == 2, "never slower than the cars are going");
            Check(SpeedZones.LimitFor(100f, 0, 2, false) == 60f && SpeedZones.LimitFor(100f, 0, 0, false) == 100f, "the road's own, lowered");
            Check(SpeedZones.LimitFor(100f, 80, 1, false) == 60f, "what the signs say");
            Check(SpeedZones.LimitFor(50f, 100, 1, false) == 50f, "never raised");
            Check(SpeedZones.LimitFor(1000f, 0, 1, false) == 120f, "no limit counts as 140");
            float mph = SpeedZones.LimitFor(112.6f, 113, 1, true);
            Check(Mathf.Abs(mph / SpeedUnits.KmhPerMph - SpeedUnits.Display(93, true)) < 0.5f, "mph signs too: " + mph);

            Check(SpeedZones.Score(0.99f, 3, 3, 3) > SpeedZones.Score(0.95f, 3, 1, 3), "motorway, not the exit");
            Check(SpeedZones.Score(0.9f, 3, 2, 3) > SpeedZones.Score(0.99f, 3, 1, 3), "even where the exit is straighter");
            Check(SpeedZones.Score(0f, 2, 2, 4) == 0f, "not a side road");
            Check(SpeedZones.Score(0.95f, 3, 5, 3) > 0f, "still the same road where it widens");
            Check(SpeedZones.Score(-0.2f, 2, 4, 2) > 0f, "a bend or a wider road is still the same road");
            Check(SpeedZones.Score(1f, 2, 0, 2) == 0f, "nothing the wrong way up a one-way road");

            var g = new Gantry { Id = 9, Start = new Vector3(1f, 2f, 3f), End = new Vector3(20f, 2f, 3f), RealLimits = true, Reach = 650f };
            var same = new Gantry { Id = 9, Start = g.Start, End = g.End };
            var moved = new Gantry { Id = 9, Start = g.Start, End = new Vector3(99f, 2f, 3f) };
            byte[] data = SpeedZones.Write(new List<Gantry> { g }, new object());
            string error;
            Check(SpeedZones.Read(data, new List<Gantry> { same }, out error) == 1 && error == null && same.RealLimits && same.Reach == 650f, "saved, with its length");
            byte[] old = new byte[33];
            Array.Copy(data, old, 33);
            old[0] = 1;
            var before = new Gantry { Id = 9, Start = g.Start, End = g.End };
            Check(SpeedZones.Read(old, new List<Gantry> { before }, out error) == 1 && error == null && before.RealLimits && before.Reach == SpeedZones.UsualReach, "saves from before lengths: " + error);
            Check(SpeedZones.Read(data, new List<Gantry> { moved }, out error) == 0 && !moved.RealLimits, "not onto a gantry that's moved");
            Check(SpeedZones.Read(null, new List<Gantry>(), out error) == 0 && error == null, "old saves have none");
            Check(SpeedZones.Read(new byte[] { 1, 5, 0 }, new List<Gantry>(), out error) == 0 && error != null, "cut short");
            GantryState state = GantryState.Capture(g);
            g.RealLimits = false;
            Check(!state.SameAs(g), "undo sees it");
            state.ApplyTo(g);
            Check(g.RealLimits, "and brings it back");
        }

        private static void HeavyTrafficSetting()
        {
            Check(LiveSigns.StepFor(29, 30) == 0 && LiveSigns.StepFor(30, 30) == 1 && LiveSigns.StepFor(50, 30) == 2 && LiveSigns.StepFor(65, 30) == 3, "speed signals start from the setting");
            Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("us", "message");
            doc[GantryTool.Guide.GuidePages.WhenKey] = GantryTool.Guide.GuidePages.WhenBusy;
            string normal = GantryTool.Guide.Json.Write(doc);
            Check(Lines(GantryTool.Guide.GuidePages.Shown(normal, 0f, 29, false)).Count == 0 && Lines(GantryTool.Guide.GuidePages.Shown(normal, 0f, 30, false)).Count > 0, "30% under the limit by default");
            doc[GantryTool.Guide.GuidePages.BusyAtKey] = 20.0;
            string early = GantryTool.Guide.Json.Write(doc);
            Check(Lines(GantryTool.Guide.GuidePages.Shown(early, 0f, 19, false)).Count == 0 && Lines(GantryTool.Guide.GuidePages.Shown(early, 0f, 20, false)).Count > 0, "or the sign's own setting");
            Check(GantryTool.Guide.GuidePages.Changes(early) && !GantryTool.Guide.GuidePages.Changes(GantryTool.Guide.GuidePages.Shown(early, 0f, 50, false)), "and what's shown holds none of it");
        }

        private static void GuideHov()
        {
            string[][] signs =
            {
                new[] { "us", "hov-definition" }, new[] { "us", "hov-only-hours" }, new[] { "us", "hov-only" }, new[] { "us", "hov-lane-ahead" },
                new[] { "us", "hov-begins" }, new[] { "us", "hov-lane-ends" }, new[] { "us", "hov-restriction-ends" }, new[] { "us", "hov-entrance-advance" },
                new[] { "us", "hov-entrance" }, new[] { "us", "bus-only" }, new[] { "us", "bus-lane-ahead" }, new[] { "us", "bus-lane-ends" },
                new[] { "ca", "bc-bus-lane" }, new[] { "ca", "bc-bus-lane-hours" }, new[] { "ca", "bc-hov-lane" }, new[] { "ca", "bc-hov-lane-hours" },
                new[] { "ca", "bc-vanpool" }, new[] { "ca", "bc-hov-2" }, new[] { "ca", "bc-bus-stay" }, new[] { "ca", "bc-hov-stay" },
                new[] { "ca", "bc-bus-lane-over" }, new[] { "ca", "bc-hov-lane-over" }, new[] { "ca", "bc-stay-over" }, new[] { "ca", "bc-vanpool-permitted" },
                new[] { "ca", "bc-hov-exit" }, new[] { "ca", "bc-tab-ahead" }, new[] { "ca", "bc-tab-begins" }, new[] { "ca", "bc-tab-ends" },
                new[] { "ca", "bc-tab-left-lane" }, new[] { "ca", "bc-tab-right-lane" }, new[] { "ca", "bc-tab-bus-lane" }, new[] { "ca", "bc-tab-bus-hov" },
                new[] { "ca", "vancouver-bus-bike" }, new[] { "ca", "on-hov-lane" }, new[] { "ca", "on-hov-ahead" }, new[] { "ca", "on-hov-begins" },
                new[] { "ca", "on-hov-ends" }
            };
            foreach (string[] s in signs)
            {
                Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template(s[0], s[1]);
                Check(doc != null, s[1] + " is there");
                GantryTool.Guide.GuideSign sign = GantryTool.Guide.GuideRenderer.Render(doc, 2048, 3f);
                Check(sign.Pixels.Length > 0 && sign.Width > 0f, s[1] + " draws");
                CheckLetters(s[0], GantryTool.Guide.Json.Arr(doc, "items"), s[1]);
                // A corner block (Ontario) only fills the top corner; a strip runs down the whole left edge.
                if (GantryTool.Guide.Json.Has(doc, "sideBand") && !GantryTool.Guide.Json.Has(GantryTool.Guide.Json.Obj(doc, "sideBand"), "corner"))
                {
                    // Black down the left edge, white diamond in it, and the words clear of the strip.
                    int y = sign.PixelHeight / 2, black = 0;
                    for (int x = sign.PixelWidth / 40; x < sign.PixelWidth / 8; x++)
                    {
                        Color32 p = sign.Pixels[y * sign.PixelWidth + x];
                        black += p.r < 40 && p.g < 40 && p.b < 40 ? 1 : 0;
                    }

                    Check(black > 0, s[1] + ": a black strip");
                    float strip = 0f;
                    foreach (GantryTool.Guide.GuidePart part in sign.Parts)
                    {
                        if (part.Type == "text" && part.Y >= sign.TabHeight)   // a tab above the sign can sit anywhere
                        {
                            strip = strip == 0f ? part.X : Math.Min(strip, part.X);
                        }
                    }

                    Check(strip > sign.Width * 0.18f, s[1] + ": words clear of the strip: " + strip / sign.Width);
                }
            }

            foreach (string pic in new[] { "hov-diamond", "hov-car", "hov-bus", "hov-van", "hov-bike" })
            {
                Check(GantryTool.Guide.GuideAssets.Image("us", pic) != null && GantryTool.Guide.GuideAssets.Image("ca", pic) != null, pic + " in both");
            }

            // A sign drawn to its standard keeps its shape: a height the player gives scales the whole sign.
            Dictionary<string, object> plate = GantryTool.Guide.GuideAssets.Template("ca", "bc-bus-lane");
            var plateLanes = new List<GantryTool.Detect.GantryLane>();
            for (int i = 0; i < 3; i++)
            {
                plateLanes.Add(new GantryTool.Detect.GantryLane { Offset = 2.5f + i * 3.75f, Width = 3.75f, TravelSign = 1 });
            }

            var natural = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 2, FitLast = 2, Design = GantryTool.Guide.Json.Write(plate) };
            GantryTool.Guide.GuidePlacement before = GantryTool.Guide.GuideFit.Resolve(natural, plateLanes, 2.4f);
            plate[GantryTool.Guide.GuideFit.HeightKey] = 3.0;
            var tall = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 2, FitLast = 2, Design = GantryTool.Guide.Json.Write(plate) };
            GantryTool.Guide.GuidePlacement after = GantryTool.Guide.GuideFit.Resolve(tall, plateLanes, 2.4f);
            Check(before.Design.Contains("\"height\"") && after.Scale > before.Scale * 1.2f && Math.Abs(after.Along - 6.25f) < 0.01f,
                "a B.C. sign keeps its shape when made taller: " + before.Scale + " -> " + after.Scale + ", along " + after.Along);

            // A strip on a sign over lanes, with arrows: the arrows stay over their lanes.
            Dictionary<string, object> laned = GantryTool.Guide.GuideAssets.Template("us", "pull-through");
            laned["sideBand"] = new Dictionary<string, object> { { "items", new List<object> { new Dictionary<string, object> { { "type", "symbol" }, { "name", "hov-diamond" }, { "height", 40.0 } } } } };
            var lanes = new List<GantryTool.Detect.GantryLane>();
            for (int i = 0; i < 3; i++)
            {
                lanes.Add(new GantryTool.Detect.GantryLane { Offset = 2.5f + i * 3.75f, Width = 3.75f, TravelSign = 1 });
            }

            var head = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 1, FitLast = 3, LaneArrows = true, Design = GantryTool.Guide.Json.Write(laned) };
            string placed = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { head }, lanes)[1].Design;
            Check(GantryTool.Guide.GuideRenderer.Render((Dictionary<string, object>)GantryTool.Guide.Json.Parse(placed), 2048, 3f).Pixels.Length > 0, "with lane arrows too");
        }

        private static void CheckLetters(string theme, List<object> items, string sign)
        {
            if (items == null)
            {
                return;
            }

            foreach (object o in items)
            {
                var item = (Dictionary<string, object>)o;
                string words = GantryTool.Guide.Json.Str(item, "text");
                if (words != null)
                {
                    Dictionary<string, object> def = GantryTool.Guide.GuideAssets.Theme(theme);
                    string family = GantryTool.Guide.Json.Str(item, "font") ?? GantryTool.Guide.Json.Str(GantryTool.Guide.Json.Obj(def, "defaults"), "font", "RG2014EM");
                    GantryTool.Guide.GlyphFont font = GantryTool.Guide.GuideAssets.Font(theme, family);
                    foreach (char c in words)
                    {
                        Check(font != null && font.Has(c), sign + ": the letter '" + c + "' in " + family);
                    }
                }

                CheckLetters(theme, GantryTool.Guide.Json.Arr(item, "items"), sign);
            }
        }

        private static void UndoGroups()
        {
            float now = 100f;
            UndoStack.Clock = () => now;
            UndoStack.Clear();
            Action<Gantry> cleaner = GantryManager.MeshCleaner;
            GantryManager.MeshCleaner = x => { };
            GantryManager.ReplaceAll(new List<Gantry>());
            try
            {
                Gantry a = GantryManager.Add(new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), 8f, 1f);
                Gantry b = GantryManager.Add(new Vector3(0f, 0f, 50f), new Vector3(10f, 0f, 50f), 8f, 1f);
                a.HeightAboveRoad = b.HeightAboveRoad = 1f;
                UndoStack.PushModified(a, "before", coalesce: false);
                a.HeightAboveRoad = 2f;
                UndoStack.BeginGroup();
                UndoStack.PushModified(a, "x", coalesce: false);
                a.HeightAboveRoad = 3f;
                UndoStack.PushModified(b, "x", coalesce: false);
                b.HeightAboveRoad = 3f;
                UndoStack.EndGroup();
                Check(UndoStack.Undo() != null && a.HeightAboveRoad == 2f && b.HeightAboveRoad == 1f, "one undo takes them all back");
                Check(UndoStack.Count == 1, "and nothing else");
                Check(UndoStack.Redo() != null && a.HeightAboveRoad == 3f && b.HeightAboveRoad == 3f, "one redo puts them all back");
                Check(UndoStack.Count == 3 && UndoStack.RedoCount == 0, "as they were");
            }
            finally
            {
                UndoStack.Clear();
                GantryManager.ReplaceAll(new List<Gantry>());
                UndoStack.Clock = () => UnityEngine.Time.realtimeSinceStartup;
                GantryManager.MeshCleaner = cleaner;
            }
        }

        private static List<GantryTool.Guide.RoadFacts> Road(string name, string second = null)
        {
            var roads = new List<GantryTool.Guide.RoadFacts> { new GantryTool.Guide.RoadFacts { Name = name, Heading = new Vector2(1f, 0f) } };
            if (second != null)
            {
                roads.Add(new GantryTool.Guide.RoadFacts { Name = second });
            }

            return roads;
        }

        private static void GuideLiveRoads()
        {
            Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("ca", "combined-bc");
            int missing;
            GantryTool.Guide.GuideAutoFill.FillSections(doc, Road("Coco Highway"), Road("Oak Street", "Elm Avenue"), out missing);

            // Renamed: it follows, on the right sides.
            GantryTool.Guide.GuideAutoFill.Refresh(doc, w => w == "exit" ? Road("Pine Road", "Elm Avenue") : Road("Marine Drive"));
            string json = GantryTool.Guide.Json.Write(doc);
            Check(json.Contains("Marine Drive") && json.Contains("Pine Road") && !json.Contains("Coco Highway") && !json.Contains("Oak Street"), "it follows: " + json);

            // Unchanged: no change.
            GantryTool.Guide.GuideAutoFill.Refresh(doc, w => w == "exit" ? Road("Pine Road", "Elm Avenue") : Road("Marine Drive"));
            Check(GantryTool.Guide.Json.Write(doc) == json, "no change, no change");

            // Never filled in from the road: its sample or typed words are left alone.
            Dictionary<string, object> unfilled = GantryTool.Guide.GuideAssets.Template("ca", "exit-two-bc");
            string asItWas = GantryTool.Guide.Json.Write(unfilled);
            GantryTool.Guide.GuideAutoFill.Refresh(unfilled, w => Road("Pine Road"));
            Check(GantryTool.Guide.Json.Write(unfilled) == asItWas, "a sign that was never filled in isn't touched");

            // Nothing found or unwritable: leaves it.
            GantryTool.Guide.GuideAutoFill.Refresh(doc, w => null);
            GantryTool.Guide.GuideAutoFill.Refresh(doc, w => Road("\u041c\u0438\u0440\u0430"));
            Check(GantryTool.Guide.Json.Write(doc) == json, "nothing it can write leaves it alone");

            // Words the player changed stay, until they ask for the road again.
            Dictionary<string, object> mine = FindAuto(doc, "name");
            mine["text"] = "My Own Words";
            mine[GantryTool.Guide.GuideAutoFill.EditedKey] = true;
            GantryTool.Guide.GuideAutoFill.Refresh(doc, w => Road("Renamed Again"));
            json = GantryTool.Guide.Json.Write(doc);
            Check(json.Contains("My Own Words") && json.Contains("Renamed Again"), "the player's words stay: " + json);
            GantryTool.Guide.GuideAutoFill.ForgetEdits(doc);
            GantryTool.Guide.GuideAutoFill.Refresh(doc, w => Road("Renamed Again"));
            Check(!GantryTool.Guide.Json.Write(doc).Contains("My Own Words"), "and follow again when asked");

            // One-road signs too, and a sign that follows nothing is untouched.
            Dictionary<string, object> one = GantryTool.Guide.GuideAssets.Template("ca", "exit-two-bc");
            GantryTool.Guide.GuideAutoFill.Fill(one, Road("Oak Street", "Elm Avenue"));
            GantryTool.Guide.GuideAutoFill.Refresh(one, w => Road("Pine Road", "Elm Avenue"));
            Check(GantryTool.Guide.Json.Write(one).Contains("Pine Road"), "one road");
            Dictionary<string, object> plain = GantryTool.Guide.GuideAssets.Template("us", "blank-green");
            string before = GantryTool.Guide.Json.Write(plain);
            GantryTool.Guide.GuideAutoFill.Refresh(plain, w => Road("Pine Road"));
            Check(GantryTool.Guide.Json.Write(plain) == before, "no road, no change");
        }

        private static Dictionary<string, object> FindAuto(Dictionary<string, object> parent, string what)
        {
            foreach (object o in GantryTool.Guide.Json.Arr(parent, "items"))
            {
                var item = (Dictionary<string, object>)o;
                if (GantryTool.Guide.Json.Str(item, "auto") == what)
                {
                    return item;
                }

                if (GantryTool.Guide.Json.Arr(item, "items") != null)
                {
                    Dictionary<string, object> inner = FindAuto(item, what);
                    if (inner != null)
                    {
                        return inner;
                    }
                }
            }

            return null;
        }

        private static void GuideBanner()
        {
            var lanes = new List<GantryTool.Detect.GantryLane>();
            for (int i = 0; i < 4; i++)
            {
                lanes.Add(new GantryTool.Detect.GantryLane { Offset = 2.5f + i * 3.75f, Width = 3.75f, TravelSign = 1 });
            }

            foreach (string theme in GantryTool.Guide.GuideAssets.Ids())
            {
                Dictionary<string, object> banner = GantryTool.Guide.GuideFit.NewBanner(theme);
                string design = GantryTool.Guide.Json.Write(banner);
                Check(GantryTool.Guide.GuideFit.IsBanner(design), "it's a banner");
                Check(GantryTool.Guide.GuideAutoFill.Fill(banner, Road("Coco Highway")) && GantryTool.Guide.Json.Write(banner).Contains("Coco Highway"), theme + " fills in");

                var strip = new GuideHead { Id = 1, Side = -1, Scale = 1f, FitFirst = 1, FitLast = 4, Design = GantryTool.Guide.Json.Write(banner) };
                var sign = new GuideHead { Id = 2, Side = -1, Scale = 1f, FitFirst = 1, FitLast = 2, Design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template(theme, GantryTool.Guide.GuideThemes.DefaultTemplate(theme))) };
                Dictionary<byte, GantryTool.Guide.GuidePlacement> alone = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { sign }, lanes);
                Dictionary<byte, GantryTool.Guide.GuidePlacement> both = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { strip, sign }, lanes);
                Check(both[1].WidthMetres > 12f, theme + ": across all the lanes: " + both[1].WidthMetres);
                Check(both[1].PanelMetres < 1.2f, theme + ": a strip: " + both[1].PanelMetres);
                Check(both[1].PanelMetres > GantryTool.Guide.GuideFit.LowestHeight(banner), theme + ": its height is on the slider: " + both[1].PanelMetres);
                banner[GantryTool.Guide.GuideFit.HeightKey] = (double)GantryTool.Guide.GuideFit.LowestHeight(banner);
                strip.Design = GantryTool.Guide.Json.Write(banner);
                float lowest = GantryTool.Guide.GuideFit.Arrange(new List<GuideHead> { strip }, lanes)[1].PanelMetres;
                Check(Math.Abs(lowest - GantryTool.Guide.GuideFit.LowestHeight(banner)) < 0.05f, theme + ": and goes down as far as the slider does: " + lowest);
                Check(Math.Abs(both[2].PanelMetres - alone[2].PanelMetres) < 0.01f, theme + ": the other signs stay the same size");
            }

            Check(!GantryTool.Guide.GuideFit.IsBanner(GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template("us", "pull-through"))), "other signs aren't");

            // One strip on each side of a two-way road; only one over a one-way road.
            var signs = new List<GuideHead>();
            string name = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideFit.NewBanner("us"));
            Check(GantryTool.Guide.GuideFit.BannerSide(lanes, signs, 1) == -1, "one-way: the side with lanes");
            signs.Add(new GuideHead { Id = 1, Side = -1, Design = name });
            Check(GantryTool.Guide.GuideFit.BannerSide(lanes, signs, -1) == 0, "one-way: just the one");
            lanes.Add(new GantryTool.Detect.GantryLane { Offset = 20f, Width = 3.75f, TravelSign = -1 });
            Check(GantryTool.Guide.GuideFit.BannerSide(lanes, signs, -1) == 1, "two-way: then the other side");
            signs.Add(new GuideHead { Id = 2, Side = 1, Design = name });
            Check(GantryTool.Guide.GuideFit.BannerSide(lanes, signs, -1) == 0, "two-way: then no more");

            // Compressed pictures are stretched to power-of-two sizes; strips aren't compressed.
            Check(!GantryTool.Render.GuideCache.CanCompress(2048, 108) && !GantryTool.Render.GuideCache.CanCompress(1198, 129) && GantryTool.Render.GuideCache.CanCompress(1198, 405), "strips stay uncompressed");
            var px = new[] { new Color32(0, 0, 0, 255), new Color32(200, 0, 0, 255), new Color32(0, 0, 0, 255), new Color32(200, 0, 0, 255), new Color32(0, 0, 0, 255), new Color32(200, 0, 0, 255) };
            Color32[] big = GantryTool.Render.GuideCache.Stretch(px, 2, 3, 4, 4);
            Check(big.Length == 16 && big[0].r == 0 && big[3].r == 200 && big[12].r == 0 && big[15].r == 200 && big[1].r == 50 && big[2].r == 150, "stretched evenly, corner to corner");
        }

        private static void GuideAdvance()
        {
            Check(GantryTool.Guide.GuideFit.DistanceWords("us", 800f) == "1/2 MILE", GantryTool.Guide.GuideFit.DistanceWords("us", 800f));
            Check(GantryTool.Guide.GuideFit.DistanceWords("us", 1700f) == "1 MILE", GantryTool.Guide.GuideFit.DistanceWords("us", 1700f));
            Check(GantryTool.Guide.GuideFit.DistanceWords("us", 3300f) == "2 MILES", GantryTool.Guide.GuideFit.DistanceWords("us", 3300f));
            Check(GantryTool.Guide.GuideFit.DistanceWords("uk", 800f) == "1/2 m", GantryTool.Guide.GuideFit.DistanceWords("uk", 800f));
            Check(GantryTool.Guide.GuideFit.DistanceWords("ca", 480f) == "500 m", GantryTool.Guide.GuideFit.DistanceWords("ca", 480f));
            Check(GantryTool.Guide.GuideFit.DistanceWords("de", 1500f) == "1.5 km", GantryTool.Guide.GuideFit.DistanceWords("de", 1500f));
            Check(GantryTool.Guide.GuideFit.DistanceWords("nl", 12000f) == "12 km", GantryTool.Guide.GuideFit.DistanceWords("nl", 12000f));

            Dictionary<string, object> sign = GantryTool.Guide.GuideAssets.Template("ca", "exit-two-bc");
            string before = GantryTool.Guide.Json.Write(sign);
            Dictionary<string, object> copy = GantryTool.Guide.GuideFit.AdvanceCopy(sign, 1500f);
            Check(GantryTool.Guide.Json.Write(sign) == before, "the sign itself is untouched");
            List<object> items = GantryTool.Guide.Json.Arr(copy, "items");
            int line = items.FindIndex(o => GantryTool.Guide.Json.Str((Dictionary<string, object>)o, "text") == "1.5 km");
            Check(line >= 0 && GantryTool.Guide.GuideFit.IsArrows((Dictionary<string, object>)items[line + 1]), "the distance goes above the arrows");
            Check(GantryTool.Guide.GuideRenderer.Render(copy, 1024, 2f).Pixels.Length > 0, "and it draws");
        }

        private static void GuideDuplicateAndColours()
        {
            Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("ca", "exit-two-bc");
            int before = GantryTool.Guide.Json.Arr(doc, "items").Count;
            Dictionary<string, object> copy = GantryTool.Guide.GuideFit.Duplicate(doc, "1");
            List<object> items = GantryTool.Guide.Json.Arr(doc, "items");
            Check(copy != null && items.Count == before + 1 && items[2] == copy, "the copy comes right after it");
            Check(GantryTool.Guide.Json.Str(copy, "text") == GantryTool.Guide.Json.Str((Dictionary<string, object>)items[1], "text"), "and says the same");
            Check(!GantryTool.Guide.Json.Has(copy, "auto") && GantryTool.Guide.Json.Has((Dictionary<string, object>)items[1], "auto"), "and doesn't follow the road");
            Check(GantryTool.Guide.GuideFit.Duplicate(doc, "99") == null && GantryTool.Guide.GuideFit.Duplicate(doc, "") == null, "nothing there, no copy");
            Dictionary<string, object> nested = GantryTool.Guide.GuideFit.Duplicate(doc, "3/0");
            Check(nested != null && GantryTool.Guide.Json.Arr((Dictionary<string, object>)items[3], "items")[1] == nested, "inside a row too");

            Check(GantryTool.Guide.GuideRenderer.IsColour("#ffb000") && GantryTool.Guide.GuideRenderer.IsColour("#fff"), "real colours");
            foreach (string bad in new[] { "", null, "ffb000", "#ffb00", "#gggggg", "#ffb0000" })
            {
                Check(!GantryTool.Guide.GuideRenderer.IsColour(bad), "not a colour: " + bad);
            }

            var coloured = new Dictionary<string, object>
            {
                { "theme", "us" },
                { "background", "#c8102e" },
                { "foreground", "#ffb000" },
                { "items", new List<object> { new Dictionary<string, object> { { "type", "text" }, { "text", "Hello" }, { "color", "#1a5ca8" } } } }
            };
            GantryTool.Guide.GuideSign sign = GantryTool.Guide.GuideRenderer.Render(coloured, 1024, 2f);
            Check(Array.Exists(sign.Pixels, p => p.r == 0xc8 && p.g == 0x10 && p.b == 0x2e), "the sign's colour");
            Check(Array.Exists(sign.Pixels, p => p.r == 0xff && p.g == 0xb0 && p.b == 0x00), "the border's colour");
            Check(Array.Exists(sign.Pixels, p => p.r == 0x1a && p.g == 0x5c && p.b == 0xa8), "the text's own colour");
        }

        private static void GuideLineUp()
        {
            Func<string, Dictionary<string, object>> make = place =>
            {
                var line = new Dictionary<string, object> { { "type", "text" }, { "text", "Hi" } };
                if (place != null)
                {
                    line["place"] = place;
                }

                return new Dictionary<string, object>
                {
                    { "theme", "us" },
                    { "items", new List<object> { line, new Dictionary<string, object> { { "type", "text" }, { "text", "A much longer line" } } } }
                };
            };
            Func<string, float> x = place => GantryTool.Guide.GuideRenderer.Render(make(place), 1024, 2f).Parts.Find(p => p.Type == "text").X;
            Check(x("start") < x("center") && x("center") < x("end"), "left, centre, right: " + x("start") + " " + x("center") + " " + x("end"));

            Dictionary<string, object> doc = make(null);
            string place2;
            Check(GantryTool.Guide.GuideFit.LineOf(doc, "0", out place2) == GantryTool.Guide.Json.Arr(doc, "items")[0] && place2 == "start", "a line of the sign: " + place2);
            GantryTool.Guide.Json.Arr(doc, "items")[0].GetType();
            doc["align"] = "center";
            GantryTool.Guide.GuideFit.LineOf(doc, "0", out place2);
            Check(place2 == "center", "it starts where the sign puts its lines");

            // In a row: the whole row moves. On a tab or band, or a row spread across the sign: no.
            var nested = new Dictionary<string, object>
            {
                { "theme", "us" },
                { "items", new List<object>
                    {
                        new Dictionary<string, object> { { "type", "row" }, { "items", new List<object> { new Dictionary<string, object> { { "type", "text" }, { "text", "A" } } } } },
                        new Dictionary<string, object> { { "type", "tab" }, { "items", new List<object> { new Dictionary<string, object> { { "type", "text" }, { "text", "B" } } } } },
                        new Dictionary<string, object> { { "type", "panel" }, { "items", new List<object> { new Dictionary<string, object> { { "type", "text" }, { "text", "C" } } } } },
                        new Dictionary<string, object> { { "type", "row" }, { "justify", "even" }, { "items", new List<object> { new Dictionary<string, object> { { "type", "text" }, { "text", "D" } } } } }
                    }
                }
            };
            Check(GantryTool.Guide.GuideFit.LineOf(nested, "0/0", out place2) == GantryTool.Guide.Json.Arr(nested, "items")[0], "the row it's in");
            Check(GantryTool.Guide.GuideFit.LineOf(nested, "1/0", out place2) == null, "not on a tab");
            Check(GantryTool.Guide.GuideFit.LineOf(nested, "2/0", out place2) == null, "not on a band");
            Check(GantryTool.Guide.GuideFit.LineOf(nested, "3/0", out place2) == null, "not in a spread row");
            Check(GantryTool.Guide.GuideFit.LineOf(nested, "9", out place2) == null, "not somewhere that isn't there");
        }

        private static void GuideTabSides()
        {
            Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("us", "guide-exit-tab");
            Dictionary<string, object> tab = GantryTool.Guide.GuideFit.TabOf(doc, "0/0");
            Check(tab != null && GantryTool.Guide.GuideFit.TabOf(doc, "1/0") == null, "a part knows if it's on a tab");
            GantryTool.Guide.GuideSign right = GantryTool.Guide.GuideRenderer.Render(doc, 512, 4f);
            Check(right.Tabs.Count == 1 && right.Tabs[0].X > 1f && right.SquareRight, "on the right to start with");

            GantryTool.Guide.GuideFit.SetLeftPlate(tab, true);
            doc = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.Json.Write(doc));
            tab = GantryTool.Guide.GuideFit.TabOf(doc, "0");
            GantryTool.Guide.GuideSign left = GantryTool.Guide.GuideRenderer.Render(doc, 512, 4f);
            Check(GantryTool.Guide.GuideFit.HasLeftPlate(tab) && left.Tabs[0].X == 0f && left.SquareLeft && !left.SquareRight, "a LEFT plate moves the tab left, and is saved");
            Check(left.Tabs[0].Width > right.Tabs[0].Width + 10f, "the tab makes room for it");
            Check(Array.FindAll(left.Pixels, p => p.r == 255 && p.g == 204 && p.b == 0).Length > 100, "and it's yellow");

            GantryTool.Guide.GuideFit.SetLeftPlate(tab, false);
            Check(!GantryTool.Guide.GuideFit.HasLeftPlate(tab) && GantryTool.Guide.Json.Arr(tab, "items").Count == 1, "taken off again");

            // Right across the sign, as in Washington State.
            GantryTool.Guide.GuideFit.SetFullTab(tab, true);
            doc = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.Json.Write(doc));
            tab = GantryTool.Guide.GuideFit.TabOf(doc, "0");
            var textX = new List<float>();
            foreach (string at in new[] { "left", "center", "right" })
            {
                tab["align"] = at;
                GantryTool.Guide.GuideSign full = GantryTool.Guide.GuideRenderer.Render(doc, 512, 4f);
                Check(full.Tabs.Count == 1 && full.Tabs[0].X == 0f && Math.Abs(full.Tabs[0].Width - full.Width) < 0.01f && full.SquareLeft && full.SquareRight, "full width, text " + at);
                Check(Math.Abs(full.Width - right.Width) < 0.01f && Math.Abs(full.Height - right.Height) < 0.01f, "and the sign stays the same size");
                float x = -1f;
                foreach (GantryTool.Guide.GuidePart p in full.Parts)
                {
                    x = p.Path == "0/0" ? p.X : x;
                }

                textX.Add(x);
                // Down the left edge the outline never breaks: the tab's line runs into the sign's.
                float ppu = full.PixelWidth / full.Width;
                int column = (int)(3f * ppu);
                int gaps = 0;
                for (int y = full.PixelHeight / 6; y < full.PixelHeight * 5 / 6; y++)
                {
                    gaps += full.Pixels[y * full.PixelWidth + column].r < 128 ? 1 : 0;
                }

                Check(gaps == 0, "one outline round the whole sign (" + gaps + " gaps)");
            }

            Check(textX[0] >= 0f && textX[0] < textX[1] - 5f && textX[1] < textX[2] - 5f, "its text goes left, centre and right");
            GantryTool.Guide.GuideFit.SetFullTab(tab, false);
            GantryTool.Guide.GuideSign back = GantryTool.Guide.GuideRenderer.Render(doc, 512, 4f);
            Check(back.Tabs[0].Width < back.Width && back.Tabs[0].X > 1f, "and back to a tab on the right");

            GantryTool.Guide.GuideSign wa = GantryTool.Guide.GuideRenderer.Render(GantryTool.Guide.GuideAssets.Template("us", "exit-washington"), 512, 4f);
            Check(Math.Abs(wa.Tabs[0].Width - wa.Width) < 0.01f, "the ready-made one has it too");

            // Washington's route marker: its own shape, and a number that fits however long it is.
            Check(GantryTool.Guide.GuideAssets.Image("us", "wa_route") != null, "the Washington route marker is there");
            foreach (string number in new[] { "", "5", "20", "512", "5120" })
            {
                var item = new Dictionary<string, object> { { "type", "shield" }, { "network", "WA" }, { "number", number }, { "height", 36.0 } };
                var sign = new Dictionary<string, object> { { "theme", "us" }, { "scheme", "green" }, { "items", new List<object> { item } } };
                GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(sign, 512, 4f);
                GantryTool.Guide.GuidePart part = s.Parts.Find(p => p.Type == "shield");
                Check(Math.Abs(part.W - 36f * 0.921f) < 0.1f && Math.Abs(part.H - 36f) < 0.1f, "marker keeps its shape with number " + number);
                float ppu = s.PixelWidth / s.Width;
                int dark = 0, outside = 0;
                for (int y = 0; y < s.PixelHeight; y++)
                {
                    for (int x = 0; x < s.PixelWidth; x++)
                    {
                        Color32 p = s.Pixels[y * s.PixelWidth + x];
                        if (p.a > 200 && p.r < 40 && p.g < 40 && p.b < 40)
                        {
                            dark++;
                            outside += x < (part.X + 1f) * ppu || x > (part.X + part.W - 1f) * ppu || y < part.Y * ppu || y > (part.Y + part.H) * ppu ? 1 : 0;
                        }
                    }
                }

                Check((dark > 100) == (number.Length > 0) && outside == 0, "its number is inside it: " + number);
            }
        }

        private static void GuideAsianLetters()
        {
            Func<string, string, int> white = (country, words) =>
            {
                Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template(country, country == "us" ? "blank-green" : "blank-blue");
                GantryTool.Guide.Json.Arr(doc, "items").Add(new Dictionary<string, object> { { "type", "text" }, { "text", words }, { "height", 30.0 } });
                GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(doc, 512, 4f);
                return Array.FindAll(s.Pixels, p => p.r > 250 && p.g > 250 && p.b > 250).Length;
            };
            foreach (string country in new[] { "us", "uk", "de" })
            {
                Check(white(country, "\uc11c\uc6b8") != white(country, "??"), country + " sign draws Hangul instead of question marks");
            }

            GantryTool.Guide.GlyphFont own = GantryTool.Guide.GuideAssets.Font("us", "RG2014E");
            Check(GantryTool.Guide.GuideAssets.FontFor('A', own) == own && GantryTool.Guide.GuideAssets.FontFor('\u0142', own) == own, "other letters stay in the sign's own font");
            Check(GantryTool.Guide.GuideAssets.FontFor('\uc11c', own) != own, "Hangul comes from the Korean one");
            foreach (char c in "\u5929\u6d25\u5733\u6771\u3068\u30ab\u99c5")
            {
                Check(GantryTool.Guide.GuideAssets.FontFor(c, own).Has(c), "Chinese and Japanese letters too: " + c);
            }

            // The packed fonts come out whole: the last letter in each still has its picture.
            foreach (string[] f in new[] { new[] { "ko", "NotoSansKR", "\ud799" }, new[] { "zh", "NotoSansSC", "\u9f44" }, new[] { "zh", "NotoSansJP", "\u9d8f" } })
            {
                GantryTool.Guide.GlyphFont font = GantryTool.Guide.GuideAssets.Font(f[0], f[1]);
                Check(font != null && font.Has('A') && Array.Exists(font.Get(f[2][0]).Coverage, b => b > 200), f[1] + " unpacks");
            }
        }

        private static void GuideHazards()
        {
            foreach (string name in new[] { "warning", "hazard-queue", "hazard-accident", "hazard-roadworks", "hazard-slippery", "hazard-fog" })
            {
                Check(GantryTool.Guide.GuideAssets.Image("uk", name) != null, name + " is there");
            }
        }

        private static void Shortcuts()
        {
            Check(GantryTool.Tool.HotkeyListener.Choices[0] == "Ctrl+Shift+G", "the usual shortcut stays the default");
            Check(GantryTool.Tool.HotkeyListener.Matches("Ctrl+Shift+G", 'G', true, true, false), "it matches");
            Check(!GantryTool.Tool.HotkeyListener.Matches("Ctrl+Shift+G", 'G', true, true, true) && !GantryTool.Tool.HotkeyListener.Matches("Ctrl+Shift+G", 'Y', true, true, false), "not with another key held, or another letter");
            Check(!GantryTool.Tool.HotkeyListener.Matches("None", 'G', false, false, false), "None never matches");
        }

        private static void GuideOverlays()
        {
            // A half-transparent red square stands in for the player's PNG.
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = new Color32(255, 0, 0, (byte)(i < 8 ? 255 : 0));   // top half solid, bottom half clear
            }

            GantryTool.Guide.GuidePictures.Decoder = b => new GantryTool.Guide.GuideImage { Width = 4, Height = 4, Pixels = px };
            GantryTool.Guide.GuidePictures.Clear();
            string id = GantryTool.Guide.GuidePictures.Add(new byte[] { 9, 8, 7 });

            Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("us", "pull-through");
            GantryTool.Guide.GuideSign plain = GantryTool.Guide.GuideRenderer.Render(doc, 512, 4f);
            Dictionary<string, object> overlay = GantryTool.Guide.GuidePictures.AddOverlay(doc, id);
            Check(overlay != null, "a picture goes on top");
            doc = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.Json.Write(doc));
            GantryTool.Guide.GuideSign top = GantryTool.Guide.GuideRenderer.Render(doc, 512, 4f);
            Func<GantryTool.Guide.GuideSign, int> red = sgn => Array.FindAll(sgn.Pixels, p => p.r > 240 && p.g < 30 && p.b < 30).Length;
            Check(red(plain) == 0 && red(top) > 100, "drawn over the sign (" + red(top) + " red pixels)");

            // Its clear half lets the sign show through: the middle rows stay green, the ones above turn red.
            int w = top.PixelWidth, h = top.PixelHeight, cx = w / 2;
            Color32 above = top.Pixels[(int)(h * 0.45f) * w + cx], below = top.Pixels[(int)(h * 0.55f) * w + cx];
            Check(above.r > 200 && below.g > below.r, "transparent parts of a picture leave the sign showing (" + above + " / " + below + ")");

            ((Dictionary<string, object>)GantryTool.Guide.Json.Arr(doc, GantryTool.Guide.GuidePictures.OverlaysKey)[0])["opacity"] = 0.5;
            GantryTool.Guide.GuideSign faint = GantryTool.Guide.GuideRenderer.Render(doc, 512, 4f);
            Color32 half = faint.Pixels[(int)(h * 0.45f) * w + cx];
            Check(half.r > 60 && half.r < 220 && half.g > 30, "half opacity mixes with the sign (" + half + ")");

            var ids = new HashSet<string>();
            GantryTool.Guide.GuidePictures.IdsIn(GantryTool.Guide.Json.Write(doc), ids);
            Check(ids.Contains(id), "the picture is kept with the city");
            for (int i = 0; i < 3; i++)
            {
                GantryTool.Guide.GuidePictures.AddOverlay(doc, id);
            }

            Check(GantryTool.Guide.GuidePictures.AddOverlay(doc, id) == null, "at most " + GantryTool.Guide.GuidePictures.MaxOverlays);
            GantryTool.Guide.GuidePictures.Decoder = null;
            GantryTool.Guide.GuidePictures.Clear();
        }

        private static void GuideImportedPictures()
        {
            // Stands in for the game's PNG reading: two wide, solid red pixels from any bytes.
            GantryTool.Guide.GuidePictures.Decoder = b => new GantryTool.Guide.GuideImage
            {
                Width = 2, Height = 1, Pixels = new[] { new Color32(255, 0, 0, 255), new Color32(255, 0, 0, 255) }
            };
            GantryTool.Guide.GuidePictures.Clear();
            byte[] png = { 1, 2, 3, 4, 5 };
            string id = GantryTool.Guide.GuidePictures.Add(png);
            Check(id != null && id == GantryTool.Guide.GuidePictures.Add((byte[])png.Clone()), "the same picture is kept once");
            Check(GantryTool.Guide.GuidePictures.Add(new byte[GantryTool.Guide.GuidePictures.MaxBytes + 1]) == null, "too big is refused");

            // On a sign: it keeps the picture's shape, and draws.
            Func<Dictionary<string, object>> sign = () =>
            {
                Dictionary<string, object> part = GantryTool.Guide.GuidePictures.NewPart(id);
                return new Dictionary<string, object>
                {
                    { "theme", "us" },
                    { "items", new List<object> { part } }
                };
            };
            GantryTool.Guide.GuideSign drawn = GantryTool.Guide.GuideRenderer.Render(sign(), 1024, 3f);
            GantryTool.Guide.GuidePart shown = drawn.Parts.Find(p => p.Type == "symbol");
            Check(Math.Abs(shown.W / shown.H - 2f) < 0.01f, "keeps its shape: " + shown.W + " x " + shown.H);
            Check(Array.Exists(drawn.Pixels, p => p.r == 255 && p.g == 0 && p.b == 0), "the picture is drawn");

            // A big one doesn't push the margins out with it.
            Dictionary<string, object> small = sign(), big = sign();
            ((Dictionary<string, object>)GantryTool.Guide.Json.Arr(big, "items")[0])["height"] = 300.0;
            float smallGap = GantryTool.Guide.GuideRenderer.Render(small, 2048, 3f, true).Height - 48f;
            float bigGap = GantryTool.Guide.GuideRenderer.Render(big, 2048, 3f, true).Height - 300f;
            Check(Math.Abs(smallGap - bigGap) < 0.01f, "margins stay put: " + smallGap + " and " + bigGap);

            // Only pictures in use are saved, and they come back under the same name.
            string spare = GantryTool.Guide.GuidePictures.Add(new byte[] { 9, 9 });
            var gantry = new Gantry();
            gantry.GuideSigns.Add(new GuideHead { Id = 1, Scale = 1f, Design = GantryTool.Guide.Json.Write(sign()) });
            HashSet<string> used = GantryTool.Guide.GuidePictures.UsedIds(new List<Gantry> { gantry }, new object());
            Check(used.Count == 1 && used.Contains(id) && !used.Contains(spare), "only the picture in use counts");
            byte[] saved = GantryTool.Guide.GuidePictures.Write(used);
            GantryTool.Guide.GuidePictures.Clear();
            string error;
            // Loading must not read pictures: that uses a Unity texture, which crashes the game on the thread a city loads on.
            int decoded = 0;
            Func<byte[], GantryTool.Guide.GuideImage> decoder = GantryTool.Guide.GuidePictures.Decoder;
            GantryTool.Guide.GuidePictures.Decoder = b =>
            {
                decoded++;
                return decoder(b);
            };
            Check(GantryTool.Guide.GuidePictures.Read(saved, out error) == 1 && error == null, "reads back: " + error);
            Check(decoded == 0, "loading a city doesn't touch a texture: " + decoded);
            Check(GantryTool.Guide.GuidePictures.Image(id) == null, "so it has no pixels yet");
            GantryTool.Guide.GuidePictures.DecodePending();
            Check(decoded == 1 && GantryTool.Guide.GuidePictures.Image(id) != null, "until the first thing that draws asks");
            GantryTool.Guide.GuidePictures.DecodePending();
            Check(decoded == 1, "and only once");
            GantryTool.Guide.GuidePictures.Decoder = decoder;
            Check(GantryTool.Guide.GuidePictures.Image(id) != null && GantryTool.Guide.GuidePictures.Bytes(spare) == null, "the same picture, and not the spare");

            // A sign whose picture is gone still draws, leaving the space.
            GantryTool.Guide.GuidePictures.Clear();
            GantryTool.Guide.GuideSign without = GantryTool.Guide.GuideRenderer.Render(new Dictionary<string, object>
            {
                { "theme", "us" },
                { "items", new List<object> { new Dictionary<string, object> { { "type", "symbol" }, { "height", 48.0 }, { "picture", "gone" }, { "aspect", 2.0 } } } }
            }, 1024, 3f);
            Check(without.Pixels.Length > 0 && without.Parts.Find(p => p.Type == "symbol").W > 90f, "no picture still draws, with its space");

            // Damaged or missing data never throws, and keeps what it could read.
            Check(GantryTool.Guide.GuidePictures.Read(null, out error) == 0 && error == null, "old saves have no pictures");
            Check(GantryTool.Guide.GuidePictures.Read(new byte[] { 99, 1, 2 }, out error) == 0 && error != null, "unknown version");
            var cut = new byte[saved.Length - 2];
            Array.Copy(saved, cut, cut.Length);
            Check(GantryTool.Guide.GuidePictures.Read(cut, out error) == 0 && error != null, "cut short");
            var rnd = new System.Random(7);
            for (int i = 0; i < 200; i++)
            {
                var junk = new byte[rnd.Next(64)];
                rnd.NextBytes(junk);
                if (junk.Length > 0)
                {
                    junk[0] = 1;
                }

                GantryTool.Guide.GuidePictures.Read(junk, out error);
            }

            // A saved sign carries its picture in its one file, and its design stays clean.
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "GantryToolPictures" + Guid.NewGuid().ToString("N"));
            try
            {
                GantryTool.Guide.GuidePictures.Clear();
                GantryTool.Guide.GuidePictures.Add(png);
                Check(GantryTool.Guide.MySigns.Save(folder, "With picture", sign()), "saves");
                GantryTool.Guide.GuidePictures.Clear();
                List<GantryTool.Guide.MySign> mine = GantryTool.Guide.MySigns.List(folder);
                Check(mine.Count == 1 && GantryTool.Guide.GuidePictures.Image(id) != null, "the picture comes back with it");
                Check(!GantryTool.Guide.Json.Has(mine[0].Design, "pictures"), "the design only names it");
            }
            finally
            {
                if (System.IO.Directory.Exists(folder))
                {
                    System.IO.Directory.Delete(folder, true);
                }

                GantryTool.Guide.GuidePictures.Clear();
                GantryTool.Guide.GuidePictures.Decoder = null;
            }
        }

        private static void GuideDropAbovePicture()
        {
            Func<Dictionary<string, object>> start = () =>
            {
                Dictionary<string, object> d = GantryTool.Guide.GuideAssets.Template("uk", "roundabout");
                d["height"] = 135.0;
                return d;
            };
            Dictionary<string, object> first = start();
            GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(first, 2048, 3f);
            GantryTool.Guide.GuidePart picture = s.Parts.Find(p => p.Type == "symbol");

            // Anywhere over the picture's width, above its top: straight back on top of it.
            for (float x = picture.X; x <= picture.X + picture.W; x += picture.W / 8f)
            {
                Dictionary<string, object> doc = start();
                Dictionary<string, object> york = PartWithText(GantryTool.Guide.Json.Arr(doc, "items"), "York");
                GantryTool.Guide.GuideDrop drop;
                Check(GantryTool.Guide.GuideDrag.Find(doc, s.Parts, york, x, picture.Y - 2f, out drop) && drop.Path == picture.Path && drop.Side == GantryTool.Guide.DropSide.Above, "above the picture at " + x + ": " + drop.Path + " " + drop.Side);
            }

            // Level with it, at its side: beside it, and it can come back from there.
            Dictionary<string, object> moved = start();
            Dictionary<string, object> text = PartWithText(GantryTool.Guide.Json.Arr(moved, "items"), "York");
            GantryTool.Guide.GuideDrop side;
            GantryTool.Guide.GuideDrag.Find(moved, s.Parts, text, picture.X + 2f, picture.Y + picture.H * 0.5f, out side);
            Check(side.Side == GantryTool.Guide.DropSide.Left && GantryTool.Guide.GuideDrag.Apply(moved, text, side), "beside the picture");
            GantryTool.Guide.GuideSign beside = GantryTool.Guide.GuideRenderer.Render(moved, 2048, 3f);
            GantryTool.Guide.GuidePart again = beside.Parts.Find(p => p.Type == "symbol");
            GantryTool.Guide.GuideDrop back;
            Check(GantryTool.Guide.GuideDrag.Find(moved, beside.Parts, text, again.X + again.W * 0.1f, again.Y - 2f, out back) && back.Side == GantryTool.Guide.DropSide.Above && GantryTool.Guide.GuideDrag.Apply(moved, text, back), "and back on top");
            string after = GantryTool.Guide.Json.Write(moved);
            string original = GantryTool.Guide.Json.Write(start());
            Check(after == original, "leaving the sign as it was: " + after);
        }

        private static void GuideSimpleSigns()
        {
            GantryTool.Guide.GuideSign blank = GantryTool.Guide.GuideRenderer.Render(GantryTool.Guide.GuideAssets.Template("us", "blank-green"));
            Check(blank.Width == 200f && blank.Height >= 130f && blank.Parts.Count == 0, "a blank sign has a size and nothing on it");

            Dictionary<string, object> ending = GantryTool.Guide.GuideAssets.Template("us", "lane-ending");
            GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(ending);
            Check(s.Height == s.Width && s.Parts.Count == 1 && s.Parts[0].Type == "symbol" && s.Parts[0].Path == "0", "the symbol can be clicked");
            int black = 0;
            foreach (Color32 c in s.Pixels)
            {
                black += c.a > 200 && c.r < 40 && c.g < 40 && c.b < 40 ? 1 : 0;
            }

            Check(black > s.PixelWidth, "and it draws (" + black + " dark pixels)");
            foreach (string name in new[] { "lane-ends-right", "lane-ends-left" })
            {
                Check(GantryTool.Guide.GuideAssets.Image("us", name) != null, name);
            }

            var missing = new Dictionary<string, object> { { "items", new List<object> { new Dictionary<string, object> { { "type", "symbol" }, { "name", "nope" } } } } };
            GantryTool.Guide.GuideRenderer.Render(missing, 256); // must not throw
        }

        private static void GuideExitSections()
        {
            Func<string, bool, Dictionary<string, object>> arrow = (dir, exit) =>
            {
                var a = new Dictionary<string, object> { { "type", "arrow" }, { "direction", dir } };
                if (exit)
                {
                    a[GantryTool.Guide.GuideFit.ExitOnlyKey] = true;
                }

                return a;
            };
            var row = new Dictionary<string, object>
            {
                { "type", "row" },
                { GantryTool.Guide.GuideFit.PerLaneKey, true },
                { "items", new List<object> { arrow("down", false), arrow("down", false), arrow("down", true) } }
            };
            var doc = new Dictionary<string, object> { { "theme", "us" }, { "items", new List<object> { row } } };
            var h = new GuideHead { Id = 1, Scale = 1f, Side = -1, Design = GantryTool.Guide.Json.Write(doc), FitFirst = 1, FitLast = 3, LaneArrows = true };
            GantryTool.Guide.GuidePlacement placed = GantryTool.Guide.GuideFit.Resolve(h, GuideLanes());
            var fitted = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(placed.Design);
            GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(fitted, 2048, 3f);
            var parts = new Dictionary<string, GantryTool.Guide.GuidePart>();
            foreach (GantryTool.Guide.GuidePart p in s.Parts)
            {
                parts[p.Path] = p;
            }

            // Yellow only in the third lane's share of the sign, along its bottom.
            float ppu = s.PixelWidth / s.Width;
            int y = Mathf.RoundToInt((s.Height - 12f) * ppu);   // in the band along the bottom
            int yellowFirst = -1, yellowLast = -1;
            for (int x = 0; x < s.PixelWidth; x++)
            {
                Color32 c = s.Pixels[y * s.PixelWidth + x];
                if (c.r > 230 && c.g > 170 && c.b < 60)
                {
                    yellowFirst = yellowFirst < 0 ? x : yellowFirst;
                    yellowLast = x;
                }
            }

            float laneUnits = 3f / (GantryTool.Guide.GuideFit.MetresPerUnit * placed.Scale);
            float centre = s.Width * 0.5f;
            Check(yellowFirst >= 0, "a yellow section is drawn");
            Check(Mathf.Abs(yellowFirst / ppu - (centre + laneUnits * 0.5f)) < 6f, "it starts at the lane's left edge (" + yellowFirst / ppu + " vs " + (centre + laneUnits * 0.5f) + ")");
            Check(yellowLast / ppu > centre + laneUnits, "and carries on across the lane");

            // Wording can change, and is carried through fitting.
            row[GantryTool.Guide.GuideFit.ExitTextKey] = "EXIT 12 ONLY";
            h.Design = GantryTool.Guide.Json.Write(doc);
            Check(GantryTool.Guide.GuideFit.Resolve(h, GuideLanes()).Design.Contains("EXIT 12 ONLY"), "its wording");
            h.FitFirst = 0;
            GantryTool.Guide.GuideRenderer.Render((Dictionary<string, object>)GantryTool.Guide.Json.Parse(h.Design)); // placed by hand: plain arrows

            // New lanes aren't exit only just because the last one was.
            GantryTool.Guide.GuideFit.PadLaneRow(doc, 5);
            List<object> arrows = GantryTool.Guide.Json.Arr(row, "items");
            Check(arrows.Count == 5 && !((Dictionary<string, object>)arrows[4]).ContainsKey(GantryTool.Guide.GuideFit.ExitOnlyKey), "padding doesn't copy it");

            // Bad data still draws.
            var bad = new Dictionary<string, object>
            {
                { "items", new List<object> { new Dictionary<string, object>
                {
                    { "type", "laneArrows" },
                    { "at", new List<object> { 0.0, 1.0 } },
                    { "edges", new List<object> { "x" } },
                    { "items", new List<object> { arrow("down", true), arrow("none", true) } }
                } } }
            };
            GantryTool.Guide.GuideRenderer.Render(bad, 256);
        }

        private static void GuideDividerAndPlate()
        {
            Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("us", "pull-through");
            Check(!GantryTool.Guide.GuideFit.HasDivider(doc), "no divider yet");
            Dictionary<string, object> text = GantryTool.Guide.GuideFit.SplitSign(doc);
            Check(GantryTool.Guide.GuideFit.HasDivider(doc) && text != null, "split");
            List<object> items = GantryTool.Guide.Json.Arr(doc, "items");
            Check(items.Count == 2 && GantryTool.Guide.GuideFit.IsArrows((Dictionary<string, object>)items[1]), "wording together, arrows still below");
            Check(GantryTool.Guide.GuideRenderer.Render(doc).Parts.Count >= 5, "draws both sides");

            Dictionary<string, object> plate = GantryTool.Guide.GuideFit.AddExitPlate(doc);
            var arrowRow = (Dictionary<string, object>)items[1];
            Check(GantryTool.Guide.Json.Arr(arrowRow, "items").Count == 3 && GantryTool.Guide.Json.Str((Dictionary<string, object>)GantryTool.Guide.Json.Arr(arrowRow, "items")[1], "type") == "chip", "plate goes between the arrows");
            Check(GantryTool.Guide.Json.Str(plate, "text") == "EXIT ONLY", "with its text");

            var empty = new Dictionary<string, object> { { "theme", "us" } };
            GantryTool.Guide.GuideFit.AddExitPlate(empty);
            Check(GantryTool.Guide.Json.Arr((Dictionary<string, object>)GantryTool.Guide.Json.Arr(empty, "items")[0], "items").Count == 3, "with no arrows it brings its own");
            GantryTool.Guide.GuideFit.SplitSign(new Dictionary<string, object>());
            GantryTool.Guide.GuideRenderer.Render(empty);
        }

        private static void GuideDragging()
        {
            Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("us", "guide-exit-only");
            GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(doc);
            Func<string, Dictionary<string, object>> at = path => GantryTool.Guide.GuideDrag.ItemAt(doc, path);
            var parts = new Dictionary<string, GantryTool.Guide.GuidePart>();
            foreach (GantryTool.Guide.GuidePart p in s.Parts)
            {
                parts[p.Path] = p;
            }

            // Items: 0 tab, 1 row(shield, SOUTH), 2 Saugus, 3 band.
            Check(GantryTool.Guide.GuideDrag.Movable(doc, "0/0", -1) == null, "a tab's text stays");
            Check(GantryTool.Guide.GuideDrag.Movable(doc, "3/0", -1) == null, "a band's parts stay");
            Check(GantryTool.Guide.GuideDrag.Movable(doc, "3", -1) == null, "the band itself moves with its buttons");
            Check(GantryTool.Guide.GuideDrag.Movable(doc, "1/0", 1) == null, "lane arrows stay");
            Dictionary<string, object> saugus = GantryTool.Guide.GuideDrag.Movable(doc, "2", -1);
            Check(saugus != null && GantryTool.Guide.Json.Str(saugus, "text") == "Saugus", "text moves");

            GantryTool.Guide.GuidePart south = parts["1/1"];
            GantryTool.Guide.GuideDrop drop;
            Check(GantryTool.Guide.GuideDrag.Find(doc, s.Parts, saugus, south.X + south.W * 0.95f, south.Y + south.H * 0.5f, out drop), "finds a place");
            Check(drop.Path == "1/1" && drop.Side == GantryTool.Guide.DropSide.Right, "the right end of a word: beside it (" + drop.Path + " " + drop.Side + ")");
            Check(GantryTool.Guide.GuideDrag.Find(doc, s.Parts, saugus, south.X + south.W * 0.5f, south.Y + 1f, out drop) && drop.Side == GantryTool.Guide.DropSide.Above, "the top of a word: above it");
            GantryTool.Guide.GuideDrag.Find(doc, s.Parts, saugus, parts["3"].X + parts["3"].W * 0.05f, parts["3"].Y + 1f, out drop);
            Check(drop.Side == GantryTool.Guide.DropSide.Above || drop.Side == GantryTool.Guide.DropSide.Below, "a band is only above or below");
            Check(drop.Path != "0" && drop.Path != "0/0", "never into the tab");

            // Beside a word in a row: it joins the row.
            GantryTool.Guide.GuideDrag.Find(doc, s.Parts, saugus, south.X + south.W * 0.95f, south.Y + south.H * 0.5f, out drop);
            Check(GantryTool.Guide.GuideDrag.Apply(doc, saugus, drop), "moves");
            List<object> top = GantryTool.Guide.Json.Arr(doc, "items");
            List<object> row = GantryTool.Guide.Json.Arr((Dictionary<string, object>)top[1], "items");
            Check(top.Count == 3 && row.Count == 3 && row[2] == saugus, "joined the row, on the right");

            // Above a word in a row: above the whole row.
            s = GantryTool.Guide.GuideRenderer.Render(doc);
            Dictionary<string, object> shield = at("1/0");
            var above = new GantryTool.Guide.GuideDrop { Path = "1/1", Side = GantryTool.Guide.DropSide.Above };
            Check(GantryTool.Guide.GuideDrag.Apply(doc, saugus, above), "moves again");
            top = GantryTool.Guide.Json.Arr(doc, "items");
            Check(top[1] == saugus && GantryTool.Guide.Json.Arr((Dictionary<string, object>)top[2], "items").Count == 2, "above the row, which is left with two");

            // Beside a line of its own: the two become a row.
            var beside = new GantryTool.Guide.GuideDrop { Path = "1", Side = GantryTool.Guide.DropSide.Left };
            Check(GantryTool.Guide.GuideDrag.Apply(doc, shield, beside), "moves a third time");
            top = GantryTool.Guide.Json.Arr(doc, "items");
            var made = (Dictionary<string, object>)top[1];
            Check(GantryTool.Guide.Json.Str(made, "type") == "row" && GantryTool.Guide.Json.Arr(made, "items")[0] == shield && GantryTool.Guide.Json.Arr(made, "items")[1] == saugus, "a new row, shield on the left");
            GantryTool.Guide.GuideRenderer.Render(doc);

            var self = new GantryTool.Guide.GuideDrop { Path = "1/0", Side = GantryTool.Guide.DropSide.Left };
            Check(!GantryTool.Guide.GuideDrag.Apply(doc, shield, self), "not onto itself");
            Check(!GantryTool.Guide.GuideDrag.Apply(doc, shield, new GantryTool.Guide.GuideDrop { Path = "9/9", Side = GantryTool.Guide.DropSide.Left }), "not onto nothing");
        }

        private static void GantryTypes()
        {
            Check(GantryShape.PostAtStart(GantryShape.Span) && GantryShape.PostAtEnd(GantryShape.Span), "span: both ends");
            Check(GantryShape.PostAtStart(GantryShape.CantileverStart) && !GantryShape.PostAtEnd(GantryShape.CantileverStart), "cantilever: first end");
            Check(!GantryShape.PostAtStart(GantryShape.CantileverEnd) && GantryShape.PostAtEnd(GantryShape.CantileverEnd), "cantilever: second end");
            Check(!GantryShape.PostAtStart(GantryShape.MedianT) && !GantryShape.PostAtEnd(GantryShape.MedianT), "median T: neither");
            Check(GantryShape.Valid(200) == GantryShape.Span, "an unknown type is a span");
            Check(GantryShape.Names.Length == GantryShape.Count, "all named");

            // Lanes at 5, 8, 11, then a wide gap to 20 and 23: the post goes in the median.
            var lanes = GuideLanes();
            lanes.RemoveAt(3);
            lanes.Add(new GantryTool.Detect.GantryLane { Offset = 20f, Width = 3f, TravelSign = -1 });
            lanes.Add(new GantryTool.Detect.GantryLane { Offset = 23f, Width = 3f, TravelSign = -1 });
            Check(Mathf.Abs(GantryShape.MedianPost(lanes, 30f) - 15.5f) < 0.01f, "post in the widest gap (" + GantryShape.MedianPost(lanes, 30f) + ")");
            Check(GantryShape.MedianPost(new List<GantryTool.Detect.GantryLane>(), 30f) == 15f, "no lanes: the middle");
            Check(GantryShape.MedianPost(GuideLanes(), 40f) == 20f, "lanes side by side: the middle");
            Check(GantryShape.PostPosition(7f, lanes, 30f) == 7f, "the player's position wins");
            Check(GantryShape.PostPosition(99f, lanes, 30f) == 30f, "kept on the beam");

            List<Gantry> gantries = Sample();
            gantries[0].Type = GantryShape.MedianT;
            gantries[0].PostAlong = 3.5f;
            gantries[1].Type = GantryShape.CantileverEnd;
            List<Gantry> loaded = Sample();
            string err;
            GuideData.Apply(GuideData.Write(gantries, new object()), loaded, out err);
            Check(err == null && loaded[0].Type == GantryShape.MedianT && loaded[0].PostAlong == 3.5f, "saved");
            Check(loaded[1].Type == GantryShape.CantileverEnd && float.IsNaN(loaded[1].PostAlong), "automatic post stays automatic");
            Check(loaded[2].Type == GantryShape.Span && loaded[2].LaneHeads, "others are spans with their signals");
            Check(SameBytes(GantryData.WriteLegacy(Sample(), new object()), GantryData.WriteLegacy(gantries, new object())), "legacy block unchanged");
            Check(SameBytes(GantryData.WriteExt(Sample()), GantryData.WriteExt(gantries)), "extension block unchanged");
            Check(GuideData.Write(Sample(), new object()).Length == 8, "plain gantries add nothing");

            gantries = Sample();
            gantries[2].Look = GantryShape.CurvedTube;
            loaded = Sample();
            GuideData.Apply(GuideData.Write(gantries, new object()), loaded, out err);
            Check(err == null && loaded[2].Look == GantryShape.CurvedTube && loaded[0].Look == GantryShape.BoxTruss, "its look is saved");
            Check(GantryShape.ValidLook(99) == GantryShape.BoxTruss && GantryShape.LookNames.Length == GantryShape.LookCount, "looks are named; unknown is a box truss");

            // The curved tube: up from the ground, over, and down again.
            List<Vector2> arch = GantryShape.CurvedPath(GantryShape.Span, 30f, 8f, 1f, 2f, 3f);
            Check(arch[0] == new Vector2(0f, 1f) && arch[arch.Count - 1] == new Vector2(30f, 2f), "from foot to foot");
            float high = 0f;
            for (int i = 1; i < arch.Count; i++)
            {
                high = Mathf.Max(high, arch[i].y);
                Check(arch[i].x >= arch[i - 1].x - 0.001f, "always moving along");
            }

            Check(Mathf.Abs(high - 8f) < 0.01f, "reaching the beam");
            Check(Mathf.Abs(arch[5].x - arch[0].x) < 3f && arch[9].y > 7.9f, "after a bend at the start");
            List<Vector2> arm = GantryShape.CurvedPath(GantryShape.CantileverStart, 20f, 8f, 0f, 0f, 3f);
            Check(arm[arm.Count - 1] == new Vector2(20f, 8f), "a cantilever's free end stays up");
            List<Vector2> other = GantryShape.CurvedPath(GantryShape.CantileverEnd, 20f, 8f, 0f, 0f, 3f);
            Check(other[0] == new Vector2(0f, 8f) && other[other.Count - 1] == new Vector2(20f, 0f), "or the other way round");
            List<Vector2> tiny = GantryShape.CurvedPath(GantryShape.Span, 4f, 8f, 0f, 0f, 3f);
            for (int i = 1; i < tiny.Count; i++)
            {
                Check(tiny[i].x >= tiny[i - 1].x - 0.001f, "bends don't cross on a short span");
            }

            // A save from before types.
            List<Gantry> older = Sample();
            Check(older[0].Type == GantryShape.Span, "a gantry starts as a span");
        }

        private static void GuideArrangement()
        {
            // Beam 20 m; lanes centred at 5, 8 and 11 m run towards +side, and the one at 14 m the other way.
            List<GantryTool.Guide.ArrangeLane> minus = GantryTool.Guide.GuideArrange.Lanes(GuideLanes(), 20f, -1);
            Check(minus.Count == 4 && Mathf.Abs(minus[0].X0 - 3.5f) < 0.01f && minus[0].Facing && !minus[3].Facing, "-side face: left to right along the beam");
            List<GantryTool.Guide.ArrangeLane> plus = GantryTool.Guide.GuideArrange.Lanes(GuideLanes(), 20f, 1);
            Check(Mathf.Abs(plus[0].X0 - 4.5f) < 0.01f && plus[0].Facing && !plus[1].Facing, "+side face: mirrored, with the other direction facing");

            List<GantryTool.Guide.ArrangeLane> facing = GantryTool.Guide.GuideArrange.Facing(minus);
            Check(facing.Count == 3, "only lanes this face's drivers use");

            // Same numbering as a fitted sign's lanes.
            List<GantryTool.Detect.GantryLane> numbered = GantryTool.Guide.GuideFit.FaceLanes(GuideLanes(), 1);
            Check(numbered.Count == GantryTool.Guide.GuideArrange.Facing(plus).Count, "the same lanes as fitting uses");
            Check(Mathf.Abs(GantryTool.Guide.GuideArrange.ViewX(numbered[0].Offset, 20f, 1) - 6f) < 0.01f, "and the same way round");

            int first = 0, last = 1;
            GantryTool.Guide.GuideArrange.Move(facing, 8.6f, ref first, ref last);
            Check(first == 1 && last == 2, "moves over, still covering two (" + first + "-" + last + ")");
            GantryTool.Guide.GuideArrange.Move(facing, -50f, ref first, ref last);
            Check(first == 0 && last == 1, "stops at the left end");
            GantryTool.Guide.GuideArrange.Move(facing, 500f, ref first, ref last);
            Check(first == 1 && last == 2, "stops at the right end");
            first = 0;
            last = 8;
            GantryTool.Guide.GuideArrange.Move(facing, 8f, ref first, ref last);
            Check(first == 0 && last == 2, "never more lanes than there are");

            Check(GantryTool.Guide.GuideArrange.LeftEdge(facing, 6.4f, 2) == 1, "left edge goes to the nearest lane edge");
            Check(GantryTool.Guide.GuideArrange.LeftEdge(facing, 500f, 1) == 1, "left edge can't pass the last lane");
            Check(GantryTool.Guide.GuideArrange.RightEdge(facing, 9.6f, 0) == 1, "right edge goes to the nearest lane edge");
            Check(GantryTool.Guide.GuideArrange.RightEdge(facing, -500f, 1) == 1, "right edge can't pass the first lane");

            Check(GantryTool.Guide.GuideArrange.SnapToLane(facing, 8.3f) == 8f, "a hand-placed sign settles on a lane's middle");
            Check(GantryTool.Guide.GuideArrange.SnapToLane(facing, 9.5f) == 9.5f, "and stays put between them");
        }

        private static void BareGantries()
        {
            // A gantry from any save older than this block has no record in it, and must come back with its signals.
            List<Gantry> old = Sample();
            string err;
            Check(GuideData.Apply(null, old, out err) == 0 && err == null, "no block in the save");
            foreach (Gantry g in old)
            {
                Check(g.LaneHeads && !g.IsBare, "signals stay on");
            }

            int version;
            List<Gantry> read = GantryData.ReadLegacy(GantryData.WriteLegacy(Sample(), new object()), out version, out err);
            Check(read.Count > 0, "read back");
            foreach (Gantry g in read)
            {
                Check(g.LaneHeads, "the old block alone gives signals");
            }

            // A gantry saved bare comes back bare; the older blocks don't change for it.
            List<Gantry> bare = Sample();
            bare[0].LaneHeads = false;
            Check(bare[0].IsBare, "no signals, no signs: bare");
            List<Gantry> loaded = Sample();
            GuideData.Apply(GuideData.Write(bare, new object()), loaded, out err);
            Check(err == null && loaded[0].IsBare && !loaded[1].IsBare, "stays bare");
            Check(SameBytes(GantryData.WriteLegacy(Sample(), new object()), GantryData.WriteLegacy(bare, new object())), "legacy block unchanged");
            Check(SameBytes(GantryData.WriteExt(Sample()), GantryData.WriteExt(bare)), "extension block unchanged");

            bare[0].GuideSigns.Add(new GuideHead { Id = 1, Scale = 1f, Side = 1, Design = "{}" });
            Check(!bare[0].IsBare, "a guide sign counts");
            bare[0].GuideSigns.Clear();
            bare[0].ExtraHeads.Add(new ExtraHead { Id = 1 });
            Check(!bare[0].IsBare, "an added sign counts");
        }

        private static void GuideMySigns()
        {
            string folder = Path.Combine(Path.GetTempPath(), "GantryToolTest" + Guid.NewGuid().ToString("N"));
            try
            {
                Check(GantryTool.Guide.MySigns.List(folder).Count == 0, "no folder yet: no signs");
                Dictionary<string, object> design = GantryTool.Guide.GuideAssets.Template("us", "pull-through");
                Check(!GantryTool.Guide.MySigns.Save(folder, "   ", design), "a name is needed");
                Check(GantryTool.Guide.MySigns.Save(folder, " My exit: sign/2 ", design), "saved despite odd characters");
                Check(GantryTool.Guide.MySigns.Save(folder, "CON", design), "a name Windows reserves");
                List<GantryTool.Guide.MySign> signs = GantryTool.Guide.MySigns.List(folder);
                Check(signs.Count == 2 && signs[0].Name == "CON" && signs[1].Name == "My exit: sign/2", "listed by name");
                Check(signs[1].Id == GantryTool.Guide.MySigns.IdPrefix + "My exit: sign/2", "marked as the player's own");
                Check(GantryTool.Guide.Json.Str(design, "id") == "pull-through", "the design handed in is left alone");
                Check(GantryTool.Guide.GuideRenderer.Render(signs[1].Design).Width > 0f, "draws");

                Dictionary<string, object> other = GuideText("Changed");
                Check(GantryTool.Guide.MySigns.Save(folder, "CON", other), "saved again");
                signs = GantryTool.Guide.MySigns.List(folder);
                Check(signs.Count == 2 && GantryTool.Guide.Json.Write(signs[0].Design).Contains("Changed"), "the same name replaces it");

                File.WriteAllText(Path.Combine(folder, "sign-broken.json"), "{ not json");
                File.WriteAllText(Path.Combine(folder, "sign-list.json"), "[1,2]");
                File.WriteAllText(Path.Combine(folder, "other.txt"), "x");
                Check(GantryTool.Guide.MySigns.List(folder).Count == 2, "files it can't use are skipped");

                GantryTool.Guide.MySigns.Delete(folder, "CON");
                GantryTool.Guide.MySigns.Delete(folder, "never existed");
                Check(GantryTool.Guide.MySigns.List(folder).Count == 1, "deleted");
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        private static void GuideParts()
        {
            Dictionary<string, object> doc = GantryTool.Guide.GuideAssets.Template("us", "guide-exit-only");
            GantryTool.Guide.GuideSign s = GantryTool.Guide.GuideRenderer.Render(doc);
            var found = new Dictionary<string, GantryTool.Guide.GuidePart>();
            foreach (GantryTool.Guide.GuidePart p in s.Parts)
            {
                found[p.Path] = p;
                Check(p.W > 0f && p.H > 0f && p.X >= -0.01f && p.Y >= -0.01f && p.X + p.W <= s.Width + 0.01f && p.Y + p.H <= s.Height + 0.01f, "part " + p.Path + " inside the sign");
            }

            Check(found.ContainsKey("0") && found["0"].Type == "tab" && found.ContainsKey("0/0") && found["0/0"].Type == "text", "the tab and its text");
            Check(found["0/0"].Y + found["0/0"].H <= s.TabHeight + 0.01f, "the tab's text is in the tab row");
            Check(found["1/0"].Type == "shield" && found["1/1"].Type == "text", "shield and direction in their row");
            Check(found["2"].Type == "text" && found["2"].Y > found["1/0"].Y, "place name below them");
            Check(found["3"].Type == "panel" && Mathf.Abs(found["3"].Y + found["3"].H - s.Height) < 6f, "band at the bottom");
            Check(!found.ContainsKey("1"), "rows aren't parts themselves");

            // Fitting to lanes doesn't move anything the editor knows about.
            string design = GantryTool.Guide.Json.Write(GantryTool.Guide.GuideAssets.Template("us", "pull-through"));
            var h = new GuideHead { Id = 1, Scale = 1f, Side = -1, Design = design, FitFirst = 1, FitLast = 3, LaneArrows = true };
            var fitted = (Dictionary<string, object>)GantryTool.Guide.Json.Parse(GantryTool.Guide.GuideFit.Resolve(h, GuideLanes()).Design);
            bool place = false, arrows = false;
            foreach (GantryTool.Guide.GuidePart p in GantryTool.Guide.GuideRenderer.Render(fitted).Parts)
            {
                place |= p.Path == "1" && p.Type == "text";
                arrows |= p.Path == "2" && p.Type == "laneArrows";
            }

            Check(place && arrows, "same paths on a fitted sign");
        }

        private static void GuideBlankBacks()
        {
            List<GantryTool.Detect.GantryLane> lanes = GuideLanes();
            FaceSign minus = new FaceSign(SignalSymbol.Arrow, 0), plus = new FaceSign(SignalSymbol.Cross, 0);
            SignalRules.BlankBack(lanes, null, 0, ref minus, ref plus);
            Check(minus.Symbol == SignalSymbol.Arrow && plus.Symbol == SignalSymbol.Blank, "+side traffic: the plus face goes blank");
            minus = new FaceSign(SignalSymbol.Cross, 0);
            plus = new FaceSign(SignalSymbol.Arrow, 0);
            SignalRules.BlankBack(lanes, null, 3, ref minus, ref plus);
            Check(minus.Symbol == SignalSymbol.Blank && plus.Symbol == SignalSymbol.Arrow, "-side traffic: the minus face goes blank");
            minus = new FaceSign(SignalSymbol.Cross, 0);
            plus = new FaceSign(SignalSymbol.Reserved, 0);
            SignalRules.BlankBack(lanes, null, 0, ref minus, ref plus);
            Check(minus.Symbol == SignalSymbol.Cross && plus.Symbol == SignalSymbol.Reserved, "the driver's own face, and other symbols, stay");

            List<Gantry> g = Sample();
            g[2].BlankBacks = true;
            List<Gantry> loaded = Sample();
            string err;
            GuideData.Apply(GuideData.Write(g, new object()), loaded, out err);
            Check(err == null && loaded[2].BlankBacks && !loaded[0].BlankBacks && loaded[2].LaneHeads, "saved");
            List<Gantry> plain = Sample();
            Check(SameBytes(GantryData.WriteExt(plain), GantryData.WriteExt(g)), "extension block unchanged");
        }

        private static void GuideSaveData()
        {
            List<Gantry> gantries = Sample();
            gantries[0].LaneHeads = false;
            gantries[1].GuideSigns.Add(new GuideHead { Id = 2, Along = 7.5f, Scale = 1.25f, Side = -1, Design = "{\"id\":\"x\"}" });
            gantries[1].GuideSigns.Add(new GuideHead { Id = 2, Along = 1f, Scale = 1f, Side = 1, Design = "{}" });   // duplicate id
            gantries[1].GuideSigns.Add(new GuideHead { Id = 3, Along = 1e9f, Scale = 99f, Side = 5, Design = "{}" }); // out of range
            gantries[1].GuideSigns.Add(new GuideHead { Id = 4, Along = 1f, Scale = 1f, Side = 1, Design = "" });     // empty

            List<Gantry> plain = Sample();
            Check(SameBytes(GantryData.WriteLegacy(plain, new object()), GantryData.WriteLegacy(gantries, new object())), "legacy block unchanged");
            Check(SameBytes(GantryData.WriteExt(plain), GantryData.WriteExt(gantries)), "extension block unchanged");
            Check(SameBytes(ExtraHeadData.Write(plain, new object()), ExtraHeadData.Write(gantries, new object())), "added signs block unchanged");

            byte[] bytes = GuideData.Write(gantries, new object());
            List<Gantry> loaded = Sample();
            string err;
            GuideData.Apply(bytes, loaded, out err);
            Check(err == null, "no error: " + err);
            Check(!loaded[0].LaneHeads && loaded[1].LaneHeads && loaded[2].LaneHeads, "lane signals switch");
            Check(loaded[1].GuideSigns.Count == 2, "duplicate and empty dropped (" + loaded[1].GuideSigns.Count + ")");
            GuideHead a = loaded[1].GuideSigns[0], b = loaded[1].GuideSigns[1];
            Check(a.Id == 2 && a.Along == 7.5f && a.Scale == 1.25f && a.Side == -1 && a.Design == "{\"id\":\"x\"}", "sign kept");
            Check(b.Along <= loaded[1].Span && b.Scale == GuideData.MaxScale && b.Side == 1, "values repaired");

            List<Gantry> moved = Sample();
            moved[0].End = moved[0].End + new Vector3(5f, 0f, 0f);
            GuideData.Apply(bytes, moved, out err);
            Check(moved[0].LaneHeads, "stale data ignored");

            for (int cut = 0; cut < bytes.Length; cut += 3)
            {
                var part = new byte[cut];
                Array.Copy(bytes, part, cut);
                GuideData.Apply(part, Sample(), out err); // must not throw
            }

            var garbage = new byte[64];
            new System.Random(4).NextBytes(garbage);
            GuideData.Apply(garbage, Sample(), out err);
            Check(err != null, "garbage reported, not thrown");
            Check(GuideData.Write(Sample(), new object()).Length == 8, "nothing to store for ordinary gantries");
            Check(HeadRef.IsGuide(HeadRef.OfGuide(3)) && !HeadRef.IsExtra(HeadRef.OfGuide(3)) && HeadRef.GuideId(HeadRef.OfGuide(3)) == 3, "numbering");
        }

        private static ExtraHead Extra(byte id, float along, SignalSymbol minus, SignalSymbol plus)
        {
            return new ExtraHead { Id = id, Along = along, Minus = minus, Plus = plus };
        }

        private static void ExtraHeadsRoundTrip()
        {
            List<Gantry> gantries = Sample();
            ExtraHead first = Extra(1, 12.5f, SignalSymbol.Custom, SignalSymbol.Roadworks);
            first.MinusValue = 4;
            gantries[0].ExtraHeads.Add(first);
            ExtraHead linked = Extra(3, 20f, SignalSymbol.SpeedAuto, SignalSymbol.Auto);
            linked.Linked = true;
            linked.LinkOffset = 6.32f;
            linked.LinkSign = 1;
            linked.Nudge = -0.5f;
            linked.Size = 1.6f;
            gantries[0].ExtraHeads.Add(linked);

            byte[] bytes = ExtraHeadData.Write(gantries, new object());
            List<Gantry> loaded = SaveAndLoad(gantries, true);
            string err;
            int added = ExtraHeadData.Apply(bytes, loaded, out err);
            Check(err == null && added == 2, "2 heads, no error: " + err);
            ExtraHead a = loaded[0].ExtraHeads[0], b = loaded[0].ExtraHeads[1];
            Check(a.Id == 1 && a.Along == 12.5f && a.Minus == SignalSymbol.Custom && a.MinusValue == 4 &&
                  a.Plus == SignalSymbol.Roadworks && !a.Linked, "unlinked head");
            Check(b.Id == 3 && b.Linked && b.LinkOffset == 6.32f && b.LinkSign == 1 && b.Nudge == -0.5f && b.Size == 1.6f &&
                  b.Minus == SignalSymbol.SpeedAuto && b.Plus == SignalSymbol.Auto, "linked head");
            Check(loaded[1].ExtraHeads.Count == 0 && loaded[2].ExtraHeads.Count == 0, "other gantries untouched");
        }

        private static void ExtraHeadsBadData()
        {
            List<Gantry> gantries = Sample();
            gantries[0].ExtraHeads.Add(Extra(1, 5f, SignalSymbol.Arrow, SignalSymbol.Auto));   // Auto without a lane
            gantries[0].ExtraHeads.Add(Extra(1, 6f, SignalSymbol.Cross, SignalSymbol.Cross));  // duplicate id
            gantries[0].ExtraHeads.Add(Extra(2, float.NaN, SignalSymbol.Hidden, (SignalSymbol)500));
            for (byte i = 10; i < 20; i++)
            {
                gantries[1].ExtraHeads.Add(Extra(i, 3f, SignalSymbol.Blank, SignalSymbol.Blank)); // over the limit
            }

            byte[] bytes = ExtraHeadData.Write(gantries, new object());
            List<Gantry> target = SaveAndLoad(gantries, true);
            string err;
            ExtraHeadData.Apply(bytes, target, out err);
            Check(err == null, "no error: " + err);
            Check(target[0].ExtraHeads.Count == 2, "duplicate id dropped (" + target[0].ExtraHeads.Count + ")");
            Check(target[0].ExtraHeads[0].Plus == SignalSymbol.Blank, "Auto without a lane becomes blank");
            ExtraHead repaired = target[0].ExtraHeads[1];
            Check(!float.IsNaN(repaired.Along), "NaN position repaired");
            Check(repaired.Minus == SignalSymbol.Blank && repaired.Plus == SignalSymbol.Blank, "Hidden and unknown signs become blank");
            Check(target[1].ExtraHeads.Count == HeadRef.MaxExtraHeads, "capped at " + HeadRef.MaxExtraHeads);

            // A gantry moved or recreated in an older version: its heads are not attached to the new one.
            List<Gantry> moved = Sample();
            moved[0].End = moved[0].End + new Vector3(5f, 0f, 0f);
            ExtraHeadData.Apply(bytes, moved, out err);
            Check(moved[0].ExtraHeads.Count == 0, "stale heads ignored");

            for (int cut = 0; cut < bytes.Length; cut += 5)
            {
                var part = new byte[cut];
                Array.Copy(bytes, part, cut);
                ExtraHeadData.Apply(part, Sample(), out err); // must not throw
            }

            var garbage = new byte[80];
            new System.Random(9).NextBytes(garbage);
            ExtraHeadData.Apply(garbage, Sample(), out err);
            Check(err != null, "garbage reported, not thrown");
        }

        private static void ExtraHeadsLeaveOldBlocksAlone()
        {
            List<Gantry> plain = Sample();
            List<Gantry> withHeads = Sample();
            withHeads[0].ExtraHeads.Add(Extra(1, 8f, SignalSymbol.Cross, SignalSymbol.Cross));
            Check(SameBytes(GantryData.WriteLegacy(plain, new object()), GantryData.WriteLegacy(withHeads, new object())),
                  "legacy block identical (1.0 reads it as before)");
            Check(SameBytes(GantryData.WriteExt(plain), GantryData.WriteExt(withHeads)),
                  "extension block identical (1.1.0 reads it as before)");
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static List<GantryTool.Detect.GantryLane> TwoLanes()
        {
            return new List<GantryTool.Detect.GantryLane>
            {
                new GantryTool.Detect.GantryLane { Offset = 4f, TravelSign = 1, SpeedKmh = 100f },
                new GantryTool.Detect.GantryLane { Offset = 8f, TravelSign = -1, SpeedKmh = 80f }
            };
        }

        private static void ExtraHeadsResolve()
        {
            var lanes = TwoLanes();
            FaceSign m, p;
            ExtraHead free = Extra(1, 6f, SignalSymbol.Auto, SignalSymbol.SpeedAuto);
            SignalRules.ResolveExtra(lanes, free, out m, out p);
            Check(m.Symbol == SignalSymbol.Blank && p.Symbol == SignalSymbol.Blank, "unlinked: Auto and Road speed show blank");

            ExtraHead linked = free;
            linked.Linked = true;
            linked.LinkOffset = 8.3f; // lane 2 has moved a little
            linked.LinkSign = -1;
            Check(SignalRules.LinkedLane(lanes, linked) == 1, "finds its lane");
            SignalRules.ResolveExtra(lanes, linked, out m, out p);
            Check(m.Symbol == SignalSymbol.Cross && p.Symbol == SignalSymbol.SpeedLimit && p.Value == 80,
                  "linked: Auto reads the lane's direction, Road speed its limit");

            linked.LinkOffset = 30f;
            Check(SignalRules.LinkedLane(lanes, linked) == -1, "lane gone: no link");
            SignalRules.ResolveExtra(lanes, linked, out m, out p);
            Check(m.Symbol == SignalSymbol.Blank, "lane gone: blank");

            ExtraHead own = Extra(2, 6f, SignalSymbol.Roadworks, SignalSymbol.Custom);
            own.PlusValue = 3;
            SignalRules.ResolveExtra(lanes, own, out m, out p);
            Check(m.Symbol == SignalSymbol.Roadworks && p.Symbol == SignalSymbol.Custom && p.Value == 3, "own signs kept");

            SignalRules.ResolveHead(lanes, new List<SignalOverride>(), new List<ExtraHead> { own }, HeadRef.Of(2), out m, out p);
            Check(m.Symbol == SignalSymbol.Roadworks, "resolved by head number");
            SignalRules.ResolveHead(lanes, new List<SignalOverride>(), new List<ExtraHead>(), HeadRef.Of(9), out m, out p);
            Check(SignalRules.IsHidden(m.Symbol, p.Symbol), "missing head draws nothing");
        }

        private static void ExtraHeadsLayout()
        {
            var lanes = TwoLanes();
            float along, size;
            GantryTool.Render.SignalMeshBuilder.ExtraLayout(lanes, Extra(1, 6f, SignalSymbol.Blank, SignalSymbol.Blank),
                1.2f, 1.5f, 20f, out along, out size);
            Check(along == 6f && Mathf.Abs(size - 1.4f) < 0.001f, "unlinked: its own position, gantry box size (" + along + ", " + size + ")");
            GantryTool.Render.SignalMeshBuilder.ExtraLayout(lanes, Extra(1, 50f, SignalSymbol.Blank, SignalSymbol.Blank),
                1.2f, 1.5f, 20f, out along, out size);
            Check(along <= 20f - size * 0.5f + 0.001f, "kept on the beam");
            ExtraHead linked = Extra(1, 0f, SignalSymbol.Blank, SignalSymbol.Blank);
            linked.Linked = true;
            linked.LinkOffset = 4f;
            linked.LinkSign = 1;
            linked.Nudge = 1.5f;
            linked.Size = 2f;
            GantryTool.Render.SignalMeshBuilder.ExtraLayout(lanes, linked, 1.2f, 1.5f, 20f, out along, out size);
            Check(along == 5.5f && Mathf.Abs(size - 2.2f) < 0.001f, "linked: lane + nudge, own size (" + along + ", " + size + ")");
            Check(HeadRef.IsExtra(HeadRef.Of(1)) && !HeadRef.IsExtra(7) && HeadRef.ExtraId(HeadRef.Of(5)) == 5, "head numbering");
        }

        private static void ExtraHeadsKeepCustomSigns()
        {
            List<Gantry> gantries = Sample();
            ExtraHead h = Extra(1, 5f, SignalSymbol.Custom, SignalSymbol.Blank);
            h.MinusValue = 7;
            gantries[2].ExtraHeads.Add(h);
            Check(CustomSigns.UsedIds(gantries, new object()).Contains(7), "custom sign on an added head counts as used");
        }

        // ------------------------------------------------------------------------------ helpers

        private static List<Gantry> Sample()
        {
            var a = new Gantry { Id = 3, Start = new Vector3(-1117.4f, 117.2f, 551.7f), End = new Vector3(-1148.4f, 116.3f, 572.3f), PostHeight = 7.5f, BeamDepth = 1.5f };
            a.Overrides.Add(new SignalOverride { Offset = 6.32f, Minus = SignalSymbol.MergeRight, Plus = SignalSymbol.Auto, Sign = 1 });
            a.Overrides.Add(new SignalOverride { Offset = 30.18f, Minus = SignalSymbol.Hidden, Plus = SignalSymbol.Hidden, Sign = -1 });
            var b = new Gantry { Id = 7, Start = new Vector3(10, 60, 10), End = new Vector3(10, 60, 50), PostHeight = 9f, BeamDepth = 2f };
            var c = new Gantry { Id = 12, Start = new Vector3(0, 0, 0), End = new Vector3(40, 3, 0), PostHeight = 7.5f, BeamDepth = 1.5f };
            c.Overrides.Add(new SignalOverride { Offset = 2f, Minus = SignalSymbol.Reserved, Plus = SignalSymbol.Cross, Sign = SignalOverride.UnknownSign });
            return new List<Gantry> { a, b, c };
        }

        private static List<Gantry> SaveAndLoad(List<Gantry> gantries, bool withExt)
        {
            byte[] legacy = GantryData.WriteLegacy(gantries, new object());
            byte[] ext = withExt ? GantryData.WriteExt(gantries) : null;
            int v;
            string err;
            List<Gantry> loaded = GantryData.ReadLegacy(legacy, out v, out err);
            Check(err == null, "legacy read ok: " + err);
            string extErr;
            GantryData.ApplyExt(ext, loaded, out extErr);
            Check(extErr == null, "ext read ok: " + extErr);
            return loaded;
        }

        private static void AssertSameCore(List<Gantry> a, List<Gantry> b)
        {
            Check(a.Count == b.Count, "same count");
            for (int i = 0; i < Math.Min(a.Count, b.Count); i++)
            {
                Check(a[i].Id == b[i].Id && a[i].Start == b[i].Start && a[i].End == b[i].End &&
                      a[i].PostHeight == b[i].PostHeight && a[i].BeamDepth == b[i].BeamDepth, "core fields #" + a[i].Id);
                Check(a[i].Overrides.Count == b[i].Overrides.Count, "override count #" + a[i].Id);
                for (int k = 0; k < Math.Min(a[i].Overrides.Count, b[i].Overrides.Count); k++)
                {
                    SignalOverride x = a[i].Overrides[k], y = b[i].Overrides[k];
                    Check(x.Offset == y.Offset && x.Minus == y.Minus && x.Plus == y.Plus && x.Sign == y.Sign, "override " + k + " #" + a[i].Id);
                }
            }
        }

        private static void WriteGantryCore(BinaryWriter w, int id, Vector3 s, Vector3 e, float post, float depth)
        {
            w.Write(id);
            w.Write(s.x); w.Write(s.y); w.Write(s.z);
            w.Write(e.x); w.Write(e.y); w.Write(e.z);
            w.Write(post);
            w.Write(depth);
        }

        private static byte[] Bytes(Action<BinaryWriter> write)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                write(w);
                w.Flush();
                return ms.ToArray();
            }
        }

        private static byte[] Truncate(byte[] b, int n)
        {
            var r = new byte[n];
            Array.Copy(b, r, n);
            return r;
        }

        private static string _current;

        private static void DllRewrites()
        {
            string problem = DllChecks.RewriteAlone();
            Check(problem == null, "rewriting the DLL on its own failed: " + problem);
        }

        private static void DllLeavesUiUpdateAlone()
        {
            List<string> uses = DllChecks.UiUpdateUses();
            Check(uses.Count == 0, "use FrameTicker instead: " + string.Join("; ", uses.ToArray()));
        }

        private static void DllMatchesBothGames()
        {
            // reference/ is at the repository root: copies of each platform's game DLLs (not in git).
            string root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("..", Path.Combine("..", Path.Combine("..", Path.Combine("..", ".."))))));
            foreach (string platform in new[] { "windows", "mac" })
            {
                int looked;
                List<string> missing = DllChecks.MissingFromGame(Path.Combine(Path.Combine(root, "reference"), platform + "-managed"), out looked);
                if (missing == null)
                {
                    Console.WriteLine("  note: no " + platform + " game DLLs in reference/" + platform + "-managed, so that side wasn't checked");
                    continue;
                }

                Check(looked > 500, "only " + looked + " game references found for " + platform + ": the check isn't looking properly");
                Check(missing.Count == 0, "missing from the " + platform + " game: " + string.Join("; ", missing.ToArray()));
            }
        }

        private static void WhatsNew()
        {
            int all = GantryTool.UI.UpdateNotesPanel.NotesFor("").Count;
            int since = GantryTool.UI.UpdateNotesPanel.NotesFor("2.1").Count;
            Check(since == 3 && all == 8, "after 2.1: " + since + ", otherwise: " + all);
            Check(GantryTool.UI.UpdateNotesPanel.NotesFor("2.0").Count == all && GantryTool.UI.UpdateNotesPanel.NotesFor(null).Count == all, "older releases see both");
            Check(GantryTool.UI.UpdateNotesPanel.NotesFor("2.1").Count == since, "asking twice adds nothing");
            Check(GantryTool.Mod.Version.StartsWith(GantryTool.UI.UpdateNotesPanel.NotesVersion), "the notes are for this version");
            foreach (string[] note in GantryTool.UI.UpdateNotesPanel.NotesFor(""))
            {
                Check(note.Length == 2 && note[0].Length > 0 && note[1].Length > 0, "a title and a text");
            }
        }

        private static void Run(string name, Action test)
        {
            _current = name;
            int before = _failed;
            try
            {
                test();
            }
            catch (Exception e)
            {
                _failed++;
                Console.WriteLine("  FAIL " + name + ": threw " + e);
            }

            if (_failed == before)
            {
                _passed++;
                Console.WriteLine("  ok   " + name);
            }
        }

        private static void Check(bool condition, string what)
        {
            if (!condition)
            {
                _failed++;
                Console.WriteLine("  FAIL " + _current + ": " + what);
            }
        }
    }

    /// <summary>
    /// The save and load code of Gantry Tool 1.0 (tag v1.0.0, src/Data/GantrySerializer.cs), with only the
    /// game calls (serializableDataManager, logging, GantryManager) replaced by parameters/returns.
    /// </summary>
    internal static class Old10
    {
        private const int CurrentVersion = 3;

        public static byte[] Write(List<Gantry> gantries)
        {
            byte[] bytes;
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(CurrentVersion);
                w.Write(gantries.Count);
                for (int i = 0; i < gantries.Count; i++)
                {
                    Gantry g = gantries[i];
                    w.Write(g.Id);
                    WriteVector(w, g.Start);
                    WriteVector(w, g.End);
                    w.Write(g.PostHeight);
                    w.Write(g.BeamDepth);
                    w.Write(g.Overrides.Count);
                    for (int k = 0; k < g.Overrides.Count; k++)
                    {
                        w.Write(g.Overrides[k].Offset);
                        w.Write((byte)g.Overrides[k].Minus);
                        w.Write((byte)g.Overrides[k].Plus);
                        w.Write(g.Overrides[k].Sign);
                    }
                }

                w.Flush();
                bytes = ms.ToArray();
            }

            return bytes;
        }

        public static List<Gantry> Read(byte[] bytes, out string error)
        {
            error = null;
            var loaded = new List<Gantry>();
            try
            {
                using (var ms = new MemoryStream(bytes))
                using (var r = new BinaryReader(ms))
                {
                    int version = r.ReadInt32();
                    if (version < 1 || version > CurrentVersion)
                    {
                        error = "Gantry data version " + version + " not supported (max " + CurrentVersion + "); gantries skipped";
                    }
                    else
                    {
                        int count = r.ReadInt32();
                        for (int i = 0; i < count; i++)
                        {
                            var g = new Gantry
                            {
                                Id = r.ReadInt32(),
                                Start = ReadVector(r),
                                End = ReadVector(r),
                                PostHeight = r.ReadSingle(),
                                BeamDepth = r.ReadSingle()
                            };
                            if (version >= 2)
                            {
                                int overrides = r.ReadInt32();
                                for (int k = 0; k < overrides; k++)
                                {
                                    g.Overrides.Add(new SignalOverride
                                    {
                                        Offset = r.ReadSingle(),
                                        Minus = ReadSymbol(r),
                                        Plus = ReadSymbol(r),
                                        Sign = version >= 3 ? r.ReadSByte() : SignalOverride.UnknownSign
                                    });
                                }
                            }

                            loaded.Add(g);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                error = "OnLoadData failed after " + loaded.Count + " gantries: " + e.Message;
            }

            return loaded;
        }

        private static SignalSymbol ReadSymbol(BinaryReader r)
        {
            byte b = r.ReadByte();
            return b <= (byte)SignalSymbol.Hidden ? (SignalSymbol)b : SignalSymbol.Auto;
        }

        private static void WriteVector(BinaryWriter w, Vector3 v)
        {
            w.Write(v.x);
            w.Write(v.y);
            w.Write(v.z);
        }

        private static Vector3 ReadVector(BinaryReader r)
        {
            float x = r.ReadSingle();
            float y = r.ReadSingle();
            float z = r.ReadSingle();
            return new Vector3(x, y, z);
        }
    }
}
