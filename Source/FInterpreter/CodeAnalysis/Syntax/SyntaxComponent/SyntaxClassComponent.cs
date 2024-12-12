using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxClassComponent(SyntaxTree tree, SyntaxToken classKeyword, SyntaxToken identifierToken,
    SyntaxToken openParenthesisToken, ImmutableArray<SyntaxParameterSet> parameterSets,
    SyntaxToken closeParenthesisToken, SyntaxToken openBraceToken, SyntaxRootComponent rootComponent,
    SyntaxToken closeBraceToken)
: SyntaxComponent(tree), ISyntaxParameterizedComponent
{
    public override SyntaxKind Kind => SyntaxKind.ClassComponent;

    public SyntaxToken ClassKeyword { get; } = classKeyword;
    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public ImmutableArray<SyntaxParameterSet> ParameterSets { get; } = parameterSets;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;
    public SyntaxToken OpenBraceToken { get; } = openBraceToken;
    public SyntaxRootComponent RootComponent { get; } = rootComponent;
    public SyntaxToken CloseBraceToken { get; } = closeBraceToken;
}