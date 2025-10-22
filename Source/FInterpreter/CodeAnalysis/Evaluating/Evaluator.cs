using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Evaluating;

/// <summary>
/// Evaluates bound nodes at runtime and maintains evaluation state for a single program or class instance.
/// </summary>
internal sealed class Evaluator
{
    private Evaluator? _base = null;
    private readonly EvaluationData _data;

    /// <summary>
    /// Creates an evaluator that uses the provided parent evaluator data (when evaluating imported programs or instances).
    /// </summary>
    /// <param name="parent">Optional parent evaluator whose <see cref="EvaluationData"/> will be used as the evaluator's parent context.</param>
    /// <param name="fileManager">File manager used to resolve imports and program files.</param>
    /// <param name="root">Bound root component representing the program to evaluate.</param>
    /// <param name="class">Optional class symbol when evaluating a class instance.</param>
    private Evaluator(Evaluator? parent, FileManager fileManager, BoundRootComponent root, ClassSymbol? @class) =>
        _data = new EvaluationData(parent?._data, fileManager, root, @class);

    /// <summary>
    /// Creates a shallow copy evaluator that shares file/class identity with the previous evaluator.
    /// Used when linking imported evaluators or creating nested evaluators.
    /// </summary>
    /// <param name="previous">Previous evaluator to copy identity from.</param>
    private Evaluator(Evaluator previous) => _data = new EvaluationData(previous._data);

    /// <summary>
    /// Creates a new evaluator for the program at the specified path.
    /// </summary>
    /// <param name="fileManager">File manager used to locate the program.</param>
    /// <param name="path">Path of the program to evaluate.</param>
    /// <returns>A new <see cref="Evaluator"/> instance ready to evaluate the program.</returns>
    public static Evaluator Create(FileManager fileManager, string path)
    {
        var parent = fileManager.IsScript && path == fileManager.RootPath ? fileManager.GetParentEvaluator() : null;
        var program = fileManager.GetProgram(path);
        return new Evaluator(parent, fileManager, program.Root, @class: null);
    }

    /// <summary>
    /// Executes top-level initialization (imports, properties) and evaluates the program root statement.
    /// </summary>
    public void Evaluate()
    {
        LinkImports();
        InitializeProperties();

        // The root statement is a block and has no return value for top-level evaluation.
        _ = EvaluateStatement(_data.Root.Statement);
    }

    /// <summary>
    /// Links import components by creating and evaluating evaluators for imported programs, then registers them
    /// in the current evaluation data globals so they are available to access.
    /// </summary>
    private void LinkImports()
    {
        var importComponents = _data.Root.ImportComponents;
        if (importComponents.Count == 0)
            return;

        foreach (var importComponent in importComponents.Values)
        {
            var import = importComponent.Import;
            var path = import.Path;
            var evaluator = new Evaluator(_data.FileManager.GetEvaluator(path));
            evaluator.Evaluate();

            _data.SetGlobalVariable(import.Name, evaluator);
        }
    }

    /// <summary>
    /// Evaluates and sets initial values for all property components declared on the current root.
    /// </summary>
    private void InitializeProperties()
    {
        foreach (var propertyComponent in _data.Root.PropertyComponents.Values)
        {
            var property = propertyComponent.Property;
            var value = EvaluateExpression(propertyComponent.SourceExpression);
            _data.SetPropertyVariable(property.Name, value);
        }
    }

    /// <summary>
    /// Evaluates a block statement and implements control flow (labels, goto's, conditional goto's and returns).
    /// </summary>
    /// <param name="root">Bound block statement to evaluate.</param>
    /// <returns>Return value from the block when a return statement is hit; otherwise null.</returns>
    private object? EvaluateStatement(BoundBlockStatement root)
    {
        var labelToIndex = new Dictionary<BoundLabel, int>();

        for (var i = 0; i < root.Statements.Length; i++)
        {
            if (root.Statements[i] is BoundLabelStatement labelStatement)
                labelToIndex[labelStatement.Label] = i;
        }

