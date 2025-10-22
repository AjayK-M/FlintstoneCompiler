using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Scoping;

internal sealed class Scope
{
    /// <summary>
    /// Reserved words that may not be used as symbol identifiers inside scopes.
    /// </summary>
    private static readonly ImmutableHashSet<string> _reservedWords;

    static Scope()
    {
        var reserved = new HashSet<string>();
        reserved.UnionWith(Enum.GetValues<SyntaxKind>().Where(SyntaxFacts.IsKeyword).Select(SyntaxFacts.GetText)!);
        reserved.UnionWith(BuiltInFunctions.GetAll().Select(static f => f.Name));
        reserved.UnionWith(BuiltInTypes.GetAll().Select(static t => t.Name));
        _reservedWords = [.. reserved];
    }

    private readonly Scope? _parent;
    private readonly FileManager _fileManager;
    private readonly bool _inFunction;
    private readonly bool _inClass;
    private readonly bool _canOverride;
    private readonly Dictionary<string, Symbol> _hoistedSymbols = [];
    private readonly Dictionary<string, Symbol> _symbols = [];
    private readonly Dictionary<string, Scope> _children = [];
    private readonly DiagnosticBag _diagnostics = [];
    private DiagnosticBag? _completeDiagnostics = null;
    private bool _completed = false;

    /// <summary>
    /// Creates a new scope instance.
    /// </summary>
    /// <param name="parent">Optional parent scope.</param>
    /// <param name="key">Unique key identifying the scope.</param>
    /// <param name="fileManager">File manager used for resolving imports and program scopes.</param>
    /// <param name="inClass">True when the scope represents a class body.</param>
    /// <param name="inFunction">True when the scope represents a function body.</param>
    /// <param name="canOverride">True when symbols in parent scopes may be overridden.</param>
    private Scope(Scope? parent, string key, FileManager fileManager, bool inClass = false, bool inFunction = false,
      bool canOverride = false)
    {
        _parent = parent;
        _fileManager = fileManager;
        _inClass = inClass;
        _inFunction = inFunction;
        _canOverride = canOverride;

        Key = key;

        if (Key == Constants.root && _parent != null)
            _parent._children[key] = this;
        else
            _parent?._children.Add(key, this);
    }

    /// <summary>
    /// The unique key used to identify this scope (usually a path or positional key).
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets the declared symbols in this scope as an immutable dictionary.
    /// </summary>
    public ImmutableDictionary<string, Symbol> Symbols => _symbols.ToImmutableDictionary();

    /// <summary>
    /// Gets the hoisted symbols (declared early for lookup/forward references) as an immutable dictionary.
    /// </summary>
    public ImmutableDictionary<string, Symbol> HoistedSymbols => _hoistedSymbols.ToImmutableDictionary();

    /// <summary>
    /// Gets child scopes created under this scope.
    /// </summary>
    public ImmutableDictionary<string, Scope> Children => _children.ToImmutableDictionary();

    /// <summary>
    /// Diagnostics collected for this scope and all its descendant scopes.
    /// </summary>
    public DiagnosticBag Diagnostics
    {
        get
        {
            if (_completeDiagnostics != null)
                return _completeDiagnostics;

            _completeDiagnostics = [.. _diagnostics];

            foreach (var child in _children.Values)
                _completeDiagnostics.AddRange(child.Diagnostics);

            return _completeDiagnostics;
        }
    }

    /// <summary>
    /// Creates a top-level scope for the specified program path and hoists symbols from the root syntax.
    /// </summary>
    /// <param name="fileManager">File manager used to retrieve program trees and parent scopes.</param>
    /// <param name="path">File path of the program to create the scope for.</param>
    /// <returns>A new <see cref="Scope"/> representing the program root scope.</returns>
    public static Scope CreateScope(FileManager fileManager, string path)
    {
        var parent = fileManager.IsScript && path == fileManager.RootPath ? fileManager.GetParentScope() : null;
        var root = fileManager.GetTree(path).Root;

        var scope = new Scope(parent, path, fileManager, canOverride: false);
        scope.CreateHoistSymbols(root, path);

        return scope;
    }

