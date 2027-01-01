// 다시 보기 · 그 자리에서 이어 하기 · 내 바다 고치기 · 신호의 밤 표시
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NowKit;

namespace NowPlay
{
    internal sealed partial class Play
    {
        const string TapeApp = "JustHarbor"; Tape _tape, _src; public Tape LastTape; Replay _rp; bool _practice; public bool Practice => _practice; int _srcAt; bool _then; List<int> _marks = new List<int>(); readonly int[] _f = new int[Tape.Fields]; Craft _own; Seas.Sea _sea; readonly List<double> _run = new List<double>(); string _diff; double _slow = 1; string _home = "main";

        // ── 기록하기 ──
        static Tape NewTape(int mode, ulong seed, int night, Craft own) { using (var ms = new MemoryStream()) { var w = new BinaryWriter(ms); w.Write((byte)mode); w.Write(seed); w.Write((byte)night); var b = own == null ? new byte[0] : own.Bytes(); w.Write((byte)b.Length); w.Write(b); w.Flush(); return new Tape { App = TapeApp, Rules = Game.Rules, Key = "m" + mode, Head = ms.ToArray() }; } }
        static Game FromHead(Tape t)
        {
            if (t.Rules != Game.Rules) throw new InvalidDataException(); using (var r = new BinaryReader(new MemoryStream(t.Head))) { int mode = r.ReadByte(); ulong seed = r.ReadUInt64(); int night = r.ReadByte(), n = r.ReadByte(); var b = r.ReadBytes(n); if (mode > 4 || night > 60 || b.Length != n) throw new InvalidDataException(); return new Game(mode, seed, night, mode == 4 ? Craft.From(b) : null); }
        }
        void Do(Cmd c) { Game.Pack(c, _f); if (!_attract) _tape?.Tick(_f); G1.Step(Game.Unpack(_f)); }
        void EndTape(bool best) { LastTape = _tape; _tape = null; if (LastTape == null || LastTape.Ticks < 120 * 15) { LastTape = null; return; } LastTape.Name = PlayerName; LastTape.Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"); LastTape.Score = (long)G1.Score; LastTape.Time = G1.Time; Shelf.Keep(LastTape, best && G1.Mode != 4); }
        /// <summary>밤이 끝날 때마다 최고 기록을 낸 판의 같은 밤과 견줌</summary>
        void Dawned() { _diff = null; if (_practice || _rp != null || G1.Mode == 0 && _night0 > 0 || G1.Mode == 4) return; _run.Add(G1.Score); var p = Store.Pace(G1.Mode); if (p == null || p.Length < _run.Count) return; double d = G1.Score - p[_run.Count - 1]; _diff = d >= 0 ? T("최고 기록보다 +" + d.ToString("N0"), d.ToString("N0") + " ahead of your best") : T("최고 기록보다 −" + (-d).ToString("N0"), (-d).ToString("N0") + " behind your best"); }

        // ── 다시 보기 ──
        public static bool Playable(Tape t) => t.Rules == Game.Rules; public static string ModeName(int m) => m == 0 ? T("일곱 밤", "Seven Nights") : m == 1 ? T("끝없는 밤", "Endless Nights") : m == 2 ? T("오늘의 밤", "Tonight's Sea") : m == 3 ? T("신호의 밤", "Signal Nights") : T("내 바다", "My Sea"); public static string NameOf(Tape t) => t.Key.Length == 2 && t.Key[1] >= '0' && t.Key[1] <= '4' ? ModeName(t.Key[1] - '0') : "—";
        /// <summary>at 걸음으로 옮겨서 보기 시작. take = 도착하면 바로 이어 하기</summary>
        public void Watch(Tape t, int at = 0, bool take = false)
        {
            if (t == null) return; if (!Playable(t)) { Toast(T("다른 버전에서 만든 기록이라 볼 수 없습니다", "This recording was made by a different version")); return; } Record(); _home = Ui.Page == "tapes" ? "tapes" : Ui.Page == "over" ? "over" : "main"; _attract = false; _practice = false; _tape = null; _src = t; _marks = t.Find(2); _then = take; _bigT = 9; _overT = 0; _rp = null;
            var rp = new Replay(t, Game.Dt, () => { G1 = FromHead(t); _sc.Reset(); _shown = 0; }, f => { _aimWas = G1.Aim; G1.Step(Game.Unpack(f)); if (_rp == null || _rp.Seeking) G1.Cues.Clear(); else Cues(); }, (c, a) => { if (c == 1) G1.Pick(a); }); _rp = rp; if (at > 0) rp.Seek(at); Ui.Set("tape"); In.Active = false; ResetClock(); Snds?.Song(1); Snd("ok");
        }
        public void WatchLast() => Watch(LastTape); public int LossAt { get { if (LastTape == null) return -1; if (_lossOf != LastTape) { _lossOf = LastTape; var l = LastTape.Find(2); _loss = l.Count > 0 ? l[l.Count - 1] : -1; } return _loss; } } Tape _lossOf; int _loss;
        /// <summary>마지막으로 잃은 배의 12초 전부터 이어 함</summary>
        public void TakeLast() { if (LossAt >= 0) Watch(LastTape, Math.Max(0, LossAt - 120 * 12), true); } public void TakeSame() => Watch(_src, _srcAt, true); public bool CanSame => _src != null;
        void RunTape(double dt) { _rp.Run(dt); _acc = _rp.Alpha * Game.Dt; if (_then && !_rp.Seeking) { _then = false; TakeOver(); } }
        public void TakeOver()
        {
            if (_rp == null || _rp.Seeking) return; if (G1.Over || _rp.Bad) { Toast(T("끝난 자리입니다. 조금 앞으로 옮겨 보세요", "The watch has ended here. Go back a little")); return; } _srcAt = _rp.Tick; _tape = _src.Cut(_rp.Tick); _rp = null; _practice = true; _saved = false; Rank = 0; _acc = 0; _overT = 0; _bias = 0; _point = true; _slow = 0; _bot = null; if (G1.Offer != null) { Ui.Set("offer"); return; } Ui.Set("play"); In.Active = true; ResetClock(); Snd("ok");
        }
        public void TapeExit() { _rp = null; _tape = null; G1 = null; _practice = false; Ui.Set("main"); string h = _home; Attract(); if (h == "tapes") Ui.Stack("main", "records", "tapes"); Snd("back"); }
        public Replay Rp => _rp; public IList<int> Marks => _marks; public string TapeTitle => NameOf(_src) + "  ·  " + _src.Score.ToString("N0") + (_src.Name == "" ? "" : "  ·  " + _src.Name);
        protected override bool PageKey(Keys k, bool repeat)
        {
            if (Ui.Page == "edit" && k == Keys.Delete) { EditAt(_mp.X, _mp.Y, true); return true; } if (Ui.Page != "tape" || _rp == null) return false; switch (k) { case Keys.Space: if (!repeat) NowPlay.Menu.TapeToggle(_rp); return true; case Keys.Left: _rp.Seek(_rp.Tick - 600); return true; case Keys.Right: _rp.Seek(_rp.Tick + 600); return true; case Keys.Up: _rp.Faster(1); return true; case Keys.Down: _rp.Faster(-1); return true; case Keys.Enter: if (!repeat) TakeOver(); return true; } return false;
        }

        // ── 내 바다 ──
        public Craft Draft; public int Tool, EditIx = -1; bool _redo; ulong _mix = (ulong)DateTime.Now.Ticks; public bool Blocked; static readonly double[] ToolR = { 1.6, 2.8, 9 };
        public void EditSea(int ix) { EditIx = ix; Draft = ix >= 0 ? Seas.All[ix].C.Copy() : new Craft(); if (ix < 0) Draft.Shuffle(++_mix); _attract = true; _bot = null; Redraft(); Ui.Go("edit"); }
        public void Redraft() { _redo = true; } public void MixDraft() { Draft.Shuffle(++_mix); Redraft(); Snd("ok"); }
        void EditTick()
        {
            if (Draft == null) return; if (_redo || G1.Phase != "edit") { _redo = false; G1 = new Game(4, 1, 0, Draft.Copy()); Blocked = !G1.AllReach(); G1.Phase = "edit"; G1.Cues.Clear(); } var p = Pick(_mp.X, _mp.Y); bool on = _mp.X > PanelW(D.W, UiS(D.W, D.H)); if (!on) { _sc.MarkR = 0; return; } _sc.MarkP = p; if (Tool == 3) { _sc.MarkR = 1.2; _sc.MarkC = 0xFF6050; } else { _sc.MarkR = ToolR[Tool]; _sc.MarkC = Tool == 2 || Craft.Fits(p, ToolR[Tool]) ? 0x7CF5B0u : 0xFF6050u; }
        }
        void EditAt(float mx, float my, bool remove) { if (Draft == null || mx <= PanelW(D.W, UiS(D.W, D.H))) return; var p = Pick(mx, my); bool ok = remove || Tool == 3 ? Draft.Remove(p) : Tool == 2 ? Draft.AddFog(p, ToolR[2]) : Draft.AddRock(p, ToolR[Tool]); Snd(ok ? "ok" : "horncd"); if (ok) Redraft(); }
        protected override void OnMouseDown(MouseEventArgs e) { if (Ui != null && Ui.Page == "edit" && e.X > PanelW(D.W, UiS(D.W, D.H))) { _mp = e.Location; if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right) EditAt(e.X, e.Y, e.Button == MouseButtons.Right); return; } base.OnMouseDown(e); }
        /// <summary>고치기를 끝냄. save = 목록에 둠</summary>
        public int EditDone(bool save) { _sc.MarkR = 0; var d = Draft; Draft = null; if (save && d != null) { if (EditIx >= 0) { if (Seas.All[EditIx].C.Code != d.Code) { Seas.All[EditIx].C = d; Seas.All[EditIx].Best = 0; } } else if (Seas.All.Count < Seas.Max) { Seas.All.Add(new Seas.Sea { Name = T("내 바다 ", "My sea ") + (Seas.All.Count + 1), C = d }); EditIx = Seas.All.Count - 1; } Seas.Save(); } Attract(); return EditIx; }
        public void StartSea(int ix) { var s = Seas.All[ix]; if (!new Game(4, 1, 0, s.C).AllReach()) { Toast(T("바위에 막혀 항구까지 갈 수 없는 배가 있습니다", "Some ships cannot reach the harbour past these rocks")); return; } Start(4, 0, s.C.Copy()); _sea = s; }
        public void NameSea(int ix) => Dialog(() => { string n = Dialogs.Input(this, T("바다 이름 (20자까지)", "Name of this sea (up to 20 characters)"), Seas.All[ix].Name, App); if (n == null || n.Trim() == "") return; Seas.All[ix].Name = Seas.Clean(n); Seas.Save(); });
        public void CodeSea(int ix) => Dialog(() => Dialogs.Input(this, T("이 글을 복사해 친구에게 보내세요. 받은 사람은 ‘글로 가져오기’에 붙여 넣으면 됩니다.", "Copy this text and send it to a friend. They paste it into “Add from text”."), Seas.All[ix].C.Code, App));
        public void AddSea() => Dialog(() => { string c = Dialogs.Input(this, T("받은 글을 붙여 넣으세요 (JH1- 로 시작)", "Paste the text you were given (starts with JH1-)"), "", App); if (c == null || c.Trim() == "") return; var s = Craft.Parse(c); if (s == null) { Toast(T("읽을 수 없는 글입니다. 빠진 글자가 없는지 확인하세요", "That text cannot be read. Check that nothing is missing")); return; } if (Seas.All.Count >= Seas.Max) return; Seas.All.Add(new Seas.Sea { Name = T("받은 바다 ", "Shared sea ") + (Seas.All.Count + 1), C = s }); Seas.Save(); Toast(T("추가했습니다", "Added")); });
        public void DropSea(int ix) => Dialog(() => { if (!Dialogs.Confirm(this, T("‘" + Seas.All[ix].Name + "’ 바다를 삭제할까요?", "Delete “" + Seas.All[ix].Name + "”?"), T("삭제", "Delete"), T("취소", "Cancel"), true)) return; Seas.All.RemoveAt(ix); Seas.Save(); Ui.Stack("main", "seas"); });

