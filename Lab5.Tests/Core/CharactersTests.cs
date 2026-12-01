using Lab5.Core.Abstractions;
using Lab5.Core.Characters;
using Moq;

namespace Lab5.Tests.Core;

public class CharactersTests
{
    [Theory]
    [InlineData(100, 0.2, 50, 60)] // (1 - 0.2) * 50 = 40 шкоди -> 100 - 40 = 60 HP
    [InlineData(100, 0.0, 30, 70)] // без опору -> 100 - 30 = 70 HP
    [InlineData(50, 0.5, 200, 0)]  // здоров'я не падає нижче 0
    public void Character_TakeDamage_CalculatesHealthCorrectly(int initialHp, double res, int rawDmg, int expectedHp)
    {
        // Arrange
        var character = new Character(1, "Arthur", initialHp, 20, res);

        // Act
        character.TakeDamage(rawDmg);

        // Assert
        Assert.Equal(expectedHp, character.Health);
    }

    [Fact]
    public void Character_EquipItem_AppliesStatBoosts()
    {
        // Arrange
        var character = new Character(1, "Arthur", 100, 10, 0.1);
        var sword = new Item(1, "Excalibur", hpBoost: 20, powerBoost: 15, resBoost: 0.1);

        // Act
        character.EquipItem(sword);

        // Assert
        Assert.Equal(120, character.Health);
        Assert.Equal(25, character.Power);
        Assert.Equal(0.2, character.Resistance, precision: 2);
        Assert.Contains(sword, character.ActiveItems);
    }

    [Fact]
    public void GameService_Attack_LogsActionUsingDisplayMock()
    {
        // Arrange
        var displayMock = new Mock<IDisplay>();
        var game = new GameService(displayMock.Object);
        var hero = game.CreateCharacter("Arthur", 100, 20, 0.0);
        var orc = game.CreateCharacter("Orc", 100, 10, 0.0);

        // Act
        game.Attack(hero, orc);

        // Assert
        Assert.Equal(80, orc.Health);
        displayMock.Verify(d => d.WriteLine(It.Is<string>(s => s.Contains("attacked Orc for 20 dmg"))), Times.Once);
    }

    [Fact]
    public void GameService_ExportAndImportState_PreservesCharacters()
    {
        // Arrange
        var displayMock = new Mock<IDisplay>();
        var game = new GameService(displayMock.Object);
        game.CreateCharacter("Arthur", 150, 25, 0.3);
        var snapshot = game.ExportState();

        var restoredGame = new GameService(displayMock.Object);

        // Act
        restoredGame.ImportState(snapshot);

        // Assert
        var restoredHero = restoredGame.FindCharacter("Arthur");
        Assert.NotNull(restoredHero);
        Assert.Equal(150, restoredHero.Health);
        Assert.Equal(25, restoredHero.Power);
    }
}