        var index = 0;
        while (index < root.Statements.Length)
        {
            var statement = root.Statements[index];
            switch (statement)
            {
                case BoundExpressionStatement expressionStatement:
                    EvaluateExpressionStatement(expressionStatement);
                    index++;
                    break;
                case BoundVariableStatement variableStatement:
                    EvaluateVariableStatement(variableStatement);
                    index++;
                    break;
                case BoundLabelStatement:
                    index++;
                    break;
                case BoundGotoStatement gotoStatement:
                    index = labelToIndex[gotoStatement.Label];
                    break;
                case BoundConditionalGotoStatement conditionalGotoStatement:
                    var conditionValue = EvaluateExpression(conditionalGotoStatement.ConditionExpression, typeof(bool));
                    if (conditionValue is true)
                        index = labelToIndex[conditionalGotoStatement.Label];
                    else
                        index++;
                    break;
                case BoundReturnStatement returnStatement:
                    return returnStatement.Expression != null ? EvaluateExpression(returnStatement.Expression) : null;
                default:
                    throw new Exception($"Unexpected bound statement kind: <{statement.Kind}>.");
            }
        }

        return null;
    }

    /// <summary>
    /// Evaluates an expression statement (evaluates the contained expression and discards the result).
    /// </summary>
    /// <param name="statement">Expression statement to evaluate.</param>
    private void EvaluateExpressionStatement(BoundExpressionStatement statement) =>
        EvaluateExpression(statement.Expression);

    /// <summary>
    /// Evaluates a variable declaration statement and stores the resulting value into the appropriate scope.
    /// </summary>
    /// <param name="statement">Variable statement containing the declared variable and initializer expression.</param>
    private void EvaluateVariableStatement(BoundVariableStatement statement)
    {
        var expression = statement.SourceExpression;
        var value = EvaluateExpression(expression, GetType(statement.Variable.Type));

        switch (statement.Variable.Kind)
        {
            case SymbolKind.GlobalVariable:
                _data.SetGlobalVariable(statement.Variable.Name, value);
                break;
            default:
                _data.SetLocalVariable(statement.Variable.Name, value);
                break;
        }
    }

    /// <summary>
    /// Dispatches evaluation by bound expression kind.
    /// </summary>
    /// <param name="expression">Bound expression to evaluate.</param>
    /// <returns>Evaluated value.</returns>
    private object? EvaluateExpression(BoundExpression expression) => expression switch
    {
        BoundLiteralExpression literalExpression => EvaluateLiteralExpression(literalExpression),
        BoundVariableExpression variableExpression => EvaluateVariableExpression(variableExpression),
        BoundAssignmentExpression assignmentExpression => EvaluateAssignmentExpression(assignmentExpression),
        BoundUnaryExpression unaryExpression => EvaluateUnaryExpression(unaryExpression),
        BoundBinaryExpression binaryExpression => EvaluateBinaryExpression(binaryExpression),
        BoundArrayExpression arrayExpression => EvaluateArrayExpression(arrayExpression),
        BoundCallExpression callExpression => EvaluateCallExpression(callExpression),
        BoundNewObjectExpression newObjectExpression => EvaluateNewObjectExpression(newObjectExpression),
        BoundAccessExpression accessExpression => EvaluateAccessExpression(accessExpression),
        BoundConversionExpression conversionExpression => EvaluateConversionExpression(conversionExpression),
        _ => throw new Exception($"Unexpected bound expression kind: <{expression.Kind}>."),
    };

    /// <summary>
    /// Evaluates an expression and validates that the runtime value matches the expected type.
    /// Expected type may be a CLR <see cref="System.Type"/>, a <see cref="TypeSymbol"/> or a <see cref="ClassSymbol"/>.
    /// </summary>
    /// <param name="expression">Expression to evaluate.</param>
    /// <param name="expectedType">Expected runtime/type symbol for the result.</param>
    /// <returns>Evaluated value.</returns>
    /// <exception cref="Exception">Thrown when the evaluated value does not match the expected type.</exception>
    private object? EvaluateExpression(BoundExpression expression, object expectedType)
    {
        var value = EvaluateExpression(expression)
            ?? throw new Exception("Expression evaluated to null when a value was expected.");