        // ── 신호의 밤 표시 ──
        static uint KindC(Ship s) => s.D.Color;
        void Badge(Ship u, float x, float y, float s)
        {
            bool next = u.No == G1.Next; float r = (next ? 15 : 12.5f) * s; G.Dot(x, y, r + 2 * s, 0x0A0F1A, 0.6f); G.Dot(x, y, r, next ? 0xFFC862 : 0x2C3A57u); G.Text(u.No.ToString(), x, y - r * 0.86f, r * 1.25f, next ? 0x2A1B04 : 0xFFFFFFu, true, 0.5f); if (u.Order == 0) return; float ox = x + r + 15 * s; G.Dot(ox, y, 11 * s, 0x0A0F1A, 0.75f);
            if (u.Order == 1) { G.Box(ox - 5 * s, y - 6 * s, 3.6f * s, 12 * s, 0xFFD24A, 1, 1.5f * s); G.Box(ox + 1.4f * s, y - 6 * s, 3.6f * s, 12 * s, 0xFFD24A, 1, 1.5f * s); } else for (int i = 0; i < 2; i++) { float q = ox - 5 * s + i * 5.5f * s; G.Line(q, y - 5.5f * s, q + 5 * s, y, 2.2f * s, 0x7FE0FF); G.Line(q + 5 * s, y, q, y + 5.5f * s, 2.2f * s, 0x7FE0FF); }
        }
        /// <summary>들어올 차례 (지금 차례 + 뒤의 셋)</summary>
        void Orders(float w, float s)
        {
            var l = G1.Ships.Where(u => u.No >= G1.Next && !u.Safe && u.Sink <= 0).OrderBy(u => u.No).Take(4).ToList(); float cw = 118 * s, tw = Math.Max(1, l.Count) * (cw + 6 * s) - 6 * s + 24 * s, x = w / 2 - tw / 2, y = 84 * s; G.Box(x, y, tw, 54 * s, K.Panel, 0.82f, 12 * s); if (l.Count == 0) { G.Text("…", w / 2, y + 12 * s, 20 * s, K.Sub, true, 0.5f); return; } for (int i = 0; i < l.Count; i++) { float cx = x + 12 * s + i * (cw + 6 * s); bool n = l[i].No == G1.Next; if (n) G.Box(cx, y + 7 * s, cw, 40 * s, K.Accent, 1, 9 * s); G.Text(l[i].No.ToString(), cx + 12 * s, y + 12 * s, 22 * s, n ? K.OnAccent : K.Text, true); G.Fit(l[i].D.Name.Get(Tr.En), cx + 38 * s, y + 17 * s, cw - 46 * s, 15 * s, n ? K.OnAccent : K.Sub, n); } if (G1.Row > 1) G.Text(T("차례대로 ", "In order ") + G1.Row, x + tw + 12 * s, y + 15 * s, 17 * s, 0xFFC862, true);
        }

