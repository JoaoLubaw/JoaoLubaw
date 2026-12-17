using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ProfileGen;

public sealed record ContributionDay(DateOnly Date, int Count);

public sealed record RepoInfo(int Stars, DateTimeOffset? PushedAt, bool IsPrivate);

public sealed record LanguageShare(string Name, long Bytes);

public sealed record ProfileData
{
    public int TotalContributions { get; init; }
    public int Commits { get; init; }
    public int PullRequests { get; init; }
    public int Reviews { get; init; }
    public int Issues { get; init; }
    public int PrivateContributions { get; init; }
    public int Repositories { get; init; }
    public int Stars { get; init; }
    public int Followers { get; init; }
    public List<ContributionDay> Calendar { get; init; } = [];
    public List<LanguageShare> Languages { get; init; } = [];
    public Dictionary<string, RepoInfo> Repos { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public (int Current, int Longest) Streaks()
    {
        int longest = 0, run = 0;
        foreach (ContributionDay d in Calendar)
        {
            run = d.Count > 0 ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        int current = 0;
        for (int i = Calendar.Count - 1; i >= 0; i--)
        {
            if (Calendar[i].Count > 0) current++;
            else if (i == Calendar.Count - 1) continue;
            else break;
        }
        return (current, longest);
    }
}

public static class GitHubData
{
    public static async Task<ProfileData> FetchAsync(ProfileConfig cfg, string token)
    {
        using HttpClient http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("JoaoLubaw-profile-generator");
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        StringBuilder repoAliases = new StringBuilder();
        Dictionary<string, string> aliasToRepo = new Dictionary<string, string>();
        int i = 0;
        foreach (Project p in cfg.Projects.Where(p => !string.IsNullOrWhiteSpace(p.Repo)))
        {
            string[] parts = p.Repo!.Split('/', 2);
            if (parts.Length != 2) continue;
            string alias = $"p{i++}";
            aliasToRepo[alias] = p.Repo!;
            repoAliases.Append($$"""
                {{alias}}: repository(owner: {{JsonSerializer.Serialize(parts[0])}}, name: {{JsonSerializer.Serialize(parts[1])}}) { stargazerCount pushedAt isPrivate }
                """).Append('\n');
        }

        string query = $$"""
            query($login: String!) {
              user(login: $login) {
                followers { totalCount }
                repositories(ownerAffiliations: OWNER, isFork: false, first: 100, orderBy: {field: PUSHED_AT, direction: DESC}) {
                  totalCount
                  nodes {
                    stargazerCount
                    languages(first: 10, orderBy: {field: SIZE, direction: DESC}) { edges { size node { name } } }
                  }
                }
                contributionsCollection {
                  totalCommitContributions
                  totalPullRequestContributions
                  totalPullRequestReviewContributions
                  totalIssueContributions
                  restrictedContributionsCount
                  contributionCalendar {
                    totalContributions
                    weeks { contributionDays { date contributionCount } }
                  }
                }
              }
              {{repoAliases}}
            }
            """;

        string body = JsonSerializer.Serialize(new { query, variables = new { login = cfg.Login } });
        using HttpResponseMessage resp = await http.PostAsync("https://api.github.com/graphql",
            new StringContent(body, Encoding.UTF8, "application/json"));
        string text = await resp.Content.ReadAsStringAsync();
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"GitHub respondeu {(int)resp.StatusCode}: {text}");

        JsonNode root = JsonNode.Parse(text)!;
        if (root["errors"] is JsonArray errs && root["data"]?["user"] is null)
            throw new InvalidOperationException("Erro no GraphQL: " + errs.ToJsonString());

        JsonNode data = root["data"]!;
        JsonNode user = data["user"]!;
        JsonNode cc = user["contributionsCollection"]!;

        List<ContributionDay> calendar = cc["contributionCalendar"]!["weeks"]!.AsArray()
            .SelectMany(w => w!["contributionDays"]!.AsArray())
            .Select(d => new ContributionDay(DateOnly.Parse(d!["date"]!.GetValue<string>()),
                                              d["contributionCount"]!.GetValue<int>()))
            .OrderBy(d => d.Date)
            .ToList();

        HashSet<string> ignore = new HashSet<string>(cfg.IgnoreLanguages, StringComparer.OrdinalIgnoreCase);
        Dictionary<string, long> langBytes = new Dictionary<string, long>();
        int stars = 0;
        JsonArray repoNodes = user["repositories"]!["nodes"]!.AsArray();
        foreach (JsonNode r in repoNodes)
        {
            stars += r!["stargazerCount"]!.GetValue<int>();
            foreach (JsonNode e in r["languages"]!["edges"]!.AsArray())
            {
                string name = e!["node"]!["name"]!.GetValue<string>();
                if (ignore.Contains(name)) continue;
                langBytes[name] = langBytes.GetValueOrDefault(name) + e["size"]!.GetValue<long>();
            }
        }

        Dictionary<string, RepoInfo> repos = new Dictionary<string, RepoInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, string> aliasEntry in aliasToRepo)
        {
            string alias = aliasEntry.Key;
            string full = aliasEntry.Value;
            if (data[alias] is not JsonObject r) continue; // Repository unavailable or inaccessible.
            repos[full] = new RepoInfo(
                r["stargazerCount"]!.GetValue<int>(),
                r["pushedAt"] is JsonValue v ? DateTimeOffset.Parse(v.GetValue<string>()) : null,
                r["isPrivate"]!.GetValue<bool>());
        }

        return new ProfileData
        {
            TotalContributions = cc["contributionCalendar"]!["totalContributions"]!.GetValue<int>(),
            Commits = cc["totalCommitContributions"]!.GetValue<int>(),
            PullRequests = cc["totalPullRequestContributions"]!.GetValue<int>(),
            Reviews = cc["totalPullRequestReviewContributions"]!.GetValue<int>(),
            Issues = cc["totalIssueContributions"]!.GetValue<int>(),
            PrivateContributions = cc["restrictedContributionsCount"]!.GetValue<int>(),
            Repositories = user["repositories"]!["totalCount"]!.GetValue<int>(),
            Stars = stars,
            Followers = user["followers"]!["totalCount"]!.GetValue<int>(),
            Calendar = calendar,
            Languages = langBytes.OrderByDescending(kv => kv.Value)
                                 .Select(kv => new LanguageShare(kv.Key, kv.Value)).ToList(),
            Repos = repos,
        };
    }

