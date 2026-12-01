using Lab5.Core.Characters;
using Lab5.Core.Text;
using Lab5.Infra.Data;

namespace Lab5.Tests.Infra;

public class JsonFileStorageTests
{
    [Fact]
    public void JsonFileStorage_SaveAndLoad_RestoresDocumentModel()
    {
        // Arrange
        var storage = new JsonFileStorage<TextNodeModel>();
        string tempFile = Path.Combine(Path.GetTempPath(), $"test_doc_{Guid.NewGuid()}.json");
        var doc = new DocumentService("SavedDoc");
        doc.AddParagraph("p1", "Persistent content");

        try
        {
            // Act
            storage.Save(tempFile, doc.ExportDocument());
            var loadedModel = storage.Load(tempFile);

            // Assert
            Assert.NotNull(loadedModel);
            Assert.Equal("SavedDoc", loadedModel.Name);
            Assert.Single(loadedModel.Children);
            Assert.Equal("Persistent content", loadedModel.Children[0].Content);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public void JsonFileStorage_LoadNonExistentFile_ReturnsNull()
    {
        // Arrange
        var storage = new JsonFileStorage<GameSnapshot>();

        // Act
        var result = storage.Load("non_existent_file_12345.json");

        // Assert
        Assert.Null(result);
    }
}
