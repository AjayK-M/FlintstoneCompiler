namespace FInterpreter.CodeAnalysis.Text;

public readonly struct TextLocation
{
    internal TextLocation(SourceText text, TextSpan span)
    {
        Span = span;
        Path = text.Path;
        StartLine = text.GetLineIndex(span.Start);
        StartCharacter = span.Start - text.Lines[StartLine].Start;
        EndLine = text.GetLineIndex(span.End);
        EndCharacter = span.End - text.Lines[StartLine].Start;
    }

    internal TextLocation(SourceText text, int start, int length) : this(text, new TextSpan(start, length)) { }

    public TextSpan Span { get; }
    public string Path { get; }
    public int StartLine { get; }
    public int StartCharacter { get; }
    public int EndLine { get; }
    public int EndCharacter { get; }

    public override string ToString()
    {
        return $"{Path}({StartLine}:{StartCharacter})";
    }
}
