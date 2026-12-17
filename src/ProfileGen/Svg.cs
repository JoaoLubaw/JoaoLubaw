using System.Globalization;
using System.Security;
using System.Text;
using System.Text.Json;

namespace ProfileGen;

public static class Palette
{
    public const string Base = "#3F2B27";      // Base brown
    public const string Dark = "#2A1C19";      // Dark brown
    public const string Beige = "#EFD7B8";     // Beige
    public const string Peach = "#F2B79E";     // Peach
    public const string Moss = "#5B7247";      // Moss green
    public const string Brick = "#9B4A45";     // Brick red
    public const string Cream = "#F8EDE1";     // Cream (light text)
    public const string Line = "#5A413B";      // Subtle divider over the base brown

    /// <summary>
    /// Heatmap colors for contributions (green to yellow, orange, brick, and dark brown).
    /// </summary>
    public static readonly string[] Heat = ["#4C3530", "#74574A", "#A6866A", "#DBBE99", Peach];

    /// <summary>
    /// Series colors for languages and other charts. All remain readable over brown.
    /// </summary>
    public static readonly string[] Series = [Beige, Peach, "#8FA67A", "#C9726B", "#B89B7E", Cream];
}

public enum Font { Spartan, Mulish, MulishSemi, MulishBold, Caveat, CaveatBold, Sedgwick, LoraItalic }

/// <summary>
/// Fonts
/// </summary>
public sealed class Fonts
{
    private sealed record Def(string File, string Family, int Weight, string Style);

    private static readonly Dictionary<Font, Def> Defs = new()
    {
        [Font.Spartan] = new("LeagueSpartan-Bold", "jlspartan", 700, "normal"),
        [Font.Mulish] = new("Mulish-Regular", "jlmulish", 400, "normal"),
        [Font.MulishSemi] = new("Mulish-SemiBold", "jlmulish", 600, "normal"),
        [Font.MulishBold] = new("Mulish-Bold", "jlmulish", 700, "normal"),
        [Font.Caveat] = new("Caveat-SemiBold", "jlcaveat", 600, "normal"),
        [Font.CaveatBold] = new("Caveat-Bold", "jlcaveat", 700, "normal"),
        [Font.Sedgwick] = new("SedgwickAve-Regular", "jlsedgwick", 400, "normal"),
        [Font.LoraItalic] = new("Lora-Italic", "jllora", 400, "italic"),
    };

    private static readonly Dictionary<Font, string> Fallback = new()
    {
        [Font.Spartan] = "'League Spartan', 'Arial Black', sans-serif",
        [Font.Mulish] = "Mulish, 'Segoe UI', Arial, sans-serif",
        [Font.MulishSemi] = "Mulish, 'Segoe UI', Arial, sans-serif",
        [Font.MulishBold] = "Mulish, 'Segoe UI', Arial, sans-serif",
        [Font.Caveat] = "Caveat, 'Segoe Print', cursive",
        [Font.CaveatBold] = "Caveat, 'Segoe Print', cursive",
        [Font.Sedgwick] = "'Sedgwick Ave', 'Segoe Print', cursive",
        [Font.LoraItalic] = "Lora, Georgia, serif",
    };

    private readonly string _dir;
    private readonly Dictionary<string, (int Upm, Dictionary<char, int> Adv)> _metrics = new();

