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
        _parent = parent ?? fileManager.GetParentScope();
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
        var scope = new Scope(parent: null, Constants.root, fileManager, canOverride: true);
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
            CreateImportVariableSymbol(importComponent, directory);
        }
    }

    private void CreateClassSymbol(SyntaxClassComponent classComponent)
    {
        var name = !classComponent.IdentifierToken.IsMissing ? classComponent.IdentifierToken.Text : "";
        var keywordLocation = classComponent.ClassKeyword.Location;
        var nameLocation = classComponent.IdentifierToken.Location;

        if (IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingClassName))
        {
            var exported = classComponent.ExportToken != null;
            var type = new TypeSymbol(name);

            var @class = new ClassSymbol(name, exported, [], type);
            _hoistedSymbols.Add(@class.Name, @class);
        }
    }

    private void CreateFunctionSymbol(SyntaxFunctionComponent functionComponent)
    {
        var name = !functionComponent.IdentifierToken.IsMissing ? functionComponent.IdentifierToken.Text : "";
        var keywordLocation = functionComponent.FunctionKeyword.Location;
        var nameLocation = functionComponent.IdentifierToken.Location;

        if (IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingFunctionName))
        {
            var exported = functionComponent.ExportToken != null;
            var function = new FunctionSymbol(name, exported, [], BuiltInTypes.Void);
            _hoistedSymbols.Add(function.Name, function);
        }
    }

    private void CreatePropertySymbol(SyntaxPropertyComponent propertyComponent)
    {
        var name = !propertyComponent.IdentifierToken.IsMissing ? propertyComponent.IdentifierToken.Text : "";
        var keywordLocation = propertyComponent.ExportToken.Location;
        var nameLocation = propertyComponent.IdentifierToken.Location;

        if (IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingPropertyName))
        {
            var property = new PropertyVariableSymbol(name, BuiltInTypes.Object);
            _hoistedSymbols.Add(property.Name, property);
        }
    }

    private void CreateImportVariableSymbol(SyntaxImportComponent importComponent, string directory)
    {
        var keywordLocation = importComponent.ImportKeyword.Location;

        var linkedSymbolToken = importComponent.LinkedSymbolToken;
        var linkedSymbolName = !linkedSymbolToken.IsMissing ? linkedSymbolToken.Text : "";
        var linkedSymbolLocation = linkedSymbolToken.Location;

        if (linkedSymbolToken.IsMissing || string.IsNullOrEmpty(linkedSymbolName))
        {
            Diagnostics.ReportMissingVariableName(linkedSymbolLocation);
            return;
        }

        var symbolName = linkedSymbolName;
        var symbolLocation = linkedSymbolLocation;

        var nameToken = importComponent.NameToken;
        if (nameToken != null)
        {
            var name = !nameToken.IsMissing ? nameToken.Text : "";
            var nameLocation = nameToken.Location;

            symbolName = name;
            symbolLocation = nameLocation;
        }

        if (IsValidSymbolName(symbolName, keywordLocation, symbolLocation, _diagnostics.ReportMissingVariableName))
        {
            var relativePathToken = importComponent.RelativePath;
            if (relativePathToken.IsMissing || relativePathToken.Value is not string)
            {
                Diagnostics.ReportMissingPath(relativePathToken.Location);
                return;
            }

            var relativePath = (string)relativePathToken.Value;
            var path = Path.GetFullPath(Path.Combine(directory, relativePath));

            var importVariable = new ImportVariableSymbol(symbolName, linkedSymbolName, relativePath, path);
            _hoistedSymbols.Add(importVariable.Name, importVariable);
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
                    UpdateImportVariableSymbol(importComponent);
                    break;
                case SyntaxClassComponent classComponent:
                    UpdateClassSymbol(classComponent);
                    break;
                case SyntaxFunctionComponent functionComponent:
                    UpdateFunctionSymbol(functionComponent);
                    break;
                case SyntaxPropertyComponent propertyComponent:
                    UpdatePropertySymbol(propertyComponent);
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

    private void UpdateImportVariableSymbol(SyntaxImportComponent importComponent)
    {
        var name = importComponent.NameToken?.Text ?? importComponent.LinkedSymbolToken.Text;
        var location = importComponent.NameToken?.Location ?? importComponent.LinkedSymbolToken.Location;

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
            location = importComponent.RelativePath.Location;
            Diagnostics.ReportInvalidImportFile(location, path);
            return;
        }

        var linkedSymbolName = importComponent.LinkedSymbolToken.Text;
        location = importComponent.LinkedSymbolToken.Location;

        if (!scope.HoistedSymbols.TryGetValue(name, out var linkedSymbol))
        {
            Diagnostics.ReportInvalidImportVariable(location, linkedSymbolName, path);
            return;
        }

        if (linkedSymbol is not IExportableSymbol exportable || !exportable.Exported)
        {
            var type =
                linkedSymbol.Kind == SymbolKind.Class ? Constants.@class :
                linkedSymbol.Kind == SymbolKind.Function ? Constants.function :
                Constants.property;
            Diagnostics.ReportNotAnExportedMember(location, linkedSymbolName, type);
            return;
        }
    }

    private void UpdateClassSymbol(SyntaxClassComponent classComponent)
    {
        var identifierToken = classComponent.IdentifierToken;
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

        var parameters = CreateParameterSymbols(classComponent);
        @class.Parameters = parameters;

        var scope = new Scope(this, @class.Name, _fileManager, inClass: true, canOverride: true);
        foreach (var parameter in @class.Parameters)
        {
            // Adding the parameter as global variable to ensure, we look for it the global scope rather
            // than the local scope. Parameters are expected to be in the local scope for function calls.
            var variable = new GlobalVariableSymbol(parameter.Name, readOnly: false, parameter.Type);
            scope._symbols.Add(parameter.Name, variable);
        }

        scope.CreateComponentSymbols(classComponent.Root);
        scope.CompleteScope(classComponent.Root);
    }

    private void UpdateFunctionSymbol(SyntaxFunctionComponent functionComponent)
    {
        var identifierToken = functionComponent.IdentifierToken;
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

        var parameters = CreateParameterSymbols(functionComponent);
        function.Parameters = parameters;

        var type = GetTypeSymbol(functionComponent.TypeSet) ?? BuiltInTypes.Void;
        function.Type = type;

        var scope = new Scope(this, function.Name, _fileManager, _inClass, inFunction: true, canOverride: true);
        foreach (var parameter in function.Parameters)
        {
            scope._symbols.Add(parameter.Name, parameter);
        }

        scope.CreateStatementScope(functionComponent.BodyStatement);
    }

    private ImmutableArray<ParameterVariableSymbol> CreateParameterSymbols(ISyntaxParameterizedComponent component)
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
                Diagnostics.ReportVoidVariableType(parameterSet.Location, Constants.parameter);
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

    private void UpdatePropertySymbol(SyntaxPropertyComponent propertyComponent)
    {
        var identifierToken = propertyComponent.IdentifierToken;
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

        var type = GetTypeSymbol(propertyComponent.TypeSet) ?? BuiltInTypes.Object;
        property.Type = type;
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
        return IsValidSymbolName(name, keywordLocation, nameLocation, missingNameReportFunction)
               && IsValidSymbolDeclaration(name, nameLocation, checkOverride);
    }

    private bool IsValidSymbolName(string name, TextLocation keywordLocation, TextLocation nameLocation,
        Action<TextLocation> missingNameReportFunction)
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