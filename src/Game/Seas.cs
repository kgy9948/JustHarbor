// 내 바다 목록 (data\\seas.json): 이름 · 글(코드) · 최고 점수
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NowKit;

namespace NowPlay
{
    internal static class Seas
    {
        public const int Max = 10; public sealed class Sea { public string Name; public Craft C; public long Best; } static List<Sea> _l; static string FilePath => Path.Combine(Kit.DataDir, "seas.json");
        public static List<Sea> All { get { if (_l != null) return _l; _l = new List<Sea>(); if (Store.ReadOnly) return _l; try { if (File.Exists(FilePath) && new FileInfo(FilePath).Length < 1 << 20) foreach (var o in MiniJson.Arr(MiniJson.Parse(File.ReadAllText(FilePath, Encoding.UTF8))) ?? new List<object>()) { var c = Craft.Parse(MiniJson.Str(o, "code")); if (c != null && _l.Count < Max) _l.Add(new Sea { Name = Clean(MiniJson.Str(o, "name")), C = c, Best = (long)Mth.Clamp(MiniJson.Num(o, 0, "best"), 0, 1e12) }); } } catch (Exception e) { Kit.Log("내 바다 읽기 실패: " + e.Message); try { File.Copy(FilePath, FilePath + ".bad", true); } catch { } } return _l; } }
        public static string Clean(string n) { n = new string((n ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim(); return n.Length == 0 ? Tr.S("이름 없는 바다", "Unnamed sea") : n.Length > 20 ? n.Substring(0, 20) : n; }
        public static void Save() { if (Store.ReadOnly || _l == null) return; try { string tmp = FilePath + ".tmp"; File.WriteAllText(tmp, MiniJson.Write(_l.Select(s => (object)MiniJson.O("name", s.Name, "code", s.C.Code, "best", (double)s.Best)).ToList()), new UTF8Encoding(false)); if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath); } catch (Exception e) { Kit.Log("내 바다 저장 실패: " + e.Message); } }
    }
}
