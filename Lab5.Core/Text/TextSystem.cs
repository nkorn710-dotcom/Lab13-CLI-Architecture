using System.Text;

namespace Lab5.Core.Text;

public class TextNodeModel
{
    public int Id { get; set; }
    public string NodeType { get; set; } = ""; // Root, Heading, Paragraph, Link
    public string Name { get; set; } = "";
    public string? Content { get; set; }
    public string? Url { get; set; }
    public int Rank { get; set; }
    public List<TextNodeModel> Children { get; set; } = [];
}

public interface IText
{
    int Id { get; }
    string Name { get; }
    Container? Parent { get; set; }
    string Render(bool showId = false, int indent = 0);
    TextNodeModel ToModel();
}

public abstract class Container(int id, string name, Container? parent = null) : IText
{
    protected readonly List<IText> _children = [];
    public int Id { get; } = id;
    public string Name { get; } = name;
    public Container? Parent { get; set; } = parent;
    public IReadOnlyList<IText> Children => _children.AsReadOnly();
    public bool IsRoot => Parent is null;

    public void AddChild(IText child)
    {
        child.Parent = this;
        _children.Add(child);
    }

    public bool RemoveChild(IText child) => _children.Remove(child);

    public IText? FindChildByName(string name) =>
        _children.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public abstract string Render(bool showId = false, int indent = 0);
    public abstract TextNodeModel ToModel();
}

public abstract class Leaf(int id, string name, string? content) : IText
{
    protected readonly string? _content = content;
    public int Id { get; } = id;
    public string Name { get; } = name;
    public Container? Parent { get; set; }

    public abstract string Render(bool showId = false, int indent = 0);
    public abstract TextNodeModel ToModel();
}

public class Root(int id, string title) : Container(id, title, null)
{
    public override string Render(bool showId = false, int indent = 0)
    {
        var sb = new StringBuilder();
        string idTag = showId ? $"[ID:{Id}] " : "";
        sb.AppendLine($"{idTag}Document: {Name}");
        foreach (var child in _children)
            sb.Append(child.Render(showId, indent + 1));
        return sb.ToString();
    }

    public override TextNodeModel ToModel() => new()
    {
        Id = Id,
        NodeType = "Root",
        Name = Name,
        Children = _children.Select(c => c.ToModel()).ToList()
    };
}

public class Heading(int id, string name, int rank, Container? parent = null) : Container(id, name, parent)
{
    public int Rank { get; } = Math.Max(0, rank);

    public override string Render(bool showId = false, int indent = 0)
    {
        var sb = new StringBuilder();
        string tabs = new('\t', indent);
        string idTag = showId ? $"[ID:{Id}] " : "";
        sb.AppendLine($"{tabs}{idTag}# {Name} (Rank {Rank})");
        foreach (var child in _children)
            sb.Append(child.Render(showId, indent + 1));
        return sb.ToString();
    }

    public override TextNodeModel ToModel() => new()
    {
        Id = Id,
        NodeType = "Heading",
        Name = Name,
        Rank = Rank,
        Children = _children.Select(c => c.ToModel()).ToList()
    };
}

public class Paragraph(int id, string name, string? content) : Leaf(id, name, content)
{
    public override string Render(bool showId = false, int indent = 0)
    {
        string tabs = new('\t', indent);
        string idTag = showId ? $"[ID:{Id}] " : "";
        return $"{tabs}{idTag}{_content ?? ""}{Environment.NewLine}";
    }

    public override TextNodeModel ToModel() => new()
    {
        Id = Id,
        NodeType = "Paragraph",
        Name = Name,
        Content = _content
    };
}

public class Link(int id, string name, string url) : Leaf(id, name, name)
{
    public string Url { get; } = url;

    public override string Render(bool showId = false, int indent = 0)
    {
        string tabs = new('\t', indent);
        string idTag = showId ? $"[ID:{Id}] " : "";
        return $"{tabs}{idTag}[{Name}]({Url}){Environment.NewLine}";
    }

    public override TextNodeModel ToModel() => new()
    {
        Id = Id,
        NodeType = "Link",
        Name = Name,
        Url = Url
    };
}

public class DocumentService
{
    private int _nextId = 1;
    public Root Root { get; private set; }
    public Container Current { get; private set; }

    public DocumentService(string title = "MainDocument")
    {
        Root = new Root(_nextId++, title);
        Current = Root;
    }

    public string GetCurrentPath()
    {
        var stack = new Stack<string>();
        Container? node = Current;
        while (node is not null && !node.IsRoot)
        {
            stack.Push(node.Name);
            node = node.Parent;
        }
        return "/" + string.Join("/", stack);
    }

    public Heading AddHeading(string name, int rank = 1)
    {
        var h = new Heading(_nextId++, name, rank, Current);
        Current.AddChild(h);
        return h;
    }

    public Paragraph AddParagraph(string name, string content)
    {
        var p = new Paragraph(_nextId++, name, content);
        Current.AddChild(p);
        return p;
    }

    public Link AddLink(string name, string url)
    {
        var l = new Link(_nextId++, name, url);
        Current.AddChild(l);
        return l;
    }

    public bool MoveUp()
    {
        if (Current.IsRoot || Current.Parent is null) return false;
        Current = Current.Parent;
        return true;
    }

    public bool ChangeDirectoryByPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path == ".") return true;
        if (path == "/") { Current = Root; return true; }

        Container target = path.StartsWith('/') ? Root : Current;
        foreach (var part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == ".") continue;
            if (part == "..")
            {
                if (target.Parent is null) return false;
                target = target.Parent;
            }
            else
            {
                if (target.FindChildByName(part) is not Container next) return false;
                target = next;
            }
        }
        Current = target;
        return true;
    }

    public bool ChangeDirectoryById(int id)
    {
        var found = FindContainerById(Root, id);
        if (found is null) return false;
        Current = found;
        return true;
    }

    private static Container? FindContainerById(Container node, int id)
    {
        if (node.Id == id) return node;
        foreach (var child in node.Children.OfType<Container>())
        {
            var res = FindContainerById(child, id);
            if (res is not null) return res;
        }
        return null;
    }

    public bool RemoveChildByName(string name)
    {
        var child = Current.FindChildByName(name);
        return child is not null && Current.RemoveChild(child);
    }

    public bool RemoveCurrentAndMoveUp()
    {
        if (Current.IsRoot || Current.Parent is null) return false;
        var toRemove = Current;
        Current = Current.Parent;
        return Current.RemoveChild(toRemove);
    }

    public TextNodeModel ExportDocument() => Root.ToModel();

    public void ImportDocument(TextNodeModel model)
    {
        int maxId = 0;
        IText BuildNode(TextNodeModel m, Container? parent)
        {
            if (m.Id > maxId) maxId = m.Id;
            return m.NodeType switch
            {
                "Root" => BuildContainer(new Root(m.Id, m.Name), m.Children),
                "Heading" => BuildContainer(new Heading(m.Id, m.Name, m.Rank, parent), m.Children),
                "Paragraph" => new Paragraph(m.Id, m.Name, m.Content),
                "Link" => new Link(m.Id, m.Name, m.Url ?? ""),
                _ => new Paragraph(m.Id, m.Name, m.Content)
            };
        }

        Container BuildContainer(Container c, List<TextNodeModel> children)
        {
            foreach (var childModel in children)
                c.AddChild(BuildNode(childModel, c));
            return c;
        }

        if (BuildNode(model, null) is Root newRoot)
        {
            Root = newRoot;
            Current = Root;
            _nextId = maxId + 1;
        }
    }
}
