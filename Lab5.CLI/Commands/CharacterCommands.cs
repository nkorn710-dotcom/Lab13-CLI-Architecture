using Lab5.CLI.Parsing;
using Lab5.CLI.Presenter;
using Lab5.Core.Abstractions;
using Lab5.Core.Characters;

namespace Lab5.CLI.Commands;

public class CreateCharEntityCommand(GameService game, ConsolePresenter ui) : ICommand
{
    public string Name => "create";
    public string Description => "create <char|item|ability> - create entity interactively";

    public void Execute(ParsedCommand args)
    {
        if (args.PositionalArgs.Count == 0) { ui.ShowError("Usage: create <char|item|ability>"); return; }
        switch (args.PositionalArgs[0].ToLowerInvariant())
        {
            case "char":
                string name = ui.Ask("Name");
                int.TryParse(ui.Ask("Health (int)"), out int hp);
                int.TryParse(ui.Ask("Power (int)"), out int pwr);
                double.TryParse(ui.Ask("Resistance (0.0-1.0)"), out double res);
                game.CreateCharacter(string.IsNullOrWhiteSpace(name) ? "Hero" : name, hp > 0 ? hp : 100, pwr, res);
                break;
            case "item":
                string iName = ui.Ask("Item Name");
                int.TryParse(ui.Ask("HP Boost"), out int hpB);
                int.TryParse(ui.Ask("Power Boost"), out int pwrB);
                double.TryParse(ui.Ask("Res Boost (0.0-1.0)"), out double resB);
                game.CreateItem(string.IsNullOrWhiteSpace(iName) ? "Item" : iName, hpB, pwrB, resB);
                break;
            case "ability":
                string aName = ui.Ask("Ability Name");
                string desc = ui.Ask("Description");
                int.TryParse(ui.Ask("Damage Multiplier (e.g. 2)"), out int mult);
                game.CreateAbility(string.IsNullOrWhiteSpace(aName) ? "Skill" : aName, desc, mult > 0 ? mult : 2);
                break;
            default:
                ui.ShowError("Unknown type. Use: char, item, ability.");
                break;
        }
    }
}

public class AddToCharCommand(GameService game, ConsolePresenter ui) : ICommand
{
    public string Name => "add";
    public string Description => "add --char_id <id/name> --id <id/name> [--ability_id <num>]";

    public void Execute(ParsedCommand args)
    {
        string? cKey = args.GetOptionValue("--char_id") ?? (args.PositionalArgs.Count > 0 ? args.PositionalArgs[0] : null);
        string? oKey = args.GetOptionValue("--id") ?? (args.PositionalArgs.Count > 1 ? args.PositionalArgs[1] : null);
        if (cKey is null || oKey is null) { ui.ShowError("Specify --char_id and --id."); return; }

        var ch = game.FindCharacter(cKey);
        if (ch is null) { ui.ShowError($"Character '{cKey}' not found."); return; }

        string kind = ui.Ask("Add (item) or (ability)?").ToLowerInvariant();
        if (kind == "item")
        {
            var item = game.FindItem(oKey);
            if (item is null) { ui.ShowError("Item not found."); return; }
            game.GiveItem(ch, item);
        }
        else if (kind == "ability")
        {
            var ab = game.FindAbility(oKey);
            if (ab is null) { ui.ShowError("Ability not found."); return; }
            int? customId = int.TryParse(args.GetOptionValue("--ability_id"), out int cid) ? cid : null;
            game.GrantAbility(ch, ab, customId);
        }
        else ui.ShowError("Type 'item' or 'ability'.");
    }
}

public class ActCharCommand(GameService game, ConsolePresenter ui) : ICommand
{
    public string Name => "act";
    public string Description => "act <attack|heal|ability> <actor> <target> [--id <id/name>]";

