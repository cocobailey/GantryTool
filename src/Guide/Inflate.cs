using System;
using System.IO;

namespace GantryTool.Guide
{
    /// <summary>
    /// Unpacks raw Deflate data (RFC 1951), for the big Korean, Chinese and Japanese fonts. .NET's own DeflateStream needs
    /// a native library that not every copy of the game has.
    /// </summary>
    public static class Inflate
    {
        private static readonly int[] LengthBase = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258 };
        private static readonly int[] LengthBits = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0 };
        private static readonly int[] DistanceBase = { 1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577 };
        private static readonly int[] DistanceBits = { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13 };
        private static readonly int[] CodeOrder = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };

        /// <summary>A Huffman code: how many symbols have each length, and the symbols in order.</summary>
        private sealed class Code
        {
            public readonly int[] Count = new int[16];
            public readonly int[] Symbol;

            public Code(int[] lengths, int from, int n)
            {
                Symbol = new int[n];
                for (int i = 0; i < n; i++)
                {
                    Count[lengths[from + i]]++;
                }

                Count[0] = 0;
                var at = new int[16];
                for (int i = 1; i < 15; i++)
                {
                    at[i + 1] = at[i] + Count[i];
                }

                for (int i = 0; i < n; i++)
                {
                    if (lengths[from + i] != 0)
                    {
                        Symbol[at[lengths[from + i]]++] = i;
                    }
                }
            }
        }

        private sealed class Reader
        {
            public byte[] In;
            public int At, Held, Bits;

            public int Take(int n)
            {
                while (Bits < n)
                {
                    if (At >= In.Length)
                    {
                        throw new InvalidDataException("Packed data ends early");
                    }

                    Held |= In[At++] << Bits;
                    Bits += 8;
                }

                int v = Held & ((1 << n) - 1);
                Held >>= n;
                Bits -= n;
                return v;
            }

            public int Next(Code c)
            {
                int code = 0, first = 0, index = 0;
                for (int len = 1; len <= 15; len++)
                {
                    code |= Take(1);
                    int count = c.Count[len];
                    if (code - count < first)
                    {
                        return c.Symbol[index + (code - first)];
                    }

                    index += count;
                    first = (first + count) << 1;
                    code <<= 1;
                }

                throw new InvalidDataException("Bad code in packed data");
            }
        }

        /// <summary>Unpacks <paramref name="packed"/>, which must come to exactly <paramref name="length"/> bytes.</summary>
        public static byte[] Unpack(byte[] packed, int length)
        {
            var r = new Reader { In = packed };
            var result = new byte[length];
            int o = 0;
            bool last;
            do
            {
                last = r.Take(1) == 1;
                int kind = r.Take(2);
                if (kind == 0)
                {
                    r.Held = r.Bits = 0;
                    int n = packed[r.At] | (packed[r.At + 1] << 8);
                    r.At += 4;
                    Array.Copy(packed, r.At, result, o, n);
                    r.At += n;
                    o += n;
                    continue;
                }

                Code literals, distances;
                Codes(r, kind, out literals, out distances);
                for (;;)
                {
                    int s = r.Next(literals);
                    if (s < 256)
                    {
                        result[o++] = (byte)s;
                    }
                    else if (s == 256)
                    {
                        break;
                    }
                    else
                    {
                        int n = LengthBase[s - 257] + r.Take(LengthBits[s - 257]);
                        int d = r.Next(distances);
                        int back = DistanceBase[d] + r.Take(DistanceBits[d]);
                        for (; n > 0; n--, o++)
                        {
                            result[o] = result[o - back];
                        }
                    }
                }
            }
            while (!last);

            if (o != length)
            {
                throw new InvalidDataException("Packed data came to " + o + " bytes, not " + length);
            }

            return result;
        }

        private static void Codes(Reader r, int kind, out Code literals, out Code distances)
        {
            if (kind == 1)
            {
                var fixedLengths = new int[318];
                for (int i = 0; i < 318; i++)
                {
                    fixedLengths[i] = i < 144 ? 8 : i < 256 ? 9 : i < 280 ? 7 : i < 288 ? 8 : 5;
                }

                literals = new Code(fixedLengths, 0, 288);
                distances = new Code(fixedLengths, 288, 30);
                return;
            }

            if (kind != 2)
            {
                throw new InvalidDataException("Bad block in packed data");
            }

            int nl = r.Take(5) + 257, nd = r.Take(5) + 1, nc = r.Take(4) + 4;
            var lengths = new int[nl + nd < 19 ? 19 : nl + nd];
            for (int i = 0; i < nc; i++)
            {
                lengths[CodeOrder[i]] = r.Take(3);
            }

            var codes = new Code(lengths, 0, 19);
            Array.Clear(lengths, 0, lengths.Length);
            for (int i = 0; i < nl + nd;)
            {
                int s = r.Next(codes);
                if (s < 16)
                {
                    lengths[i++] = s;
                    continue;
                }

                int value = s == 16 ? lengths[i - 1] : 0;
                for (int n = s == 16 ? 3 + r.Take(2) : s == 17 ? 3 + r.Take(3) : 11 + r.Take(7); n > 0; n--)
                {
                    lengths[i++] = value;
                }
            }

            literals = new Code(lengths, 0, nl);
            distances = new Code(lengths, nl, nd);
        }
    }
}
