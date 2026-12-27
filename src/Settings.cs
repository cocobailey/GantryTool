using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using ColossalFramework.IO;

namespace GantryTool
{
    /// <summary>
    /// Global mod options, stored in %LOCALAPPDATA%\Colossal Order\Cities_Skylines\GantryTool.xml.
    /// Post height and beam depth are defaults for NEW gantries (each gantry saves its own); the rest apply
    /// to every gantry immediately.
    /// </summary>
    [XmlRoot("GantryToolSettings")]
    public sealed class Settings
    {
        public float PostHeight = 7.5f;        // 1.0 setting (post height); no longer used
        public float HeightAboveRoad = 5.5f;   // beam underside above the highest road crossed, for new gantries
        public float BeamDepth = 1.5f;         // truss depth (new gantries)
        public float RoadClearance = 5.5f;     // 1.0 setting; only used to convert 1.0 gantries
        public float SignalSize = 1.2f;        // LED face edge (m), clamped to fit the truss
        public float TrussBrightness = 0.62f;  // grey level of the steel
        public float GuideGlow = DefaultGuideGlow; // how much guide signs without lamps light themselves at night, 0-0.6 (2.0 used 0.32)
        public const float DefaultGuideGlow = 0.08f;
        public float GridPadding = 128f;       // road search padding (m) for long modded segments
        public bool DebugLogging;              // per-lane scan details in the log
        public bool UseTmpeRestrictions = true; // TM:PE: banned lanes -> red X, bus-only lanes -> diamond
        public byte DefaultStyle = 1;          // SignStyle used by gantries set to "Default" (1 = Europe)
        public byte NewGantries;               // what a newly placed gantry starts with: Start* below
        public byte NewGantryType;             // GantryShape of a newly placed gantry
        public byte NewGantryLook;             // and what it's built from
        public bool NewNoRedXs;                // new gantries start with no red Xs on the back of signals
        public float NewSignSize = 1f;         // new guide signs' text and symbol size
        public bool AutoFillSigns = true;      // new guide signs start with the road's name and the next exit's
        public bool LiveRoadNames = true;      // and keep up when a road is renamed
        public string DefaultSignCountry = "";  // for cities that haven't chosen; empty = the country of the default signal style
        public int SlowTraffic = 30;           // speed signals start dropping when traffic is this far (%) under the limit
        public bool GuideTipSeen;              // the sign editor's first-use tip has been dismissed
        public byte Hotkey;                    // HotkeyListener.Choices: the shortcut that opens the tool
        public bool AlwaysShowButton;          // our floating button even when Unified UI has one
        public string LastSeenNotes = "";      // "what's new" release the player has closed
        public bool CompressGuideSigns = true;  // guide sign pictures in the game's compressed texture format: about a quarter of the memory
        public List<string> ColourPresets = new List<string>();  // the player's saved colours ("#rrggbb"), newest first
        public const int MaxColourPresets = 12;

        public const byte StartAsk = 0;        // bare, with the gantry panel open to choose
        public const byte StartLaneSignals = 1;
        public const byte StartGuideSigns = 2; // no lane signals, and straight into a new guide sign

        /// <summary>Whether a settings file existed when the game started (1.0 only wrote one after an option change).</summary>
        [XmlIgnore]
        public static bool FileExisted;

        private static Settings _current;

        public static Settings Current
        {
            get
            {
                if (_current == null)
                {
                    _current = Load();
                }

                return _current;
            }
        }

        private static string FilePath => Path.Combine(DataLocation.localApplicationData, "GantryTool.xml");

        private static Settings Load()
        {
            try
            {
                FileExisted = File.Exists(FilePath);
                if (FileExisted)
                {
                    using (var reader = new StreamReader(FilePath))
                    {
                        var s = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(reader);
                        Log.Info("Settings loaded from " + FilePath);
                        return s;
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("Settings load failed; using defaults", e);
            }

            return new Settings();
        }

        public void Save()
        {
            try
            {
                using (var writer = new StreamWriter(FilePath))
                {
                    new XmlSerializer(typeof(Settings)).Serialize(writer, this);
                }
            }
            catch (Exception e)
            {
                Log.Error("Settings save failed", e);
            }
        }
    }
}
