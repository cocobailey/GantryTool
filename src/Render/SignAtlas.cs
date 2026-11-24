using System.Collections.Generic;
using GantryTool.Data;
using UnityEngine;

namespace GantryTool.Render
{
    public enum TileKind
    {
        Lane,      // one of the 1.0 lane signs (row 1, unchanged since 1.0)
        Housing,   // plain housing colour for the box sides
        Empty,
        Speed,     // speed limit; Shown = number on the sign in the style's units
        Pictogram, // warning or restriction sign
        Lamp,      // beacon lens (BC speed signs, ramp metering signs); Shown = 1 when lit
        RampSign,  // printed RAMP METERED WHEN FLASHING panel
        Custom     // player-made sign; Shown = CustomSigns id
    }

    public struct TileSpec
    {
        public TileKind Kind;
        public SignalSymbol Symbol;
        public int Shown;
    }

    /// <summary>
    /// Layout of one style's sign atlas: 8 columns of 256 px tiles, row by row from the bottom of the texture.
    /// Row 1 is the 1.0 layout (Open, Closed, Merge left, Merge right, Reserved, Blank, housing) plus one newer sign, so
    /// the 1.0 signs keep their exact pixels; the style's speed limits follow.
    /// </summary>
    public sealed class SignAtlas
    {
        public const int Tile = 256;
        public const int Columns = 8;
        public const int HousingTile = 6;
        private const int BlankTile = 5;

        public readonly SignStyle Style;
        public readonly bool Mph;
        public readonly List<TileSpec> Tiles = new List<TileSpec>();
        private readonly Dictionary<int, int> _speedTile = new Dictionary<int, int>();
        private readonly Dictionary<SignalSymbol, int> _pictogramTile = new Dictionary<SignalSymbol, int>();
        private readonly Dictionary<SignalSymbol, int> _extraLaneTile = new Dictionary<SignalSymbol, int>();
        private readonly Dictionary<ushort, int> _customTile = new Dictionary<ushort, int>();

        /// <summary>The custom sign library revision this atlas was laid out for.</summary>
        public readonly int CustomRevision;

        /// <summary>Beacon lens tiles (unlit / lit).</summary>
        /// <summary>One tile holding the beacon and flasher lenses, a quarter each: unlit, lit amber, lit red.</summary>
        public readonly int LampTile;

        /// <summary>The printed ramp metering sign.</summary>
        public readonly int RampTile;

        public int Width => Tile * Columns;
        public int Rows => (Tiles.Count + Columns - 1) / Columns;

        /// <summary>Texture height: rows rounded up to a power of two (mip chains want power-of-two sizes).</summary>
        public int Height
        {
            get
            {
                int h = Tile;
                while (h < Rows * Tile)
                {
                    h *= 2;
                }

                return h;
            }
        }

