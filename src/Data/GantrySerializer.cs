using System;
using System.Collections.Generic;
using ICities;

namespace GantryTool.Data
{
    /// <summary>
    /// Stores gantries in the savegame. The encoding lives in <see cref="GantryData"/>: a legacy block in the
    /// 1.0 format (so 1.0 can still load saves made by newer versions) plus an extension block for everything
    /// added later. Only placement and settings are saved; meshes, lanes and signals are always recomputed.
    ///
    /// OnSaveData runs on the simulation thread (SimulationManager.Data.Serialize), OnLoadData during
    /// loading (SimulationManager.LateUpdateData) — neither may touch Unity objects.
    /// </summary>
    public sealed class GantrySerializer : SerializableDataExtensionBase
    {
        public override void OnSaveData()
        {
            try
            {
                var gantries = new List<Gantry>();
                GantryManager.GetAll(gantries);

                byte[] legacy = GantryData.WriteLegacy(gantries, GantryManager.Lock);
                byte[] ext = GantryData.WriteExt(gantries, GantryManager.Lock);
                serializableDataManager.SaveData(GantryData.LegacyKey, legacy);
                serializableDataManager.SaveData(GantryData.ExtKey, ext);
                SaveExtraHeads(gantries);
                SaveGuideSigns(gantries);
                SaveGuidePictures(gantries);
                SaveLiveSigns(gantries);
                SaveCustomSigns(gantries);
                Log.Info("Saved " + gantries.Count + " gantries (" + legacy.Length + " + " + ext.Length + " bytes, v" +
                         GantryData.LegacyVersion + " + ext v" + GantryData.ExtVersion + ")");
            }
            catch (Exception e)
            {
                Log.Error("OnSaveData failed; gantries not saved", e);
            }
        }

        /// <summary>Custom signs in use go under their own key, so a problem there can never touch the gantries.</summary>
        private void SaveCustomSigns(List<Gantry> gantries)
        {
            try
            {
                HashSet<ushort> used = CustomSigns.UsedIds(gantries, GantryManager.Lock);
                byte[] custom = CustomSigns.Write(CustomSigns.All(), used);
                serializableDataManager.SaveData(CustomSigns.Key, custom);
                if (used.Count > 0)
                {
                    Log.Info("Saved " + used.Count + " custom signs (" + custom.Length + " bytes)");
                }
            }
            catch (Exception e)
            {
                Log.Error("Saving custom signs failed", e);
            }
        }

        /// <summary>Extra heads go under their own key too, so versions without them still load everything else.</summary>
        private void SaveExtraHeads(List<Gantry> gantries)
        {
            try
            {
                byte[] heads = ExtraHeadData.Write(gantries, GantryManager.Lock);
                serializableDataManager.SaveData(ExtraHeadData.Key, heads);
            }
            catch (Exception e)
            {
                Log.Error("Saving extra signal heads failed", e);
            }
        }

        /// <summary>Guide sign pictures go under their own key too, so a problem there can never touch the gantries.</summary>
        private void SaveGuidePictures(List<Gantry> gantries)
        {
            try
            {
                HashSet<string> used = GantryTool.Guide.GuidePictures.UsedIds(gantries, GantryManager.Lock);
                byte[] pictures = GantryTool.Guide.GuidePictures.Write(used);
                serializableDataManager.SaveData(GantryTool.Guide.GuidePictures.Key, pictures);
                if (used.Count > 0)
                {
                    Log.Info("Saved " + used.Count + " guide sign pictures (" + pictures.Length + " bytes)");
                }
            }
            catch (Exception e)
            {
                Log.Error("Saving guide sign pictures failed", e);
            }
        }

        /// <summary>Live signs under their own key too, so a problem there can never touch the gantries.</summary>
        private void SaveLiveSigns(List<Gantry> gantries)
        {
            try
            {
                serializableDataManager.SaveData(LiveSigns.Key, LiveSigns.Write(gantries, GantryManager.Lock));
                serializableDataManager.SaveData(GantryTool.Detect.SpeedZones.Key, GantryTool.Detect.SpeedZones.Write(gantries, GantryManager.Lock));
            }
            catch (Exception e)
            {
                Log.Error("Saving live signs failed", e);
            }
        }

        private void LoadLiveSigns(List<Gantry> loaded)
        {
            try
            {
                string error;
                LiveSigns.Apply(serializableDataManager.LoadData(LiveSigns.Key), loaded, out error);
                if (error != null)
                {
                    Log.Warn("Live signs: " + error);
                }

                GantryTool.Detect.SpeedZones.Read(serializableDataManager.LoadData(GantryTool.Detect.SpeedZones.Key), loaded, out error);
                if (error != null)
                {
                    Log.Warn("Real speed limits: " + error);
                }
            }
            catch (Exception e)
            {
                Log.Error("Loading live signs failed; those signals show their own signs", e);
            }
        }

