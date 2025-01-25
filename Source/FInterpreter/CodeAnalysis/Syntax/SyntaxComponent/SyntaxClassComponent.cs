using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxClassComponent(SourceText text, SyntaxToken? exportToken, SyntaxToken classKeyword,
    SyntaxToken identifierToken, SyntaxToken openParenthesisToken, ImmutableArray<SyntaxParameterSet> parameterSets,
    SyntaxToken closeParenthesisToken, SyntaxToken openBraceToken, SyntaxRootComponent root, SyntaxToken closeBraceToken)
: SyntaxComponent(text), ISyntaxParameterizedComponent
{
    public override SyntaxKind Kind => SyntaxKind.ClassComponent;

    public SyntaxToken? ExportToken { get; } = exportToken;
    public SyntaxToken ClassKeyword { get; } = classKeyword;
    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public ImmutableArray<SyntaxParameterSet> ParameterSets { get; } = parameterSets;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;
    public SyntaxToken OpenBraceToken { get; } = openBraceToken;
    public SyntaxRootComponent Root { get; } = root;
    public SyntaxToken CloseBraceToken { get; } = closeBraceToken;
}