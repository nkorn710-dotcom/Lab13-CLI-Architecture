using Lab5.CLI.Commands;
using Lab5.CLI.Parsing;
using Lab5.CLI.Presenter;
using Lab5.Core.Abstractions;
using Lab5.Core.Characters;
using Lab5.Core.Text;
using Moq;

namespace Lab5.Tests.CLI;

public class CliCommandsTests
{
    [Fact]
    public void CommandLineParser_ParsesQuotedArgsAndOptions()
    {
        // Arrange
        string input = "act ability Arthur Orc --id 1";

        // Act
        var parsed = CommandLineParser.Parse(input);

        // Assert
        Assert.Equal("act", parsed.Name);
        Assert.Equal(3, parsed.PositionalArgs.Count);
        Assert.Equal("ability", parsed.PositionalArgs[0]);
        Assert.Equal("1", parsed.GetOptionValue("--id"));
    }

    [Fact]
    public void PwdTextCommand_ExecutesAndPrintsCurrentPath()
    {
        // Arrange
        var displayMock = new Mock<IDisplay>();
        var ui = new ConsolePresenter(displayMock.Object);
        var doc = new DocumentService("Doc");
        doc.AddHeading("Chapter1", 1);
        doc.ChangeDirectoryByPath("Chapter1");
        var cmd = new PwdTextCommand(doc, ui);

        // Act
        cmd.Execute(CommandLineParser.Parse("pwd"));

        // Assert
        displayMock.Verify(d => d.WriteLine("/Chapter1"), Times.Once);
    }

    [Fact]
    public void ActCharCommand_Attack_DamagesTargetAndLogs()
    {
        // Arrange
        var displayMock = new Mock<IDisplay>();
        var ui = new ConsolePresenter(displayMock.Object);
        var game = new GameService(displayMock.Object);
        var hero = game.CreateCharacter("Arthur", 100, 25, 0.0);
        var orc = game.CreateCharacter("Orc", 100, 10, 0.0);
        var cmd = new ActCharCommand(game, ui);

        // Act
        cmd.Execute(CommandLineParser.Parse("act attack Arthur Orc"));

        // Assert
        Assert.Equal(75, orc.Health);
    }
}