        private void LoadGuidePictures()
        {
            try
            {
                GantryTool.Guide.GuidePictures.Decoder = GantryTool.Render.ImageImport.Decode;
                string error;
                int added = GantryTool.Guide.GuidePictures.Read(serializableDataManager.LoadData(GantryTool.Guide.GuidePictures.Key), out error);
                if (error != null)
                {
                    Log.Warn("Guide sign pictures: " + error);
                }

                if (added > 0)
                {
                    Log.Info("Loaded " + added + " guide sign pictures");
                }
            }
            catch (Exception e)
            {
                Log.Error("Loading guide sign pictures failed; those signs show without them", e);
            }
        }

        private void SaveGuideSigns(List<Gantry> gantries)
        {
            try
            {
                serializableDataManager.SaveData(GuideData.Key, GuideData.Write(gantries, GantryManager.Lock));
                serializableDataManager.SaveData(GantryTool.Guide.GuideThemes.Key, GantryTool.Guide.GuideThemes.Write());
            }
            catch (Exception e)
            {
                Log.Error("Saving guide signs failed", e);
            }
        }

        private void LoadGuideSigns(List<Gantry> loaded)
        {
            try
            {
                string error;
                GantryTool.Guide.GuideThemes.Read(serializableDataManager.LoadData(GantryTool.Guide.GuideThemes.Key));
                int added = GuideData.Apply(serializableDataManager.LoadData(GuideData.Key), loaded, out error);
                if (error != null)
                {
                    Log.Warn("Guide signs: " + error);
                }

                if (added > 0)
                {
                    Log.Info("Loaded " + added + " guide signs");
                }
            }
            catch (Exception e)
            {
                Log.Error("Loading guide signs failed; the gantries load without them", e);
            }
        }

        private void LoadExtraHeads(List<Gantry> loaded)
        {
            try
            {
                string error;
                int added = ExtraHeadData.Apply(serializableDataManager.LoadData(ExtraHeadData.Key), loaded, out error);
                if (error != null)
                {
                    Log.Warn("Extra signal heads: " + error);
                }

                if (added > 0)
                {
                    Log.Info("Loaded " + added + " extra signal heads");
                }
            }
            catch (Exception e)
            {
                Log.Error("Loading extra signal heads failed; the gantries load without them", e);
            }
        }

        private void LoadCustomSigns()
        {
            try
            {
                string error;
                List<CustomSign> signs = CustomSigns.Read(serializableDataManager.LoadData(CustomSigns.Key), out error);
                if (error != null)
                {
                    Log.Warn("Custom signs: " + error);
                }

                CustomSigns.ReplaceAll(signs);
                if (signs.Count > 0)
                {
                    Log.Info("Loaded " + signs.Count + " custom signs");
                }
            }
            catch (Exception e)
            {
                Log.Error("Loading custom signs failed; those heads show blank", e);
                CustomSigns.Clear();
            }
        }

        public override void OnLoadData()
        {
            LoadCustomSigns();
            LoadGuidePictures();

            var loaded = new List<Gantry>();
            try
            {
                byte[] legacy = serializableDataManager.LoadData(GantryData.LegacyKey);
                if (legacy == null || legacy.Length == 0)
                {
                    Log.Info("No gantry data in this save");
                }
                else
                {
                    int version;
                    string error;
                    loaded = GantryData.ReadLegacy(legacy, out version, out error);
                    if (error != null)
                    {
                        // Keep whatever was read before the failure rather than losing everything.
                        Log.Error("Gantry data: " + error);
                    }

                    Log.Info("Loaded " + loaded.Count + " gantries (v" + version + ")");

                    byte[] ext = serializableDataManager.LoadData(GantryData.ExtKey);
                    string extError;
                    int applied = GantryData.ApplyExt(ext, loaded, out extError);
                    if (extError != null)
                    {
                        Log.Warn("Gantry extension data: " + extError);
                    }

                    if (ext != null && ext.Length > 0)
                    {
                        Log.Info("Per-gantry settings for " + applied + " of " + loaded.Count + " gantries");
                    }

                    int rampSigns = 0;
                    foreach (Gantry g in loaded)
                    {
                        foreach (SignalOverride o in g.Overrides)
                        {
                            rampSigns += (o.Minus == SignalSymbol.RampMetered ? 1 : 0) + (o.Plus == SignalSymbol.RampMetered ? 1 : 0);
                        }
                    }

                    Log.Info("Ramp metering signs in this save: " + rampSigns);

                    LoadExtraHeads(loaded);
                    LoadGuideSigns(loaded);
                    LoadLiveSigns(loaded);
                }
            }
            catch (Exception e)
            {
                Log.Error("OnLoadData failed after " + loaded.Count + " gantries", e);
            }

            try
            {
                GantryManager.ReplaceAll(loaded);
            }
            catch (Exception e)
            {
                Log.Error("ReplaceAll failed", e);
            }
        }
    }
}
