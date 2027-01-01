// 내 바다: 사람이 놓은 바위 · 안개 · 배 수. 짧은 글(코드)로 주고받으므로 읽을 때 개수와 자리를 모두 확인한다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NowPlay
{
    internal sealed class Craft
    {
        public const int MaxRocks = 30, MaxFogs = 5, MaxShips = 40; const string Tag = "JH1-";
        public struct Dot { public V3 P; public double R; } public readonly List<Dot> Rocks = new List<Dot>(), Fogs = new List<Dot>(); public int Boats = 8, Ferries = 2, Couriers = 2, Ghosts, Gap = 6; public bool Signal;
        public int Ships => Boats + Ferries + Couriers;
        /// <summary>바위를 놓을 수 있는 자리인가 (등대와 항구 둘레는 비워 둠)</summary>
        public static bool Fits(V3 p, double r) => Math.Abs(p.X) <= Game.HalfX - 3 && p.Y >= -15 && p.Y <= 33 && (p - Game.Tower).Len >= 11 + r && (p - Game.Harbor).Len >= 12 + r;
        static double Q(double v, double lo, double step) => lo + Math.Round((v - lo) / step) * step;
        public bool AddRock(V3 p, double r) { p = new V3(Q(p.X, -64, 0.5), Q(p.Y, -32, 0.5), 0); if (Rocks.Count >= MaxRocks || !Fits(p, r) || Rocks.Any(o => (o.P - p).Len < 1.5)) return false; Rocks.Add(new Dot { P = p, R = r }); return true; }
        public bool AddFog(V3 p, double r) { p = new V3(Q(Mth.Clamp(p.X, -34, 34), -64, 0.5), Q(Mth.Clamp(p.Y, -4, 28), -32, 0.5), 0); if (Fogs.Count >= MaxFogs || Fogs.Any(o => (o.P - p).Len < 3)) return false; Fogs.Add(new Dot { P = p, R = r }); return true; }
        /// <summary>p 에서 가장 가까운 것을 지움</summary>
        public bool Remove(V3 p) { int i = Rocks.FindIndex(o => (o.P - p).Len < o.R + 1.2); if (i >= 0) { Rocks.RemoveAt(i); return true; } i = Fogs.FindIndex(o => (o.P - p).Len < o.R * 0.7); if (i < 0) return false; Fogs.RemoveAt(i); return true; }
        /// <summary>아무렇게나 채움 (놓은 것을 바꿔 가며 고치는 출발점)</summary>
        public void Shuffle(ulong seed) { var r = new Rng(seed); Rocks.Clear(); Fogs.Clear(); int n = 8 + r.Int(13); for (int k = 0; k < 2000 && Rocks.Count < n; k++) { double q = 1.5 + r.Int(7) * 0.25; V3 p = new V3(r.Range(-43, 43), r.Range(-15, 31), 0); if (Rocks.All(o => (o.P - p).Len > o.R + q + 5.2)) AddRock(p, q); } for (int k = r.Int(4); k > 0; k--) AddFog(new V3(r.Range(-34, 34), r.Range(0, 28), 0), 7.5 + r.Int(7) * 0.5); }

        public byte[] Bytes()
        {
            var b = new List<byte> { 1, (byte)Boats, (byte)Ferries, (byte)Couriers, (byte)Ghosts, (byte)Gap, (byte)(Signal ? 1 : 0), (byte)Rocks.Count, (byte)Fogs.Count }; foreach (var o in Rocks.Concat(Fogs)) { b.Add((byte)Math.Round((o.P.X + 64) * 2)); b.Add((byte)Math.Round((o.P.Y + 32) * 2)); b.Add((byte)Math.Round(o.R * 20)); } return b.ToArray();
        }
        public static Craft From(byte[] b)
        {
            if (b == null || b.Length < 9 || b[0] != 1) throw new InvalidDataException(); var c = new Craft { Boats = b[1], Ferries = b[2], Couriers = b[3], Ghosts = b[4], Gap = b[5], Signal = (b[6] & 1) != 0 }; int nr = b[7], nf = b[8]; if (nr > MaxRocks || nf > MaxFogs || b.Length != 9 + 3 * (nr + nf) || c.Ships < 1 || c.Ships > MaxShips || c.Ghosts > 12 || c.Gap < 2 || c.Gap > 12) throw new InvalidDataException();
            for (int i = 0; i < nr + nf; i++) { V3 p = new V3(b[9 + i * 3] / 2.0 - 64, b[10 + i * 3] / 2.0 - 32, 0); double r = b[11 + i * 3] / 20.0; if (i < nr ? r < 1 || r > 4.5 || !c.AddRock(p, r) : r < 5 || r > 12 || !c.AddFog(p, r)) throw new InvalidDataException(); } return c;
        }
        public Craft Copy() => From(Bytes());
        static byte Sum(byte[] b) { uint h = 2166136261; foreach (byte q in b) h = unchecked((h ^ q) * 16777619); return (byte)(h ^ h >> 8 ^ h >> 16 ^ h >> 24); }
        /// <summary>주고받는 글</summary>
        public string Code { get { var b = Bytes(); return Tag + Convert.ToBase64String(b.Concat(new[] { Sum(b) }).ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_'); } }
        public static Craft Parse(string s)
        {
            s = new string((s ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray()); if (s.Length > 600 || !s.StartsWith(Tag, StringComparison.OrdinalIgnoreCase)) return null; try { s = s.Substring(Tag.Length).Replace('-', '+').Replace('_', '/'); var a = Convert.FromBase64String(s + new string('=', (4 - s.Length % 4) % 4)); if (a.Length < 10) return null; var b = a.Take(a.Length - 1).ToArray(); return Sum(b) == a[a.Length - 1] ? From(b) : null; } catch (FormatException) { return null; } catch (InvalidDataException) { return null; }
        }
    }
}
