using static ProfileGen.Palette;
using static ProfileGen.Shapes;

namespace ProfileGen;

public sealed record Ctx(ProfileConfig Cfg, ProfileData Data, DateTimeOffset Now, Fonts Fonts, Lang L)
{
    public string T(string key, params object[] args) => L.T(key, args);
}

public static class Cards
{
    public const double W = 840;
    public const double Half = 412;

    private static string N(double v) => SvgDoc.N(v);
    private static readonly string[] Accents = [Peach, Moss, Brick, Beige];

    public static string Ago(Ctx c, DateTimeOffset when)
    {
        int days = (int)Math.Floor((c.Now - when).TotalDays);
        return days switch
        {
            <= 0 => c.T("ago.today"),
            1 => c.T("ago.yesterday"),
            < 14 => c.T("ago.days", days),
            < 60 => c.T("ago.weeks", days / 7),
            < 365 => c.T("ago.months", days / 30),
            _ => c.T("ago.years"),
        };
    }

    // ───────────────────────────── Header ─────────────────────────────
    public static string Header(Ctx c)
    {
        ProfileConfig cfg = c.Cfg;
        Lang L = c.L;
        SvgDoc d = new SvgDoc(c.Fonts, W, 320, $"{cfg.Name} — {cfg.Role[L]}");
        d.Card();
        string clip = d.Clip("hc");

        d.Raw($"<g {clip}>");
        d.Raw(Assets.Draw("corner-fill", W - 118, -14, 130, 348, Peach));
        d.Raw(Assets.Draw("corner-line", W - 128, -14, 112, 348, Beige, 0.55));
        d.Raw(Assets.Draw("blob-pebble", -70, 252, 190, 150, Moss, 0.95));
        d.Raw("</g>");

        d.Raw(Assets.Draw("cluster-line", 548, 18, 96, 100, Peach, 0.9, keepAspect: true));
        d.Raw(Assets.Draw("blob-logo", 612, 62, 180, 170, Beige));
        d.Text(702, 172, cfg.Monogram, Font.Sedgwick, 70, Dark, anchor: "middle");
        d.Raw(Assets.Draw("heart", 770, 22, 36, 36, Brick, rotate: 12, keepAspect: true));
        d.Raw(Assets.Draw("blot", 596, 214, 24, 24, Moss));
        d.Raw(Dot(552, 150, 4, Peach));

        double x = 56;
        string greeting = cfg.Greeting[L];
        double gw = d.Measure(Font.Spartan, 22, greeting, 3);
        d.Raw(Assets.Draw("brush", x - 20, 52, gw + 62, 44, Beige));
        d.Text(x, 82, greeting, Font.Spartan, 22, Dark, letterSpacing: 3);
        d.Text(x - 2, 150, cfg.Name, Font.Sedgwick, 56, Beige);
        d.Text(x, 190, cfg.Role[L], Font.Spartan, 18, Peach, letterSpacing: 3);
        d.Text(x, 222, cfg.Subtitle[L], Font.Mulish, 15, Cream, extra: "opacity=\"0.85\"");

        string tag = cfg.Tagline[L];
        double tw = d.Measure(Font.Caveat, 28, tag);
        d.Text(x + 96, 270, tag, Font.Caveat, 28, Beige, extra: $"transform=\"rotate(-2 {x + 96} 270)\"");
        d.Raw(Assets.Draw("heart", x + 96 + tw + 10, 246, 22, 22, Peach, rotate: -8, keepAspect: true));

        // Changes every day, forcing the cache to refresh daily.
        d.Text(696, 270, L.Stamp(c.Now), Font.Caveat, 19, Cream, anchor: "middle", extra: "opacity=\"0.75\"");
        return d.ToString();

    }

