using System.Diagnostics.CodeAnalysis;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Scoping;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundScope
{
    public static readonly Dictionary<string, TypeSymbol> BuiltInTypes = [];
    public static readonly Dictionary<string, FunctionSymbol> BuiltInFunctions = [];

    static BoundScope()
    {
        foreach (var builtInFunction in Symbols.BuiltInFunctions.GetAll())
        {
            BuiltInFunctions.Add(builtInFunction.Name, builtInFunction);
        }

        foreach (var builtInType in Symbols.BuiltInTypes.GetAll())
        {
            BuiltInTypes.Add(builtInType.Name, builtInType);
        }
    }

    private readonly bool _isRoot;
    private readonly BoundScope? _parent;
    private readonly Scope _scope;
    private readonly FileManager _fileManager;
    private readonly Dictionary<string, Symbol> _declaredSymbols = [];
    private readonly Dictionary<string, BoundScope> _children = [];

    private BoundScope(bool isRoot, BoundScope? parent, FileManager fileManager, Scope scope)
    {
        _isRoot = isRoot;
        _parent = parent;
        _scope = scope;
        _fileManager = fileManager;

        foreach (Scope childScope in scope.Children.Values)
        {
            _children[childScope.Key] = new BoundScope(isRoot: false, parent: this, fileManager, childScope);
        }
    }

    public static BoundScope Create(FileManager fileManager, string path)
    {
        var parent = fileManager.IsScript && path == fileManager.RootPath
            ? fileManager.GetParentProgram()?.BoundScope : null;
        var scope = fileManager.GetScope(path);

        return new BoundScope(isRoot: true, parent, fileManager, scope);
    }

    public T? GetAvailableSymbol<T>(string name, out ImportVariableSymbol? importVariable)
    where T : Symbol, IExportableSymbol
    {
        importVariable = null;

        var current = this;
        while (current != null)
        {
            if (current._scope.Symbols.TryGetValue(name, out var symbol) && symbol is T tSymbol)
            {
                return tSymbol;
            }

            if (current.TryGetImportVariable(name, out importVariable))
            {
                var boundScope = _fileManager.GetProgram(importVariable.Path).BoundScope;
                return boundScope.GetScopeSymbol<T>(importVariable.LinkedSymbolName);
            }

            current = current._parent;
        }

        return null;
    }

    public BoundScope FindClassScope(
        string name, out bool checkAccess, out ImportVariableSymbol? classImportVariable)
    {
        checkAccess = false;
        classImportVariable = null;

        if (BuiltInTypes.TryGetValue(name, out var builtInType))
        {
            return this;
        }

        classImportVariable = null;

        var root = this;
        while (!root._isRoot)
        {
            root = root._parent ?? throw new Exception("Could not get the root bound scope.");
        }

        var boundScopes = new Stack<BoundScope>();
        boundScopes.Push(root);

        BoundScope? classScope = null;
        var imports = new HashSet<string>();
        while (boundScopes.Count != 0)
        {
            var current = boundScopes.Pop();

            if (current._isRoot)
            {
                var importVariables = current._scope.HoistedSymbols.Values.OfType<ImportVariableSymbol>();
                foreach (var importVariable in importVariables)
                {
                    var program = _fileManager.GetProgram(importVariable.Path);

                    if (importVariable.LinkedSymbolName == name)
                    {
                        classImportVariable = importVariable;
                        classScope = program.BoundScope._children[importVariable.LinkedSymbolName];
                        break;
                    }
                    else if (imports.Add(importVariable.Path))
                    {
                        boundScopes.Push(program.BoundScope);
                    }
                }

                if (classScope != null)
                {
                    break;
                }

                if (current._parent != null)
                {
                    boundScopes.Push(current._parent);
                }
            }

            var symbols = current._scope.Symbols;
            if (symbols.TryGetValue(name, out var symbol) && symbol is ClassSymbol @class)
            {
                classScope = current._children[@class.Name];
                break;
            }

            symbols.Values.OfType<ClassSymbol>().ForEach(@class => Add(@class, boundScopes, current));
        }

        if (classScope != null)
        {
            checkAccess = true;

            root = this;
            while (!root._isRoot)
            {
                if (root._scope.Key == classScope._scope.Key)
                {
                    checkAccess = false;
                    break;
                }

                root = root._parent ?? throw new Exception("Could not get the root bound scope.");
            }

            return classScope;
        }

        throw new Exception($"Could not fetch the class the variable '{name}' was initialized with.");

        static void Add(ClassSymbol @class, Stack<BoundScope> BoundScopes, BoundScope boundScope)
        {
            BoundScopes.Push(boundScope._children[@class.Name]);
        }
    }

    public T GetScopeSymbol<T>(string name) where T : Symbol
    {
        return _scope.Symbols.TryGetValue(name, out var symbol) && symbol is T tSymbol
            ? tSymbol
            : throw new Exception($"Could not get the symbol with the name '{name}' from the scope.");
    }

    public T? TryGetScopeSymbol<T>(string name) where T : Symbol
    {
        return _scope.Symbols.TryGetValue(name, out var symbol) && symbol is T tSymbol ? tSymbol : null;
    }

    public VariableSymbol? GetDeclaredVariable(string name)
    {
        var current = this;
        while (current != null)
        {
            if (current == this)
            {
                if (_declaredSymbols.TryGetValue(name, out var symbol)
                    && symbol is VariableSymbol variable)
                {
                    return variable;
                }
            }
            else
            {
                if (current._scope.Symbols.TryGetValue(name, out var symbol)
                    && symbol is VariableSymbol variable)
                {
                    return variable;
                }
            }

            current = current._parent;
        }

        return null;
    }

    public void TryDeclareVariable(VariableSymbol variable)
    {
        _ = _scope.Symbols.ContainsKey(variable.Name) && !_declaredSymbols.ContainsKey(variable.Name)
            ? _declaredSymbols.TryAdd(variable.Name, variable)
            : throw new Exception($"Could not declare scope symbol '{variable.Name}'.");
    }

    public BoundScope GetChildScope(string key)
    {
        return _children?.TryGetValue(key, out var boundScope) == true
            ? boundScope
            : throw new Exception($"Could not get the child scope with the key '{key}'.");
    }

    private bool TryGetImportVariable(string name, [NotNullWhen(true)] out ImportVariableSymbol? importVariable)
    {
        var root = this;
        while (!root._isRoot)
        {
            root = root._parent ?? throw new Exception("Could not get the root bound scope.");
        }

        try
        {
            importVariable = root.GetScopeSymbol<ImportVariableSymbol>(name);
        }
        catch
        {
            importVariable = null;
        }

        return importVariable != null;
    }
}