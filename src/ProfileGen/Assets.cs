using System.Globalization;
using System.Text.RegularExpressions;

namespace ProfileGen;

/// <summary>
/// Visual Identity (assets/shapes/*.svg, the same as the portfolio).
/// Every one is drawn within a box (x, y, w, h) with the requested color.
/// </summary>
public static partial class Assets
{
    private sealed record Shape(double MinX, double MinY, double W, double H, string Inner);

    private static readonly Dictionary<string, Shape> Shapes = new();
    private static int _uid;

    public static void Load(string dir)
    {
        foreach (string file in Directory.GetFiles(dir, "*.svg"))
        {
            string src = File.ReadAllText(file);
            double[] vb = ViewBoxRx().Match(src).Groups[1].Value
                .Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray();
            int open = src.IndexOf('>', src.IndexOf("<svg", StringComparison.Ordinal)) + 1;
            int close = src.LastIndexOf("</svg>", StringComparison.Ordinal);
            Shapes[Path.GetFileNameWithoutExtension(file)] = new Shape(vb[0], vb[1], vb[2], vb[3], src[open..close].Trim());
        }
    }

    /// <summary>
    /// Draw the shape <paramref name="name"/> stretched to fit in (x,y,w,h).
    /// keepAspect: keeps the aspect ratio (centered) — use for strokes, which should not be deformed.
    /// </summary>
    public static string Draw(string name, double x, double y, double w, double h, string color,
        double opacity = 1, double rotate = 0, bool keepAspect = false, bool flipX = false)
    {
        Shape s = Shapes[name];
        double sx = w / s.W, sy = h / s.H;
        double ox = 0, oy = 0;
        if (keepAspect)
        {
            double k = Math.Min(sx, sy);
            ox = (w - s.W * k) / 2; oy = (h - s.H * k) / 2;
            sx = sy = k;
        }
        double cx = x + w / 2; double cy = y + h / 2;
        string flip = flipX ? $" translate({N(cx)} 0) scale(-1 1) translate({N(-cx)} 0)" : "";
        string rot = rotate != 0 ? $" rotate({N(rotate)} {N(cx)} {N(cy)})" : "";
        string t = $"{flip}{rot} translate({N(x + ox)} {N(y + oy)}) scale({N(sx, 4)} {N(sy, 4)}) translate({N(-s.MinX)} {N(-s.MinY)})".Trim();

        string inner = s.Inner.Replace("#000", color);
        if (inner.Contains("id=\""))
        {
            string id = $"u{++_uid}";
            inner = IdRx().Replace(inner, m => $"id=\"{m.Groups[1].Value}-{id}\"");
            inner = UrlRx().Replace(inner, m => $"url(#{m.Groups[1].Value}-{id})");
        }
        string op = opacity < 1 ? $" opacity=\"{N(opacity)}\"" : "";
        return $"<g transform=\"{t}\" fill=\"{color}\"{op}>{inner}</g>";
    }

    private static string N(double v, int d = 2) => Math.Round(v, d).ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex("viewBox=\"([^\"]+)\"")] private static partial Regex ViewBoxRx();
    [GeneratedRegex("id=\"([^\"]+)\"")] private static partial Regex IdRx();
    [GeneratedRegex(@"url\(#([^)]+)\)")] private static partial Regex UrlRx();
}
