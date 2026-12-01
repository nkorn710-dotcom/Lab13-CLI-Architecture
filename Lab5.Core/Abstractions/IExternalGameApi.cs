using Lab5.Core.Characters;
using Lab5.Core.Text;

namespace Lab5.Core.Abstractions;

public record ExternalCharacterData(
    string Name,
    string Description,
    int Rarity,
    string Vision,
    string WeaponType,
    List<(string Name, string Description)> Skills);

public record ExternalWeaponData(
    string Name,
    string Type,
    int Rarity,
    int BaseAttack,
    string SubStat);

public interface IExternalGameApi
{
    Task<List<string>> GetCharacterIdsAsync();
    Task<ExternalCharacterData?> GetCharacterAsync(string id);
    Task<List<string>> GetWeaponIdsAsync();
    Task<ExternalWeaponData?> GetWeaponAsync(string id);
}

public static class CharacterTextPresenter
{
    public static DocumentService BuildCharacterSheet(Character character, string description = "", string vision = "")
    {
        var doc = new DocumentService($"Character Sheet: {character.Name}");
        
        if (!string.IsNullOrWhiteSpace(vision))
            doc.AddParagraph("vision", $"Element / Vision: {vision}");
        if (!string.IsNullOrWhiteSpace(description))
            doc.AddParagraph("desc", $"Description: {description}");

        var statsHeading = doc.AddHeading("Stats", 1);
        statsHeading.AddChild(new Paragraph(100, "hp", $"Health (HP): {character.Health}"));
        statsHeading.AddChild(new Paragraph(101, "pwr", $"Power (ATK): {character.Power}"));
        statsHeading.AddChild(new Paragraph(102, "res", $"Resistance: {character.Resistance:P0}"));

        var itemsHeading = doc.AddHeading("Equipped Items", 1);
        if (character.ActiveItems.Count == 0)
            itemsHeading.AddChild(new Paragraph(200, "none_item", "No items equipped."));
        else
        {
            int idx = 201;
            foreach (var item in character.ActiveItems)
                itemsHeading.AddChild(new Paragraph(idx++, item.Name, $"{item.Name} (+HP: {item.HpBoost}, +PWR: {item.PowerBoost}, +RES: {item.ResBoost:P0})"));
        }

        var abilitiesHeading = doc.AddHeading("Abilities", 1);
        if (character.AvailableAbilities.Count == 0)
            abilitiesHeading.AddChild(new Paragraph(300, "none_ab", "No abilities learned."));
        else
        {
            int idx = 301;
            foreach (var ab in character.AvailableAbilities)
                abilitiesHeading.AddChild(new Paragraph(idx++, ab.Name, $"[ID:{ab.Id}] {ab.Name}: {ab.Description}"));
        }

        return doc;
    }
}