        // ExpectedType can be:
        // - System.Type for builtins (int, double, bool, string, object)
        // - TypeSymbol / ClassSymbol for user-defined types (we compare against ArrayData.Type or Evaluator._data._class.Type)
        if (value is Evaluator evaluator)
        {
            if (evaluator._data._class?.Type != expectedType)
                throw new Exception($"The evaluated value is not of the expected type <{expectedType}>.");
        }
        else if (value is ArrayData arrayData)
        {
            if (arrayData.Type != expectedType)
                throw new Exception($"The evaluated value is not of the expected type <{expectedType}>.");
        }
        else if (expectedType as Type != typeof(object) && value.GetType() != expectedType as Type)
        {
            throw new Exception($"The evaluated value is not of the expected type <{expectedType}>.");
        }

        return value;
    }

    /// <summary>
    /// Evaluates a literal expression and returns its constant value.
    /// </summary>
    /// <param name="expression">Literal expression to evaluate.</param>
    /// <returns>Literal value.</returns>
    private static object? EvaluateLiteralExpression(BoundLiteralExpression expression) => expression.Value;

    /// <summary>
    /// Evaluates a variable expression by fetching the variable value from the appropriate evaluation scope,
    /// optionally indexing into array values.
    /// </summary>
    /// <param name="expression">Variable expression bound to a variable symbol and optional index expressions.</param>
    /// <returns>Resolved variable value.</returns>
    private object? EvaluateVariableExpression(BoundVariableExpression expression)
    {
        GetVariableAndIndices(expression, out var variable, out var indices);

        return variable.Kind switch
        {
            SymbolKind.PropertyVariable => _data.GetPropertyVariable(variable.Name, indices),
            SymbolKind.GlobalVariable => _data.GetGlobalVariable(variable.Name, indices),
            _ => _data.GetLocalVariable(variable.Name, indices)
        };
    }

    /// <summary>
    /// Evaluates an assignment expression, storing the evaluated source value into the target variable.
    /// </summary>
    /// <param name="expression">Assignment expression.</param>
    /// <returns>The value that was assigned.</returns>
    private object? EvaluateAssignmentExpression(BoundAssignmentExpression expression)
    {
        GetVariableAndIndices(expression.VariableExpression, out var variable, out var indices);

        var value = EvaluateExpression(expression.SourceExpression, GetType(variable.Type));
        switch (variable.Kind)
        {
            case SymbolKind.PropertyVariable:
                _data.AssignPropertyVariable(variable.Name, indices, value);
                break;
            case SymbolKind.GlobalVariable:
                _data.AssignGlobalVariable(variable.Name, indices, value);
                break;
            default:
                _data.AssignLocalVariable(variable.Name, indices, value);
                break;
        }

        return value;
    }

    /// <summary>
    /// Evaluates a unary expression.
    /// </summary>
    /// <param name="expression">Unary expression to evaluate.</param>
    /// <returns>Result of unary operation.</returns>
    private object? EvaluateUnaryExpression(BoundUnaryExpression expression)
    {
        var operand = EvaluateExpression(expression.Operand);

        return operand switch
        {
            int integer => expression.Operator.OperatorKind switch
            {
                BoundUnaryOperatorKind.BitwiseNegation => ~integer,
                _ => EvaluateNumber(expression, integer)
            },
            double number => expression.Operator.OperatorKind switch
            {
                _ => EvaluateNumber(expression, number, roundValue: true)
            },
            bool boolean => expression.Operator.OperatorKind switch
            {
                BoundUnaryOperatorKind.LogicalNegation => !boolean,
                _ => throw new Exception($"Unexpected unary operator: '{expression.Operator.SyntaxKind}'.")
            },
            _ => throw new Exception($"Unexpected unary operand type: {operand?.GetType().Name}."),
        };

        static object EvaluateNumber(BoundUnaryExpression expression, dynamic number, bool roundValue = false)
        {
            var value = expression.Operator.OperatorKind switch
            {
                BoundUnaryOperatorKind.Identity => number,
                BoundUnaryOperatorKind.Negation => -number,
                _ => throw new Exception($"Unexpected unary operator: '{expression.Operator.SyntaxKind}'.")
            };

