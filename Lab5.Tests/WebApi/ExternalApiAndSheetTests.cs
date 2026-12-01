using System.Net;
using Lab5.CLI.Commands;
using Lab5.CLI.Parsing;
using Lab5.CLI.Presenter;
using Lab5.Core.Abstractions;
using Lab5.Core.Characters;
using Lab5.Infra.WebApi;
using Moq;

namespace Lab5.Tests.WebApi;

// Фікстура (IClassFixture<T>) для підготовки спільного тестового контексту
public class ExternalApiFixture
{
    public ExternalCharacterData SampleCharacter { get; } = new(
        Name: "Albedo",
        Description: "A genius known as the Kreideprinz.",
        Rarity: 5,
        Vision: "Geo",
        WeaponType: "Sword",
        Skills:
        [
            ("Favonius Bladework - Weiss", "Normal Attack"),
            ("Abiogenesis: Solar Isotoma", "Creates a Solar Isotoma.")
        ]);

    public ExternalWeaponData SampleWeapon { get; } = new(
        Name: "Cinnabar Spindle",
        Type: "Sword",
        Rarity: 4,
        BaseAttack: 45,
        SubStat: "DEF");
}

public class ExternalApiAndSheetTests(ExternalApiFixture fixture) : IClassFixture<ExternalApiFixture>
{
    [Fact]
    public void GameService_ImportCharacterAndWeapon_CreatesCharacterWithAbilitiesAndItem()
    {
        // Arrange
        var displayMock = new Mock<IDisplay>();
        var game = new GameService(displayMock.Object);

        // Act
        var character = game.ImportCharacterFromExternal(fixture.SampleCharacter, new Random(42));
        var weapon = game.ImportWeaponFromExternal(fixture.SampleWeapon);
        game.GiveItem(character, weapon);

        // Assert
        Assert.Equal("Albedo", character.Name);
        Assert.Equal(2, character.AvailableAbilities.Count);
        Assert.Single(character.ActiveItems);
        Assert.Equal("Cinnabar Spindle", character.ActiveItems[0].Name);
    }

    [Fact]
    public void CharacterTextPresenter_BuildCharacterSheet_RendersStructuredText()
    {
        // Arrange
        var displayMock = new Mock<IDisplay>();
        var game = new GameService(displayMock.Object);
        var character = game.ImportCharacterFromExternal(fixture.SampleCharacter, new Random(42));
        var weapon = game.ImportWeaponFromExternal(fixture.SampleWeapon);
        game.GiveItem(character, weapon);

        // Act
        var doc = CharacterTextPresenter.BuildCharacterSheet(
            character,
            fixture.SampleCharacter.Description,
            fixture.SampleCharacter.Vision);
        string rendered = doc.Root.Render(showId: true);

        // Assert
        Assert.Contains("Document: Character Sheet: Albedo", rendered);
        Assert.Contains("Element / Vision: Geo", rendered);
        Assert.Contains("# Stats (Rank 1)", rendered);
        Assert.Contains("Cinnabar Spindle", rendered);
        Assert.Contains("Abiogenesis: Solar Isotoma", rendered);
    }

    [Fact]
    public void ApiImportCharacterCommand_WithMockedApi_ImportsAndDisplaysSheet()
    {
        // Arrange
        var apiMock = new Mock<IExternalGameApi>();
        apiMock.Setup(a => a.GetCharacterAsync("albedo")).ReturnsAsync(fixture.SampleCharacter);
        apiMock.Setup(a => a.GetWeaponAsync("cinnabar-spindle")).ReturnsAsync(fixture.SampleWeapon);

        var displayMock = new Mock<IDisplay>();
        var ui = new ConsolePresenter(displayMock.Object);
        var game = new GameService(displayMock.Object);
        var cmd = new ApiImportCharacterCommand(apiMock.Object, game, ui);

        // Act
        cmd.Execute(CommandLineParser.Parse("api-import albedo --weapon cinnabar-spindle"));

        // Assert
        var imported = game.FindCharacter("Albedo");
        Assert.NotNull(imported);
        Assert.Single(imported.ActiveItems);
        displayMock.Verify(d => d.WriteLine(It.Is<string>(s => s.Contains("Character Sheet: Albedo"))), Times.Once);
    }

    [Fact]
    public async Task GenshinApiClient_ParsesHttpJsonResponseCorrectly()
    {
        // Arrange (імітація HTTP-відповіді від https://genshin.jmp.blue)
        string fakeJson = """
        {
          "name": "Diluc",
          "vision": "Pyro",
          "weapon": "Claymore",
          "rarity": 5,
          "description": "The tycoon of a winery empire in Mondstadt.",
          "skillTalents": [
            { "name": "Searing Onslaught", "description": "Performs a forward slash." }
          ]
        }
        """;

        var handler = new StubHttpMessageHandler(fakeJson);
        using var httpClient = new HttpClient(handler);
        var client = new GenshinApiClient(httpClient);

        // Act
        var result = await client.GetCharacterAsync("diluc");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Diluc", result.Name);
        Assert.Equal("Pyro", result.Vision);
        Assert.Equal(5, result.Rarity);
        Assert.Single(result.Skills);
        Assert.Equal("Searing Onslaught", result.Skills[0].Name);
    }

    private sealed class StubHttpMessageHandler(string jsonResponse) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(jsonResponse)
            };
            return Task.FromResult(response);
        }
    }
}
