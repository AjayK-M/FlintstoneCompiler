using System.Diagnostics.CodeAnalysis;
using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Evaluating;
using FInterpreter.CodeAnalysis.Scoping;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Files;

internal partial class FileManager
{
    private readonly FileManager? _parent;
    private readonly Graph _fileGraph;

    private readonly Dictionary<string, SyntaxTree> _trees = [];
    private readonly Dictionary<string, Scope> _scopes = [];
    private readonly Dictionary<string, BoundProgram> _programs = [];
    private readonly Dictionary<string, Evaluator> _evaluators = [];
    private readonly Dictionary<string, DiagnosticBag> _diagnostics = [];

    public FileManager(FileManager? previous, SyntaxTree tree)
    {
        RootPath = tree.Text.Path;
        IsScript = tree.IsScript;

        _parent = IsScript ? previous : null;
        _fileGraph = new Graph(new(RootPath));
    }

    public string RootPath { get; }
    public bool IsScript { get; }

    public void LoadFiles(SyntaxTree tree)
    {
        _trees.Add(RootPath, tree);

        var scope = Scope.CreateScope(this, RootPath);
        _scopes.Add(RootPath, scope);

        CreateImportScopes(_fileGraph);
        foreach (var scopePair in _scopes)
        {
            var path = scopePair.Key;
            tree = _trees[path];
            scope = scopePair.Value;

            scope.CompleteScope(tree.Root, path);

            _diagnostics.Add(path, []);
            _diagnostics[path].AddRange(tree.Diagnostics);
            _diagnostics[path].AddRange(scope.Diagnostics);
        }

        if (_fileGraph.HasLoops(out var loops))
        {
            foreach (var loop in loops)
            {
                var file1 = loop[0].Path;
                var file2 = loop[1].RelativePath;

                tree = GetTree(file1);
                var importComponents = tree.Root.GetImportComponents();
                var importComponent = importComponents.First(x => x.RelativePath.Value as string == file2);

                var location = importComponent.LinkedSymbolToken.Location;
                _diagnostics[file1].ReportFileLoop(location, loop.Select(x => x.Path));
            }
        }

        CreateFilePrograms();
        foreach (var programPair in _programs)
        {
            var program = programPair.Value;
            _diagnostics[programPair.Key].AddRange(program.Diagnostics);
        }
    }

    public void EvaluateFiles()
    {
        for (int i = 0; i < _programs.Count; i++)
        {
            string path = _fileGraph.Order[i];
            var evaluator = Evaluator.Create(this, path);
            _evaluators.Add(path, evaluator);
        }

        _evaluators[RootPath].Evaluate();
    }

    private void CreateImportScopes(Graph _fileGraph)
    {
        var scopeQueue = new Queue<(string, Scope)>();

        var path = _scopes.First().Key;
        var scope = _scopes.First().Value;
        scopeQueue.Enqueue((path, scope));

        while (scopeQueue.Count != 0)
        {
            var current = scopeQueue.Dequeue();

            path = current.Item1;
            scope = current.Item2;

            var parentNode = _fileGraph.Nodes[path];

            var hoistedSymbols = scope.HoistedSymbols;
            var importVariables = hoistedSymbols.Select(x => x.Value)
                .Where(x => x is ImportVariableSymbol)
                .Cast<ImportVariableSymbol>();
            if (!importVariables.Any())
            {
                continue;
            }

            foreach (var importVariable in importVariables)
            {
                path = importVariable.Path;
                if (TryCreateFileScope(importVariable))
                {
                    scope = _scopes[path];
                    scopeQueue.Enqueue((path, scope));
                    _fileGraph.Nodes.Add(path, new Node(path));
                }

                if (_fileGraph.Nodes.TryGetValue(path, out var childNode))
                {
                    childNode.Parents.Add(parentNode);
                    parentNode.Children.Add((childNode, importVariable.RelativePath));
                }
            }
        }
    }

    private bool TryCreateFileScope(ImportVariableSymbol importVariable)
    {
        var path = importVariable.Path;
        if (TryGetScope(path, out _))
        {
            // The file has already been added to the scope list.
            return false;
        }

        if (!File.Exists(path) && !Path.GetExtension(path).Equals("fl"))
        {
            // Diagnostic must be handled by the caller expecting the file.
            return false;
        }

        var tree = SyntaxTree.Execute(path);
        _trees.Add(path, tree);
        var scope = Scope.CreateScope(this, path);
        _scopes.Add(path, scope);

        return true;
    }

    private void CreateFilePrograms()
    {
        for (int i = 0; i < _scopes.Count; i++)
        {
            string path = _fileGraph.Order[i];
            var program = BoundProgram.Bind(this, path);
            _programs.Add(path, program);
        }
    }

    public Scope? GetParentScope()
    {
        return _parent?.GetScope(_parent.RootPath);
    }

    public BoundProgram? GetParentProgram()
    {
        return _parent?.GetProgram(_parent.RootPath);
    }

    public Evaluator? GetParentEvaluator()
    {
        return _parent?.GetEvaluator(_parent.RootPath);
    }

    public SyntaxTree GetTree(string path)
    {
        var current = this;
        while (current != null)
        {
            if (current._trees.TryGetValue(path, out var tree))
            {
                return tree;
            }

            current = current._parent;
        }

        throw new Exception($"Could not get the syntax tree for the file '{path}'.");
    }

    public bool TryGetScope(string path, [NotNullWhen(true)] out Scope? scope)
    {
        scope = null;

        var current = this;
        while (current != null)
        {
            if (current._scopes.TryGetValue(path, out scope))
            {
                return true;
            }

            current = current._parent;
        }

        return false;
    }

    public Scope GetScope(string path)
    {
        return TryGetScope(path, out var scope) ? 
            scope : throw new Exception($"Could not get the scope for the file '{path}'.");
    }

    public BoundProgram GetProgram(string path)
    {
        var current = this;
        while (current != null)
        {
            if (current._programs.TryGetValue(path, out var program))
            {
                return program;
            }

            current = current._parent;
        }

        throw new Exception($"Could not get the program for the file '{path}'.");
    }

    public Evaluator GetEvaluator(string path)
    {
        var current = this;
        while (current != null)
        {
            if (current._evaluators.TryGetValue(path, out var evaluator))
            {
                return evaluator;
            }

            current = current._parent;
        }
        
        throw new Exception($"Could not get the evaluator for the file '{path}'.");
    }

    public DiagnosticBag GetDiagnostics()
    {
        var diagnostics = new DiagnosticBag();
        foreach (var diagnostic in _diagnostics)
        {
            diagnostics.AddRange(diagnostic.Value);
        }
        return diagnostics;
    }
}