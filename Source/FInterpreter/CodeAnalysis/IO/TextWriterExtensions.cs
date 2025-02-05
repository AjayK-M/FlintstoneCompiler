using System.CodeDom.Compiler;

namespace FInterpreter.CodeAnalysis.IO;

public static class TextWriterExtensions
{
    public static bool IsConsoleOut(this TextWriter textWriter)
    {
        return textWriter == Console.Out
            ? !Console.IsOutputRedirected
            : textWriter == Console.Error
            ? !Console.IsErrorRedirected && !Console.IsOutputRedirected
            : textWriter is IndentedTextWriter indentedTextWriter
              && indentedTextWriter.InnerWriter.IsConsoleOut();
    }

    public static void SetForeground(this TextWriter textWriter, ConsoleColor foregroundColor)
    {
        if (textWriter.IsConsoleOut())
        {
            Console.ForegroundColor = foregroundColor;
        }
    }

    public static void ResetColor(this TextWriter textWriter)
    {
        if (textWriter.IsConsoleOut())
        {
            Console.ResetColor();
        }
    }

    public static void WriteSpace(this TextWriter textWriter)
    {
        textWriter.Write(" ");
    }

    public static void WriteTab(this TextWriter textWriter)
    {
        textWriter.Write("    ");
    }

    public static void WriteNumber(this TextWriter textWriter, string? text)
    {
        textWriter.SetForeground(ConsoleColor.DarkCyan);
        textWriter.Write(text);
        textWriter.ResetColor();
    }

    public static void WriteIdentifier(this TextWriter textWriter, string? text)
    {
        textWriter.SetForeground(ConsoleColor.Red);
        textWriter.Write(text);
        textWriter.ResetColor();
    }

    public static void WriteKeyword(this TextWriter textWriter, string? text)
    {
        textWriter.SetForeground(ConsoleColor.DarkYellow);
        textWriter.Write(text);
        textWriter.ResetColor();
    }

    public static void WriteString(this TextWriter textWriter, string? text)
    {
        textWriter.SetForeground(ConsoleColor.Blue);
        textWriter.Write(text);
        textWriter.ResetColor();
    }

    public static void WritePunctuation(this TextWriter textWriter, string? text)
    {
        textWriter.SetForeground(ConsoleColor.DarkGray);
        textWriter.Write(text);
        textWriter.ResetColor();
    }

    public static void WriteDiagnostics(this TextWriter textWriter, Result result)
    {
        var diagnosticGroups = result.Diagnostics
            .Sort(static (x, y) => x.Location.Span.CompareTo(y.Location.Span))
            .GroupBy(x => x.Location.Path);

        foreach (var diagnosticGroup in diagnosticGroups)
        {
            foreach (var diagnostic in diagnosticGroup)
            {
                var path = diagnostic.Location.Path;
                var fileName = result.FileManager.RootPath == Constants.root ? "" : Path.GetFileName(path);
                var startLine = diagnostic.Location.StartLine + 1;
                var startCharacter = diagnostic.Location.StartCharacter + 1;
                var endLine = diagnostic.Location.EndLine + 1;
                var endCharacter = diagnostic.Location.EndCharacter + 1;

                textWriter.SetForeground(ConsoleColor.DarkRed);
                textWriter.Write($"{fileName}({startLine},{startCharacter},{endLine},{endCharacter}): ");
                textWriter.WriteLine(diagnostic);
                textWriter.ResetColor();

                var sourceText = result.FileManager.GetTree(path).Text;
                var lineIndex = sourceText.GetLineIndex(diagnostic.Location.Span.Start);
                var startIndex = sourceText.Lines[lineIndex].Start;
                var endIndex = sourceText.Lines[lineIndex].End + sourceText.Lines[lineIndex].LineBreakWidth;
                var characterIndex = diagnostic.Location.Span.Start;

                var text = sourceText.ToString();
                var prefix = text[startIndex..characterIndex];
                var error = text.Substring(characterIndex, diagnostic.Location.Span.Length);
                var suffix = text[(characterIndex + diagnostic.Location.Span.Length)..endIndex];

                textWriter.WriteTab();
                textWriter.Write(prefix);

                textWriter.SetForeground(ConsoleColor.DarkRed);
                textWriter.Write(error);
                textWriter.ResetColor();

                textWriter.Write(suffix);

                textWriter.WriteLine();
            }
        }

        textWriter.WriteLine();
    }
}