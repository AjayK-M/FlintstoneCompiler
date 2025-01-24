using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Scoping;

internal sealed class Scope
{
    private static readonly List<string> _reservedWords = [];

    static Scope()
    {
        _reservedWords.AddRange(Enum.GetValues(typeof(SyntaxKind)).Cast<SyntaxKind>()
                                    .Where(static k => SyntaxFacts.IsKeyword(k))
                                    .Select(static k => SyntaxFacts.GetText(k)
                                    ?? throw new Exception("Could not get keyword text.")));

        _reservedWords.AddRange(BuiltInFunctions.GetAll().Select(static function => function.Name));
        _reservedWords.AddRange(BuiltInTypes.GetAll().Select(static types => types.Name));
    }

    private readonly Scope? _parent;
    private readonly FileManager _fileManager;
    private readonly bool _inFunction;
    private readonly bool _inClass;
    private readonly bool _canOverride;
    private readonly Dictionary<string, Symbol> _hoistedSymbols = [];
    private readonly Dictionary<string, Symbol> _symbols = [];
    private readonly Dictionary<string, Scope> _children = [];
    private readonly DiagnosticBag _diagnostics = new();
    private DiagnosticBag? _completeDiagnostics = null;
    private bool _completed = false;

    private Scope(Scope? parent, string key, FileManager fileManager, bool inClass = false, bool inFunction = false,
        bool canOverride = false)
    {
        _parent = parent;
        _fileManager = fileManager;
        _inClass = inClass;
        _inFunction = inFunction;
        _canOverride = canOverride;

        Key = key;

        if (_parent != null && key == Constants.root)
        {
            _parent._children[key] = this;
        }
        else
        {
            _parent?._children.Add(key, this);
        }
    }

    public string Key { get; }
    public ImmutableDictionary<string, Symbol> Symbols => _symbols.ToImmutableDictionary();
    public ImmutableDictionary<string, Symbol> HoistedSymbols => _hoistedSymbols.ToImmutableDictionary();
    public ImmutableArray<ImportVariableSymbol> ImportVariables => GetImportVariables();

    public ImmutableDictionary<string, Scope> Children => _children.ToImmutableDictionary();

    public DiagnosticBag Diagnostics
    {
        get
        {
            if (_completeDiagnostics != null)
            {
                return _completeDiagnostics;
            }

            _completeDiagnostics = new DiagnosticBag();
            _completeDiagnostics.AddRange(_diagnostics);

            foreach (var child in _children.Values)
            {
                _completeDiagnostics.AddRange(child.Diagnostics);
            }

            return _completeDiagnostics;
        }
    }

    public static Scope CreateScope(FileManager fileManager, SyntaxRootComponent root)
    {
        var parent = fileManager.RootPath == root.Path ? fileManager.GetParentScope() : null;
        var canOverride = fileManager.RootPath != Constants.root;
        var scope = new Scope(parent, Constants.root, fileManager, canOverride);
        scope.CreateComponentSymbols(root);

        return scope;
    }

    private void CreateComponentSymbols(SyntaxRootComponent root)
    {
        foreach (var builtInFunction in BuiltInFunctions.GetAll())
        {
            _symbols.Add(builtInFunction.Name, builtInFunction);
        }

        foreach (SyntaxClassComponent classComponent in root.GetClassComponents())
        {
            CreateClassSymbol(classComponent);
        }

        foreach (SyntaxFunctionComponent functionComponent in root.GetFunctionComponents())
        {
            CreateFunctionSymbol(functionComponent);
        }

        foreach (SyntaxPropertyComponent propertyComponent in root.GetPropertyComponents())
        {
            CreatePropertySymbol(propertyComponent);
        }

        var directory = Path.GetDirectoryName(root.Path) ?? throw new Exception("GetDirectoryName failed.");
        foreach (SyntaxImportComponent importComponent in root.GetImportComponents())
        {
            CreateImportSymbol(importComponent, directory);
        }
    }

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