            return roundValue && value is double doubleValue ? Math.Round(doubleValue, 2) : value;
        }
    }

    /// <summary>
    /// Evaluates a binary expression and performs type-appropriate operations (numeric, boolean, string).
    /// </summary>
    /// <param name="expression">Binary expression to evaluate.</param>
    /// <returns>Result of binary operation.</returns>
    private object? EvaluateBinaryExpression(BoundBinaryExpression expression)
    {
        var leftOperand = EvaluateExpression(expression.LeftOperand);
        var rightOperand = EvaluateExpression(expression.RightOperand);

        if (leftOperand is int leftInteger && rightOperand is int rightInteger)
        {
            return expression.Operator.OperatorKind switch
            {
                BoundBinaryOperatorKind.BitwiseAnd => leftInteger & rightInteger,
                BoundBinaryOperatorKind.BitwiseOr => leftInteger | rightInteger,
                _ => EvaluateNumber(expression, leftInteger, rightInteger)
            };
        }
        else if (leftOperand is int or double && rightOperand is int or double)
        {
            dynamic leftNumber = leftOperand is int leftInt ? leftInt : (double)leftOperand;
            dynamic rightNumber = rightOperand is int rightInt ? rightInt : (double)rightOperand;
            return EvaluateNumber(expression, leftNumber, rightNumber, roundValue: true);
        }
        else if (leftOperand is bool leftBoolean && rightOperand is bool rightBoolean)
        {
            return expression.Operator.OperatorKind switch
            {
                BoundBinaryOperatorKind.LogicalAnd => leftBoolean && rightBoolean,
                BoundBinaryOperatorKind.LogicalOr => leftBoolean || rightBoolean,
                BoundBinaryOperatorKind.Equality => leftBoolean == rightBoolean,
                BoundBinaryOperatorKind.InEquality => leftBoolean != rightBoolean,
                BoundBinaryOperatorKind.BitwiseAnd => leftBoolean & rightBoolean,
                BoundBinaryOperatorKind.BitwiseOr => leftBoolean | rightBoolean,
                BoundBinaryOperatorKind.BitwiseXor => leftBoolean ^ rightBoolean,
                _ => throw new Exception($"Unexpected binary operator: '{expression.Operator.SyntaxKind}'.")
            };
        }
        else if (leftOperand is string leftString && rightOperand is string rightString)
        {
            return expression.Operator.OperatorKind switch
            {
                BoundBinaryOperatorKind.Addition => leftString + rightString,
                BoundBinaryOperatorKind.Equality => leftString == rightString,
                BoundBinaryOperatorKind.InEquality => leftString != rightString,
                _ => throw new Exception($"Unexpected binary operator: '{expression.Operator.SyntaxKind}'.")
            };
        }

        throw new Exception($"Unexpected binary operands: {leftOperand?.GetType().Name} and {rightOperand?.GetType().Name}.");

        static object EvaluateNumber(BoundBinaryExpression expression, dynamic leftNumber, dynamic rightNumber,
          bool roundValue = false)
        {
            var value = expression.Operator.OperatorKind switch
            {
                BoundBinaryOperatorKind.Addition => leftNumber + rightNumber,
                BoundBinaryOperatorKind.Subtraction => leftNumber - rightNumber,
                BoundBinaryOperatorKind.Multiplication => leftNumber * rightNumber,
                BoundBinaryOperatorKind.Division => leftNumber / rightNumber,
                BoundBinaryOperatorKind.Equality => leftNumber == rightNumber,
                BoundBinaryOperatorKind.InEquality => leftNumber != rightNumber,
                BoundBinaryOperatorKind.LessThan => leftNumber < rightNumber,
                BoundBinaryOperatorKind.LessThanOrEqualTo => leftNumber <= rightNumber,
                BoundBinaryOperatorKind.GreaterThan => leftNumber > rightNumber,
                BoundBinaryOperatorKind.GreaterThanOrEqualTo => leftNumber >= rightNumber,
                BoundBinaryOperatorKind.Exponential => Math.Pow(leftNumber, rightNumber),
                _ => throw new Exception($"Unexpected binary operator: '{expression.Operator.SyntaxKind}'.")
            };

            return roundValue && value is double doubleValue ? Math.Round(doubleValue, 2) : value;
        }
    }

