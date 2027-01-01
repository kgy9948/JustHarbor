// 신호의 밤: 비춘 배에게 빛을 깜빡여 "기다려 / 가" 와 "서둘러" 를 시키고, 번호 순서대로 항구에 들인다.
using System;
using System.Collections.Generic;
using System.Linq;

namespace NowPlay
{
    internal sealed partial class Game
    {
        /// <summary>규칙의 번호. 배 · 빛 · 점수의 셈을 바꾸면 올려야 함 (다르면 옛 기록은 다시 볼 수 없음)</summary>
        public const int Rules = 1; public Craft Own; public bool Signal => Mode == 3 || Mode == 4 && Own.Signal;
        public double SigCd, Blink = 9; int _sig; public int Next = 1, Row, Wrong; readonly HashSet<int> _done = new HashSet<int>(); readonly Queue<int> _nos = new Queue<int>();
        /// <summary>신호를 보내느라 잠깐 꺼진 동안: 길게 한 번(기다려) · 짧게 두 번(서둘러)</summary>
        public bool Dark => Blink < 0.34 && (_sig == 1 || Blink < 0.11 || Blink > 0.22);
        public static readonly Night[] SigNights =
        {
            new Night { Title = "신호 배우기|Learning to Signal", Say = "배마다 번호가 있습니다. 비춘 배에게 신호를 보내 번호 순서대로 들이세요.|Every ship has a number. Signal the ships you light and bring them in by number.", Boats = 6, Rocks = 8, Gap = 2 },
            new Night { Title = "엇갈린 차례|Out of Turn", Say = "빛을 좁히면 한 척에게만, 넓히면 여러 척에게 한꺼번에 신호가 갑니다.|A narrow beam signals one ship, a wide one signals several at once.", Boats = 7, Ferries = 2, Rocks = 10, Gap = 3 },
            new Night { Title = "빠른 배, 느린 배|Fast and Slow", Say = "느린 여객선이 먼저라면 급행선을 기다리게 하세요.|If the slow ferry goes first, keep the courier waiting.", Boats = 6, Ferries = 3, Couriers = 3, Ghosts = 1, Rocks = 12, Gap = 3 },
            new Night { Title = "안개 속 차례|Order in the Fog", Say = "안개 속의 배에게는 신호가 닿지 않습니다.|Signals do not reach ships behind fog.", Boats = 7, Ferries = 3, Couriers = 4, Ghosts = 1, Rocks = 13, Fogs = 2, Gap = 4 },
            new Night { Title = "큰 선단|The Great Convoy", Say = "마지막 밤입니다. 네 척씩 몰려옵니다.|The last night. They come four at a time.", Boats = 8, Ferries = 4, Couriers = 6, Ghosts = 2, Rocks = 14, Fogs = 1, Gap = 4 },
        };
        /// <summary>몇 척씩 거의 함께 나타나고, 그 안에서 번호가 섞임. (신호의 밤에서 Gap = 한 무리의 배 수)</summary>
        void Convoys(List<Kind> l)
        {
            int size = Mode == 4 ? 3 : (int)N.Gap, no = 1; double at = 1; var ghosts = l.Count(k => k == Kind.Ghost); var q = l.Where(k => k != Kind.Ghost).ToList(); while (q.Count > 0)
            {
                int n = Math.Min(size, q.Count); var nos = Enumerable.Range(no, n).ToList(); no += n; double t = at; for (int i = 0; i < n; i++) { int j = _r.Int(nos.Count); _nos.Enqueue(nos[j]); nos.RemoveAt(j); _plan.Enqueue(new KeyValuePair<double, Kind>(t, q[i])); t += _r.Range(0.8, 2.6); } q.RemoveRange(0, n); at = t + (Mode == 4 ? Own.Gap * n * 0.9 : 5.2 * n + 1 - NightN * 0.5 * n); if (ghosts > 0 && q.Count > 0 && _r.Hit(0.6)) { ghosts--; _plan.Enqueue(new KeyValuePair<double, Kind>(at - 2, Kind.Ghost)); }
            }
        }
        /// <summary>빛 안의 배들에게 신호. 기다리는 배에게 "기다려" 를 다시 보내면 감</summary>
        void Send(int sig)
        {
            if (SigCd > 0) return; var l = Ships.Where(s => s.K != Kind.Ghost && !s.Safe && s.Sink <= 0 && Beam(s.P)).ToList(); SigCd = 0.7; _sig = sig; Blink = 0; if (l.Count == 0) { Cue("signone"); return; }
            bool hold = sig == 1 && l.Any(s => s.Order != 1); foreach (var s in l) { s.Know = Math.Max(s.Know, Memory); s.Order = sig == 2 ? 2 : hold ? 1 : 0; s.OrderT = sig == 2 ? 9 : 25; Cue("sig", s.P, 0, s.Order); }
        }
        void Arrived(int no) { _done.Add(no); while (_done.Contains(Next)) Next++; }
        double Docked(Ship s, double pt) { if (s.No == Next) { Row++; pt *= 1.5 + 0.1 * Math.Min(10, Row - 1); } else { Row = 0; Wrong++; pt *= 0.5; Cue("wrong", s.P, s.No, Next); } Arrived(s.No); return pt; }

        // ── 적어 두기: 입력을 정수로 바꿔 쓰고, 게임도 그 값으로 진행 (그래야 다시 볼 때 똑같음) ──
        static int Qi(double v, double k, double lim) => double.IsNaN(v) ? 0 : (int)Math.Round(Mth.Clamp(v, -lim, lim) * k);
        public static void Pack(Cmd c, int[] f) { f[0] = (c.Point ? 1 : 0) | (c.Horn ? 2 : 0) | (c.Flare ? 4 : 0) | (c.Sig & 3) << 3; f[1] = c.Point ? Qi(c.Aim, 1e6, 4) : 0; f[2] = Qi(c.Turn, 1000, 4); f[3] = Qi(c.Focus, 1000, 4); f[4] = Qi(c.Wheel, 100000, 200); f[5] = c.Flare ? Qi(c.At.X + 100, 10, 200) * 4096 + Qi(c.At.Y + 100, 10, 200) : 0; }
        public static Cmd Unpack(int[] f) => new Cmd { Point = (f[0] & 1) != 0, Horn = (f[0] & 2) != 0, Flare = (f[0] & 4) != 0, Sig = f[0] >> 3 & 3, Aim = f[1] / 1e6, Turn = f[2] / 1000.0, Focus = f[3] / 1000.0, Wheel = f[4] / 100000.0, At = (f[0] & 4) != 0 ? new V3((f[5] >> 12) / 10.0 - 100, (f[5] & 4095) / 10.0 - 100, 0) : default(V3) };
    }

    internal sealed partial class Bot
    {
        double Eta(Ship s) => (s.P - Game.Harbor).Len / s.D.Speed; /// <summary>차례보다 먼저 들어갈 것 같은 배</summary>
        bool Early(Ship s) { if (s.No <= _g.Next || s.Order == 1 || s.Order == 2) return false; double t = Eta(s); return t < 9 && _g.Ships.Any(o => o.No > 0 && o.No < s.No && !o.Safe && o.Sink <= 0 && Eta(o) + 2.5 > t); }
        void Talk(ref Cmd c) { if (_s == null || _g.SigCd > 0 || !_g.Beam(_s.P)) return; if (_s.Order == 1 ? _s.No == _g.Next : Early(_s)) c.Sig = 1; else if (_s.No == _g.Next && _s.Order == 0 && _skill > 0.8 && _s.Know > 1) c.Sig = 2; }
    }
}
