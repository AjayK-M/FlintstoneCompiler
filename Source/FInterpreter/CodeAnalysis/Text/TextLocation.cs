using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Text;

public readonly struct TextLocation
{
    internal TextLocation(SyntaxTree tree, TextSpan span)
    {
        Text = tree.Text;
        Span = span;
    }

    internal TextLocation(SyntaxTree tree, int start, int length)
    {
        Text = tree.Text;
        Span = new TextSpan(start, length);
    }

    internal SourceText Text { get; }
    public TextSpan Span { get; }
    public string Path => Text.Path;
    public int StartLine => Text.GetLineIndex(Span.Start);
    public int StartCharacter => Span.Start - Text.Lines[StartLine].Start;
    public int EndLine => Text.GetLineIndex(Span.End);
    public int EndCharacter => Span.End - Text.Lines[StartLine].Start;

    public override string ToString()
    {
        return $"{Path}({StartLine}:{StartCharacter})";
    }
}
