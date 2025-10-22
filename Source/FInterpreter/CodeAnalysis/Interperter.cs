using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis;

/// <summary>
/// High-level entry point that orchestrates file loading, program creation and evaluation.
/// Instances are reused for script-style evaluation to preserve state between runs.
/// </summary>
public sealed class Interpreter
{
    private static Interpreter? _current;
    private static Result? _lastResult = null;
    private static Result? _emitResult = null;

    private SyntaxTree _tree;
    private FileManager? _fileManager = null;
    private FileManager? _previousFileManager = null;

    internal Interpreter(SyntaxTree tree) => _tree = tree ?? throw new ArgumentNullException(nameof(tree));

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
        _tree = tree ?? throw new ArgumentNullException(nameof(tree));
        _fileManager = null;
    }

    /// <summary>
    /// Interprets the current syntax tree, loading files and evaluating program(s).
    /// When isTest is true the evaluation side-effects are minimized.
    /// </summary>
    /// <param name="isTest">When true, skip non-test actions (e.g. CFG emission).</param>
    /// <returns>Result containing diagnostics, symbols and evaluation state.</returns>
    internal Result Interpret(bool isTest = false)
    {
        FileManager.LoadFiles(_tree);

        var path = FileManager.RootPath ?? throw new InvalidOperationException("FileManager.RootPath is not set.");
        var program = FileManager.GetProgram(path);

        var diagnostics = FileManager.GetDiagnostics();
        if (diagnostics.Count != 0)
            return new Result(_lastResult, FileManager, path);

        if (!isTest)
            ControlFlowGraph.CreateDotFile(program.Root.Statement);

        FileManager.EvaluateFiles();

        if (_tree.IsScript)
            _previousFileManager = FileManager;

        return new Result(_lastResult, FileManager, path);
    }

    /// <summary>
    /// Interprets the provided syntax tree. Reuses a single Interpreter instance for script-style trees
    /// to preserve state between successive calls. This method is thread-safe.
    /// </summary>
    /// <param name="tree">Syntax tree to interpret.</param>
    /// <returns>Result of the interpretation.</returns>
    public static Result Interpret(SyntaxTree tree)
    {
        _current ??= new Interpreter(tree);
        _current.Next(tree);

        var result = _current.Interpret();

        if (!result.Diagnostics.Any())
        {
            if (tree.IsScript)
                _lastResult = result;

            _emitResult = result;
        }

        return result;
    }

    /// <summary>
    /// Resets global interpreter state. Useful for tests to ensure a clean environment.
    /// </summary>
    public static void Reset()
    {
        _current = null;
        _lastResult = null;
        _emitResult = null;
    }

    /// <summary>
    /// Lists symbols collected from prior successful script evaluations.
    /// </summary>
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

    /// <summary>
    /// Emits the last successful syntax tree to the provided TextWriter.
    /// </summary>
    public static void EmitSyntaxTree(TextWriter textWriter)
    {
        ArgumentNullException.ThrowIfNull(textWriter);
        _emitResult?.EmitSyntaxTree(textWriter);
    }

    /// <summary>
    /// Emits the last successful program tree to the provided TextWriter.
    /// </summary>
    public static void EmitProgramTree(TextWriter textWriter)
    {
        ArgumentNullException.ThrowIfNull(textWriter);
        _emitResult?.EmitProgramTree(textWriter);
    }

    /// <summary>
    /// Emits a named program tree from the last successful results (if available).
    /// </summary>
    public static void EmitProgramTree(TextWriter textWriter, string name)
    {
        ArgumentNullException.ThrowIfNull(textWriter);
        if (string.IsNullOrEmpty(name)) throw new ArgumentException("Name must be provided.", nameof(name));
        _lastResult?.EmitProgramTree(textWriter, name);
    }
}