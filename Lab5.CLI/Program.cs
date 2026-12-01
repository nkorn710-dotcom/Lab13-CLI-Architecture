using Lab5.CLI.Commands;
using Lab5.CLI.Presenter;
using Lab5.CLI.Repl;
using Lab5.Core.Abstractions;
using Lab5.Core.Characters;
using Lab5.Core.Text;
using Lab5.Infra.Data;
using Lab5.Infra.Display;
using Lab5.Infra.WebApi;

IDisplay display = new ConsoleDisplay();
var ui = new ConsolePresenter(display);

string? mode = args.FirstOrDefault(a => a is "--text" or "--chars" or "-chars");
if (mode is null)
{
    ui.ShowInfo("Select mode (default: text):");
    ui.ShowInfo("  1. Text (--text)");
    ui.ShowInfo("  2. Characters (--chars)");
    mode = ui.Ask("Choice [1/2]") == "2" ? "--chars" : "--text";
}

if (mode is "--chars" or "-chars")
{
    var game = new GameService(display);
    IDataStorage<GameSnapshot> storage = new JsonFileStorage<GameSnapshot>();
    using var httpClient = new HttpClient();
    IExternalGameApi webApi = new GenshinApiClient(httpClient);

    var hero = game.CreateCharacter("Arthur", 100, 20, 0.2);
    var orc = game.CreateCharacter("Orc", 120, 15, 0.1);
    var fireball = game.CreateAbility("Fireball", "2x power fire damage", 2);
    game.GrantAbility(hero, fireball);

    ICommand[] cmds =
    [
        new CreateCharEntityCommand(game, ui),
        new AddToCharCommand(game, ui),
        new ActCharCommand(game, ui),
        new LsCharCommand(game, ui),
        new SaveGameCommand(game, storage, ui),
        new LoadGameCommand(game, storage, ui),
        new ApiListCommand(webApi, ui),
        new ApiImportCharacterCommand(webApi, game, ui)
    ];
    new ReplEngine(cmds, ui, () => "[Chars]").Run();
}
else
{
    var doc = new DocumentService("MainDocument");
    IDataStorage<TextNodeModel> storage = new JsonFileStorage<TextNodeModel>();
    doc.AddParagraph("intro", "Welcome to Lab5 structured text.");

    ICommand[] cmds =
    [
        new PwdTextCommand(doc, ui),
        new PrintTextCommand(doc, ui),
        new AddTextCommand(doc, ui),
        new RmTextCommand(doc, ui),
        new UpTextCommand(doc, ui),
        new CdTextCommand(doc, ui),
        new SaveDocCommand(doc, storage, ui),
        new LoadDocCommand(doc, storage, ui)
    ];
    new ReplEngine(cmds, ui, () => $"[Text:{doc.GetCurrentPath()}]").Run();
}
