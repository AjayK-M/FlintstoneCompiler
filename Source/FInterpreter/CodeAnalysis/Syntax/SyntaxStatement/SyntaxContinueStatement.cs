using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxContinueStatement(SourceText text, SyntaxToken continueKeyword, SyntaxToken endOfLineToken)
: SyntaxStatement(text)
{
    public override SyntaxKind Kind => SyntaxKind.ContinueStatement;

    public SyntaxToken ContinueKeyword { get; } = continueKeyword;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return ContinueKeyword;
        yield return EndOfLineToken;
    }
}