    /// <summary>
    /// Hoists classes, functions, properties and import symbols from the provided root syntax node into this scope.
    /// </summary>
    /// <param name="root">The root syntax component to scan for top-level declarations.</param>
    /// <param name="path">The file path used to resolve import relative paths.</param>
    private void CreateHoistSymbols(SyntaxRootComponent root, string path)
    {
        foreach (SyntaxClassComponent classComponent in root.GetClassComponents())
            CreateClassSymbol(classComponent);

        foreach (SyntaxFunctionComponent functionComponent in root.GetFunctionComponents())
            CreateFunctionSymbol(functionComponent);

        foreach (SyntaxPropertyComponent propertyComponent in root.GetPropertyComponents())
            CreatePropertySymbol(propertyComponent);

        var directory = Path.GetDirectoryName(path) ?? throw new Exception("GetDirectoryName failed.");

        foreach (SyntaxImportComponent importComponent in root.GetImportComponents())
            CreateImportSymbol(importComponent, directory);
    }

    /// <summary>
    /// Creates a class symbol for a class component and adds it to the hoisted symbols.
    /// </summary>
    /// <param name="component">Syntax node representing the class declaration.</param>
    private void CreateClassSymbol(SyntaxClassComponent component)
    {
        var name = !component.IdentifierToken.IsMissing ? component.IdentifierToken.Text : "";
        var keywordLocation = component.ClassKeyword.Location;
        var nameLocation = component.IdentifierToken.Location;

        if (!IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingClassName))
            return;

