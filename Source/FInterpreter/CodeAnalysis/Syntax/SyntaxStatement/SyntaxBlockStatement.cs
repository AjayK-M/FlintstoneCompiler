using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxBlockStatement(SyntaxTree tree, SyntaxToken openBraceToken,
    ImmutableArray<SyntaxStatement> statements, SyntaxToken closeBraceToken) 
: SyntaxStatement(tree)
{
    public override SyntaxKind Kind => SyntaxKind.BlockStatement;

    public SyntaxToken OpenBraceToken { get; } = openBraceToken;
    public ImmutableArray<SyntaxStatement> Statements { get; } = statements;
    public SyntaxToken CloseBraceToken { get; } = closeBraceToken;
}