    public Fonts(string dir)
    {
        _dir = dir;
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "metrics.json")));
        foreach (JsonProperty f in doc.RootElement.EnumerateObject())
        {
            Dictionary<char, int> adv = new Dictionary<char, int>();
            foreach (JsonProperty a in f.Value.GetProperty("adv").EnumerateObject())
                adv[a.Name[0]] = a.Value.GetInt32();
            _metrics[f.Name] = (f.Value.GetProperty("upm").GetInt32(), adv);
        }
    }

    public string Attrs(Font f)
    {
        Def d = Defs[f];
        string s = $"font-family=\"{d.Family}, {Fallback[f]}\" font-weight=\"{d.Weight}\"";
        return d.Style == "italic" ? s + " font-style=\"italic\"" : s;
    }

    public double Measure(Font f, double size, string text, double letterSpacing = 0)
    {
        (int upm, Dictionary<char, int> adv) = _metrics[Defs[f].File];
        double w = 0;
        foreach (char ch in text) w += adv.TryGetValue(ch, out int a) ? a : upm * 0.55;
        return w / upm * size + letterSpacing * Math.Max(0, text.Length - 1);
    }

    public List<string> Wrap(Font f, double size, string text, double maxWidth)
    {
        List<string> lines = new List<string>();
        string cur = "";
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string test = cur.Length == 0 ? word : cur + " " + word;
            if (cur.Length > 0 && Measure(f, size, test) > maxWidth)
            {
                lines.Add(cur);
                cur = word;
            }
            else cur = test;
        }
        if (cur.Length > 0) lines.Add(cur);
        return lines;
    }

    public string FontFaces(IEnumerable<Font> used)
    {
        StringBuilder sb = new StringBuilder();
        foreach (Font f in used.Distinct())
        {
            Def d = Defs[f];
            string b64 = Convert.ToBase64String(File.ReadAllBytes(Path.Combine(_dir, d.File + ".woff2")));
            sb.Append($"@font-face{{font-family:'{d.Family}';font-weight:{d.Weight};font-style:{d.Style};" +
                      $"src:url(data:font/woff2;base64,{b64}) format('woff2');}}");
        }
        return sb.ToString();
    }
}

/// <summary>
/// Simple SVG builder that retains the document body and fonts in use.
/// </summary>
public sealed class SvgDoc(Fonts fonts, double width, double height, string title)
{
    private readonly StringBuilder _body = new();
    private readonly HashSet<Font> _used = [];
    public double Width { get; } = width;
    public double Height { get; set; } = height;
    public Fonts Fonts { get; } = fonts;

    public static string N(double v) => Math.Round(v, 2).ToString(CultureInfo.InvariantCulture);
    public static string Esc(string s) => SecurityElement.Escape(s) ?? "";

    public SvgDoc Raw(string s) { _body.Append(s).Append('\n'); return this; }

    public SvgDoc Text(double x, double y, string text, Font f, double size, string fill,
        string anchor = "start", double letterSpacing = 0, string extra = "")
    {
        _used.Add(f);
        string ls = letterSpacing != 0 ? $" letter-spacing=\"{N(letterSpacing)}\"" : "";
        string an = anchor != "start" ? $" text-anchor=\"{anchor}\"" : "";
        _body.Append($"<text x=\"{N(x)}\" y=\"{N(y)}\" {Fonts.Attrs(f)} font-size=\"{N(size)}\" fill=\"{fill}\"{an}{ls} {extra}>{Esc(text)}</text>\n");
        return this;
    }

    public double Measure(Font f, double size, string text, double ls = 0) => Fonts.Measure(f, size, text, ls);

    /// <summary>
    /// Card background: rounded-corner block matching the portfolio style.
    /// </summary>
    public SvgDoc Card(string fill = Palette.Base, double rx = 22)
        => Raw($"<rect width=\"{N(Width)}\" height=\"{N(Height)}\" rx=\"{N(rx)}\" fill=\"{fill}\"/>");

    /// <summary>
    /// Clip the card using the same shape and return the clip-path attribute for use on a &lt;g&gt; element.
    /// </summary>
    public string Clip(string id)
    {
        Raw($"<clipPath id=\"{id}\"><rect width=\"{N(Width)}\" height=\"{N(Height)}\" rx=\"22\"/></clipPath>");
        return $"clip-path=\"url(#{id})\"";
    }

    /// <summary>
    /// Section title with a brush stroke, League Spartan text, and an optional handwritten number.
    /// </summary>
    public SvgDoc SectionTitle(double x, double y, string title, string? number = null)
    {
        double tw = Measure(Font.Spartan, 20, title, 2.4);
        Raw(Assets.Draw("brush", x - 8, y - 6, tw + 18, 16, Palette.Brick, 0.9));
        Text(x, y, title, Font.Spartan, 20, Palette.Cream, letterSpacing: 2.4);
        if (number is not null) Text(x + tw + 14, y + 1, number, Font.Caveat, 22, Palette.Peach);
        return this;
    }

