using System.Diagnostics.CodeAnalysis;
using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Evaluating;
using FInterpreter.CodeAnalysis.Scoping;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Files;

/// <summary>
/// Manages files, their scopes, programs, evaluators, and diagnostics for the interpreter.
/// Handles file imports, dependency graphs, and evaluation order.
/// </summary>
internal partial class FileManager
{
    private readonly FileManager? _parent;
    private readonly Graph _fileGraph;

    private readonly Dictionary<string, SyntaxTree> _trees = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Scope> _scopes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, BoundProgram> _programs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Evaluator> _evaluators = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DiagnosticBag> _diagnostics = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of <see cref="FileManager"/> for the given syntax tree.
    /// </summary>
    /// <param name="previous">The parent file manager, if any.</param>
    /// <param name="tree">The root syntax tree.</param>
    public FileManager(FileManager? previous, SyntaxTree tree)
    {
        RootPath = tree.Text.Path;
        IsScript = tree.IsScript;

        _parent = IsScript ? previous : null;
        _fileGraph = new Graph(new(RootPath));
    }

    /// <summary>
    /// Gets the root file path.
    /// </summary>
    public string RootPath { get; }

    /// <summary>
    /// Gets a value indicating whether the file is a script.
    /// </summary>
    public bool IsScript { get; }

    /// <summary>
    /// Returns a predicate to match an import component by its relative path.
    /// </summary>
    /// <param name="importPath">The import path to match.</param>
    static Func<SyntaxImportComponent, bool> GetImportPath(string importPath) =>
        x => x.RelativePath.Value as string == importPath;

    /// <summary>
    /// Loads all files referenced by the root syntax tree, builds scopes, and collects diagnostics.
    /// </summary>
    /// <param name="rootTree">The root syntax tree.</param>
    public void LoadFiles(SyntaxTree rootTree)
    {
        _trees.Add(RootPath, rootTree);

        var rootScope = Scope.CreateScope(this, RootPath);
        _scopes.Add(RootPath, rootScope);
        _diagnostics.Add(RootPath, []);

        CreateImportScopes(rootScope);
        foreach (var scopePair in _scopes)
        {
            var path = scopePair.Key;
            var tree = GetTree(path);
            var scope = scopePair.Value;

            scope.CompleteScope(tree.Root, path);

            _diagnostics[path].AddRange(tree.Diagnostics);
            _diagnostics[path].AddRange(scope.Diagnostics);
        }

        CheckFileLoops();

        CreateFilePrograms();
        foreach (var programPair in _programs)
        {
            var program = programPair.Value;
            _diagnostics[programPair.Key].AddRange(program.Diagnostics);
        }
    }

    /// <summary>
    /// Creates import scopes for all imported files and updates the file graph.
    /// </summary>
    /// <param name="rootScope">The root scope.</param>
    private void CreateImportScopes(Scope rootScope)
    {
        var scopeQueue = new Queue<(string, Scope)>();
        scopeQueue.Enqueue((RootPath, rootScope));

        while (scopeQueue.Count != 0)
        {
            var current = scopeQueue.Dequeue();

            var path = current.Item1;
            var scope = current.Item2;
            var parentNode = _fileGraph.Nodes[path];

            var hoistedSymbols = scope.HoistedSymbols;
            var imports = hoistedSymbols.Values.OfType<ImportSymbol>();
            if (!imports.Any())
                continue;

            foreach (var import in imports)
            {
                var importPath = import.Path;

                if (TryCreateFileScope(import))
                {
                    var importScope = GetScope(importPath);
                    scopeQueue.Enqueue((importPath, importScope));
                    _fileGraph.Nodes.Add(importPath, new Node(importPath));
                }

                if (_fileGraph.Nodes.TryGetValue(importPath, out var childNode))
                {
                    childNode.Parents.Add(parentNode);
                    parentNode.Children.Add((childNode, import.RelativePath));
                }
            }
        }
    }

    /// <summary>
    /// Attempts to create a scope for the imported file.
    /// </summary>
    /// <param name="import">The import symbol.</param>
    /// <returns>True if the scope was created; otherwise, false.</returns>
    private bool TryCreateFileScope(ImportSymbol import)
    {
        var path = import.Path;
        if (TryGetScope(path, out _))
            // The file has already been added to the scope list.
            return false;

        if (!File.Exists(path) || !Path.GetExtension(path).Equals(".fl", StringComparison.OrdinalIgnoreCase))
            // Diagnostic must be handled by the caller expecting the file.
            return false;

        var tree = SyntaxTree.Execute(path);
        _trees.Add(path, tree);
        var scope = Scope.CreateScope(this, path);
        _scopes.Add(path, scope);
        _diagnostics.Add(path, []);

        return true;
    }

