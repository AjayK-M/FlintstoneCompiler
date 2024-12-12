using FInterpreter.CodeAnalysis.Diagnostics;

namespace FInterpreter.CodeAnalysis.Syntax;

public sealed partial class SyntaxTree
{
    internal record struct SyntaxTreeData(SyntaxRootComponent Root, DiagnosticBag Diagnostics)
    {
        public static implicit operator (SyntaxRootComponent, DiagnosticBag)(SyntaxTreeData value)
        {
            return (value.Root, value.Diagnostics);
        }

        public static implicit operator SyntaxTreeData((SyntaxRootComponent, DiagnosticBag) value)
        {
            return new SyntaxTreeData(value.Item1, value.Item2);
        }
    }
}