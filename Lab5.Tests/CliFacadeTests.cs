using Lab5.CLI.Architecture;
using Lab5.CLI.Strategies;
using Lab5.Core.Abstractions;
using Lab5.Core.Characters;
using Xunit;

namespace Lab5.Tests;

public class CliFacadeTests
{
    private sealed class FakeDisplay(params string[] scriptedInputs) : IDisplay
    {
        private readonly Queue<string> _inputs = new(scriptedInputs);
        public List<string> Output { get; } = [];

        public void WriteLine(string text) => Output.Add(text);
        public void Write(string text) => Output.Add(text);
        public string? ReadLine() => _inputs.Count > 0 ? _inputs.Dequeue() : null;
    }

    [Fact]
    public void ArgParser_ShouldParseCommandPositionalAndOptions()
    {
        var parser = new ArgParser();
        var args = parser.ParseArgs("create \"Amber\" --hp 140 --pwr 28");

        Assert.Equal("create", args.CommandName);
        Assert.Equal("Amber", args.GetPositional(0));
        Assert.Equal(140, args.GetIntOption("hp", 0));
        Assert.Equal(28, args.GetIntOption("pwr", 0));
    }

    [Fact]
    public void CliFacade_ShouldListCharactersWithArtLink_AndShowCard()
    {
        var display = new FakeDisplay();
        var game = new GameService(display);
        var session = new CliGameSession(game);
        var cli = new CliFacade(display);

        cli.UseStrategy(new InfoCommandStrategy(cli, session))
           .UseStrategy(new InfrastructureCommandStrategy(cli, session, "test_save.json"));

        cli.ExecCommand("seed");
        cli.ExecCommand("list");
        cli.ExecCommand("info Diluc");

        Assert.Contains(display.Output, line => line.Contains("https://game.local"));
        Assert.Contains(display.Output, line => line.Contains("КАРТКА ПЕРСОНАЖА"));
    }

    [Fact]
    public void CliFacade_ShouldCreateCharacterViaDialog_AndRunMatchLoop()
    {
        var tempSave = Path.Combine(Path.GetTempPath(), $"lab13_{Guid.NewGuid():N}.json");
        try
        {
            var display = new FakeDisplay("Klee", "135", "38", "10");
            var game = new GameService(display);
            var session = new CliGameSession(game);
            var cli = new CliFacade(display);

            cli.UseStrategy(new InfoCommandStrategy(cli, session))
               .UseStrategy(new GameplayCommandStrategy(cli, session))
               .UseStrategy(new InfrastructureCommandStrategy(cli, session, tempSave));

            cli.ExecCommand("seed");
            cli.ExecCommand("create");
            Assert.NotNull(game.FindCharacter("Klee"));

            cli.ExecCommand("select Klee \"Ruin Guard\"");
            cli.ExecCommand("strategy crit");
            cli.ExecCommand("start");
            cli.ExecCommand("attack");
            cli.ExecCommand($"save \"{tempSave}\"");

            Assert.True(File.Exists(tempSave));
            Assert.Contains(display.Output, line => line.Contains("ГРУ РОЗПОЧАТО!"));
        }
        finally
        {
            if (File.Exists(tempSave)) File.Delete(tempSave);
        }
    }
}
