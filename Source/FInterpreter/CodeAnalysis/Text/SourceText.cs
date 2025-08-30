using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Text;

/// <summary>
/// Represents the source text for Flintstone code, including line information and utility methods.
/// </summary>
internal sealed class SourceText
{
    private readonly string _text;
    private readonly List<int> _lineStarts = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="SourceText"/> class.
    /// </summary>
    /// <param name="text">The source text.</param>
    /// <param name="path">The file path associated with the source text.</param>
    private SourceText(string text, string path)
    {
        _text = text;
        Path = path;
        Lines = ParseLines(text);
    }

    /// <summary>
    /// Gets the file path associated with the source text.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the collection of lines in the source text.
    /// </summary>
    public ImmutableArray<TextLine> Lines { get; }

    /// <summary>
    /// Gets the character at the specified index in the source text.
    /// </summary>
    /// <param name="index">The character index.</param>
    /// <returns>The character at the specified index.</returns>
    public char this[int index] => _text[index];

    /// <summary>
    /// Gets the length of the source text.
    /// </summary>
    public int Length => _text.Length;

    /// <summary>
    /// Creates a new <see cref="SourceText"/> instance from the specified text and path.
    /// </summary>
    /// <param name="text">The source text.</param>
    /// <param name="path">The file path associated with the source text.</param>
    /// <returns>A new <see cref="SourceText"/> instance.</returns>
    public static SourceText From(string text, string path)
    {
        return new SourceText(text, path);
    }

    /// <summary>
    /// Parses the source text into lines.
    /// </summary>
    /// <param name="text">The source text to parse.</param>
    /// <returns>An immutable array of <see cref="TextLine"/> objects.</returns>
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
                position++;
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

    /// <summary>
    /// Gets the index of the line containing the specified character position.
    /// </summary>
    /// <param name="position">The character position.</param>
    /// <returns>The zero-based line index.</returns>
    public int GetLineIndex(int position)
    {
        if (_lineStarts.Count == 0)
            _lineStarts.AddRange(Lines.Select(static text => text.Start));

        var index = _lineStarts.BinarySearch(position);
        index = index < 0 ? ~index - 1 : index;

        return index;
    }

    /// <summary>
    /// Returns the entire source text as a string.
    /// </summary>
    /// <returns>The source text.</returns>
    public override string ToString()
    {
        return _text;
    }

    /// <summary>
    /// Returns a substring of the source text.
    /// </summary>
    /// <param name="start">The starting index.</param>
    /// <param name="length">The length of the substring.</param>
    /// <returns>The substring of the source text.</returns>
    public string ToString(int start, int length)
    {
        return _text.Substring(start, length);
    }
}