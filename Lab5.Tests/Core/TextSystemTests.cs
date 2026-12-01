using Lab5.Core.Text;

namespace Lab5.Tests.Core;

public class TextSystemTests
{
    [Fact]
    public void DocumentService_Navigation_UpdatesCurrentPath()
    {
        // Arrange
        var doc = new DocumentService("RootDoc");
        doc.AddHeading("Chapter1", 1);

        // Act
        bool moved = doc.ChangeDirectoryByPath("Chapter1");
        doc.AddHeading("Section1", 2);
        doc.ChangeDirectoryByPath("Section1");

        // Assert
        Assert.True(moved);
        Assert.Equal("/Chapter1/Section1", doc.GetCurrentPath());
    }

    [Fact]
    public void DocumentService_Render_IncludesIdWhenRequested()
    {
        // Arrange
        var doc = new DocumentService("TestDoc");
        doc.AddParagraph("p1", "Hello world");

        // Act
        string renderedWithoutId = doc.Root.Render(showId: false);
        string renderedWithId = doc.Root.Render(showId: true);

        // Assert
        Assert.DoesNotContain("[ID:", renderedWithoutId);
        Assert.Contains("[ID:1] Document: TestDoc", renderedWithId);
        Assert.Contains("[ID:2] Hello world", renderedWithId);
    }

    [Fact]
    public void DocumentService_MoveUp_ReturnsToParent()
    {
        // Arrange
        var doc = new DocumentService("RootDoc");
        doc.AddHeading("Intro", 1);
        doc.ChangeDirectoryByPath("Intro");

        // Act
        bool movedUp = doc.MoveUp();

        // Assert
        Assert.True(movedUp);
        Assert.Equal("/", doc.GetCurrentPath());
    }
}
