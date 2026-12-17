using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProfileGen;

public enum Lang { En, Pt }

[JsonConverter(typeof(LocConverter))]
public sealed record Loc(string En, string Pt)
{
    public string this[Lang l] => l == Lang.Pt ? Pt : En;
    public static implicit operator Loc(string s) => new(s, s);
}

public sealed class LocConverter : JsonConverter<Loc>
{
    public override Loc Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        if (r.TokenType == JsonTokenType.String) return r.GetString()!;
        using JsonDocument doc = JsonDocument.ParseValue(ref r);
        string en = doc.RootElement.TryGetProperty("en", out JsonElement enElement) ? enElement.GetString() ?? "" : "";
        string pt = doc.RootElement.TryGetProperty("pt", out JsonElement ptElement) ? ptElement.GetString() ?? en : en;
        return new Loc(en.Length > 0 ? en : pt, pt);
    }

    public override void Write(Utf8JsonWriter w, Loc v, JsonSerializerOptions o)
    {
        w.WriteStartObject(); w.WriteString("en", v.En); w.WriteString("pt", v.Pt); w.WriteEndObject();
    }
}

/// <summary>
/// Editable content (profile.json).
/// </summary>
public sealed record ProfileConfig
{
    public required string Login { get; init; }
    public string Name { get; init; } = "";
    public string Monogram { get; init; } = "jl.";
    public Loc Greeting { get; init; } = "HI,";
    public Loc Role { get; init; } = "";
    public Loc Subtitle { get; init; } = "";
    public Loc Tagline { get; init; } = "";
    public string TimeZone { get; init; } = "America/Sao_Paulo";
    public List<Loc> About { get; init; } = [];
    public List<Pillar> Pillars { get; init; } = [];
    public List<Project> Projects { get; init; } = [];
    public List<StackGroup> Stack { get; init; } = [];
    public Contact Contact { get; init; } = new();
    public List<string> IgnoreLanguages { get; init; } = [];

    public static ProfileConfig Load(string path)
        => JsonSerializer.Deserialize<ProfileConfig>(File.ReadAllText(path), JsonOpts)
           ?? throw new InvalidOperationException($"Não consegui ler {path}");

    public static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };
}

public sealed record Pillar(Loc Title, Loc Text);

public sealed record Project
{
    public required Loc Name { get; init; }
    public string? Repo { get; init; }
    public string? Url { get; init; }
    public Loc Note { get; init; } = "";
    public Loc Description { get; init; } = "";
    public List<Loc> Tags { get; init; } = [];
    public Loc? Status { get; init; }
}

public sealed record StackGroup(Loc Label, List<Loc> Items);

public sealed record Contact
{
    public Loc Title { get; init; } = "Let's talk?";
    public Loc Text { get; init; } = "";
    public List<LinkButton> Buttons { get; init; } = [];
}

public sealed record LinkButton(string Id, Loc Label, string Url);