    // ───────────────────────────── About Me ─────────────────────────────
    public static string About(Ctx c)
    {
        ProfileConfig cfg = c.Cfg;
        Lang L = c.L;
        double x = 48, inner = W - 96;
        List<List<string>> paras = cfg.About.Select(p => c.Fonts.Wrap(Font.Mulish, 16, p[L], inner - 40)).ToList();
        double textH = paras.Sum(p => p.Count * 26) + Math.Max(0, paras.Count - 1) * 12;

        int n = Math.Max(1, cfg.Pillars.Count);
        double gap = 16, bw = (inner - gap * (n - 1)) / n;
        List<List<string>> pillarLines = cfg.Pillars.Select(p => c.Fonts.Wrap(Font.Mulish, 13.5, p.Text[L], bw - 40)).ToList();
        double boxH = cfg.Pillars.Count == 0 ? 0 : 78 + pillarLines.Max(l => l.Count) * 20;

        double pillarsTop = 108 + textH + 22;
        double h = pillarsTop + (cfg.Pillars.Count > 0 ? 40 + boxH : 0) + 48;

        SvgDoc d = new SvgDoc(c.Fonts, W, h, c.T("about"));
        d.Card();
        string clip = d.Clip("ac");
        d.Raw($"<g {clip}>");
        d.Raw(Assets.Draw("corner-fill", W - 80, -10, 90, 150, Moss, 0.95));
        d.Raw("</g>");
        d.Raw(Assets.Draw("cluster-line", W - 160, 30, 56, 58, Beige, 0.8, keepAspect: true));
        d.SectionTitle(x, 66, c.T("about"), "01");

        double y = 108;
        foreach (List<string> lines in paras)
        {
            foreach (string l in lines) { d.Text(x, y, l, Font.Mulish, 16, Cream); y += 26; }
            y += 12;
        }

        if (cfg.Pillars.Count == 0) return d.ToString();

        y = pillarsTop;
        string label = c.T("pillars");
        double lw = d.Measure(Font.CaveatBold, 26, label);
        d.Text(x, y + 4, label, Font.CaveatBold, 26, Peach);
        d.Raw(HandArrow(x + lw + 10, y - 4, x + lw + 46, y + 8, Peach, 10, 1.8));
        y += 22;
        for (int i = 0; i < cfg.Pillars.Count; i++)
        {
            double bx = x + i * (bw + gap);
            d.Raw($"<rect x=\"{N(bx)}\" y=\"{N(y)}\" width=\"{N(bw)}\" height=\"{N(boxH)}\" rx=\"18\" fill=\"{Dark}\"/>");
            d.Raw(Assets.Draw("blot", bx + 20, y + 22, 26, 26, Accents[i % Accents.Length]));
            d.Text(bx + 58, y + 42, cfg.Pillars[i].Title[L], Font.MulishBold, 16, Beige);
            double ly = y + 74;
            foreach (string l in pillarLines[i]) { d.Text(bx + 22, ly, l, Font.Mulish, 13.5, Cream, extra: "opacity=\"0.9\""); ly += 20; }
        }
        return d.ToString();
    }

    // ───────────────────────────── Section Titles ─────────────────────────────
    public static string SlimTitle(Ctx c, string number, string titleKey, string hintKey)
    {
        string title = c.T(titleKey);
        SvgDoc d = new SvgDoc(c.Fonts, W, 76, title);
        d.Card();
        d.SectionTitle(48, 48, title, number);
        d.Text(W - 48, 48, c.T(hintKey), Font.Caveat, 20, Peach, anchor: "end");
        return d.ToString();
    }

    // ───────────────────────────── Projects ─────────────────────────────
    public static string Project(Ctx c, Project p, int index)
    {
        Lang L = c.L;
        SvgDoc d = new SvgDoc(c.Fonts, Half, 232, p.Name[L]);
        d.Card();
        string clip = d.Clip($"pc{index}");
        d.Raw($"<g {clip}>");
        d.Raw(Assets.Draw("blob-pebble", Half - 92, 166, 130, 110, Accents[index % Accents.Length], 0.85, flipX: index % 2 == 1));
        d.Raw("</g>");

        double x = 32;
        d.Text(x, 52, p.Note[L], Font.Caveat, 21, Peach);
        d.Text(x, 92, p.Name[L], Font.Spartan, 30, Beige, letterSpacing: 0.5);

        if (p.Status is { } st && st[L].Length > 0)
        {
            double sw = ChipWidth(d, st[L], Font.MulishBold, 11);
            Chip(d, Half - 34 - sw, 32, st[L], Moss, Moss, Cream, Font.MulishBold, 11);
        }

        List<string> lines = c.Fonts.Wrap(Font.Mulish, 14, p.Description[L], Half - 2 * x);
        double y = 120;
        foreach (string l in lines.Take(3)) { d.Text(x, y, l, Font.Mulish, 14, Cream, extra: "opacity=\"0.9\""); y += 21; }

        double cx = x;
        foreach (string t in p.Tags.Select(t => t[L]))
        {
            double w = ChipWidth(d, t, Font.MulishSemi, 11.5);
            if (cx + w > Half - 40) break;
            Chip(d, cx, 168, t, Beige, "none", Beige, Font.MulishSemi, 11.5);
            cx += w + 8;
        }

        if (p.Repo is not null && c.Data.Repos.TryGetValue(p.Repo, out RepoInfo info))
        {
            string foot = info.PushedAt is { } pushed ? Ago(c, pushed) : "";
            if (info.Stars > 0)
                foot += (foot.Length > 0 ? "  ·  " : "") + (info.Stars == 1 ? c.T("stars.one") : c.T("stars.many", info.Stars));
            d.Text(x, 214, foot, Font.Caveat, 18, Cream, extra: "opacity=\"0.7\"");
        }
        return d.ToString();
    }