        var exported = component.ExportToken != null;
        var type = new TypeSymbol(name);
        var @class = new ClassSymbol(name, exported, [], type);
        _hoistedSymbols.Add(@class.Name, @class);
    }

    /// <summary>
    /// Creates a function symbol for a function component and adds it to the hoisted symbols.
    /// </summary>
    /// <param name="component">Syntax node representing the function declaration.</param>
    private void CreateFunctionSymbol(SyntaxFunctionComponent component)
    {
        var name = !component.IdentifierToken.IsMissing ? component.IdentifierToken.Text : "";
        var keywordLocation = component.FunctionKeyword.Location;
        var nameLocation = component.IdentifierToken.Location;

        if (!IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingFunctionName))
            return;

        var exported = component.ExportToken != null;
        var function = new FunctionSymbol(name, exported, [], BuiltInTypes.Void);
        _hoistedSymbols.Add(function.Name, function);
    }

    /// <summary>
    /// Creates a property symbol for a property component and adds it to the hoisted symbols.
    /// </summary>
    /// <param name="component">Syntax node representing the property declaration.</param>
    private void CreatePropertySymbol(SyntaxPropertyComponent component)
    {
        var name = !component.IdentifierToken.IsMissing ? component.IdentifierToken.Text : "";
        var keywordLocation = component.ExportToken.Location;
        var nameLocation = component.IdentifierToken.Location;

        if (!IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingPropertyName))
            return;

        var property = new PropertyVariableSymbol(name, BuiltInTypes.Any);
        _hoistedSymbols.Add(property.Name, property);
    }

    /// <summary>
    /// Creates an import symbol for an import component and adds it to the hoisted symbols.
    /// </summary>
    /// <param name="component">Syntax node representing the import declaration.</param>
    /// <param name="directory">Directory of the file to resolve relative import paths.</param>
    private void CreateImportSymbol(SyntaxImportComponent component, string directory)
    {
        var keywordLocation = component.ImportKeyword.Location;

        var linkedSymbolToken = component.LinkedSymbolToken;
        var linkedSymbolName = !linkedSymbolToken.IsMissing ? linkedSymbolToken.Text : "";
        var linkedSymbolLocation = linkedSymbolToken.Location;
        if (linkedSymbolToken.IsMissing || string.IsNullOrEmpty(linkedSymbolName))
        {
            _diagnostics.ReportMissingModuleName(keywordLocation);
            return;
        }

        var symbolName = linkedSymbolName;
        var symbolLocation = linkedSymbolLocation;

        var nameToken = component.NameToken;
        if (nameToken != null)
        {
            var name = !nameToken.IsMissing ? nameToken.Text : "";
            var nameLocation = nameToken.Location;

            symbolName = name;
            symbolLocation = nameLocation;

            keywordLocation = component.AsKeyword?.Location ?? keywordLocation;
        }

        if (!IsValidSymbolName(symbolName, keywordLocation, symbolLocation, _diagnostics.ReportMissingVariableName))
            return;

        var relativePathToken = component.RelativePath;
        if (relativePathToken.IsMissing || relativePathToken.Value is not string)
        {
            _diagnostics.ReportMissingPath(component.FromKeyword.Location);
            return;
        }

        var relativePath = (string)relativePathToken.Value;
        var path = Path.GetFullPath(Path.Combine(directory, relativePath));

        var import = new ImportSymbol(symbolName, linkedSymbolName, relativePath, path);
        _hoistedSymbols.Add(import.Name, import);
    }

    /// <summary>
    /// Completes the scope by processing component bodies and creating nested scopes and symbols.
    /// This should be called once the syntax root is available for full processing.
    /// </summary>
    /// <param name="root">The root syntax component containing declarations and statements.</param>
    /// <param name="path">The file path of the current scope's source.</param>
    public void CompleteScope(SyntaxRootComponent root, string path)
    {
        if (_completed)
            return;

        var components = root.Components;
        foreach (var component in components)
        {
            switch (component)
            {
                case SyntaxImportComponent importComponent:
                    UpdateImportSymbol(importComponent);
                    break;
                case SyntaxPropertyComponent propertyComponent:
                    UpdatePropertySymbol(propertyComponent);
                    break;
                case SyntaxFunctionComponent functionComponent:
                    UpdateFunctionSymbol(functionComponent);
                    break;
                case SyntaxClassComponent classComponent:
                    UpdateClassSymbol(classComponent, path);
                    break;
                case SyntaxStatementComponent statementComponent:
                    CreateStatementScope(statementComponent.Statement);
                    break;
                default:
                    throw new Exception($"Unexpected syntax component kind: {component.Kind}.");
            }
        }

        _completed = true;
    }

    /// <summary>
    /// Validates and finalizes an import symbol, linking to the imported scope and reporting diagnostics when needed.
    /// </summary>
    /// <param name="component">The import syntax component.</param>
    private void UpdateImportSymbol(SyntaxImportComponent component)
    {
        var name = component.NameToken?.Text ?? component.LinkedSymbolToken.Text;
        var location = component.NameToken?.Location ?? component.LinkedSymbolToken.Location;

        if (!_hoistedSymbols.TryGetValue(name, out var symbol) || symbol is not ImportSymbol import)
            return;

        if (!IsValidSymbolDeclaration(name, location))
            return;

        _symbols.Add(name, symbol);

        var path = import.Path;
        if (!_fileManager.TryGetScope(path, out var scope))
        {
            location = component.RelativePath.Location;
            _diagnostics.ReportInvalidImportFile(location, path);
            return;
        }

        var linkedSymbolName = component.LinkedSymbolToken.Text;
        location = component.LinkedSymbolToken.Location;

        if (!scope.HoistedSymbols.TryGetValue(name, out var linkedSymbol))
        {
            _diagnostics.ReportInvalidImport(location, linkedSymbolName, path);
            return;
        }

        if (linkedSymbol is not IExportableSymbol exportable || !exportable.Exported)
        {
            var type =
                linkedSymbol.Kind == SymbolKind.Class ? Constants.@class :
                linkedSymbol.Kind == SymbolKind.Function ? Constants.function :
                Constants.property;
            _diagnostics.ReportNotAnExportedMember(location, linkedSymbolName, type);
            return;
        }
    }

    /// <summary>
    /// Finalizes a property symbol by resolving its declared type and adding the symbol to the scope.
    /// </summary>
    /// <param name="component">The property syntax component.</param>
    private void UpdatePropertySymbol(SyntaxPropertyComponent component)
    {
        var identifierToken = component.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : "";
        var location = identifierToken.Location;

        if (!_hoistedSymbols.TryGetValue(name, out var symbol) || symbol is not PropertyVariableSymbol)
            return;

        if (!IsValidSymbolDeclaration(name, location))
            return;

        var type = GetTypeSymbol(component.TypeSet) ?? BuiltInTypes.Any;
        var property = new PropertyVariableSymbol(name, type);

        _hoistedSymbols[name] = property;
        _symbols.Add(name, property);

        if (component.TypeSet != null && type == BuiltInTypes.Void)
        {
            location = component.TypeSet.IdentifierToken.Location;
            _diagnostics.ReportVoidVariableType(location, Constants.property);
        }
    }

    /// <summary>
    /// Finalizes a function symbol by resolving parameter and return types, creating a nested function scope.
    /// </summary>
    /// <param name="component">The function syntax component.</param>
    private void UpdateFunctionSymbol(SyntaxFunctionComponent component)
    {
        var identifierToken = component.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : "";
        var location = identifierToken.Location;

        if (!_hoistedSymbols.TryGetValue(name, out var symbol) || symbol is not FunctionSymbol function)
            return;

        if (!IsValidSymbolDeclaration(name, location))
            return;

        var parameters = CreateParameterSymbols(component);
        var type = GetTypeSymbol(component.TypeSet) ?? BuiltInTypes.Void;
        function = new FunctionSymbol(name, function.Exported, parameters, type);

        _hoistedSymbols[name] = function;
        _symbols.Add(name, function);

        var scope = new Scope(this, function.Name, _fileManager, _inClass, inFunction: true, canOverride: true);
        foreach (var parameter in function.Parameters)
            scope._symbols.Add(parameter.Name, parameter);

        scope.CreateStatementScope(component.BodyStatement);
    }

    /// <summary>
    /// Finalizes a class symbol by resolving parameters and creating the nested class scope.
    /// </summary>
    /// <param name="component">The class syntax component.</param>
    /// <param name="path">The file path used to resolve imports for nested class members.</param>
    private void UpdateClassSymbol(SyntaxClassComponent component, string path)
    {
        var identifierToken = component.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : "";
        var location = identifierToken.Location;

        if (!_hoistedSymbols.TryGetValue(name, out var symbol) || symbol is not ClassSymbol @class)
            return;

        if (!IsValidSymbolDeclaration(name, location))
            return;

        var parameters = CreateParameterSymbols(component);
        @class = new ClassSymbol(name, @class.Exported, parameters, @class.Type);

        _hoistedSymbols[name] = @class;
        _symbols.Add(name, @class);

        var scope = new Scope(this, @class.Name, _fileManager, inClass: true, canOverride: true);
        foreach (var parameter in @class.Parameters)
        {
            // Adding the parameter as global variable to ensure, we look for it the global scope rather
            // than the local scope. Parameters are expected to be in the local scope for function calls.
            var variable = new GlobalVariableSymbol(parameter.Name, readOnly: false, parameter.Type);
            scope._symbols.Add(parameter.Name, variable);
        }

        scope.CreateHoistSymbols(component.Root, path);
        scope.CompleteScope(component.Root, path);
    }

    /// <summary>
    /// Builds parameter symbols from a function or class component.
    /// </summary>
    /// <param name="component">Component to extract parameter sets from.</param>
    /// <returns>Immutable array of created <see cref="ParameterVariableSymbol"/> instances.</returns>
    private ImmutableArray<ParameterVariableSymbol> CreateParameterSymbols(SyntaxComponent component)
    {
        var (parameterSets, closeParenthesisToken) =
            component is SyntaxFunctionComponent functionComponent
            ? (functionComponent.ParameterSets, functionComponent.CloseParenthesisToken)
            : component is SyntaxClassComponent classComponent
            ? (classComponent.ParameterSets, classComponent.CloseParenthesisToken)
            : throw new Exception($"Unexpected component kind: {component.Kind}.");

        var parameters = ImmutableArray.CreateBuilder<ParameterVariableSymbol>();
        var declaredParameters = new HashSet<string>();

        foreach (var parameterSet in parameterSets)
        {
            var name = parameterSet.IdentifierToken.Text;
            var identifierLocation = parameterSet.IdentifierToken.Location;

            var type = GetTypeSymbol(parameterSet.TypeSet) ?? BuiltInTypes.Any;
            if (type == BuiltInTypes.Void)
                _diagnostics.ReportVoidVariableType(parameterSet.Location, Constants.parameter);

            var typeSet = (SyntaxNode?)parameterSet.TypeSet;
            var keyword = typeSet ?? parameterSet.CommaToken ?? closeParenthesisToken;
            var keywordLocation = keyword.Location;

            var isValidName = IsValidSymbolName(name, keywordLocation, identifierLocation,
              _diagnostics.ReportMissingParameterName, checkHoistedSymbols: false);
            if (isValidName)
            {
                if (!declaredParameters.Add(name))
                    _diagnostics.ReportParameterAlreadyDeclared(identifierLocation, name);
                else
                    parameters.Add(new ParameterVariableSymbol(name, type));
            }
        }

        return parameters.ToImmutableArray();
    }

    /// <summary>
    /// Creates nested statement scopes recursively for the provided statement node.
    /// </summary>
    /// <param name="statement">Statement node to create scopes for.</param>
    private void CreateStatementScope(SyntaxStatement statement)
    {
        switch (statement)
        {
            case SyntaxBlockStatement blockStatement:
                CreateBlockScope(blockStatement);
                break;
            case SyntaxVariableStatement variableStatement:
                CreateVariableSymbol(variableStatement);
                break;
            case SyntaxForStatement forStatement:
                CreateForScope(forStatement);
                break;
            default:
                var childStatements = statement.Children.OfType<SyntaxStatement>();
                foreach (var childStatement in childStatements)
                    CreateStatementScope(childStatement);

                break;
        }
    }

    /// <summary>
    /// Creates a new block scope for a block statement and processes its child statements.
    /// </summary>
    /// <param name="statement">Block statement node.</param>
    private void CreateBlockScope(SyntaxBlockStatement statement)
    {
        var scopeKey = statement.OpenBraceToken.Span.Start.ToString();
        var blockScope = new Scope(this, scopeKey, _fileManager, _inClass, _inFunction);

        foreach (var childStatement in statement.Statements)
            blockScope.CreateStatementScope(childStatement);
    }

    /// <summary>
    /// Creates a new scope for a 'for' statement and declares its loop variable.
    /// </summary>
    /// <param name="statement">For statement node.</param>
    private void CreateForScope(SyntaxForStatement statement)
    {
        var scopeKey = statement.ForKeyword.Span.Start.ToString();
        var forScope = new Scope(this, scopeKey, _fileManager, _inClass, _inFunction);

        var name = !statement.IdentifierToken.IsMissing ? statement.IdentifierToken.Text : "";
        var keywordLocation = statement.ForKeyword.Location;
        var nameLocation = statement.IdentifierToken.Location;

        if (forScope.IsValidSymbol(name, keywordLocation, nameLocation, _diagnostics.ReportMissingVariableName))
        {
            VariableSymbol variable = !_inFunction
                ? new GlobalVariableSymbol(name, readOnly: false, type: BuiltInTypes.Int)
                : new LocalVariableSymbol(name, readOnly: false, type: BuiltInTypes.Int);
            forScope._symbols.Add(variable.Name, variable);
        }

        forScope.CreateStatementScope(statement.BodyStatement);
    }

    /// <summary>
    /// Declares a variable symbol for a variable statement inside the current scope.
    /// </summary>
    /// <param name="statement">Variable statement node.</param>
    private void CreateVariableSymbol(SyntaxVariableStatement statement)
    {
        var identifierToken = statement.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : "";
        var keywordLocation = statement.Keyword.Location;
        var nameLocation = identifierToken.Location;

        if (IsValidSymbol(name, keywordLocation, nameLocation, _diagnostics.ReportMissingVariableName))
        {
            var readOnly = statement.Keyword.Kind == SyntaxKind.ConstKeyword;
            var type = GetTypeSymbol(statement.TypeSet) ?? BuiltInTypes.Any;

            if (statement.TypeSet != null && type == BuiltInTypes.Void)
            {
                var location = statement.TypeSet.IdentifierToken.Location;
                _diagnostics.ReportVoidVariableType(location, Constants.variable);
            }

            VariableSymbol variable = !_inFunction
                ? new GlobalVariableSymbol(name, readOnly, type)
                : new LocalVariableSymbol(name, readOnly, type);
            _symbols.Add(variable.Name, variable);
        }
    }

    /// <summary>
    /// Resolves a type symbol from a syntax type set, handling builtin and imported class types, and array dimensions.
    /// </summary>
    /// <param name="typeSet">Syntax type set node or null.</param>
    /// <returns>Resolved <see cref="TypeSymbol"/> or null when resolution fails.</returns>
    private TypeSymbol? GetTypeSymbol(SyntaxTypeSet? typeSet)
    {
        if (typeSet != null)
        {
            var identifierToken = typeSet.IdentifierToken;
            var type = BuiltInTypes.GetAll().FirstOrDefault(t => t.Name == identifierToken.Text);

            if (type == null && TryLookUpHoistedSymbol(identifierToken.Text, out var symbol))
            {
                if (symbol is ClassSymbol @class)
                    type = @class.Type;
                else if (symbol is ImportSymbol import)
                {
                    if (!_fileManager.TryGetScope(import.Path, out var scope))
                        // The diagnostic will be reported while creating import symbol.
                        return null;

                    var symbols = scope.HoistedSymbols;
                    if (!symbols.TryGetValue(import.LinkedSymbolName, out var linkedSymbol))
                        // The diagnostic will be reported while creating import symbol.
                        return null;

                    if (linkedSymbol is ClassSymbol linkedClass)
                        type = linkedClass.Type;
                }
            }

            if (type == null || type == BuiltInTypes.Error)
            {
                _diagnostics.ReportUndefinedType(identifierToken.Location, identifierToken.Text);
                return null;
            }

            if (typeSet.OpenSquareBracketTokens.Length > 0)
            {
                var dimension = typeSet.OpenSquareBracketTokens.Length;
                type = type.GetArrayType(dimension);
            }

            return type;
        }

        return null;
    }

    /// <summary>
    /// Validates a symbol declaration (name and override rules) combining name checks and declaration checks.
    /// </summary>
    private bool IsValidSymbol(string name, TextLocation keywordLocation, TextLocation nameLocation,
      Action<TextLocation> missingNameReportFunction, bool checkOverride = true) =>
          IsValidSymbolName(name, keywordLocation, nameLocation, missingNameReportFunction, checkHoistedSymbols: false)
          && IsValidSymbolDeclaration(name, nameLocation, checkOverride);

    /// <summary>
    /// Validates a symbol name for presence and reserved-word conflicts.
    /// </summary>
    private bool IsValidSymbolName(string name, TextLocation keywordLocation, TextLocation nameLocation,
      Action<TextLocation> missingNameReportFunction, bool checkHoistedSymbols = true)
    {
        if (name == "")
        {
            missingNameReportFunction(keywordLocation);
            return false;
        }
        if (_reservedWords.Contains(name))
        {
            _diagnostics.ReportInvalidSymbolName(nameLocation, name);
            return false;
        }
        if (checkHoistedSymbols && _hoistedSymbols.ContainsKey(name))
            // Will be reported in IsValidSymbolDeclaration.
            return false;

        return true;
    }

    /// <summary>
    /// Validates that a symbol has not already been declared in the accessible scope chain.
    /// </summary>
    private bool IsValidSymbolDeclaration(string name, TextLocation nameLocation, bool checkOverride = true)
    {
        if (checkOverride && TryLookUpSymbol(name, out _, checkOverride: true))
        {
            _diagnostics.ReportSymbolAlreadyDeclared(nameLocation, name);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Attempts to find a symbol by name in this scope and optionally in parent scopes.
    /// </summary>
    /// <param name="name">Symbol name to locate.</param>
    /// <param name="symbol">Found symbol or null when not found.</param>
    /// <param name="checkOverride">When true, respects override semantics when searching parents.</param>
    /// <returns>True when a symbol was found; otherwise false.</returns>
    private bool TryLookUpSymbol(string name, out Symbol? symbol, bool checkOverride = false) =>
        _symbols.TryGetValue(name, out symbol)
        || (!checkOverride || !_canOverride)
        && _parent != null
        && _parent.TryLookUpSymbol(name, out symbol, checkOverride);

    /// <summary>
    /// Attempts to find a hoisted symbol by name in this scope or parent scopes.
    /// </summary>
    /// <param name="name">Hoisted symbol name to locate.</param>
    /// <param name="symbol">Found symbol or null when not found.</param>
    /// <returns>True when a hoisted symbol was found; otherwise false.</returns>
    private bool TryLookUpHoistedSymbol(string name, out Symbol? symbol) =>
        _hoistedSymbols.TryGetValue(name, out symbol)
        || _parent != null
        && _parent.TryLookUpHoistedSymbol(name, out symbol);
}