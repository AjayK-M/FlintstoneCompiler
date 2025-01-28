using FInterpreter.CodeAnalysis;
using FInterpreter.CodeAnalysis.Text;
using Xunit;

namespace FTests.CodeAnalysis.Syntax;

public class SourceTextTest
{
    [Theory]
    [InlineData("\r\n", 2)]
    [InlineData("\r\n\r\n", 3)]
    internal void SourceText_IncludesLastLine(string text, int expectedLineCount)
    {
        var sourceText = SourceText.From(text, path: Constants.root);
        int lineCount = sourceText.Lines.Length;

        Assert.Equal(expectedLineCount, lineCount);
    }
}