    /// <summary>
    /// Checks for cyclic file imports and reports diagnostics.
    /// </summary>
    private void CheckFileLoops()
    {
        if (_fileGraph.TryGetLoops(out var loops))
        {
            foreach (var loop in loops)
            {
                var basePath = loop[0].Path;
                var importPath = loop[1].RelativePath;

                var tree = GetTree(basePath);
                var importComponents = tree.Root.GetImportComponents();
                var importComponent = importComponents.First(GetImportPath(importPath));

                var location = importComponent.LinkedSymbolToken.Location;
                _diagnostics[basePath].ReportFileLoop(location, loop.Select(static x => x.Path));
            }
        }
    }

    /// <summary>
    /// Creates bound programs for all files in dependency order.
    /// </summary>
    private void CreateFilePrograms()
    {
        for (int i = 0; i < _scopes.Count; i++)
        {
            var path = _fileGraph.Order[i];
            var program = BoundProgram.Bind(this, path);
            _programs.Add(path, program);
        }
    }

    /// <summary>
    /// Evaluates all files in dependency order.
    /// </summary>
    public void EvaluateFiles()
    {
        for (int i = 0; i < _programs.Count; i++)
        {
            var path = _fileGraph.Order[i];
            var evaluator = Evaluator.Create(this, path);
            _evaluators.Add(path, evaluator);
        }

        _evaluators[RootPath].Evaluate();
    }

    /// <summary>
    /// Gets the parent scope, if any.
    /// </summary>
    public Scope? GetParentScope() => _parent?.GetScope(_parent.RootPath);

    /// <summary>
    /// Gets the parent bound program, if any.
    /// </summary>
    public BoundProgram? GetParentProgram() => _parent?.GetProgram(_parent.RootPath);

    /// <summary>
    /// Gets the parent evaluator, if any.
    /// </summary>
    public Evaluator? GetParentEvaluator() => _parent?.GetEvaluator(_parent.RootPath);

    /// <summary>
    /// Gets the syntax tree for the specified path.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <returns>The syntax tree.</returns>
    /// <exception cref="MissingTreeException">Thrown if the tree is not found.</exception>
    public SyntaxTree GetTree(string path)
    {
        var current = this;
        while (current != null)
        {
            if (current._trees.TryGetValue(path, out var tree))
                return tree;

            current = current._parent;
        }

        throw new MissingTreeException($"Could not get the syntax tree for the file '{path}'.");
    }

    /// <summary>
    /// Attempts to get the scope for the specified path.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <param name="scope">The resulting scope, if found.</param>
    /// <returns>True if found; otherwise, false.</returns>
    public bool TryGetScope(string path, [NotNullWhen(true)] out Scope? scope)
    {
        scope = null;

        var current = this;
        while (current != null)
        {
            if (current._scopes.TryGetValue(path, out scope))
                return true;

            current = current._parent;
        }

        return false;
    }

    /// <summary>
    /// Gets the scope for the specified path.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <returns>The scope.</returns>
    /// <exception cref="MissingScopeException">Thrown if the scope is not found.</exception>
    public Scope GetScope(string path) =>
        TryGetScope(path, out var scope)
            ? scope : throw new MissingScopeException($"Could not get the scope for the file '{path}'.");

    /// <summary>
    /// Gets the bound program for the specified path.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <returns>The bound program.</returns>
    /// <exception cref="MissingProgramException">Thrown if the program is not found.</exception>
    public BoundProgram GetProgram(string path)
    {
        var current = this;
        while (current != null)
        {
            if (current._programs.TryGetValue(path, out var program))
                return program;

            current = current._parent;
        }

        throw new MissingProgramException($"Could not get the program for the file '{path}'.");
    }

    /// <summary>
    /// Gets the evaluator for the specified path.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <returns>The evaluator.</returns>
    /// <exception cref="MissingEvaluatorException">Thrown if the evaluator is not found.</exception>
    public Evaluator GetEvaluator(string path)
    {
        var current = this;
        while (current != null)
        {
            if (current._evaluators.TryGetValue(path, out var evaluator))
                return evaluator;

            current = current._parent;
        }

        throw new MissingEvaluatorException($"Could not get the evaluator for the file '{path}'.");
    }

    /// <summary>
    /// Gets all diagnostics collected for all files.
    /// </summary>
    /// <returns>The diagnostic bag.</returns>
    public DiagnosticBag GetDiagnostics()
    {
        var diagnostics = new DiagnosticBag();
        foreach (var diagnostic in _diagnostics)
            diagnostics.AddRange(diagnostic.Value);

        return diagnostics;
    }
}