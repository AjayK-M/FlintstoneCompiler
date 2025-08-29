using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxBlockStatement(SourceText text, SyntaxToken openBraceToken,
    ImmutableArray<SyntaxStatement> statements, SyntaxToken closeBraceToken)
: SyntaxStatement(text)
{
    public override SyntaxKind Kind => SyntaxKind.BlockStatement;

    public SyntaxToken OpenBraceToken { get; } = openBraceToken;
    public ImmutableArray<SyntaxStatement> Statements { get; } = statements;
    public SyntaxToken CloseBraceToken { get; } = closeBraceToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return OpenBraceToken;
        foreach (var statement in Statements)
            yield return statement;
        yield return CloseBraceToken;
    }
}