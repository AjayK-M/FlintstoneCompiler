using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal abstract class SyntaxStatement(SourceText text) : SyntaxNode(text) { }