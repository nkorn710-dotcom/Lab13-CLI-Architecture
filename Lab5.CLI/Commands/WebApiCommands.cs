using Lab5.CLI.Parsing;
using Lab5.CLI.Presenter;
using Lab5.Core.Abstractions;
using Lab5.Core.Characters;

namespace Lab5.CLI.Commands;

public class ApiListCommand(IExternalGameApi api, ConsolePresenter ui) : ICommand
{
    public string Name => "api-ls";
    public string Description => "api-ls <chars|weapons> - lists available entities from remote API";

    public void Execute(ParsedCommand args)
    {
        if (args.PositionalArgs.Count == 0)
        {
            ui.ShowError("Usage: api-ls <chars|weapons>");
            return;
        }

        string category = args.PositionalArgs[0].ToLowerInvariant();

        try
        {
            if (category == "chars")
            {
                var ids = api.GetCharacterIdsAsync().GetAwaiter().GetResult();
                ui.ShowInfo($"Remote Characters ({ids.Count}): {string.Join(", ", ids.Take(20))} ...");
            }
            else if (category == "weapons")
            {
                var ids = api.GetWeaponIdsAsync().GetAwaiter().GetResult();
                ui.ShowInfo($"Remote Weapons ({ids.Count}): {string.Join(", ", ids.Take(20))} ...");
            }
            else
            {
                ui.ShowError("Unknown API category. Use 'chars' or 'weapons'.");
            }
        }
        catch (Exception ex)
        {
            ui.ShowError($"API request failed: {ex.Message}");
        }
    }
}

public class ApiImportCharacterCommand(IExternalGameApi api, GameService game, ConsolePresenter ui) : ICommand
{
    public string Name => "api-import";
    public string Description => "api-import <char_id> [--weapon <weapon_id>] - imports character & weapon from API and renders sheet";

    public void Execute(ParsedCommand args)
    {
        if (args.PositionalArgs.Count == 0)
        {
            ui.ShowError("Usage: api-import <char_id> [--weapon <weapon_id>]");
            return;
        }

        string charId = args.PositionalArgs[0];
        
        string? weaponId = args.GetOptionValue("--weapon");

        try
        {
            var extChar = api.GetCharacterAsync(charId).GetAwaiter().GetResult();
            if (extChar is null)
            {
                ui.ShowError($"Character '{charId}' not found in remote API.");
                return;
            }

            var character = game.ImportCharacterFromExternal(extChar);

            if (!string.IsNullOrWhiteSpace(weaponId))
            {
                var extWeapon = api.GetWeaponAsync(weaponId).GetAwaiter().GetResult();
                if (extWeapon is not null)
                {
                    var item = game.ImportWeaponFromExternal(extWeapon);
                    game.GiveItem(character, item);
                }
                else
                {
                    ui.ShowError($"Weapon '{weaponId}' not found in remote API.");
                }
            }

            var sheetDoc = CharacterTextPresenter.BuildCharacterSheet(character, extChar.Description, extChar.Vision);
            ui.ShowInfo("\n=== GENERATED CHARACTER SHEET (STRUCTURED TEXT) ===");
            ui.ShowInfo(sheetDoc.Root.Render(showId: true));
        }
        catch (Exception ex)
        {
            ui.ShowError($"API import failed: {ex.Message}");
        }
    }
}
