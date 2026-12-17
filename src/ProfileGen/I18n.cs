using System.Globalization;

namespace ProfileGen;

/// <summary>
/// Fixed interface text in both languages.
/// </summary>
public static class I18n
{
    private static readonly Dictionary<string, Loc> S = new()
    {
        ["about"] = new("ABOUT ME", "SOBRE MIM"),
        ["pillars"] = new("my pillars", "meus pilares"),
        ["projects"] = new("PROJECTS", "PROJETOS"),
        ["projects.hint"] = new("click a card to open it", "clique num card para abrir"),
        ["stack"] = new("TECH STACK", "TECNOLOGIAS"),
        ["activity"] = new("ACTIVITY", "ATIVIDADE"),
        ["activity.hint"] = new("updated every day", "atualizado todo dia"),
        ["stats"] = new("THIS YEAR", "NESTE ANO"),
        ["stats.contrib"] = new("contributions in the last year", "contribuições no último ano"),
        ["stats.commits"] = new("commits", "commits"),
        ["stats.prs"] = new("PRs and reviews", "PRs e revisões"),
        ["stats.repos"] = new("repositories", "repositórios"),
        ["streak.current"] = new("{0} days in a row  ·  best: {1}", "{0} dias seguidos  ·  recorde: {1}"),
        ["streak.one"] = new("1 day in a row  ·  best: {1}", "1 dia seguido  ·  recorde: {1}"),
        ["streak.best"] = new("longest streak: {1} days", "maior sequência: {1} dias"),
        ["langs"] = new("LANGUAGES", "LINGUAGENS"),
        ["langs.other"] = new("Other", "Outras"),
        ["langs.note"] = new("by code volume across my repositories", "por volume de código nos meus repositórios"),
        ["heat"] = new("CONTRIBUTIONS", "CONTRIBUIÇÕES"),
        ["heat.total"] = new("{0} in the last year", "{0} no último ano"),
        ["heat.less"] = new("less", "menos"),
        ["heat.more"] = new("more", "mais"),
        ["heat.private"] = new("includes private repositories", "inclui repositórios privados"),
        ["thanks"] = new("thanks for stopping by", "obrigado pela visita"),
        ["ago.today"] = new("updated today", "atualizado hoje"),
        ["ago.yesterday"] = new("updated yesterday", "atualizado ontem"),
        ["ago.days"] = new("updated {0} days ago", "atualizado há {0} dias"),
        ["ago.weeks"] = new("updated {0} weeks ago", "atualizado há {0} semanas"),
        ["ago.months"] = new("updated {0} months ago", "atualizado há {0} meses"),
        ["ago.years"] = new("updated over a year ago", "atualizado há mais de um ano"),
        ["stars.one"] = new("1 star", "1 estrela"),
        ["stars.many"] = new("{0} stars", "{0} estrelas"),
        ["switch"] = new("LER EM PORTUGUÊS", "READ IN ENGLISH"),
    };

    private static readonly string[] MonthsEn = ["jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec"];
    private static readonly string[] MonthsPt = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];
    private static readonly string[] DaysEn = ["sunday", "monday", "tuesday", "wednesday", "thursday", "friday", "saturday"];
    private static readonly string[] DaysPt = ["domingo", "segunda", "terça", "quarta", "quinta", "sexta", "sábado"];

    public static string T(this Lang l, string key, params object[] args)
        => args.Length == 0 ? S[key][l] : string.Format(CultureInfo.InvariantCulture, S[key][l], args);

    public static string Month(this Lang l, int m) => (l == Lang.Pt ? MonthsPt : MonthsEn)[m - 1];

    public static string Stamp(this Lang l, DateTimeOffset d) => l == Lang.Pt
        ? $"{DaysPt[(int)d.DayOfWeek]}, {d.Day} {MonthsPt[d.Month - 1]} {d.Year}"
        : $"{DaysEn[(int)d.DayOfWeek]}, {MonthsEn[d.Month - 1]} {d.Day} {d.Year}";

    public static string Num(this Lang l, double v, string fmt = "#,0")
    {
        string s = v.ToString(fmt, CultureInfo.InvariantCulture);
        return l == Lang.Pt ? s.Replace(',', '§').Replace('.', ',').Replace('§', '.') : s;
    }

    public static string Code(this Lang l) => l == Lang.Pt ? "pt" : "en";
}