    /// <summary>
    /// Evaluates an array expression and returns an <see cref="ArrayData"/> containing the evaluated elements.
    /// </summary>
    /// <param name="expression">Array expression to evaluate.</param>
    /// <returns>Runtime array data for the evaluated elements.</returns>
    private ArrayData EvaluateArrayExpression(BoundArrayExpression expression)
    {
        var elements = expression.ElementExpressions.Select(EvaluateExpression).ToArray();
        return new ArrayData(expression.Type, elements);
    }

    /// <summary>
    /// Evaluates a function call expression, prepares the callee environment and returns the call result.
    /// </summary>
    /// <param name="expression">Call expression with target function and argument expressions.</param>
    /// <returns>Result returned by the called function or null for void/built-in calls.</returns>
    internal object? EvaluateCallExpression(BoundCallExpression expression)
    {
        FunctionSymbol function = expression.Function;

        var argumentEvaluator = _base ?? this;

        // Only the first call from the base will have arguments that need to be evaluated in the base.
        _base = null;

        var arguments = ImmutableArray.CreateBuilder<(ParameterVariableSymbol Parameter, object? Value)>();
        for (int i = 0; i < function.Parameters.Length; i++)
        {
            var parameter = function.Parameters[i];
            var argumentExpression = expression.ArgumentExpressions[i];

            var argumentValue = argumentEvaluator.EvaluateExpression(argumentExpression, GetType(parameter.Type));
            arguments.Add((parameter, argumentValue));
        }

        if (function is IBuiltInFunction builtInFunction)
        {
            builtInFunction.Invoke([.. arguments.Select(static x => x.Value)]);
            return null;
        }

        var bodyStatement = _data.GetFunctionBody(function.Name, out var evaluator);
        evaluator ??= this;

        var locals = arguments.ToDictionary(a => a.Parameter.Name, a => a.Value);
        evaluator._data.PushToLocalStack(new Dictionary<string, object?>(locals));

        var result = evaluator.EvaluateStatement(bodyStatement);

        var indices = GetIndices(expression.IndexExpressions);
        if (indices.Length > 0)
        {
            var arrayData = result as ArrayData
                ?? throw new Exception($"The function '{function.Name}' does not return an array.");

            result = arrayData.GetValue([.. indices]);
        }

        evaluator._data.PopFromLocalStack();

        return result;
    }

    /// <summary>
    /// Evaluates a 'new' object expression by creating a class evaluator, initializing its globals and evaluating its body.
    /// </summary>
    /// <param name="expression">New object expression describing the class and constructor arguments.</param>
    /// <returns>Evaluator instance representing the created object.</returns>
    private Evaluator EvaluateNewObjectExpression(BoundNewObjectExpression expression)
    {
        ClassSymbol @class = expression.Class;

        var argumentEvaluator = _base ?? this;

        // Only the first call from the base will have arguments that needs to be evaluated in the base.
        // The base needs to be set to null to ensure any subsequent call uses the current evaluator for the arguments.
        _base = null;

        var globals = new Dictionary<string, object?>();
        for (int i = 0; i < expression.ArgumentExpressions.Length; i++)
        {
            var parameter = @class.Parameters[i];
            var value = argumentEvaluator.EvaluateExpression(expression.ArgumentExpressions[i], GetType(parameter.Type));

            globals.Add(parameter.Name, value);
        }

        var classProgram = _data.GetClassBody(@class.Name, out var evaluator);
        var parent = evaluator ?? this;
        var classEvaluator = new Evaluator(parent, _data.FileManager, classProgram, @class);

        foreach (var variablePair in globals)
            classEvaluator._data.SetGlobalVariable(variablePair.Key, variablePair.Value);

        classEvaluator.Evaluate();
        return classEvaluator;
    }