        // ── 시험용 ──
        void ExtraShots() { for (int i = 0; i < 3; i++) { var c = new Craft { Signal = i == 1, Boats = 8 + i * 3, Ferries = 2, Couriers = 2 + i, Ghosts = i }; c.Shuffle((ulong)i + 4); Seas.All.Add(new Seas.Sea { Name = new[] { T("좁은 물길", "Narrow channel"), T("번호 바다", "Numbered sea"), T("큰 바다", "Open water") }[i], C = c, Best = 3200 + i * 1450 }); } }
        void MoreShots(Action<string, Action> shot, Action<string, int, int, double, Func<Game, bool>> play)
        {
            play("sig", 3, 1, 60, g => g.Blink > 0.6 && g.Ships.Any(s => s.Order == 2) && g.Ships.Any(s => s.Order == 1) && g.Ships.Count(s => s.No > 0 && s.Age > 2) >= 3); play("sigfog", 3, 2, 60, g => g.Blink > 0.6 && g.Ships.Any(s => s.Order == 1) && g.Ships.Any(s => s.Order == 2)); shot("edit", () => { Attract(); EditSea(1); _mp = new System.Drawing.Point(D.W * 2 / 3, D.H / 3); Sim(1.5); }); Action<double> film = sec => { Start(1, 3); _bot = new Bot(G1, 4, 0.2); Drv = () => G1.Offer != null ? default(Cmd) : _bot.Next(); for (int i = 0; i < sec * 60 && !G1.Over; i++) { if (G1.Offer != null) PickUp(0); Sim(1 / 60.0); } Drv = null; EndTape(false); _saved = true; LastTape.Score = 12840; }; shot("tape", () => { film(70); Watch(LastTape, LastTape.Ticks / 2); for (int i = 0; i < 400; i++) Sim(1 / 60.0); });
            shot("practice", () => { film(70); Watch(LastTape, LastTape.Ticks / 2, true); for (int i = 0; i < 400; i++) Sim(1 / 60.0); }); shot("over-practice", () => { film(50); Watch(LastTape, LastTape.Ticks / 2, true); for (int i = 0; i < 200; i++) Sim(1 / 60.0); G1.Over = true; Ui.Set("over"); Sim(0.2); }); shot("over-tape", () => { Start(1, 0); Sim(5); EndTape(false); LastTape = NewTape(1, 1, 0, null); for (int i = 0; i < 3000; i++) LastTape.Tick(_f); LastTape.Event(2, 0); LastTape.Tick(_f); G1.Over = true; G1.Score = 18240; Rank = 2; Ui.Set("over"); Sim(0.3); });
        }
        IEnumerable<double> DriveNew(Action<string, bool> ok, Action<string> pic)
        {
            Func<string, bool> hit = id => Ui.Hit(id); { Kit.Set("fps.cap", 60); Apply(); yield return 0.3; int fa = Frames.Count; long fb = Input.NowUs; yield return 2; double fps = (Frames.Count - fa) * 1e6 / (Input.NowUs - fb); Kit.Set("fps.cap", null); Apply(); ok("프레임 수 제한 60 → " + fps.ToString("0.0"), fps > 50 && fps < 61.5); } ok("신호의 밤 단추", hit("signal")); yield return 0.2; hit("go"); yield return 0.3; ok("신호의 밤", G1.Mode == 3 && Ui.Page == "play"); double lim = 20; while (!G1.Ships.Any(s => s.Age > 1.5 && s.No > 0) && (lim -= 0.1) > 0) yield return 0.1; var u = G1.Ships.First(s => s.No > 0); Drv = () => { var q = u.P - Game.Tower; return new Cmd { Point = true, Aim = Math.Atan2(q.X, q.Y), Focus = 1, Sig = 0 }; }; lim = 8; while (!G1.Beam(u.P) && (lim -= 0.1) > 0) yield return 0.1; Drv = null; { float mx, my; X.Project(u.P, out mx, out my); OnMouseMove(new MouseEventArgs(MouseButtons.None, 0, (int)mx, (int)my, 0)); } yield return 0.3; Input.Fake['Q'] = true; yield return 0.1; Input.Fake['Q'] = false; yield return 0.1; ok("Q 로 기다리게 함", u.Order == 1); pic("signal"); yield return 0.8; Input.Fake['E'] = true; yield return 0.1; Input.Fake['E'] = false; yield return 0.1; ok("E 로 서두르게 함", u.Order == 2);
            var dk = new Cmd { Point = true, Aim = -1.8 }; Drv = () => { for (int i = 0; i < 12 && !G1.Over && G1.Offer == null; i++) Do(dk); return dk; }; lim = 90; while (Ui.Page != "over" && (lim -= 0.1) > 0) { if (Ui.Page == "offer") Press(Keys.D1); yield return 0.1; } Drv = null; ok("어둠 속에서 끝남 (잃은 배 표시 " + (LastTape == null ? 0 : LastTape.Find(2).Count) + ")", G1.Over && LossAt > 0); { hit("last"); lim = 10; while (Ui.Page != "play" && (lim -= 0.1) > 0) yield return 0.1; ok("잃기 12초 전으로 가서 연습", Practice && Math.Abs(G1.Time * 120 - (LossAt - 1440)) < 400); Press(Keys.Escape); yield return 0.2; hit("menu"); yield return 0.3; hit("records"); yield return 0.1; hit("tapes"); yield return 0.2; hit("t0"); yield return 0.3; Press(Keys.Escape); yield return 0.2; Press(Keys.Escape); yield return 0.1; Press(Keys.Escape); yield return 0.1; } Watch(LastTape); { ok("끝 화면에서 다시 보기", Ui.Page == "tape"); yield return 0.3; ok("다시 보기 화면", Ui.Page == "tape" && Rp != null && Rp.Tick > 5); pic("tape"); Press(Keys.Space); yield return 0.1; int k = Rp.Tick; yield return 0.3; ok("Space 로 멈춤", Rp.Paused && Rp.Tick == k); Press(Keys.Right); yield return 0.5; ok("→ 로 5초 앞", Rp.Tick == Math.Min(k + 600, Rp.T.Ticks)); Press(Keys.Left); yield return 0.6; ok("← 로 5초 뒤", Rp.Tick == Math.Min(k + 600, Rp.T.Ticks) - 600); Press(Keys.Enter); yield return 0.4; ok("Enter 로 그 자리에서 이어 하기 (" + Ui.Page + " " + G1.Time.ToString("0.0") + ")", Ui.Page == "play" && Practice && G1.Time > 0.1); pic("practice"); yield return 1.0; long sc = Store.Top(3).Count; Press(Keys.Escape); yield return 0.2; hit("menu"); yield return 0.3; ok("연습은 순위에 남지 않음", Store.Top(3).Count == sc); }
            hit("records"); yield return 0.2; hit("tapes"); yield return 0.3; ok("다시 보기 목록", Ui.Page == "tapes" && Ui.Ids.Contains("t0")); pic("tapes"); hit("t" + Shelf.List(TapeApp).FindIndex(e => e.T.Key == "m3")); yield return 0.5; ok("목록에서 재생", Ui.Page == "tape"); { Rp.Faster(2); double lm = 40; Rp.Seek(Rp.T.Ticks); while ((Rp.Seeking || !Rp.End) && !Rp.Bad && (lm -= 0.1) > 0) yield return 0.1; ok("파일의 점수와 같게 끝남 (" + G1.Score + " / " + Rp.T.Score + ")", !Rp.Bad && (long)G1.Score == Rp.T.Score); } Press(Keys.Escape); yield return 0.3; ok("목록으로 돌아옴", Ui.Page == "tapes"); Press(Keys.Escape); yield return 0.1; Press(Keys.Escape); yield return 0.2;
            hit("seas"); yield return 0.2; ok("내 바다", Ui.Page == "seas"); hit("new"); yield return 0.4; ok("바다 만들기", Ui.Page == "edit" && G1.Phase == "edit"); int n0 = Draft.Rocks.Count; Draft.Rocks.Clear(); Draft.Fogs.Clear(); Redraft(); hit("tool0"); ClickAt(D.W * 0.7f, D.H * 0.35f); yield return 0.3; ok("클릭으로 바위를 놓음 (" + n0 + " → " + Draft.Rocks.Count + ")", Draft.Rocks.Count == 1); pic("edit"); hit("save"); yield return 0.3; ok("저장", Ui.Page == "sea" && Seas.All.Count == 1 && File.Exists(Path.Combine(Kit.DataDir, "seas.json"))); pic("sea"); hit("go"); yield return 0.5; ok("내 바다에서 시작", Ui.Page == "play" && G1.Mode == 4 && G1.Rocks.Count == 1); Press(Keys.Escape); yield return 0.2; hit("menu"); yield return 0.3;
        }
    }
}
