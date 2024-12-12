using FInterpreter.CodeAnalysis.Scoping;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Files;

internal partial class FileManager
{
    private record struct FileScope(string Path, SyntaxTree Tree, Scope Scope)
    {
        public static implicit operator (string, SyntaxTree, Scope)(FileScope value)
        {
            return (value.Path, value.Tree, value.Scope);
        }

        public static implicit operator FileScope((string, SyntaxTree, Scope) value)
        {
            return new FileScope(value.Item1, value.Item2, value.Item3);
        }
    }
}