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
        Lines = ParseLines(this, text);
    }

    public string Path { get; }
    public ImmutableArray<TextLine> Lines { get; }

    public char this[int index] => _text[index];
    public int Length => _text.Length;

    public static SourceText From(string text, string path = Constants.root)
    {
        return new SourceText(text, path);
    }

    private static ImmutableArray<TextLine> ParseLines(SourceText sourceText, string text)
    {
        var lines = ImmutableArray.CreateBuilder<TextLine>();

        var position = 0;
        var lineStart = 0;

        while (position < text.Length)
        {
            var lineBreakWidth = GetLineBreakWidth(text, position);

            if (lineBreakWidth == 0)
            {
                position++;
            }
            else
            {
                AddLine(lines, sourceText, position, lineStart, lineBreakWidth);

                position += lineBreakWidth;
                lineStart = position;
            }
        }

        if (position >= lineStart)
        {
            AddLine(lines, sourceText, position, lineStart, 0);
        }

        return lines.ToImmutableArray();
    }

    private static void AddLine(ImmutableArray<TextLine>.Builder result, SourceText sourceText, int position,
        int lineStart, int lineBreakWidth)
    {
        var lineLength = position - lineStart;
        result.Add(new TextLine(sourceText, result.Count, lineStart, lineLength, lineBreakWidth));
    }

    private static int GetLineBreakWidth(string text, int i)
    {
        var current = text[i];
        var next = i + 1 >= text.Length ? '\0' : text[i + 1];

        return IsEndOfLineString(new string([current, next])) ? 2 : IsEndOfLineCharacter(current) ? 1 : 0;
    }

    private static bool IsEndOfLineCharacter(char character)
    {
        return character == '\r' || character == '\n';
    }

    private static bool IsEndOfLineString(string text)
    {
        return text == "\r\n";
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

    public string ToString(TextSpan span)
    {
        return ToString(span.Start, span.Length);
    }
}