using Lab5.CLI.Parsing;
using Lab5.CLI.Presenter;
using Lab5.Core.Abstractions;
using Lab5.Core.Text;

namespace Lab5.CLI.Commands;

public class PwdTextCommand(DocumentService doc, ConsolePresenter ui) : ICommand
{
    public string Name => "pwd";
    public string Description => "pwd - prints current path in document";
    public void Execute(ParsedCommand args) => ui.ShowInfo(doc.GetCurrentPath());
}

public class PrintTextCommand(DocumentService doc, ConsolePresenter ui) : ICommand
{
    public string Name => "print";
    public string Description => "print [--whole] [--id] - renders document";
    public void Execute(ParsedCommand args)
    {
        var target = args.HasOption("--whole") ? doc.Root : doc.Current;
        ui.ShowInfo(target.Render(args.HasOption("--id")));
    }
}

public class AddTextCommand(DocumentService doc, ConsolePresenter ui) : ICommand
{
    public string Name => "add";
    public string Description => "add <container|leaf> <heading|paragraph|link> - interactive creation";
    public void Execute(ParsedCommand args)
    {
        if (args.PositionalArgs.Count < 2) { ui.ShowError("Usage: add <container|leaf> <heading|paragraph|link>"); return; }
        string cat = args.PositionalArgs[0].ToLowerInvariant();
        string type = args.PositionalArgs[1].ToLowerInvariant();

        if (cat == "container" && type == "heading")
        {
            string title = ui.Ask("Heading title");
            int.TryParse(ui.Ask("Rank (e.g. 1)"), out int rank);
            var h = doc.AddHeading(string.IsNullOrWhiteSpace(title) ? "Heading" : title, rank > 0 ? rank : 1);
            ui.ShowSuccess($"Added Heading [ID:{h.Id}] '{h.Name}'.");
        }
        else if (cat == "leaf" && type == "paragraph")
        {
            string name = ui.Ask("Paragraph name");
            string text = ui.Ask("Text content");
            var p = doc.AddParagraph(string.IsNullOrWhiteSpace(name) ? "para" : name, text);
            ui.ShowSuccess($"Added Paragraph [ID:{p.Id}] '{p.Name}'.");
        }
        else if (cat == "leaf" && type == "link")
        {
            string title = ui.Ask("Link title");
            string url = ui.Ask("URL");
            var l = doc.AddLink(string.IsNullOrWhiteSpace(title) ? "Link" : title, url);
            ui.ShowSuccess($"Added Link [ID:{l.Id}] '{l.Name}'.");
        }
        else ui.ShowError("Supported: 'add container heading', 'add leaf paragraph', 'add leaf link'.");
    }
}

public class RmTextCommand(DocumentService doc, ConsolePresenter ui) : ICommand
{
    public string Name => "rm";
    public string Description => "rm [<elem_name>] - removes element or current container";
    public void Execute(ParsedCommand args)
    {
        string target = args.PositionalArgs.Count > 0 ? $"element '{args.PositionalArgs[0]}'" : $"current '{doc.Current.Name}'";
        if (!ui.Ask($"Remove {target}? (y/n)").Equals("y", StringComparison.OrdinalIgnoreCase)) { ui.ShowInfo("Cancelled."); return; }

        bool ok = args.PositionalArgs.Count > 0 ? doc.RemoveChildByName(args.PositionalArgs[0]) : doc.RemoveCurrentAndMoveUp();
        if (ok) ui.ShowSuccess("Removed."); else ui.ShowError("Cannot remove (not found or Root).");
    }
}

public class UpTextCommand(DocumentService doc, ConsolePresenter ui) : ICommand
{
    public string Name => "up";
    public string Description => "up - moves to parent container";
    public void Execute(ParsedCommand args) { if (!doc.MoveUp()) ui.ShowInfo("Already at Root."); }
}

public class CdTextCommand(DocumentService doc, ConsolePresenter ui) : ICommand
{
    public string Name => "cd";
    public string Description => "cd <path> | --id <container_id> - navigates to container";
    public void Execute(ParsedCommand args)
    {
        if (int.TryParse(args.GetOptionValue("--id"), out int id))
        {
            if (!doc.ChangeDirectoryById(id)) ui.ShowError($"Container ID {id} not found.");
            return;
        }
        if (args.PositionalArgs.Count > 0)
        {
            if (!doc.ChangeDirectoryByPath(args.PositionalArgs[0])) ui.ShowError($"Path '{args.PositionalArgs[0]}' not found.");
            return;
        }
        ui.ShowError("Usage: cd <path> or cd --id <id>");
    }
}

public class SaveDocCommand(DocumentService doc, IDataStorage<TextNodeModel> storage, ConsolePresenter ui) : ICommand
{
    public string Name => "save";
    public string Description => "save [<filename.json>] - saves document to JSON";
    public void Execute(ParsedCommand args)
    {
        string file = args.PositionalArgs.Count > 0 ? args.PositionalArgs[0] : "document.json";
        storage.Save(file, doc.ExportDocument());
        ui.ShowSuccess($"Document saved to '{file}'.");
    }
}

public class LoadDocCommand(DocumentService doc, IDataStorage<TextNodeModel> storage, ConsolePresenter ui) : ICommand
{
    public string Name => "load";
    public string Description => "load [<filename.json>] - loads document from JSON";
    public void Execute(ParsedCommand args)
    {
        string file = args.PositionalArgs.Count > 0 ? args.PositionalArgs[0] : "document.json";
        var model = storage.Load(file);
        if (model is null) { ui.ShowError($"File '{file}' not found."); return; }
        doc.ImportDocument(model);
        ui.ShowSuccess($"Document loaded from '{file}'.");
    }
}
