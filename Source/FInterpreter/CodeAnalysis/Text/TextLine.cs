namespace FInterpreter.CodeAnalysis.Text;

internal sealed class TextLine(SourceText text, int index, int start, int length, int lineBreakWidth)
{
    internal SourceText Text { get; } = text;
    public int Index { get; } = index;
    public int Start { get; } = start;
    public int Length { get; } = length;
    public int End => Start + Length;
    public int LineBreakWidth { get; } = lineBreakWidth;
    public TextSpan Span => new(Start, Length);

    public override string ToString()
    {
        return Text.ToString(Span);
    }
}