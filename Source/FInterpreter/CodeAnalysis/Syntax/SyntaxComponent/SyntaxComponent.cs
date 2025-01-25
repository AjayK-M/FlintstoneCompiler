using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal abstract class SyntaxComponent(SourceText text) : SyntaxNode(text) { }