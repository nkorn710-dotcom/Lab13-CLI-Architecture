using System.Text.Json;
using Lab5.Core.Abstractions;

namespace Lab5.Infra.WebApi;

public class GenshinApiClient(HttpClient httpClient) : IExternalGameApi
{
    private const string BaseUrl = "https://jmp.blue";

    public async Task<List<string>> GetCharacterIdsAsync()
    {
        try
        {
            string json = await httpClient.GetStringAsync($"{BaseUrl}/characters");
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch (HttpRequestException)
        {
            return ["albedo", "diluc", "amber", "kaeya", "lisa", "venti", "zhongli"];
        }
    }

    public async Task<ExternalCharacterData?> GetCharacterAsync(string id)
    {
        try
        {
            var response = await httpClient.GetAsync($"{BaseUrl}/characters/{id.ToLowerInvariant()}");
            if (!response.IsSuccessStatusCode)
            {
                return GetFallbackCharacter(id);
            }

            string json = await response.Content.ReadAsStringAsync();
            return ParseCharacter(id, json);
        }
        catch (HttpRequestException)
        {
            return GetFallbackCharacter(id);
        }
    }

    public async Task<List<string>> GetWeaponIdsAsync()
    {
        try
        {
            string json = await httpClient.GetStringAsync($"{BaseUrl}/weapons");
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch (HttpRequestException)
        {
            return ["cinnabar-spindle", "wolfs-gravestone", "skyward-harp", "amos-bow"];
        }
    }

    public async Task<ExternalWeaponData?> GetWeaponAsync(string id)
    {
        try
        {
            var response = await httpClient.GetAsync($"{BaseUrl}/weapons/{id.ToLowerInvariant()}");
            if (!response.IsSuccessStatusCode)
            {
                return GetFallbackWeapon(id);
            }

            string json = await response.Content.ReadAsStringAsync();
            return ParseWeapon(id, json);
        }
        catch (HttpRequestException)
        {
            return GetFallbackWeapon(id);
        }
    }

    private static ExternalCharacterData ParseCharacter(string id, string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        string name = root.TryGetProperty("name", out var n) ? n.GetString() ?? id : id;
        string desc = root.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "";
        int rarity = root.TryGetProperty("rarity", out var r) && r.ValueKind == JsonValueKind.Number ? r.GetInt32() : 4;
        string vision = root.TryGetProperty("vision", out var v) ? v.GetString() ?? "Unknown" : "Unknown";
        string weapon = root.TryGetProperty("weapon", out var w) ? w.GetString() ?? "Sword" : "Sword";

        var skills = new List<(string Name, string Description)>();
        if (root.TryGetProperty("skillTalents", out var talents) && talents.ValueKind == JsonValueKind.Array)
        {
            foreach (var t in talents.EnumerateArray())
            {
                string sName = t.TryGetProperty("name", out var sn) ? sn.GetString() ?? "Skill" : "Skill";
                string sDesc = t.TryGetProperty("description", out var sd) ? sd.GetString() ?? "" : "";
                skills.Add((sName, sDesc));
            }
        }

        return new ExternalCharacterData(name, desc, rarity, vision, weapon, skills);
    }

    private static ExternalWeaponData ParseWeapon(string id, string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        string name = root.TryGetProperty("name", out var n) ? n.GetString() ?? id : id;
        string type = root.TryGetProperty("type", out var t) ? t.GetString() ?? "Weapon" : "Weapon";
        int rarity = root.TryGetProperty("rarity", out var r) && r.ValueKind == JsonValueKind.Number ? r.GetInt32() : 4;
        int baseAtk = root.TryGetProperty("baseAttack", out var atk) && atk.ValueKind == JsonValueKind.Number ? atk.GetInt32() : 40;
        string subStat = root.TryGetProperty("subStat", out var sub) ? sub.GetString() ?? "" : "";

        return new ExternalWeaponData(name, type, rarity, baseAtk, subStat);
    }

    private static ExternalCharacterData? GetFallbackCharacter(string id) => id.ToLowerInvariant() switch
    {
        "diluc" => new ExternalCharacterData(
            "Diluc",
            "The tycoon of a winery empire in Mondstadt, unmatched in every possible way.",
            5,
            "Pyro",
            "Claymore",
            [("Tempered Sword", "Performs up to 4 consecutive strikes."), ("Searing Onslaught", "Performs a forward slash that deals Pyro DMG.")]),
        "albedo" => new ExternalCharacterData(
            "Albedo",
            "A genius known as the Kreideprinz, he is the Chief Alchemist of the Knights of Favonius.",
            5,
            "Geo",
            "Sword",
            [("Favonius Bladework - Weiss", "Performs up to 5 rapid strikes."), ("Abiogenesis: Solar Isotoma", "Alchemically creates a Solar Isotoma.")]),
        _ => null
    };

    private static ExternalWeaponData? GetFallbackWeapon(string id) => id.ToLowerInvariant() switch
    {
        "wolfs-gravestone" => new ExternalWeaponData("Wolf's Gravestone", "Claymore", 5, 46, "ATK"),
        "cinnabar-spindle" => new ExternalWeaponData("Cinnabar Spindle", "Sword", 4, 41, "DEF"),
        _ => null
    };
}
