using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Text;

internal sealed class SourceText
{
    private readonly string _text;
    private readonly List<int> _lineStarts = [];

    private SourceText(string text, string path)
    {
        _text = text;
        Path = path;
        Lines = ParseLines(text);
    }

    public string Path { get; }
    public ImmutableArray<TextLine> Lines { get; }

    public char this[int index] => _text[index];
    public int Length => _text.Length;

    public static SourceText From(string text, string path)
    {
        return new SourceText(text, path);
    }

    private static ImmutableArray<TextLine> ParseLines(string text)
    {
        var lines = ImmutableArray.CreateBuilder<TextLine>();

        var position = 0;
        var lineStart = 0;

        while (position < text.Length)
        {
            var unixChecker = text[position].ToString();
            var nonUnixChecker = position + 1 >= text.Length ? string.Empty : text.Substring(position, 2);

            var lineBreakWidth = nonUnixChecker == Environment.NewLine ? 2 : unixChecker == Environment.NewLine ? 1 : 0;

            if (lineBreakWidth == 0)
            {
                position++;
            }
            else
            {
                var lineLength = position - lineStart;
                lines.Add(new TextLine(lineStart, lineLength, lineBreakWidth));

                position += lineBreakWidth;
                lineStart = position;
            }
        }

        if (position >= lineStart)
        {
            var lineLength = position - lineStart;
            lines.Add(new TextLine(lineStart, lineLength, 0));
        }

        return lines.ToImmutableArray();
    }

    public int GetLineIndex(int position)
    {
        if (_lineStarts.Count == 0)
        {
            _lineStarts.AddRange(Lines.Select(static text => text.Start));
        }

        var index = _lineStarts.BinarySearch(position);
        index = index < 0 ? ~index - 1 : index;

        return index;
    }

    public override string ToString()
    {
        return _text;
    }

    public string ToString(int start, int length)
    {
        return _text.Substring(start, length);
    }
}