using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis;


public sealed class Interpreter
{
    private static Interpreter? _current;
    private static Result? _lastResult = null;
    private static Result? _emitResult = null;

    private SyntaxTree _tree;
    private FileManager? _fileManager = null;
    private FileManager? _previousFileManager = null;

    internal Interpreter(SyntaxTree tree)
    {
        _tree = tree;
    }

    private FileManager FileManager
    {
        get
        {
            if (_fileManager == null)
            {
                var fileManager = new FileManager(_previousFileManager, _tree);
                Interlocked.CompareExchange(ref _fileManager, fileManager, null);
            }

            return _fileManager;
        }
    }

    private void Next(SyntaxTree tree)
    {
        _tree = tree;
        _fileManager = null;
    }

    internal Result Interpret(bool isTest = false)
    {
        FileManager.LoadFiles(_tree);

        var path = FileManager.RootPath;
        var program = FileManager.GetProgram(path);

        var diagnostics = FileManager.GetDiagnostics();
        if (diagnostics.Any())
        {
            return new Result(_lastResult, FileManager, path);
        }

        if (!isTest)
        {
            var cfgStatement = program.Root.Statement;
            ControlFlowGraph.CreateDotFile(cfgStatement);
        }

        FileManager.EvaluateFiles();
        if (_tree.IsScript)
        {
            _previousFileManager = FileManager;
        }

        return new Result(_lastResult, FileManager, path);
    }

    public static Result Interpret(SyntaxTree tree)
    {
        _current ??= new Interpreter(tree);
        _current.Next(tree);

        var result = _current.Interpret();

        if (!result.Diagnostics.Any())
        {
            _lastResult = tree.IsScript ? result : _lastResult;
            _emitResult = result;
        }

        return result;
    }

    public static void Reset()
    {
        _current = null;
        _lastResult = null;
        _emitResult = null;
    }

    public static IEnumerable<Symbol> ListSymbols()
    {
        var symbols = new List<Symbol>();
        var result = _lastResult;
        while (result != null)
        {
            symbols.AddRange(result.ListSymbols());
            result = result.Parent;
        }

        return symbols;
    }

    public static void EmitSyntaxTree(TextWriter textWriter)
    {
        _emitResult?.EmitSyntaxTree(textWriter);
    }

    public static void EmitProgramTree(TextWriter textWriter)
    {
        _emitResult?.EmitProgramTree(textWriter);
    }

    public static void EmitProgramTree(TextWriter textWriter, string name)
    {
        _lastResult?.EmitProgramTree(textWriter, name);
    }
}