    /// <summary>
    /// Evaluates an access expression that traverses instance/member chains and returns the final member evaluation.
    /// </summary>
    /// <param name="expression">Access expression composed of a sequence of access expressions and a member expression.</param>
    /// <returns>Evaluated result of the final member expression.</returns>
    private object? EvaluateAccessExpression(BoundAccessExpression expression)
    {
        var evaluator = this;
        foreach (var accessExpression in expression.AccessExpressions)
        {
            evaluator._base = this;
            var value = evaluator.EvaluateExpression(accessExpression);
            if (value is not Evaluator instanceEvaluator)
                throw new Exception("Access expression did not evaluate to a class instance.");

            evaluator._base = null;
            evaluator = instanceEvaluator;
        }

        if (evaluator != this && (expression.MemberExpression is BoundCallExpression or BoundNewObjectExpression))
            evaluator._base = this;

        return evaluator.EvaluateExpression(expression.MemberExpression);
    }

    /// <summary>
    /// Evaluates a conversion expression and converts the evaluated value to the requested built-in type.
    /// </summary>
    /// <param name="expression">Conversion expression.</param>
    /// <returns>Converted value.</returns>
    private object? EvaluateConversionExpression(BoundConversionExpression expression)
    {
        var value = EvaluateExpression(expression.Expression);

        return expression.Type switch
        {
            var type when type == BuiltInTypes.Any => value,
            var type when type == BuiltInTypes.Bool => Convert.ToBoolean(value),
            var type when type == BuiltInTypes.Int => Convert.ToInt32(value),
            var type when type == BuiltInTypes.Double => Convert.ToDouble(value),
            var type when type == BuiltInTypes.String => value?.ToString(),
            _ => throw new Exception($"Unexpected type: '{expression.Type}'.")
        };
    }

#pragma warning disable CA1859 // Use concrete types when possible for improved performance
    /// <summary>
    /// Maps a language type symbol to a CLR/runtime type used for runtime validation.
    /// Returns <see cref="System.Type"/> for builtin types or the original <see cref="TypeSymbol"/> for user types.
    /// </summary>
    /// <param name="typeSymbol">Type symbol to map.</param>
    /// <returns>CLR <see cref="System.Type"/> for builtins or the original <see cref="TypeSymbol"/> for user types.</returns>
    private static object GetType(TypeSymbol typeSymbol) =>
        typeSymbol == BuiltInTypes.Any ? typeof(object)
        : typeSymbol == BuiltInTypes.Bool ? typeof(bool)
        : typeSymbol == BuiltInTypes.Int ? typeof(int)
        : typeSymbol == BuiltInTypes.Double ? typeof(double)
        : typeSymbol == BuiltInTypes.String ? typeof(string)
        : typeSymbol;
#pragma warning restore CA1859 // Use concrete types when possible for improved performance

    /// <summary>
    /// Extracts the variable symbol and evaluated index vector from a bound variable expression.
    /// </summary>
    /// <param name="expression">Variable expression to inspect.</param>
    /// <param name="variable">Out parameter that receives the variable symbol.</param>
    /// <param name="indices">Out parameter that receives the evaluated index array.</param>
    private void GetVariableAndIndices(BoundVariableExpression expression, out VariableSymbol variable,
        out ImmutableArray<int> indices)
    {
        variable = expression.Variable;
        indices = GetIndices(expression.IndexExpressions);
    }

    /// <summary>
    /// Evaluates index expressions into an immutable array of integers suitable for array accesses.
    /// </summary>
    /// <param name="indexExpressions">Index expression nodes to evaluate.</param>
    /// <returns>Immutable array of evaluated indices.</returns>
    /// <exception cref="Exception">Thrown when an index does not evaluate to an integer.</exception>
    private ImmutableArray<int> GetIndices(ImmutableArray<BoundExpression> indexExpressions)
    {
        var indexBuilder = ImmutableArray.CreateBuilder<int>();
        foreach (var indexExpression in indexExpressions)
        {
            var value = EvaluateExpression(indexExpression, typeof(int));
            if (value is not int index)
                throw new Exception($"The evaluated index is not of type <{BuiltInTypes.Int}>.");

            indexBuilder.Add(index);
        }

        return indexBuilder.ToImmutableArray();
    }
}