        private SignAtlas(SignStyle style)
        {
            Style = style;
            CustomRevision = CustomSigns.Revision;
            Mph = SignStyles.UsesMph(style);

            // Row 1: exactly the 1.0 atlas.
            for (int s = (int)SignalSymbol.Arrow; s <= (int)SignalSymbol.Blank; s++)
            {
                Tiles.Add(new TileSpec { Kind = TileKind.Lane, Symbol = (SignalSymbol)s });
            }

            Tiles.Add(new TileSpec { Kind = TileKind.Housing });

            // The last slot of row 1 was never used; it keeps the texture a size smaller for most styles.
            _extraLaneTile[SignalSymbol.ExitLeft] = Tiles.Count;
            Tiles.Add(new TileSpec { Kind = TileKind.Lane, Symbol = SignalSymbol.ExitLeft });

            // Lane signs only some styles have.
            if (SignCatalog.IsAvailable(style, SignalSymbol.YellowCross))
            {
                _extraLaneTile[SignalSymbol.YellowCross] = Tiles.Count;
                Tiles.Add(new TileSpec { Kind = TileKind.Lane, Symbol = SignalSymbol.YellowCross });
            }

            _extraLaneTile[SignalSymbol.ExitRight] = Tiles.Count;
            Tiles.Add(new TileSpec { Kind = TileKind.Lane, Symbol = SignalSymbol.ExitRight });

            // Speed limits in the style's units.
            foreach (int v in SpeedUnits.Values(Mph))
            {
                _speedTile[v] = Tiles.Count;
                Tiles.Add(new TileSpec { Kind = TileKind.Speed, Symbol = SignalSymbol.SpeedLimit, Shown = v });
            }

            // Beacon lenses: every style has the ramp metering sign, which carries two.
            // Beacon and flasher lenses: every style has the ramp metering sign, which carries two. One tile, in quarters,
            // so a red lens (UK flashers on a red cross) costs no texture space.
            LampTile = Tiles.Count;
            Tiles.Add(new TileSpec { Kind = TileKind.Lamp });

            // Warnings and restrictions this style has.
            foreach (SignDef def in SignCatalog.All)
            {
                if ((def.Category == SignCategory.Warning || def.Category == SignCategory.Restriction) &&
                    def.Symbol != SignalSymbol.RampMetered && SignCatalog.IsAvailable(style, def.Symbol))
                {
                    _pictogramTile[def.Symbol] = Tiles.Count;
                    Tiles.Add(new TileSpec { Kind = TileKind.Pictogram, Symbol = def.Symbol });
                }
            }

            RampTile = Tiles.Count;
            Tiles.Add(new TileSpec { Kind = TileKind.RampSign, Symbol = SignalSymbol.RampMetered });

            // Custom signs, after everything else (so nothing above moves when the library changes).
            foreach (CustomSign c in CustomSigns.All())
            {
                _customTile[c.Id] = Tiles.Count;
                Tiles.Add(new TileSpec { Kind = TileKind.Custom, Shown = c.Id });
            }
        }

        public static SignAtlas For(SignStyle style)
        {
            return new SignAtlas(style);
        }

        /// <summary>The tile showing a resolved face sign (anything without a tile draws as Blank).</summary>
        public int TileOf(FaceSign f)
        {
            // Signs this style doesn't have show its nearest equivalent; the face keeps its own sign.
            f = new FaceSign(SignCatalog.Fallback(Style, f.Symbol), f.Value);
            int s = (int)f.Symbol;
            if (s >= (int)SignalSymbol.Arrow && s <= (int)SignalSymbol.Blank)
            {
                return s - 1;
            }

            int tile;
            if (_pictogramTile.TryGetValue(f.Symbol, out tile) || _extraLaneTile.TryGetValue(f.Symbol, out tile))
            {
                return tile;
            }

            if (f.Symbol == SignalSymbol.RampMetered)
            {
                return RampTile;
            }

            if (f.Symbol == SignalSymbol.Custom)
            {
                return _customTile.TryGetValue(f.Value, out tile) ? tile : BlankTile;
            }

            if (f.Symbol == SignalSymbol.SpeedLimit)
            {
                if (_speedTile.TryGetValue(SpeedUnits.Display(f.Value, Mph), out tile))
                {
                    return tile;
                }
            }

            return BlankTile;
        }

        /// <summary>UV rect of a tile (x, y, width, height).</summary>
        public enum Lens { Off, Amber, Red }

        /// <summary>A lens's quarter of <see cref="LampTile"/>, pulled in a little so neighbouring quarters don't bleed in.</summary>
        public Rect LensRect(Lens lens)
        {
            Rect t = TileRect(LampTile);
            float w = t.width * 0.5f, h = t.height * 0.5f;
            int qx = lens == Lens.Amber ? 1 : 0, qy = lens == Lens.Red ? 1 : 0;
            float ix = w * 0.04f, iy = h * 0.04f;
            return new Rect(t.x + qx * w + ix, t.y + qy * h + iy, w - 2f * ix, h - 2f * iy);
        }

        public Rect TileRect(int tile)
        {
            float h = (float)Tile / Height;
            return new Rect((tile % Columns) / (float)Columns, (tile / Columns) * h, 1f / Columns, h);
        }
    }
}