    /// <summary>
    /// Mock data for testing the visual layout without a token (dotnet run -- --mock).
    /// </summary>
    public static ProfileData Mock(ProfileConfig cfg, DateOnly today)
    {
        Random rnd = new Random(42);
        DateOnly start = today.AddDays(-364 - (int)today.AddDays(-364).DayOfWeek);
        List<ContributionDay> cal = new List<ContributionDay>();
        for (DateOnly d = start; d <= today; d = d.AddDays(1))
        {
            bool weekend = d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            int c = rnd.NextDouble() < (weekend ? 0.35 : 0.8) ? rnd.Next(1, weekend ? 6 : 14) : 0;
            cal.Add(new ContributionDay(d, c));
        }
        for (int k = 1; k <= 9; k++) cal[^k] = cal[^k] with { Count = Math.Max(1, cal[^k].Count) };

        Dictionary<string, RepoInfo> repos = new Dictionary<string, RepoInfo>(StringComparer.OrdinalIgnoreCase);
        int n = 0;
        foreach (Project p in cfg.Projects.Where(p => p.Repo is not null))
            repos[p.Repo!] = new RepoInfo(n + 1, DateTimeOffset.UtcNow.AddDays(-(n++ * 9 + 1)), false);

        return new ProfileData
        {
            TotalContributions = cal.Sum(c => c.Count),
            Commits = (int)(cal.Sum(c => c.Count) * 0.82),
            PullRequests = 47,
            Reviews = 31,
            Issues = 12,
            PrivateContributions = 610,
            Repositories = 28,
            Stars = 14,
            Followers = 37,
            Calendar = cal,
            Languages =
            [
                new("C#", 912_000), new("TypeScript", 301_000), new("JavaScript", 160_000),
                new("HTML", 98_000), new("CSS", 61_000), new("Python", 22_000), new("Dockerfile", 4_000),
            ],
            Repos = repos,
        };
    }
}