        if (IsValidSymbolName(symbolName, keywordLocation, symbolLocation, _diagnostics.ReportMissingVariableName))
        {
            var relativePathToken = component.RelativePath;
            if (relativePathToken.IsMissing || relativePathToken.Value is not string)
            {
                _diagnostics.ReportMissingPath(component.FromKeyword.Location);
                return;
            }

            var relativePath = (string)relativePathToken.Value;
            var path = Path.GetFullPath(Path.Combine(directory, relativePath));

            var importVariable = new ImportVariableSymbol(symbolName, linkedSymbolName, relativePath, path);
            _hoistedSymbols.Add(importVariable.Name, importVariable);
        }
    }

    private void CreatePropertySymbol(SyntaxPropertyComponent component)
    {
        var name = !component.IdentifierToken.IsMissing ? component.IdentifierToken.Text : "";
        var keywordLocation = component.ExportToken.Location;
        var nameLocation = component.IdentifierToken.Location;

        if (IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingPropertyName))
        {
            var property = new PropertyVariableSymbol(name, BuiltInTypes.Object);
            _hoistedSymbols.Add(property.Name, property);
        }
    }

    private void CreateFunctionSymbol(SyntaxFunctionComponent component)
    {
        var name = !component.IdentifierToken.IsMissing ? component.IdentifierToken.Text : "";
        var keywordLocation = component.FunctionKeyword.Location;
        var nameLocation = component.IdentifierToken.Location;

        if (IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingFunctionName))
        {
            var exported = component.ExportToken != null;
            var function = new FunctionSymbol(name, exported, [], BuiltInTypes.Void);
            _hoistedSymbols.Add(function.Name, function);
        }
    }

    private void CreateClassSymbol(SyntaxClassComponent component)
    {
        var name = !component.IdentifierToken.IsMissing ? component.IdentifierToken.Text : "";
        var keywordLocation = component.ClassKeyword.Location;
        var nameLocation = component.IdentifierToken.Location;

        if (IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingClassName))
        {
            var exported = component.ExportToken != null;
            var type = new TypeSymbol(name);

            var @class = new ClassSymbol(name, exported, [], type);
            _hoistedSymbols.Add(@class.Name, @class);
        }
    }

    public void CompleteScope(SyntaxRootComponent root)
    {
        if (_completed)
        {
            return;
        }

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
                    UpdateClassSymbol(classComponent);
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

    private void UpdateImportSymbol(SyntaxImportComponent component)
    {
        var name = component.NameToken?.Text ?? component.LinkedSymbolToken.Text;
        var location = component.NameToken?.Location ?? component.LinkedSymbolToken.Location;

        if (!_hoistedSymbols.TryGetValue(name, out var symbol)
            || symbol is not ImportVariableSymbol importVariable)
        {
            return;
        }

        if (!IsValidSymbolDeclaration(name, location))
        {
            return;
        }

        _symbols.Add(name, symbol);

        var path = importVariable.Path;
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
            _diagnostics.ReportInvalidImportVariable(location, linkedSymbolName, path);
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

    private void UpdatePropertySymbol(SyntaxPropertyComponent component)
    {
        var identifierToken = component.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : "";
        var location = identifierToken.Location;

        if (!(_hoistedSymbols.TryGetValue(name, out var symbol)
              && symbol is PropertyVariableSymbol property))
        {
            return;
        }

        if (!IsValidSymbolDeclaration(name, location))
        {
            return;
        }

        _symbols.Add(name, symbol);

        var type = GetTypeSymbol(component.TypeSet) ?? BuiltInTypes.Object;
        property.Type = type;

        if (component.TypeSet != null && type == BuiltInTypes.Void)
        {
            location = component.TypeSet.IdentifierToken.Location;
            _diagnostics.ReportVoidVariableType(location, Constants.property);
        }
    }

    private void UpdateFunctionSymbol(SyntaxFunctionComponent component)
    {
        var identifierToken = component.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : "";
        var location = identifierToken.Location;

        if (!_hoistedSymbols.TryGetValue(name, out var symbol) || symbol is not FunctionSymbol function)
        {
            return;
        }

        if (!IsValidSymbolDeclaration(name, location))
        {
            return;
        }

        _symbols.Add(name, symbol);

        var parameters = CreateParameterSymbols(component);
        function.Parameters = parameters;

        var type = GetTypeSymbol(component.TypeSet) ?? BuiltInTypes.Void;
        function.Type = type;

        var scope = new Scope(this, function.Name, _fileManager, _inClass, inFunction: true, canOverride: true);
        foreach (var parameter in function.Parameters)
        {
            scope._symbols.Add(parameter.Name, parameter);
        }

        scope.CreateStatementScope(component.BodyStatement);
    }

    private void UpdateClassSymbol(SyntaxClassComponent component)
    {
        var identifierToken = component.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : "";
        var location = identifierToken.Location;

        if (!_hoistedSymbols.TryGetValue(name, out var symbol) || symbol is not ClassSymbol @class)
        {
            return;
        }

        if (!IsValidSymbolDeclaration(name, location))
        {
            return;
        }

        _symbols.Add(name, symbol);

        var parameters = CreateParameterSymbols(component);
        @class.Parameters = parameters;

        var scope = new Scope(this, @class.Name, _fileManager, inClass: true, canOverride: true);
        foreach (var parameter in @class.Parameters)
        {
            // Adding the parameter as global variable to ensure, we look for it the global scope rather
            // than the local scope. Parameters are expected to be in the local scope for function calls.
            var variable = new GlobalVariableSymbol(parameter.Name, readOnly: false, parameter.Type);
            scope._symbols.Add(parameter.Name, variable);
        }

        scope.CreateComponentSymbols(component.Root);
        scope.CompleteScope(component.Root);
    }

    private ImmutableArray<ParameterVariableSymbol> CreateParameterSymbols(
        ISyntaxParameterizedComponent component)
    {
        var parameterSets = component.ParameterSets;

        var parameters = ImmutableArray.CreateBuilder<ParameterVariableSymbol>();
        var declaredParameters = new HashSet<string>();

        foreach (var parameterSet in parameterSets)
        {
            var name = parameterSet.IdentifierToken.Text;
            var identifierLocation = parameterSet.IdentifierToken.Location;

            var type = GetTypeSymbol(parameterSet.TypeSet) ?? BuiltInTypes.Object;
            if (type == BuiltInTypes.Void)
            {
                _diagnostics.ReportVoidVariableType(parameterSet.Location, Constants.parameter);
            }

            var typeSet = (SyntaxNode?)parameterSet.TypeSet;
            var keyword = typeSet ?? parameterSet.CommaToken ?? component.CloseParenthesisToken;
            var keywordLocation = keyword.Location;

            if (IsValidSymbol(name, keywordLocation, identifierLocation, _diagnostics.ReportMissingParameterName,
                checkOverride: false))
            {
                if (!declaredParameters.Add(name))
                {
                    _diagnostics.ReportParameterAlreadyDeclared(identifierLocation, name);
                }
                else
                {
                    parameters.Add(new ParameterVariableSymbol(name, type));
                }
            }
        }

        return parameters.ToImmutableArray();
    }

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
                {
                    var childStatements = statement.GetChildren()
                        .Where(static c => c is SyntaxStatement)
                        .Cast<SyntaxStatement>();
                    foreach (var childStatement in childStatements)
                    {
                        CreateStatementScope(childStatement);
                    }

                    break;
                }
        }
    }

    private void CreateBlockScope(SyntaxBlockStatement statement)
    {
        var scopeKey = statement.OpenBraceToken.Span.Start.ToString();
        var blockScope = new Scope(this, scopeKey, _fileManager, _inClass, _inFunction);

        foreach (var childStatement in statement.Statements)
        {
            blockScope.CreateStatementScope(childStatement);
        }
    }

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

    private void CreateVariableSymbol(SyntaxVariableStatement statement)
    {
        var identifierToken = statement.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : "";
        var keywordLocation = statement.Keyword.Location;
        var nameLocation = identifierToken.Location;

        if (IsValidSymbol(name, keywordLocation, nameLocation, _diagnostics.ReportMissingVariableName))
        {
            var readOnly = statement.Keyword.Kind == SyntaxKind.ConstKeyword;
            var type = GetTypeSymbol(statement.TypeSet) ?? BuiltInTypes.Object;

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

    private TypeSymbol? GetTypeSymbol(SyntaxTypeSet? typeSet)
    {
        if (typeSet != null)
        {
            var identifierToken = typeSet.IdentifierToken;
            var type = BuiltInTypes.GetAll().FirstOrDefault(t => t.Name == identifierToken.Text);

            if (type == null && TryLookUpHoistedSymbol(identifierToken.Text, out var symbol))
            {
                if (symbol is ClassSymbol @class)
                {
                    type = @class.Type;
                }
                else if (symbol is ImportVariableSymbol importVariable)
                {
                    if (!_fileManager.TryGetScope(importVariable.Path, out var scope))
                    {
                        // The diagnostic will be reported while creating import symbol.
                        return null;
                    }

                    var symbols = scope.HoistedSymbols;
                    if (!symbols.TryGetValue(importVariable.LinkedSymbolName, out var linkedSymbol)
                        || linkedSymbol is not ITypeableSymbol typedSymbol)
                    {
                        // The diagnostic will be reported while creating import symbol.
                        return null;
                    }

                    type = typedSymbol.Type;
                }
            }

            if (type == null || type == BuiltInTypes.Error)
            {
                _diagnostics.ReportUndefinedType(identifierToken.Location, identifierToken.Text);
                return null;
            }

            if (typeSet.OpenSquareBracketTokens.Length > 0)
            {
                int dimension = typeSet.OpenSquareBracketTokens.Length;
                type = type.GetArrayType(dimension);
            }

            return type;
        }

        return null;
    }

    private bool IsValidSymbol(string name, TextLocation keywordLocation, TextLocation nameLocation,
        Action<TextLocation> missingNameReportFunction, bool checkOverride = true)
    {
        return IsValidSymbolName(name, keywordLocation, nameLocation, missingNameReportFunction,
            checkHoistedSymbols: false)
               && IsValidSymbolDeclaration(name, nameLocation, checkOverride);
    }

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
        {
            // Will be reported in IsValidSymbolDeclaration. 
            return false;
        }

        return true;
    }

    private bool IsValidSymbolDeclaration(string name, TextLocation nameLocation, bool checkOverride = true)
    {
        if (checkOverride && TryLookUpSymbol(name, out _, checkOverride: true))
        {
            _diagnostics.ReportSymbolAlreadyDeclared(nameLocation, name);
            return false;
        }

        return true;
    }

    private bool TryLookUpSymbol(string name, out Symbol? symbol, bool checkOverride = false)
    {
        return _symbols.TryGetValue(name, out symbol)
               || (!checkOverride || !_canOverride)
               && _parent != null
               && _parent.TryLookUpSymbol(name, out symbol, checkOverride);
    }

    private bool TryLookUpHoistedSymbol(string name, out Symbol? symbol)
    {
        return _hoistedSymbols.TryGetValue(name, out symbol)
               || _parent != null
               && _parent.TryLookUpHoistedSymbol(name, out symbol);
    }

    private ImmutableArray<ImportVariableSymbol> GetImportVariables()
    {
        return _hoistedSymbols.Values.OfType<ImportVariableSymbol>().ToImmutableArray();
    }
}