    // ───────────────────────────── Technology Stack ─────────────────────────────
    public static string Stack(Ctx c)
    {
        Lang L = c.L;
        double[] colX = [48, 444];
        const double labelW = 118, colW = 348;
        List<StackGroup> groups = c.Cfg.Stack;
        int perCol = (groups.Count + 1) / 2;
        SvgDoc tmp = new SvgDoc(c.Fonts, W, 10, "");

        List<List<string>> Lines(StackGroup g)
        {
            List<List<string>> lines = new List<List<string>> { new() };
            double cx = 0;
            foreach (string item in g.Items.Select(i => i[L]))
            {
                double w = ChipWidth(tmp, item, Font.MulishSemi, 13);
                if (cx + w > colW - labelW && lines[^1].Count > 0) { lines.Add([]); cx = 0; }
                lines[^1].Add(item);
                cx += w + 8;
            }
            return lines;
        }

        List<List<List<string>>> laid = groups.Select(Lines).ToList();
        double ColHeight(int col) => laid.Skip(col * perCol).Take(perCol).Sum(l => l.Count * 38 + 10);
        double h = 100 + Math.Max(ColHeight(0), ColHeight(1)) + 32;

        SvgDoc d = new SvgDoc(c.Fonts, W, h, c.T("stack"));
        d.Card();
        string clip = d.Clip("sc");
        d.Raw($"<g {clip}>{Assets.Draw("blob-pebble", -60, h - 46, 120, 100, Brick, 0.85)}</g>");
        d.Raw(Assets.Draw("cluster-fill", W - 118, 28, 64, 66, Moss, 0.9, keepAspect: true));
        d.SectionTitle(48, 66, c.T("stack"), "03");

        for (int col = 0; col < 2; col++)
        {
            double y = 96;
            for (int gi = col * perCol; gi < Math.Min(groups.Count, (col + 1) * perCol); gi++)
            {
                d.Text(colX[col], y + 21, groups[gi].Label[L], Font.CaveatBold, 22, Peach);
                foreach (List<string> line in laid[gi])
                {
                    double cx = colX[col] + labelW;
                    foreach (string item in line)
                        cx += Chip(d, cx, y, item, Line, Dark, Cream, Font.MulishSemi, 13) + 8;
                    y += 38;
                }
                y += 10;
            }
        }
        return d.ToString();
    }

    // ───────────────────────────── Activity ─────────────────────────────
    public static string Stats(Ctx c)
    {
        ProfileData s = c.Data;
        Lang L = c.L;
        SvgDoc d = new SvgDoc(c.Fonts, Half, 260, c.T("stats"));
        d.Card();
        d.Raw(Assets.Draw("cluster-fill", Half - 92, 18, 62, 64, Peach, 0.9, keepAspect: true));
        d.SectionTitle(32, 62, c.T("stats"));

        (string Value, string Label)[] items =
        [
            (L.Num(s.TotalContributions), c.T("stats.contrib")),
            (L.Num(s.Commits), c.T("stats.commits")),
            (L.Num(s.PullRequests + s.Reviews), c.T("stats.prs")),
            (L.Num(s.Repositories), c.T("stats.repos")),
        ];
        for (int i = 0; i < items.Length; i++)
        {
            double x = 32 + (i % 2) * 190, y = 118 + (i / 2) * 70;
            d.Text(x, y, items[i].Value, Font.Spartan, 34, Beige);
            d.Text(x, y + 22, items[i].Label, Font.Mulish, 13, Cream, extra: "opacity=\"0.8\"");
        }
        (int cur, int best) = s.Streaks();
        string streak = cur switch { 0 => c.T("streak.best", cur, best), 1 => c.T("streak.one", cur, best), _ => c.T("streak.current", cur, best) };
        d.Raw(HandLine(32, 222, Half - 32, 222, Line, 5, 1.4));
        d.Text(32, 244, streak, Font.Caveat, 19, Peach);
        return d.ToString();
    }