    public void Execute(ParsedCommand args)
    {
        if (args.PositionalArgs.Count < 3) { ui.ShowError("Usage: act <attack|heal|ability> <actor> <target> [--id <id>]"); return; }
        var actor = game.FindCharacter(args.PositionalArgs[1]);
        var target = game.FindCharacter(args.PositionalArgs[2]);
        if (actor is null || target is null) { ui.ShowError("Actor or target not found."); return; }

        switch (args.PositionalArgs[0].ToLowerInvariant())
        {
            case "attack": game.Attack(actor, target); break;
            case "heal": game.Heal(actor, target); break;
            case "ability":
                string? abKey = args.GetOptionValue("--id");
                if (abKey is null) { ui.ShowError("Specify --id <id/name>."); return; }
                game.UseAbility(actor, abKey, target);
                break;
            default: ui.ShowError("Unknown action."); break;
        }
    }
}

public class LsCharCommand(GameService game, ConsolePresenter ui) : ICommand
{
    public string Name => "ls";
    public string Description => "ls <char|item|ability> [--id <id/name>]";

    public void Execute(ParsedCommand args)
    {
        if (args.PositionalArgs.Count == 0) { ui.ShowError("Usage: ls <char|item|ability> [--id <id/name>]"); return; }
        string? filter = args.GetOptionValue("--id");

        switch (args.PositionalArgs[0].ToLowerInvariant())
        {
            case "char":
                if (filter is not null)
                {
                    var c = game.FindCharacter(filter);
                    if (c is null) { ui.ShowError("Not found."); return; }
                    ui.ShowInfo($"[ID:{c.Id}] {c.Name} | HP:{c.Health} PWR:{c.Power} RES:{c.Resistance:P0}");
                    ui.ShowInfo($"  Items: {string.Join(", ", c.ActiveItems.Select(i => i.Name))}");
                    ui.ShowInfo($"  Abilities: {string.Join(", ", c.AvailableAbilities.Select(a => $"{a.Name}(ID:{a.Id})"))}");
                }
                else foreach (var c in game.Characters) ui.ShowInfo($"[ID:{c.Id}] {c.Name} (HP:{c.Health}, Alive:{c.IsAlive})");
                break;

            case "item":
                foreach (var i in game.Items.Where(x => filter is null || x.Id.ToString() == filter || x.Name.Equals(filter, StringComparison.OrdinalIgnoreCase)))
                {
                    var owners = game.Characters.Where(c => c.ActiveItems.Contains(i)).Select(c => c.Name);
                    ui.ShowInfo($"[ID:{i.Id}] {i.Name} (+HP:{i.HpBoost}, +PWR:{i.PowerBoost}, +RES:{i.ResBoost:P0}) | Used by: {(owners.Any() ? string.Join(", ", owners) : "None")}");
                }
                break;

            case "ability":
                foreach (var a in game.Abilities.Where(x => filter is null || x.Id.ToString() == filter || x.Name.Equals(filter, StringComparison.OrdinalIgnoreCase)))
                {
                    var users = game.Characters.Where(c => c.AvailableAbilities.Contains(a)).Select(c => c.Name);
                    ui.ShowInfo($"[ID:{a.Id}] {a.Name} ({a.Description}) | Known by: {(users.Any() ? string.Join(", ", users) : "None")}");
                }
                break;
        }
    }
}

public class SaveGameCommand(GameService game, IDataStorage<GameSnapshot> storage, ConsolePresenter ui) : ICommand
{
    public string Name => "save";
    public string Description => "save [<filename.json>] - saves game state to JSON";

    public void Execute(ParsedCommand args)
    {
        string file = args.PositionalArgs.Count > 0 ? args.PositionalArgs[0] : "game_state.json";
        storage.Save(file, game.ExportState());
        ui.ShowSuccess($"Game saved to '{file}'.");
    }
}

public class LoadGameCommand(GameService game, IDataStorage<GameSnapshot> storage, ConsolePresenter ui) : ICommand
{
    public string Name => "load";
    public string Description => "load [<filename.json>] - loads game state from JSON";

    public void Execute(ParsedCommand args)
    {
        string file = args.PositionalArgs.Count > 0 ? args.PositionalArgs[0] : "game_state.json";
        var snap = storage.Load(file);
        if (snap is null) { ui.ShowError($"File '{file}' not found."); return; }
        game.ImportState(snap);
        ui.ShowSuccess($"Game loaded from '{file}'.");
    }
}
