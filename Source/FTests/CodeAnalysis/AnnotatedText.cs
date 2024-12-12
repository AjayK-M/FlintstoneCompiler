using System.Collections.Immutable;
using System.Text;
using FInterpreter.CodeAnalysis.Text;

namespace FTests.CodeAnalysis;

internal sealed class AnnotatedText(string text, ImmutableArray<TextSpan> textSpans)
{
    public string Text { get; } = text;
    public ImmutableArray<TextSpan> TextSpans { get; } = textSpans;

    public static AnnotatedText Parse(string text)
    {
        text = UnIndent(text);

        var textBuilder = new StringBuilder();
        var spanBuilder = ImmutableArray.CreateBuilder<TextSpan>();

        var startStack = new Stack<int>();
        var position = 0;
        foreach (var character in text)
        {
            if (character == '‹')
            {
                startStack.Push(position);
            }
            else if (character == '›')
            {
                if (startStack.Count == 0)
                {
                    throw new ArgumentException("Too many '›' in input", nameof(text));
                }

                var start = startStack.Pop();
                var length = position - start;

                var textSpan = new TextSpan(start, length);
                spanBuilder.Add(textSpan);
            }
            else
            {
                position++;
                textBuilder.Append(character);
            }
        }

        return startStack.Count != 0
            ? throw new ArgumentException("Too many '‹' in input", nameof(text))
            : new AnnotatedText(textBuilder.ToString(), spanBuilder.ToImmutableArray());
    }

    private static string UnIndent(string text)
    {
        var lines = UnIndentLines(text);
        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    public static string[] UnIndentLines(string text)
    {
        var lines = new List<string>();

        using (StringReader stringReader = new(text))
        {
            string? line;
            while ((line = stringReader.ReadLine()) != null)
            {
                lines.Add(line);
            }
        }

        var minIndent = int.MaxValue;
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line.Trim().Length == 0)
            {
                lines[i] = string.Empty;
                continue;
            }

            var indent = line.Length - line.TrimStart().Length;
            minIndent = Math.Min(minIndent, indent);
        }

        for (var i = 0; i < lines.Count; i++)
        {
            if (string.IsNullOrEmpty(lines[i]))
            {
                continue;
            }

            lines[i] = lines[i][minIndent..];
        }

        while (lines.Count > 0 && lines[0].Length == 0)
        {
            lines.RemoveAt(0);
        }

        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return [.. lines];
    }
}
