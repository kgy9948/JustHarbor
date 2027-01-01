// 새 화면: 신호의 밤 · 내 바다 · 다시 보기 목록
using System;
using System.Collections.Generic;
using System.Linq;
using NowKit;

namespace NowPlay
{
    internal sealed partial class Screens
    {
        List<Shelf.Entry> _list; int _ix; protected override bool OnEsc() { if (Page == "tape") { _h.TapeExit(); return true; } if (Page == "edit") { EditEnd(true); return true; } return false; }
        void SignalPage()
        {
            Head(T("신호의 밤", "Signal Nights"), T("배마다 번호가 있습니다. 빛으로 신호를 보내 번호 순서대로 항구에 들이세요. 다섯 밤입니다.", "Every ship has a number. Signal with the light and bring them in by number. Five nights.")); Button("go", T("시작", "Start"), () => _h.Start(3, 0), null, true); Y += 6 * S; var n = _h.In;
            Rule(n.Name(7) + "  ·  " + T("기다려 · 가", "Wait · go"), T("빛 안의 배가 멈춥니다. 한 번 더 보내면 다시 갑니다.", "Ships in the beam stop. Send it again and they move on.")); Rule(n.Name(8) + "  ·  " + T("서둘러", "Hurry"), T("9초 동안 1.5배 빠르게 갑니다.", "They sail 1.5 times as fast for 9 seconds.")); Rule(T("빛의 폭이 곧 받는 배의 수", "The width of the beam decides who hears it"), T("좁히면 한 척에게만, 넓히면 여러 척에게 한꺼번에 갑니다. 신호를 보내는 동안 빛이 잠깐 꺼집니다.", "Narrow reaches one ship, wide reaches several. The lamp goes dark for a moment while it signals.")); Rule(T("차례대로 들어오면 점수가 1.5배부터", "In order, a ship is worth 1.5 times or more"), T("먼저 들어온 배는 절반입니다. 어긋난 차례도 별을 깎습니다.", "A ship that comes in early is worth half, and costs stars."));
            Y += 6 * S; G.Text(T("최고 기록", "Best runs"), X, Y, 15 * S, K.Sub, true); Y += 26 * S; var l = Store.Top(3); G.Box(X, Y, W, 5 * 34 * S + 16 * S, K.Panel, 0.94f, 12 * S); if (l.Count == 0) G.Text(T("아직 기록이 없습니다", "No scores yet"), X + W / 2, Y + 78 * S, 18 * S, K.Sub, false, 0.5f); for (int i = 0; i < l.Count && i < 5; i++) { float y = Y + (10 + i * 34) * S; G.Text((i + 1).ToString(), X + 38 * S, y, 17 * S, i == 0 ? K.Accent : K.Sub, true, 1); G.Fit(l[i].Name, X + 56 * S, y, W * 0.3f, 17 * S, K.Text); G.Text(T(l[i].Night + "번째 밤", "Night " + l[i].Night), X + W * 0.6f, y + 1 * S, 14.5f * S, K.Sub, false, 1); G.Text(N(l[i].Score), X + W - 16 * S, y - 1 * S, 18 * S, K.Text, true, 1); } Y += (5 * 34 + 28) * S; Button("back", T("뒤로", "Back"), Esc);
        }

