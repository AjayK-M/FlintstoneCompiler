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
    private bool _loadSymbols;
    private FileManager? _fileManager = null;
    private FileManager? _previousFileManager = null;

    internal Interpreter(SyntaxTree tree, bool loadSymbols = true)
    {
        _tree = tree;
        _loadSymbols = loadSymbols;
    }

    private FileManager FileManager
    {
        get
        {
            if (_fileManager == null)
            {
                var fileManager = new FileManager(_loadSymbols ? _previousFileManager : null, _tree);
                Interlocked.CompareExchange(ref _fileManager, fileManager, null);
            }

            return _fileManager;
        }
    }

    private void Next(SyntaxTree tree, bool loadSymbols)
    {
        _tree = tree;
        _loadSymbols = loadSymbols;
        _fileManager = null;
    }

    internal Result Interpret(bool isTest = false)
    {
        FileManager.LoadFiles(_tree);

        var path = _tree.Root.Path;
        var program = FileManager.GetProgram(path);

        var diagnostics = FileManager.GetDiagnostics();
        if (diagnostics.Any())
        {
            return new Result(_lastResult, FileManager, program, null, [.. diagnostics]);
        }

        if (!isTest)
        {
            var cfgStatement = program.Root.Statement;
            ControlFlowGraph.CreateDotFile(cfgStatement);
        }

        FileManager.EvaluateFiles();
        var evaluator = FileManager.GetEvaluator(path);

        if (_loadSymbols)
        {
            _previousFileManager = FileManager;
        }

        return new Result(_lastResult, FileManager, program, evaluator, [.. diagnostics]);
    }

    public static Result Interpret(SyntaxTree tree, bool loadSymbols)
    {
        _current ??= new Interpreter(tree, loadSymbols);
        _current.Next(tree, loadSymbols);

        var result = _current.Interpret();
        _lastResult = loadSymbols ? result : _lastResult;
        _emitResult = result;

        return result;
    }

    public static void Reset()
    {
        _current = null;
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