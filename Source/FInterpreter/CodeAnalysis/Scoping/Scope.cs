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
                                    .Where(static k => k.ToString().EndsWith("Keyword"))
                                    .Select(static k => SyntaxFacts.GetText(k)
                                    ?? throw new Exception("Could not get keyword text.")));

        _reservedWords.AddRange(BuiltInFunctions.GetAll().Select(static function => function.Name));
        _reservedWords.AddRange(BuiltInTypes.GetAll().Select(static types => types.Name));
    }

    private readonly Scope? _parent;
    private readonly FileManager _fileManager;
    private readonly bool _canOverride;
    private readonly Dictionary<string, Symbol> _hoistedSymbols = [];
    private readonly Dictionary<string, Symbol> _symbols = [];
    private readonly Dictionary<string, Scope> _children = [];
    private readonly DiagnosticBag _diagnostics = new();
    private DiagnosticBag? _completeDiagnostics = null;
    private bool _completed = false;

    private Scope(Scope? parent, string key, FileManager fileManager, bool canOverride = false)
    {
        _parent = parent ?? fileManager.GetParentScope();
        _fileManager = fileManager;
        _canOverride = canOverride;

        Key = key;

        if (_parent != null && key == "root")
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

    public static Scope CreateScope(FileManager fileManager, SyntaxRootComponent rootComponent)
    {
        var scope = new Scope(parent: null, "root", fileManager, canOverride: true);
        scope.CreateComponentSymbols(rootComponent);

        return scope;
    }

    private void CreateComponentSymbols(SyntaxRootComponent rootComponent)
    {
        foreach (var builtInFunction in BuiltInFunctions.GetAll())
        {
            _symbols.Add(builtInFunction.Name, builtInFunction);
        }

        foreach (SyntaxClassComponent classComponent in rootComponent.GetClassComponents())
        {
            CreateClassSymbol(classComponent);
        }

        foreach (SyntaxFunctionComponent functionComponent in rootComponent.GetFunctionComponents())
        {
            CreateFunctionSymbol(functionComponent);
        }

        foreach (SyntaxImportComponent importComponent in rootComponent.GetImportComponents())
        {
            var directory = Path.GetDirectoryName(rootComponent.Path)
                ?? throw new Exception("Could not get directory from file path.");
            CreateImportVariableSymbol(importComponent, directory);
        }
    }

    private void CreateClassSymbol(SyntaxClassComponent classComponent)
    {
        var name = !classComponent.IdentifierToken.IsMissing
            ? classComponent.IdentifierToken.Text
            : string.Empty;
        var keywordLocation = classComponent.ClassKeyword.Location;
        var nameLocation = classComponent.IdentifierToken.Location;

        if (IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingClassName))
        {
            var type = new TypeSymbol(name);

            var @class = new ClassSymbol(name, [], type);
            _hoistedSymbols.Add(@class.Name, @class);
        }
    }

    private void CreateFunctionSymbol(SyntaxFunctionComponent functionComponent)
    {
        var name = !functionComponent.IdentifierToken.IsMissing
            ? functionComponent.IdentifierToken.Text
            : string.Empty;
        var keywordLocation = functionComponent.FunctionKeyword.Location;
        var nameLocation = functionComponent.IdentifierToken.Location;

        if (IsValidSymbolName(name, keywordLocation, nameLocation, _diagnostics.ReportMissingFunctionName))
        {
            var function = new FunctionSymbol(name, [], BuiltInTypes.Void);
            _hoistedSymbols.Add(function.Name, function);
        }
    }

    private void CreateImportVariableSymbol(SyntaxImportComponent importComponent, string directory)
    {
        var keywordLocation = importComponent.ImportKeyword.Location;

        var linkedSymbolToken = importComponent.LinkedSymbolToken;
        var linkedSymbolName = !linkedSymbolToken.IsMissing ? linkedSymbolToken.Text : string.Empty;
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
            var name = !nameToken.IsMissing ? nameToken.Text : string.Empty;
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
            var path = directory + "\\" + string.Join("\\", relativePath.Split('/')[1..]);
            path = Path.GetFullPath(path);

            var importVariable = new ImportVariableSymbol(symbolName, linkedSymbolName, relativePath, path);
            _hoistedSymbols.Add(importVariable.Name, importVariable);
        }
    }

    public void CompleteScope(SyntaxRootComponent rootComponent, FileManager fileManager)
    {
        if (_completed)
        {
            return;
        }

        var syntaxComponents = rootComponent.Components;
        foreach (var syntaxComponent in syntaxComponents)
        {
            switch (syntaxComponent)
            {
                case SyntaxImportComponent importComponent:
                    UpdateImportVariableSymbol(importComponent, fileManager);
                    break;
                case SyntaxClassComponent classComponent:
                    UpdateClassSymbol(classComponent, fileManager);
                    break;
                case SyntaxFunctionComponent functionComponent:
                    UpdateFunctionSymbol(functionComponent);
                    break;
                case SyntaxStatementComponent statementComponent:
                    CreateStatementScope(statementComponent.Statement);
                    break;
                default:
                    throw new Exception($"Unexpected syntax component kind: {syntaxComponent.Kind}.");
            }
        }

        _completed = true;
    }

    private void UpdateImportVariableSymbol(SyntaxImportComponent importComponent, FileManager fileManager)
    {
        var name = importComponent.NameToken?.Text ?? importComponent.LinkedSymbolToken.Text;
        var location = importComponent.NameToken?.Location ?? importComponent.LinkedSymbolToken.Location;

        if (!_hoistedSymbols.TryGetValue(name, out var symbol) || symbol is not ImportVariableSymbol importVariable)
        {
            return;
        }

        if (!IsValidSymbolDeclaration(name, location))
        {
            return;
        }

        _symbols.Add(name, symbol);

        var path = importVariable.Path;
        if (!fileManager.TryGetScope(path, out var scope))
        {
            location = importComponent.RelativePath.Location;
            Diagnostics.ReportInvalidImportFile(location, path);
            return;
        }

        if (!scope.HoistedSymbols.TryGetValue(name, out var linkedSymbol)
            || linkedSymbol is not IParameterizedSymbol || linkedSymbol is not ITypedSymbol)
        {
            var linkedSymbolName = importComponent.LinkedSymbolToken.Text;
            location = importComponent.LinkedSymbolToken.Location;
            Diagnostics.ReportInvalidImportVariable(location, linkedSymbolName, path);
            return;
        }
    }

    private void UpdateClassSymbol(SyntaxClassComponent classComponent, FileManager fileManager)
    {
        var identifierToken = classComponent.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : string.Empty;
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

        var scope = new Scope(this, @class.Name, fileManager, canOverride: true);
        foreach (var parameter in @class.Parameters)
        {
            // Adding the parameter as global variable to ensure, we look for it the global scope rather
            // than the local scope. Parameters are expected to be in the local scope for function calls.
            var variable = new GlobalVariableSymbol(parameter.Name, isReadOnly: false, parameter.Type);
            scope._symbols.Add(parameter.Name, variable);
        }

        scope.CreateComponentSymbols(classComponent.RootComponent);
        scope.CompleteScope(classComponent.RootComponent, fileManager);
    }

    private void UpdateFunctionSymbol(SyntaxFunctionComponent functionComponent)
    {
        var identifierToken = functionComponent.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : string.Empty;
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

        var scope = new Scope(this, function.Name, _fileManager, canOverride: true);
        foreach (var parameter in function.Parameters)
        {
            scope._symbols.Add(parameter.Name, parameter);
        }

        scope.CreateStatementScope(functionComponent.BodyStatement);
    }

    private ImmutableArray<ParameterSymbol> CreateParameterSymbols(ISyntaxParameterizedComponent syntaxComponent)
    {
        var syntaxParameters = syntaxComponent.ParameterSets;
        var closeParenthesisToken = syntaxComponent.CloseParenthesisToken;

        var parameters = ImmutableArray.CreateBuilder<ParameterSymbol>();
        var declaredParameters = new HashSet<string>();

        foreach (var syntaxParameter in syntaxParameters)
        {
            var parameterName = syntaxParameter.IdentifierToken.Text;
            var parameterLocation = syntaxParameter.IdentifierToken.Location;

            var parameterType = GetTypeSymbol(syntaxParameter.TypeSet) ?? BuiltInTypes.Object;
            if (parameterType == BuiltInTypes.Void)
            {
                var location = parameterLocation;
                Diagnostics.ReportVoidVariableType(syntaxParameter.Location, "parameter");
            }

            var keyword = (SyntaxNode?)syntaxParameter.TypeSet ?? syntaxParameter.CommaToken ?? closeParenthesisToken;
            var keywordLocation = keyword.Location;

            if (IsValidSymbol(parameterName, keywordLocation, parameterLocation, _diagnostics.ReportMissingParameterName,
                checkOverride: false))
            {
                if (!declaredParameters.Add(parameterName))
                {
                    _diagnostics.ReportParameterAlreadyDeclared(parameterLocation, parameterName);
                }
                else
                {
                    parameters.Add(new ParameterSymbol(parameterName, parameterType));
                }
            }
        }

        return parameters.ToImmutableArray();
    }

    private void CreateStatementScope(SyntaxStatement syntaxStatement, bool isFunction = false)
    {
        switch (syntaxStatement)
        {
            case SyntaxBlockStatement syntaxBlockStatement:
                CreateBlockScope(syntaxBlockStatement, isFunction);
                break;
            case SyntaxVariableStatement syntaxVariableDeclarationStatement:
                CreateVariableSymbol(syntaxVariableDeclarationStatement, isFunction);
                break;
            case SyntaxForStatement syntaxForStatement:
                CreateForScope(syntaxForStatement, isFunction);
                break;
            default:
                {
                    var syntaxStatements = syntaxStatement.GetChildren()
                                                          .Where(static c => c is SyntaxStatement)
                                                          .Cast<SyntaxStatement>();
                    foreach (var statement in syntaxStatements)
                    {
                        CreateStatementScope(statement, isFunction);
                    }

                    break;
                }
        }
    }

    private void CreateBlockScope(SyntaxBlockStatement syntaxStatement, bool isFunction)
    {
        var scopeKey = syntaxStatement.OpenBraceToken.Span.Start.ToString();
        var blockScope = new Scope(this, scopeKey, _fileManager);

        foreach (var statement in syntaxStatement.Statements)
        {
            blockScope.CreateStatementScope(statement, isFunction);
        }
    }

    private void CreateForScope(SyntaxForStatement syntaxStatement, bool isFunction)
    {
        var scopeKey = syntaxStatement.ForKeyword.Span.Start.ToString();
        var forScope = new Scope(this, scopeKey, _fileManager);

        var name = !syntaxStatement.IdentifierToken.IsMissing
            ? syntaxStatement.IdentifierToken.Text
            : string.Empty;
        var keywordLocation = syntaxStatement.ForKeyword.Location;
        var nameLocation = syntaxStatement.IdentifierToken.Location;

        if (forScope.IsValidSymbol(name, keywordLocation, nameLocation, _diagnostics.ReportMissingVariableName))
        {
            VariableSymbol variable = !isFunction
                ? new GlobalVariableSymbol(name, isReadOnly: false, type: BuiltInTypes.Int)
                : new LocalVariableSymbol(name, isReadOnly: false, type: BuiltInTypes.Int);
            forScope._symbols.Add(variable.Name, variable);
        }

        forScope.CreateStatementScope(syntaxStatement.BodyStatement, isFunction);
    }

    private void CreateVariableSymbol(SyntaxVariableStatement syntaxStatement, bool isFunction)
    {
        var identifierToken = syntaxStatement.IdentifierToken;
        var name = !identifierToken.IsMissing ? identifierToken.Text : string.Empty;
        var keywordLocation = syntaxStatement.Keyword.Location;
        var nameLocation = identifierToken.Location;

        if (IsValidSymbol(name, keywordLocation, nameLocation, _diagnostics.ReportMissingVariableName))
        {
            var isReadOnly = syntaxStatement.Keyword.Kind == SyntaxKind.ConstKeyword;
            var type = GetTypeSymbol(syntaxStatement.TypeSet) ?? BuiltInTypes.Object;

            if (syntaxStatement.TypeSet != null && type == BuiltInTypes.Void)
            {
                var location = syntaxStatement.TypeSet.IdentifierToken.Location;
                _diagnostics.ReportVoidVariableType(location, "variable");
            }

            VariableSymbol variable = !isFunction
                ? new GlobalVariableSymbol(name, isReadOnly, type)
                : new LocalVariableSymbol(name, isReadOnly, type);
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
                        || linkedSymbol is not ITypedSymbol typedSymbol)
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
        if (name == string.Empty)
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
