using Lab5.Core.Characters;

namespace Lab5.CLI.Rendering;

/// <summary>
/// Рендерер короткого рядка персонажа для каталогу.
/// </summary>
public class CharacterRowRenderer : IRenderer<Character>
{
    public string Render(Character c)
    {
        string status = c.IsAlive ? "ALIVE" : "DEFEATED";
        string slug = c.Name.ToLowerInvariant().Replace(' ', '-');
        return $"[{c.Id,2}] {c.Name,-16} | HP: {c.Health,4} | PWR: {c.Power,3} | RES: {c.Resistance,4:P0} | {status,-8} | Art: https://game.local{slug}.png";
    }
}

/// <summary>
/// Рендерер детальної картки персонажа (включає посилання на графіку, спорядження та вміння).
/// </summary>
public class CharacterCardRenderer : IRenderer<Character>
{
    public string Render(Character c)
    {
        string slug = c.Name.ToLowerInvariant().Replace(' ', '-');
        string items = c.ActiveItems.Count > 0 ? string.Join(", ", c.ActiveItems.Select(i => i.Name)) : "немає";
        string skills = c.AvailableAbilities.Count > 0 ? string.Join(", ", c.AvailableAbilities.Select(a => $"{a.Name} (x{a.DamageMultiplier})")) : "немає";

        return $"""
                === КАРТКА ПЕРСОНАЖА [ID:{c.Id}] ===
                Ім'я:        {c.Name}
                Стан:        {(c.IsAlive ? "Боєздатний" : "Переможений")}
                Параметри:   HP = {c.Health} | PWR = {c.Power} | RES = {c.Resistance:P0}
                Графіка:     https://game.local{slug}.png
                Спорядження: {items}
                Здібності:   {skills}
                ====================================
                """;
    }
}