    public static string Languages(Ctx c)
    {
        Lang L = c.L;
        List<LanguageShare> langs = c.Data.Languages;
        long total = Math.Max(1, langs.Sum(l => l.Bytes));
        List<(string Name, double Pct)> top = langs.Take(5).Select(l => (l.Name, Pct: l.Bytes * 100.0 / total)).ToList();
        double rest = 100 - top.Sum(t => t.Pct);
        if (rest >= 0.5) top.Add((c.T("langs.other"), rest));

        SvgDoc d = new SvgDoc(c.Fonts, Half, 260, c.T("langs"));
        d.Card();
        d.SectionTitle(32, 62, c.T("langs"));

        double bx = 32, bw = Half - 64, by = 88, bh = 14;
        d.Raw($"<clipPath id=\"bar\"><rect x=\"{bx}\" y=\"{by}\" width=\"{bw}\" height=\"{bh}\" rx=\"7\"/></clipPath><g clip-path=\"url(#bar)\">");
        double cx = bx;
        for (int i = 0; i < top.Count; i++)
        {
            double w = bw * top[i].Pct / 100;
            d.Raw($"<rect x=\"{N(cx)}\" y=\"{by}\" width=\"{N(w + (i < top.Count - 1 ? 1 : 0))}\" height=\"{bh}\" fill=\"{Series[i % Series.Length]}\"/>");
            cx += w;
        }
        d.Raw("</g>");

        for (int i = 0; i < top.Count; i++)
        {
            double x = 32 + (i % 2) * 180, y = 138 + (i / 2) * 34;
            d.Raw(Dot(x + 6, y - 5, 6, Series[i % Series.Length]));
            d.Text(x + 20, y, top[i].Name, Font.MulishSemi, 14, Cream);
            d.Text(x + 162, y, L.Num(top[i].Pct, "0.0") + "%", Font.Mulish, 13, Cream, anchor: "end", extra: "opacity=\"0.7\"");
        }
        d.Text(32, 244, c.T("langs.note"), Font.Caveat, 17, Cream, extra: "opacity=\"0.6\"");
        return d.ToString();
    }

