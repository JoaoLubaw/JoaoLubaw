using System.Text;
using ProfileGen;

// Usage:
//   dotnet run --project src/ProfileGen -- --config profile.json --out .          (requires GH_TOKEN)
//   dotnet run --project src/ProfileGen -- --config profile.json --out . --mock   (example data)

string configPath = "profile.json", outDir = ".";
bool mock = false;
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--config": configPath = args[++i]; break;
        case "--out": outDir = args[++i]; break;
        case "--mock": mock = true; break;
    }
}

ProfileConfig cfg = ProfileConfig.Load(configPath);
TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById(cfg.TimeZone);
DateTimeOffset now = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz);

ProfileData data;
if (mock)
{
    data = GitHubData.Mock(cfg, DateOnly.FromDateTime(now.DateTime));
}
else
{
    string token = Environment.GetEnvironmentVariable("GH_TOKEN")
                ?? throw new InvalidOperationException("Set GH_TOKEN or use --mock.");
    data = await GitHubData.FetchAsync(cfg, token);
}

string root = Path.GetDirectoryName(Path.GetFullPath(configPath))!;
Fonts fonts = new Fonts(Path.Combine(root, "assets", "fonts"));
Assets.Load(Path.Combine(root, "assets", "shapes"));

foreach (Lang lang in new[] { Lang.En, Lang.Pt })
{
    Ctx ctx = new Ctx(cfg, data, now, fonts, lang);
    string dir = Path.Combine(outDir, "profile", lang.Code());
    Directory.CreateDirectory(dir);
    void Save(string name, string svg)
    {
        File.WriteAllText(Path.Combine(dir, name), svg, new UTF8Encoding(false));
        Console.WriteLine($"  ✓ profile/{lang.Code()}/{name} ({svg.Length / 1024} KB)");
    }

    Save("header.svg", Cards.Header(ctx));
    Save("about.svg", Cards.About(ctx));
    Save("title-projects.svg", Cards.SlimTitle(ctx, "02", "projects", "projects.hint"));
    for (int i = 0; i < cfg.Projects.Count; i++)
        Save($"project-{i + 1}.svg", Cards.Project(ctx, cfg.Projects[i], i));
    Save("stack.svg", Cards.Stack(ctx));
    Save("title-activity.svg", Cards.SlimTitle(ctx, "04", "activity", "activity.hint"));
    Save("stats.svg", Cards.Stats(ctx));
    Save("langs.svg", Cards.Languages(ctx));
    Save("heatmap.svg", Cards.Heatmap(ctx));
    Save("contact.svg", Cards.Contact(ctx));
    Save("btn-lang.svg", Cards.Button(ctx, lang.T("switch"), outline: true));
    foreach (LinkButton b in cfg.Contact.Buttons)
        Save($"btn-{b.Id}.svg", Cards.Button(ctx, b.Label[lang]));

    string readme = lang == Lang.En ? "README.md" : "README.pt-BR.md";
    File.WriteAllText(Path.Combine(outDir, readme), Readme.Build(cfg, now, lang), new UTF8Encoding(false));
    Console.WriteLine($"  ✓ {readme}");
}

static class Readme
{
    public static string Build(ProfileConfig cfg, DateTimeOffset now, Lang lang)
    {
        // "?v=" changes every day so GitHub's image cache retrieves a new version.
        string v = now.ToString("yyyyMMdd");
        string dir = $"./profile/{lang.Code()}";
        string Img(string file, string alt, string width = "100%") =>
            $"<img src=\"{dir}/{file}?v={v}\" alt=\"{alt.Replace("\"", "'")}\" width=\"{width}\" />";
        // The profile page only renders README.md. From the English page, open the Portuguese file;
        // from the Portuguese file, go back to the profile page itself (not README.md inside the repo).
        string other = lang == Lang.En ? "./README.pt-BR.md" : $"https://github.com/{cfg.Login}";

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("<!-- Generated automatically by src/ProfileGen. Edit profile.json, not this file. -->");
        sb.AppendLine("<div align=\"center\">");
        sb.AppendLine();
        sb.AppendLine(Img("header.svg", $"{cfg.Name} — {cfg.Role[lang]}"));
        sb.AppendLine();
        sb.AppendLine($"<a href=\"{other}\"><img src=\"{dir}/btn-lang.svg?v={v}\" alt=\"{lang.T("switch")}\" height=\"40\" /></a>");
        sb.AppendLine();
        sb.AppendLine(Img("about.svg", string.Join(" ", cfg.About.Select(a => a[lang]))));
        sb.AppendLine();
        sb.AppendLine(Img("title-projects.svg", lang.T("projects")));
        sb.AppendLine();
        for (int i = 0; i < cfg.Projects.Count; i++)
        {
            Project p = cfg.Projects[i];
            string? url = p.Url ?? (p.Repo is null ? null : $"https://github.com/{p.Repo}");
            string img = Img($"project-{i + 1}.svg", $"{p.Name[lang]}: {p.Description[lang]}", "49%");
            sb.Append(url is null ? img : $"<a href=\"{url}\">{img}</a>");
            sb.AppendLine(i % 2 == 1 || i == cfg.Projects.Count - 1 ? "\n" : "");
        }
        sb.AppendLine(Img("stack.svg", lang.T("stack") + ": " + string.Join(", ", cfg.Stack.SelectMany(s => s.Items).Select(x => x[lang]))));
        sb.AppendLine();
        sb.AppendLine(Img("title-activity.svg", lang.T("activity")));
        sb.AppendLine();
        sb.AppendLine(Img("stats.svg", lang.T("stats"), "49%") + Img("langs.svg", lang.T("langs"), "49%"));
        sb.AppendLine();
        sb.AppendLine(Img("heatmap.svg", lang.T("heat")));
        sb.AppendLine();
        sb.AppendLine(Img("contact.svg", cfg.Contact.Title[lang]));
        sb.AppendLine();
        sb.AppendLine(string.Join("\n", cfg.Contact.Buttons.Select(b =>
            $"<a href=\"{b.Url}\"><img src=\"{dir}/btn-{b.Id}.svg?v={v}\" alt=\"{b.Label[lang]}\" height=\"46\" /></a>")));
        sb.AppendLine();
        sb.AppendLine("</div>");
        sb.AppendLine();
        sb.AppendLine($"<!-- {now:yyyy-MM-dd HH:mm} ({cfg.TimeZone}) -->");
        return sb.ToString();
    }
}
