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

    private readonly Dictionary<string, FileScope> _fileScopes = [];
    private readonly Dictionary<string, FileProgram> _filePrograms = [];
    private readonly Dictionary<string, FileEvaluator> _fileEvaluators = [];
    private readonly Dictionary<string, DiagnosticBag> _fileDiagnostics = [];

    public FileManager(FileManager? parent, SyntaxTree tree)
    {
        _parent = parent;

        RootPath = tree.Root.Path;
        _fileGraph = new Graph(new(RootPath));
    }

    public string RootPath;

    public void LoadFiles(SyntaxTree tree)
    {
        var root = tree.Root;
        var scope = Scope.CreateScope(this, root);
        _fileScopes.Add(RootPath, (RootPath, tree, scope));

        CreateImportScopes(_fileGraph);
        foreach (var fileScopePair in _fileScopes)
        {
            tree = fileScopePair.Value.Tree;
            scope = fileScopePair.Value.Scope;

            scope.CompleteScope(tree.Root, this);

            _fileDiagnostics.Add(fileScopePair.Key, []);
            _fileDiagnostics[fileScopePair.Key].AddRange(tree.Diagnostics);
            _fileDiagnostics[fileScopePair.Key].AddRange(scope.Diagnostics);
        }

        if (_fileGraph.HasLoops(out var loops))
        {
            foreach (var loop in loops)
            {
                var file1 = loop[0];
                var file2 = loop[1];

                tree = GetTree(file1);

                var directory = Path.GetDirectoryName(file1) ?? throw new Exception("Could not get the file directory.");
                var importComponent = tree.Root.GetImportComponents().First(CompareFilePath(file2, directory));

                var location = importComponent.LinkedSymbolToken.Location;
                _fileDiagnostics[file1].ReportFileLoop(location, loop);
            }
        }

        CreateFilePrograms();
        foreach (var fileProgramPair in _filePrograms)
        {
            var program = fileProgramPair.Value.Program;
            _fileDiagnostics[fileProgramPair.Key].AddRange(program.Diagnostics);
        }

        static Func<SyntaxImportComponent, bool> CompareFilePath(string file, string directory)
        {
            return x => Path.GetFullPath(directory + x.RelativePath.Value) == file;
        }
    }

    public void EvaluateFiles()
    {
        for (int i = 0; i < _filePrograms.Count; i++)
        {
            string path = _fileGraph.Order[i];
            var fileProgram = _filePrograms[path];

            var evaluator = Evaluator.CreateEvaluator(this, fileProgram.Program);
            _fileEvaluators.Add(path, new FileEvaluator(path, evaluator));
        }

        _fileEvaluators[RootPath].Evaluator.Evaluate();
    }

    private void CreateImportScopes(Graph _fileGraph)
    {
        var scopeQueue = new Queue<FileScope>();
        scopeQueue.Enqueue(_fileScopes.First().Value);
        while (scopeQueue.Count != 0)
        {
            var current = scopeQueue.Dequeue();

            var key = current.Path;
            var parentNode = _fileGraph.Nodes[key];

            var hoistedSymbols = current.Scope.HoistedSymbols;
            var importVariables = hoistedSymbols.Select(x => x.Value)
                                                .Where(x => x is ImportVariableSymbol)
                                                .Cast<ImportVariableSymbol>();
            if (!importVariables.Any())
            {
                continue;
            }

            foreach (var importVariable in importVariables)
            {
                var name = importVariable.Name;
                key = importVariable.Path;

                if (TryCreateFileScope(importVariable))
                {
                    var fileScope = _fileScopes.Last().Value;
                    scopeQueue.Enqueue(fileScope);

                    _fileGraph.Nodes.Add(key, new Node(key));
                }

                if (_fileGraph.Nodes.TryGetValue(key, out var childNode))
                {
                    childNode.Parents.Add(parentNode);
                    parentNode.Children.Add(childNode);
                }
            }
        }
    }

    private bool TryCreateFileScope(ImportVariableSymbol importVariable)
    {
        var path = importVariable.Path;
        if (_fileScopes.ContainsKey(path))
        {
            // The file has already been added to the scope list.
            return false;
        }

        if (!File.Exists(path) && !path.Split('.').Last().Equals("fl"))
        {
            // Diagnostic must be handled by the caller expecting the file.
            return false;
        }

        var tree = SyntaxTree.Load(path);
        var scope = Scope.CreateScope(this, tree.Root);

        _fileScopes.Add(path, (path, tree, scope));
        return true;
    }

    private void CreateFilePrograms()
    {
        for (int i = 0; i < _fileScopes.Count; i++)
        {
            string path = _fileGraph.Order[i];
            var fileScope = _fileScopes[path];

            CreateFileProgram(fileScope);
        }
    }

    private void CreateFileProgram(FileScope fileScope)
    {
        string path = fileScope.Path;
        SyntaxTree tree = fileScope.Tree;
        var scope = fileScope.Scope;

        var boundScope = BoundScope.CreateBoundScope(this, tree, scope);
        var program = Binder.BindProgram(this, tree, boundScope);
        var fileProgram = new FileProgram(path, tree, boundScope, program);

        _filePrograms.Add(path, fileProgram);
    }

    public Scope? GetParentScope()
    {
        return _parent?.GetScope(_parent.RootPath);
    }

    public BoundScope? GetParentBoundScope()
    {
        return _parent?.GetBoundScope(_parent.RootPath);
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
        return _fileScopes.TryGetValue(path, out var fileScope)
            ? fileScope.Tree
            : throw new Exception($"Could not get the syntax tree for the file '{path}'.");
    }

    public bool TryGetScope(string path, [NotNullWhen(true)] out Scope? scope)
    {
        scope = null;

        if (_fileScopes.TryGetValue(path, out var fileScope))
        {
            scope = fileScope.Scope;
            return true;
        }

        return false;
    }

    public Scope GetScope(string path)
    {
        return _fileScopes.TryGetValue(path, out var fileScope)
            ? fileScope.Scope
            : throw new Exception($"Could not get the scope for the file '{path}'.");
    }

    public BoundScope GetBoundScope(string path)
    {
        return _filePrograms.TryGetValue(path, out var fileProgram)
            ? fileProgram.BoundScope
            : throw new Exception($"Could not get the bound scope for the file '{path}'.");
    }

    public BoundProgram GetProgram(string path)
    {
        return _filePrograms.TryGetValue(path, out var fileProgram)
            ? fileProgram.Program
            : throw new Exception($"Could not get the program for the file '{path}'.");
    }

    public Evaluator GetEvaluator(string path)
    {
        return _fileEvaluators.TryGetValue(path, out var fileEvaluator)
            ? fileEvaluator.Evaluator
            : throw new Exception($"Could not get the evaluator for the file '{path}'.");
    }

    public DiagnosticBag GetDiagnostics()
    {
        var diagnostics = new DiagnosticBag();
        foreach (var diagnostic in _fileDiagnostics)
        {
            diagnostics.AddRange(diagnostic.Value);
        }
        return diagnostics;
    }
}