    public static string Heatmap(Ctx c)
    {
        Lang L = c.L;
        List<ContributionDay> cal = c.Data.Calendar;
        SvgDoc d = new SvgDoc(c.Fonts, W, 244, c.T("heat"));
        d.Card();
        d.SectionTitle(48, 62, c.T("heat"));
        d.Text(W - 48, 62, c.T("heat.total", L.Num(c.Data.TotalContributions)), Font.Caveat, 21, Peach, anchor: "end");
        if (cal.Count == 0) return d.ToString();

        int max = Math.Max(1, cal.Max(x => x.Count));
        int Level(int n) => n == 0 ? 0 : Math.Min(4, 1 + (int)Math.Floor(3.999 * Math.Sqrt((double)n / max)));

        double cell = 11, step = 13.4, x0 = 92, y0 = 100;
        int offset = (int)cal[0].Date.DayOfWeek;
        int lastMonthCol = -10;
        for (int i = 0; i < cal.Count; i++)
        {
            int idx = i + offset, col = idx / 7, row = idx % 7;
            ContributionDay day = cal[i];
            double x = x0 + col * step, y = y0 + row * step;
            d.Raw($"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{cell}\" height=\"{cell}\" rx=\"3\" fill=\"{Heat[Level(day.Count)]}\"/>");
            if (row == 0 && day.Date.Day <= 7 && col - lastMonthCol > 2)
            {
                d.Text(x, y0 - 9, L.Month(day.Date.Month), Font.Mulish, 11, Cream, extra: "opacity=\"0.7\"");
                lastMonthCol = col;
            }
        }
        string[] wd = L == Lang.Pt ? new[] { "seg", "qua", "sex" } : new[] { "mon", "wed", "fri" };
        for (int k = 0; k < 3; k++)
            d.Text(x0 - 10, y0 + (1 + 2 * k) * step + 9, wd[k], Font.Mulish, 11, Cream, anchor: "end", extra: "opacity=\"0.7\"");

        double ly = 214, lx = W - 48 - 5 * step - 34;
        d.Text(lx - 8, ly + 9, c.T("heat.less"), Font.Mulish, 11, Cream, anchor: "end", extra: "opacity=\"0.7\"");
        for (int i = 0; i < 5; i++)
            d.Raw($"<rect x=\"{N(lx + i * step)}\" y=\"{ly}\" width=\"{cell}\" height=\"{cell}\" rx=\"3\" fill=\"{Heat[i]}\"/>");
        d.Text(lx + 5 * step + 4, ly + 9, c.T("heat.more"), Font.Mulish, 11, Cream, extra: "opacity=\"0.7\"");
        d.Text(48, ly + 10, c.T("heat.private"), Font.Caveat, 17, Cream, extra: "opacity=\"0.55\"");
        return d.ToString();
    }

    // ───────────────────────────── Contact ─────────────────────────────
    public static string Contact(Ctx c)
    {
        ProfileGen.Contact ct = c.Cfg.Contact;
        Lang L = c.L;
        List<string> lines = c.Fonts.Wrap(Font.Mulish, 16, ct.Text[L], 700);
        double h = 136 + lines.Count * 25 + 76;
        SvgDoc d = new SvgDoc(c.Fonts, W, h, ct.Title[L]);
        d.Card(Dark);
        string clip = d.Clip("cc");
        d.Raw($"<g {clip}>");
        d.Raw(Assets.Draw("edge", -10, h - 40, W + 20, 46, Base));
        d.Raw(Assets.Draw("corner-fill", -40, -20, 120, 190, Base, flipX: true));
        d.Raw(Assets.Draw("blob-pebble", W - 110, h - 92, 90, 76, Peach, 0.95));
        d.Raw("</g>");
        d.Raw(Assets.Draw("blot", 66, h - 84, 20, 20, Moss));
        d.Raw(Assets.Draw("cluster-line", W - 160, 30, 60, 62, Beige, 0.75, keepAspect: true));

        d.Text(W / 2, 96, ct.Title[L], Font.Sedgwick, 46, Beige, anchor: "middle");
        double y = 136;
        foreach (string l in lines) { d.Text(W / 2, y, l, Font.Mulish, 16, Cream, anchor: "middle", extra: "opacity=\"0.9\""); y += 25; }
        string thanks = c.T("thanks");
        double tw = d.Measure(Font.Caveat, 22, thanks);
        d.Text(W / 2 - 12, y + 18, thanks, Font.Caveat, 22, Peach, anchor: "middle");
        d.Raw(Assets.Draw("heart", W / 2 - 12 + tw / 2 + 8, y - 1, 22, 22, Brick, rotate: 10, keepAspect: true));
        return d.ToString();
    }

    public static string Button(Ctx c, string label, bool outline = false)
    {
        label = label.ToUpperInvariant();
        SvgDoc tmp = new SvgDoc(c.Fonts, 10, 10, "");
        double w = tmp.Measure(Font.Spartan, 14, label, 1.6) + 56;
        SvgDoc d = new SvgDoc(c.Fonts, w, 46, label);
        d.Raw($"<rect x=\"1.5\" y=\"1.5\" width=\"{N(w - 3)}\" height=\"43\" rx=\"21.5\" fill=\"{(outline ? Base : Beige)}\" stroke=\"{(outline ? Beige : Base)}\" stroke-width=\"2\"/>");
        d.Raw(Dot(24, 23, 5, outline ? Peach : Brick));
        d.Text(38, 28.5, label, Font.Spartan, 14, outline ? Beige : Dark, letterSpacing: 1.6);
        return d.ToString();
    }
}
