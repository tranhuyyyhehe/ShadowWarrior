using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>Tóm tắt kết quả bot chơi Campaign (trước đây là summarize.ps1, aggregate.ps1, fxcover.ps1).</summary>
public static class PlayTestReport
{
    static readonly string[] Kinds = { "norm", "ELIT", "MINI", "BOSS" };
    static readonly Regex Row = new Regex(@"^L\s*(\d+) (WIN|LOSE)\s+(\d-\d) t=\s*([\d.]+)s.*P lv(\d+) hp(\d+) atk(\d+).*\| ([^|]+?) hp(\d+) atk(\d+) def\d+ \| dealt (\d+) taken (\d+)", RegexOptions.IgnoreCase);
    static readonly Regex Short = new Regex(@"^L\s*(\d+) (WIN|LOSE)\s+(\d-\d) t=\s*([\d.]+)s.*P lv(\d+) hp(\d+) atk(\d+).*\| dealt (\d+) taken (\d+)");

    static int KindOf(int lv) { return lv % 10 == 0 ? 3 : (lv % 10 == 5 ? 2 : (lv % 10 == 9 ? 1 : 0)); }
    static int N(Match m, int i) { return int.Parse(m.Groups[i].Value); }

    /// <summary>Một lượt chơi: mỗi loại màn bao nhiêu trận, thua mấy, lâu bao nhiêu, mất bao nhiêu máu.</summary>
    public static string Summarize(string file, bool rows)
    {
        if (!File.Exists(file)) return "No report: " + file;
        int[] n = new int[4], lose = new int[4];
        double[] time = new double[4], took = new double[4];
        var sb = new StringBuilder();
        var tail = new List<string>();
        foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
        {
            if (line.StartsWith("SUMMARY") || line.Contains("STUCK")) tail.Add(line);
            Match m = Row.Match(line);
            if (!m.Success) continue;
            int lv = N(m, 1), hp = N(m, 6), tk = N(m, 12), k = KindOf(lv);
            double t = double.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
            n[k]++; if (m.Groups[2].Value != "WIN") lose[k]++;
            time[k] += t; took[k] += tk / 2.0 / hp;
            if (rows) sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,2} {1} {2,-4} {3} t={4,5} pl={5,2} hp={6,4} eHp={7,6} eAtk={8,4} took={9,4}%  {10}", lv, Kinds[k], m.Groups[2].Value, m.Groups[3].Value, t, m.Groups[5].Value, hp, m.Groups[9].Value, m.Groups[10].Value, (int)Math.Round(100.0 * tk / 2 / hp), m.Groups[8].Value.Trim()));
        }
        for (int k = 0; k < 4; k++)
            if (n[k] > 0) sb.AppendLine(string.Format("{0}: fights={1} lost={2} ({3}%)  average time={4}s  health lost per round={5}%", Kinds[k], n[k], lose[k], (int)Math.Round(100.0 * lose[k] / n[k]), (int)Math.Round(time[k] / n[k]), (int)Math.Round(100.0 * took[k] / n[k])));
        foreach (string l in tail) sb.AppendLine(l);
        return sb.Length == 0 ? "No fights in this report." : sb.ToString();
    }

    /// <summary>Nhiều lượt: mỗi file một dòng.</summary>
    public static string Aggregate(string dir)
    {
        if (!Directory.Exists(dir)) return "No folder: " + dir;
        var sb = new StringBuilder();
        foreach (string f in Directory.GetFiles(dir, "*.txt").OrderBy(x => x))
        {
            var tries = new Dictionary<int, int>();
            var won = new HashSet<int>();
            var took = Kinds.Select(_ => new List<int>()).ToArray();
            int[] loss = new int[4], n = new int[4];
            string stuck = "";
            foreach (string line in File.ReadAllLines(f, Encoding.UTF8))
            {
                if (line.StartsWith("STUCK")) stuck = line;
                Match m = Short.Match(line);
                if (!m.Success || line.Contains("[grind]")) continue;
                int lv = N(m, 1), k = KindOf(lv), c;
                if (won.Contains(lv)) continue;
                tries.TryGetValue(lv, out c); tries[lv] = c + 1; n[k]++;
                if (m.Groups[2].Value == "WIN") { won.Add(lv); took[k].Add((int)Math.Round(100.0 * N(m, 9) / 2 / N(m, 6))); }
                else loss[k]++;
            }
            string boss = string.Join(" ", new[] { 10, 20, 30, 40, 50 }.Select(b => won.Contains(b) ? tries[b].ToString() : (tries.ContainsKey(b) ? "x" + tries[b] : "-")));
            string kinds = string.Join(" | ", Enumerable.Range(0, 4).Select(k => Kinds[k] + " lost " + loss[k] + "/" + n[k] + " health -" + (took[k].Count > 0 ? (int)Math.Round(took[k].Average()) : 0) + "%"));
            string worst = string.Join(",", tries.Where(t => t.Key % 10 != 0).OrderByDescending(t => t.Value).Take(3).Select(t => "L" + t.Key + "x" + t.Value));
            sb.AppendLine(string.Format("{0,-18} boss(10..50)=[{1}]  {2}  hardest={3}  {4}", Path.GetFileNameWithoutExtension(f), boss, kinds, worst, stuck));
        }
        return sb.ToString();
    }

    /// <summary>Hiệu ứng phép che bao nhiêu % sân đấu / đối thủ / nhân vật (ảnh chụp với SW_BASE=1).</summary>
    public static string EffectCover(string dir, string prefix)
    {
        if (!Directory.Exists(dir)) return "No folder: " + dir;
        var rows = new List<KeyValuePair<double, string>>();
        foreach (string b in Directory.GetFiles(dir, prefix + "*_b.png"))
        {
            string name = Path.GetFileName(b); name = name.Substring(0, name.Length - 6);
            double[] mx = new double[3];
            for (int k = 0; k < 3; k++)
            {
                string f = Path.Combine(dir, name + "_" + k + ".png");
                if (!File.Exists(f)) continue;
                double[] m = FxCover.Measure(b, f);
                for (int j = 0; j < 3; j++) mx[j] = Math.Max(mx[j], m[j]);
            }
            rows.Add(new KeyValuePair<double, string>(mx[0], string.Format(CultureInfo.InvariantCulture, "{0,-20} arena {1:0.0}%  enemy {2:0}%  hero {3:0}%", name.Substring(prefix.Length), mx[0], mx[1], mx[2])));
        }
        return rows.Count == 0 ? "No pictures found." : string.Join("\n", rows.OrderByDescending(r => r.Key).Select(r => r.Value));
    }
}
