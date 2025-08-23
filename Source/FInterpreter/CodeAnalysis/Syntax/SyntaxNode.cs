using System.Reflection;
using FInterpreter.CodeAnalysis.IO;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal abstract class SyntaxNode(SourceText text)
{
    private IEnumerable<SyntaxNode>? _children = null;

    public abstract SyntaxKind Kind { get; }

    public virtual TextSpan Span
    {
        get
        {
            var children = GetChildren();

            var first = children.First().Span;
            var last = children.Last().Span;

            return TextSpan.FromBounds(first.Start, last.End);
        }
    }

    public TextLocation Location => new(text, Span);

    public IEnumerable<SyntaxNode> GetChildren()
    {
        if (_children == null)
        {
            List<SyntaxNode> children = [];

            var properties = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var property in properties)
            {
                if (typeof(SyntaxNode).IsAssignableFrom(property.PropertyType)
                    && property.GetValue(this) is SyntaxNode nodeChild)
                {
                    children.Add(nodeChild);
                }
                else if (typeof(IEnumerable<SyntaxNode>).IsAssignableFrom(property.PropertyType)
                         && property.GetValue(this) is IEnumerable<SyntaxNode> nodeChildren)
                {
                    foreach (var child in nodeChildren.Where(static child => child != null))
                    {
                        children.Add(child);
                    }
                }
            }

            _children = children;
        }

        return _children;
    }

    public void WriteTo(TextWriter textWriter)
    {
        PrintTree(textWriter, this);
        textWriter.WriteLine();
    }

    private static void PrintTree(TextWriter textWriter, SyntaxNode node, string indent = "")
    {
        var isToConsole = textWriter == Console.Out;
        if (isToConsole)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
        }
        textWriter.Write(indent);

        if (isToConsole)
        {
            Console.ForegroundColor = node switch
            {
                SyntaxComponent => ConsoleColor.Blue,
                SyntaxStatement => ConsoleColor.DarkYellow,
                SyntaxExpression => ConsoleColor.DarkGreen,
                SyntaxSet => ConsoleColor.Green,
                _ => ConsoleColor.DarkGray,
            };
        }
        textWriter.Write(node.Kind.ToString());

        if (node is SyntaxToken token && token.Value != null)
        {
            if (isToConsole)
            {
                Console.ForegroundColor = ConsoleColor.DarkCyan;
            }
            textWriter.WriteSpace();
            textWriter.Write(token.Value.ToString() ?? "");
        }

        if (isToConsole)
        {
            Console.ResetColor();
        }

        textWriter.WriteLine();

        indent = indent.Replace("└──", "   ");
        indent = indent.Replace("├──", "│  ");
        indent += "├── ";

        IEnumerable<SyntaxNode> children = node.GetChildren();
        for (int i = 0; i < children.Count(); i++)
        {
            if (i == children.Count() - 1)
            {
                indent = indent.Replace("├──", "└──");
            }

            PrintTree(textWriter, children.ElementAt(i), indent);
        }
    }

    public override string ToString()
    {
        using var stringWriter = new StringWriter();
        WriteTo(stringWriter);
        return stringWriter.ToString();
    }
}