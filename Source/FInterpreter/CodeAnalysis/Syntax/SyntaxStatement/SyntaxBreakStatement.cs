using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxBreakStatement(SourceText text, SyntaxToken breakKeyword, SyntaxToken endOfLineToken)
: SyntaxStatement(text)
{
    public override SyntaxKind Kind => SyntaxKind.BreakStatement;

    public SyntaxToken BreakKeyword { get; } = breakKeyword;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return BreakKeyword;
        yield return EndOfLineToken;
    }
}