        // ── 내 바다 ──
        static string About(Craft c) => T("배 " + c.Ships + "척 · 유령선 " + c.Ghosts + " · 바위 " + c.Rocks.Count, c.Ships + " ships · " + c.Ghosts + " ghosts · " + c.Rocks.Count + " rocks") + (c.Signal ? T(" · 번호 순서", " · by number") : "");
        void SeasPage()
        {
            var l = Seas.All; Head(T("내 바다", "My Seas"), l.Count == 0 ? T("바위와 안개, 배의 수를 정해 나만의 밤을 만듭니다.", "Choose the rocks, the fog and the ships, and make a night of your own.") : null); if (l.Count < Seas.Max) { Button("new", T("새 바다 만들기", "Make a new sea"), () => _h.EditSea(-1), null, l.Count == 0); Button("code", T("글로 가져오기", "Add from text"), () => _h.AddSea()); } for (int i = 0; i < l.Count; i++) { int k = i; Button("s" + i, l[i].Name, () => { _ix = k; Go("sea"); }, About(l[i].C) + (l[i].Best > 0 ? T(" · 최고 ", " · best ") + N(l[i].Best) : "")); } Button("back", T("뒤로", "Back"), Esc);
        }
        void SeaPage()
        {
            var l = Seas.All; if (_ix >= l.Count) { Esc(); return; } var s = l[_ix]; Head(s.Name, About(s.C)); if (s.Best > 0) { G.Text(T("최고 ", "Best ") + N(s.Best), X, Y, 22 * S, K.Accent, true); Y += 40 * S; } Button("go", T("시작", "Start"), () => _h.StartSea(_ix), null, true); Button("edit", T("고치기", "Edit"), () => _h.EditSea(_ix), s.Best > 0 ? T("바꾸면 최고 점수는 지워집니다", "Changing it clears the best score") : null); Button("name", T("이름 바꾸기", "Rename"), () => _h.NameSea(_ix)); Button("share", T("글로 내보내기", "Share as text"), () => _h.CodeSea(_ix), T("친구가 같은 바다를 할 수 있게", "So that a friend can play the same sea")); Button("drop", T("삭제", "Delete"), () => _h.DropSea(_ix)); Button("back", T("뒤로", "Back"), Esc);
        }
        static readonly string[] ToolK = { "작은 바위", "큰 바위", "안개", "지우기" }, ToolE = { "Small rock", "Big rock", "Fog", "Erase" };
        void EditEnd(bool save) { int ix = _h.EditDone(save); if (save && ix >= 0) { _ix = ix; Stack("main", "seas", "sea"); } else Stack("main", "seas"); H0.Snd("ok"); }
        void EditPage()
        {
            var c = _h.Draft; if (c == null) return; Head(T("바다 고치기", "Edit the sea"), T("오른쪽 바다를 클릭하면 놓고, 오른쪽 클릭이면 지웁니다.", "Click the sea on the right to place, right-click to erase.")); float tw = (W - 3 * 8 * S) / 4, y0 = Y; for (int i = 0; i < 4; i++) { int k = i; string id = "tool" + i; bool on = _h.Tool == i, sel = Sel == id; float x = X + i * (tw + 8 * S); It.Add(new Item { Id = id, X = x, Y = y0, W = tw, H = 46 * S, Ok = () => _h.Tool = k }); G.Box(x, y0, tw, 46 * S, on ? K.Accent : K.Panel, 1, 10 * S); if (sel) G.Box(x, y0, tw, 46 * S, on ? K.Text : K.Accent, 1, 10 * S, 2.2f * S); G.Fit(T(ToolK[i], ToolE[i]), x + tw / 2, y0 + 12 * S, tw - 10 * S, 16 * S, on ? K.OnAccent : K.Text, true, 0.5f); } if (Sel == null) Sel = "tool0"; Y += 56 * S;
            G.Text(T("바위 ", "Rocks ") + c.Rocks.Count + " / " + Craft.MaxRocks + T("   ·   안개 ", "   ·   fog ") + c.Fogs.Count + " / " + Craft.MaxFogs, X + 2 * S, Y, 15 * S, K.Sub); Y += 28 * S; Action<string, string, int, int, int, Action<int>> num = (id, t, v, lo, hi, set) => Choice(id, t, v.ToString(), () => { if (v > lo) { set(v - 1); _h.Redraft(); } }, () => { if (v < hi) { set(v + 1); _h.Redraft(); } });
            num("n0", T("고깃배", "Fishing boats"), c.Boats, c.Ferries + c.Couriers > 0 ? 0 : 1, 20, v => c.Boats = v); num("n1", T("여객선", "Ferries"), c.Ferries, c.Boats + c.Couriers > 0 ? 0 : 1, 10, v => c.Ferries = v); num("n2", T("급행선", "Couriers"), c.Couriers, c.Boats + c.Ferries > 0 ? 0 : 1, 10, v => c.Couriers = v); num("n3", T("유령선", "Ghost ships"), c.Ghosts, 0, 12, v => c.Ghosts = v); num("n4", T("배 사이 시간 (초)", "Seconds between ships"), c.Gap, 2, 12, v => c.Gap = v); Toggle("sig", T("번호 순서대로 들이기", "Bring ships in by number"), c.Signal, v => { c.Signal = v; _h.Redraft(); }, T("빛 신호로 차례를 맞춤", "Use light signals to keep the order"));
            if (_h.Blocked) Para(T("바위에 막혀 항구까지 갈 수 없는 배가 있습니다. 길을 터 주세요.", "Some ships cannot reach the harbour. Open a way through."), 16, K.Bad); Button("mix", T("무작위로 채우기", "Fill at random"), () => _h.MixDraft()); Button("save", T("저장", "Save"), () => EditEnd(true), null, true); Button("drop", T("저장하지 않고 나가기", "Leave without saving"), () => EditEnd(false));
        }

