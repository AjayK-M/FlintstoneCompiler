namespace FInterpreter.CodeAnalysis.Text;

internal sealed class TextLine(int start, int length, int lineBreakWidth)
{
    public int Start { get; } = start;
    public int Length { get; } = length;
    public int End => Start + Length;
    public int LineBreakWidth { get; } = lineBreakWidth;
}