using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.IO;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal abstract class SyntaxNode
{
    private readonly SourceText _text;
    private readonly Lazy<ImmutableArray<SyntaxNode>> _children;

    /// <summary>
    /// Initializes a new instance of the <see cref="SyntaxNode"/> class with the specified source text.
    /// Sets up lazy initialization for the child syntax nodes in a thread-safe manner.
    /// </summary>
    /// <param name="text">The source text associated with this syntax node.</param>
    public SyntaxNode(SourceText text)
    {
        _text = text;
        _children = new Lazy<ImmutableArray<SyntaxNode>>(() => [.. GetChildren()], mode: LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>
    /// Gets the <see cref="SyntaxKind"/> value that represents the specific kind of this syntax node.
    /// </summary>
    public abstract SyntaxKind Kind { get; }

    /// <summary>
    /// Gets the text span covered by this syntax node.
    /// </summary>
    public virtual TextSpan Span
    {
        get
        {
            if (!Children.Any())
            {
                throw new InvalidOperationException("Cannot compute span for a node with no children.");
            }

            var first = Children[0].Span;
            var last = Children[^1].Span;
            return TextSpan.FromBounds(first.Start, last.End);
        }
    }

    /// <summary>
    /// Gets the location of this syntax node in the source text.
    /// </summary>
    public TextLocation Location => new(_text, Span);

    /// <summary>
    /// Gets an immutable array of child syntax nodes.
    /// </summary>
    /// <remarks>
    /// The array is created from a lazy-loaded collection to ensure thread safety and immutability
    /// after the first access.
    /// </remarks>
    public ImmutableArray<SyntaxNode> Children => _children.Value;

    /// <summary>
    /// When implemented in a derived class, retrieves the child syntax nodes of this node.
    /// </summary>
    /// <returns>
    /// An enumerable collection of child <see cref="SyntaxNode"/> instances.
    /// </returns>
    protected abstract IEnumerable<SyntaxNode> GetChildren();

    /// <summary>
    /// Writes a formatted representation of this syntax node and its subtree to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="textWriter">The writer to output the tree to.</param>
    public void WriteTo(TextWriter textWriter)
    {
        PrintTree(textWriter, this);
        textWriter.WriteLine();
    }

    /// <summary>
    /// Recursively prints the syntax tree structure to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="textWriter">The writer to output the tree to.</param>
    /// <param name="node">The current <see cref="SyntaxNode"/> being printed.</param>
    /// <param name="indent">The indentation string for formatting the tree structure.</param>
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

        var children = node.Children;
        for (int i = 0; i < children.Length; i++)
        {
            var childIndent = indent;
            if (i == children.Length - 1)
            {
                childIndent = indent.Replace("├──", "└──");
            }

            PrintTree(textWriter, children[i], childIndent);
        }
    }

    /// <summary>
    /// Returns a string representation of the syntax tree rooted at this node.
    /// </summary>
    /// <returns>
    /// A string containing the formatted syntax tree.
    /// </returns>
    public override string ToString()
    {
        using var stringWriter = new StringWriter();
        WriteTo(stringWriter);
        return stringWriter.ToString();
    }
}