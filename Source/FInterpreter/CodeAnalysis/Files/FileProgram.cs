using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Files;

internal partial class FileManager
{
    private record struct FileProgram(string Path, SyntaxTree Tree, BoundScope BoundScope, BoundProgram Program)
    {
        public static implicit operator (string, SyntaxTree, BoundScope, BoundProgram)(FileProgram value)
        {
            return (value.Path, value.Tree, value.BoundScope, value.Program);
        }

        public static implicit operator FileProgram((string, SyntaxTree, BoundScope, BoundProgram) value)
        {
            return new FileProgram(value.Item1, value.Item2, value.Item3, value.Item4);
        }
    }
}