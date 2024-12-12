using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Scoping;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundProgram(BoundProgram? parent, SyntaxTree tree, Scope scope, DiagnosticBag diagnostics,
    BoundRootComponent root)
{
    public BoundProgram? Parent { get; } = parent;
    public SyntaxTree Tree { get; } = tree;
    public Scope Scope { get; } = scope;
    public BoundRootComponent Root { get; } = root;
    public DiagnosticBag Diagnostics { get; } = diagnostics;
}