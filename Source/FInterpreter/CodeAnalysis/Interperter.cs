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
    private bool _isScript;
    private FileManager? _fileManager = null;
    private FileManager? _previousFileManager = null;

    internal Interpreter(SyntaxTree tree, bool isScript = true)
    {
        _tree = tree;
        _isScript = isScript;
    }

    private FileManager FileManager
    {
        get
        {
            if (_fileManager == null)
            {
                var fileManager = new FileManager(_isScript ? _previousFileManager : null, _tree);
                Interlocked.CompareExchange(ref _fileManager, fileManager, null);
            }

            return _fileManager;
        }
    }

    private void Next(SyntaxTree tree, bool isScript)
    {
        _tree = tree;
        _isScript = isScript;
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

        if (_isScript)
        {
            _previousFileManager = FileManager;
        }

        return new Result(_lastResult, FileManager, program, evaluator, [.. diagnostics]);
    }

    public static Result Interpret(SyntaxTree tree, bool isScript)
    {
        _current ??= new Interpreter(tree, isScript);
        _current.Next(tree, isScript);

        var result = _current.Interpret();
        _lastResult = isScript ? result : _lastResult;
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