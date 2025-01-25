using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal abstract class SyntaxExpression(SourceText text) : SyntaxNode(text) { }