        // ── 다시 보기 목록 ──
        void TapesPage()
        {
            if (_list == null) _list = Shelf.List("JustHarbor"); Head(T("다시 보기", "Replays"), T("방식마다 최고 기록과 최근 열 판을 둡니다. 보다가 그 자리에서 이어 할 수도 있습니다.", "Your best run in each mode and the last ten games. You can also play on from any moment.")); if (_list.Count == 0) { G.Box(X, Y, W, 60 * S, K.Panel, 0.94f, 10 * S); G.Text(T("아직 저장된 판이 없습니다", "No recordings yet"), X + W / 2, Y + 18 * S, 17 * S, K.Sub, false, 0.5f); Y += 70 * S; }
            int room = Math.Max(1, (int)((HH - Y - 180 * S) / (62 * S))), pages = Math.Max(1, (_list.Count + room - 1) / room); _tp = Math.Min(_tp, pages - 1); for (int i = _tp * room; i < _list.Count && i < (_tp + 1) * room; i++) { var e = _list[i]; string id = "t" + i; bool on = Sel == id, ok = Play.Playable(e.T); Add(id, 56 * S, () => { var t = Shelf.Open(e.File, "JustHarbor"); if (t == null) _h.Toast(T("읽을 수 없는 파일입니다", "This file cannot be read")); else _h.Watch(t); }); G.Box(X, Y, W, 56 * S, on ? K.Accent : K.Panel, on ? 1 : 0.94f, 10 * S); uint c0 = on ? K.OnAccent : ok ? K.Text : K.Sub, c1 = on ? K.OnAccent : K.Sub; G.Fit(Play.NameOf(e.T) + (e.Best ? T("  ·  최고 기록", "  ·  best") : ""), X + 18 * S, Y + 6 * S, W * 0.6f, 18 * S, c0, true); G.Text(N(e.T.Score), X + W - 18 * S, Y + 6 * S, 18 * S, c0, true, 1); G.Fit(ok ? e.T.Date : T("다른 버전의 기록", "From a different version"), X + 18 * S, Y + 31 * S, W * 0.6f, 14 * S, c1); G.Text(Tm(e.T.Time), X + W - 18 * S, Y + 31 * S, 14 * S, c1, false, 1); Y += 62 * S; }
            if (pages > 1) Choice("pg", T("쪽", "Page"), _tp + 1 + " / " + pages, () => _tp = (_tp + pages - 1) % pages, () => _tp = (_tp + 1) % pages); Button("dir", T("파일이 있는 폴더 열기", "Open the folder"), () => { try { System.IO.Directory.CreateDirectory(Shelf.Dir); } catch (Exception) { } Kit.Open(Shelf.Dir); }); Button("back", T("뒤로", "Back"), Esc);
        } int _tp;
    }
}