    public override string ToString()
    {
        StringBuilder sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{N(Width)}\" height=\"{N(Height)}\" viewBox=\"0 0 {N(Width)} {N(Height)}\" role=\"img\" aria-label=\"{Esc(title)}\">\n");
        sb.Append($"<title>{Esc(title)}</title>\n");
        if (_used.Count > 0) sb.Append("<style>").Append(Fonts.FontFaces(_used)).Append("</style>\n");
        sb.Append(_body);
        sb.Append("</svg>\n");
        return sb.ToString();
    }
}

/// <summary>
/// Simple code-drawn details (dots, rings, arrows, and chips). Organic shapes come from Assets.
/// </summary>
public static class Shapes
{
    private static string N(double v) => SvgDoc.N(v);

    public static string Dot(double cx, double cy, double r, string fill, double opacity = 1)
        => $"<circle cx=\"{N(cx)}\" cy=\"{N(cy)}\" r=\"{N(r)}\" fill=\"{fill}\"{Op(opacity)}/>";

    public static string Ring(double cx, double cy, double r, string stroke, double width = 1.6, double opacity = 1)
        => $"<circle cx=\"{N(cx)}\" cy=\"{N(cy)}\" r=\"{N(r)}\" fill=\"none\" stroke=\"{stroke}\" stroke-width=\"{N(width)}\"{Op(opacity)}/>";

    /// <summary>
    /// Hand-drawn line with a slight curve.
    /// </summary>
    public static string HandLine(double x1, double y1, double x2, double y2, string stroke, int seed, double width = 2, double opacity = 1)
    {
        Random rnd = new Random(seed);
        double mx = (x1 + x2) / 2 + (rnd.NextDouble() - 0.5) * 6;
        double my = (y1 + y2) / 2 + (rnd.NextDouble() - 0.5) * 6;
        return $"<path d=\"M{N(x1)},{N(y1)} Q{N(mx)},{N(my)} {N(x2)},{N(y2)}\" stroke=\"{stroke}\" stroke-width=\"{N(width)}\" fill=\"none\" stroke-linecap=\"round\"{Op(opacity)}/>";
    }

    /// <summary>
    /// Hand-drawn arrow (curve plus arrowhead).
    /// </summary>
    public static string HandArrow(double x1, double y1, double x2, double y2, string stroke, double bend = 18, double width = 2)
    {
        double mx = (x1 + x2) / 2;
        double my = (y1 + y2) / 2 - bend;
        double ang = Math.Atan2(y2 - my, x2 - mx);
        double L = 9;
        (double X, double Y) a1 = (x2 - L * Math.Cos(ang - 0.5), y2 - L * Math.Sin(ang - 0.5));
        (double X, double Y) a2 = (x2 - L * Math.Cos(ang + 0.5), y2 - L * Math.Sin(ang + 0.5));
        return $"<path d=\"M{N(x1)},{N(y1)} Q{N(mx)},{N(my)} {N(x2)},{N(y2)} M{N(a1.Item1)},{N(a1.Item2)} L{N(x2)},{N(y2)} L{N(a2.Item1)},{N(a2.Item2)}\" " +
               $"stroke=\"{stroke}\" stroke-width=\"{N(width)}\" fill=\"none\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>";
    }

    /// <summary>
    /// Outlined chip or label.
    /// </summary>
    public static double ChipWidth(SvgDoc doc, string label, Font f = Font.MulishSemi, double size = 12)
        => doc.Measure(f, size, label) + 22;

    public static double Chip(SvgDoc doc, double x, double y, string label, string stroke, string fill, string text, Font f = Font.MulishSemi, double size = 12)
    {
        double w = ChipWidth(doc, label, f, size);
        double h = size + 13;
        doc.Raw($"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(w)}\" height=\"{N(h)}\" rx=\"{N(h / 2)}\" fill=\"{fill}\" stroke=\"{stroke}\" stroke-width=\"1.2\"/>");
        doc.Text(x + w / 2, y + h / 2 + size * 0.36, label, f, size, text, anchor: "middle");
        return w;
    }

    private static string Op(double o) => o >= 1 ? "" : $" opacity=\"{N(o)}\"";
}
