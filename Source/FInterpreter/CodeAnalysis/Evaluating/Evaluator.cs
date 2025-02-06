using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Evaluating;

internal sealed class Evaluator
{
    private Evaluator? _base = null;
    private readonly EvaluationData _data;

    private Evaluator(
        Evaluator? parent, FileManager fileManager, BoundRootComponent root, ClassSymbol? @class)
    {
        _data = new EvaluationData(parent?._data, fileManager, root, @class);
    }

    private Evaluator(Evaluator previous)
    {
        _data = new EvaluationData(previous._data);
    }

    public static Evaluator Create(FileManager fileManager, string path)
    {
        var parent = fileManager.IsScript && path == fileManager.RootPath 
            ? fileManager.GetParentEvaluator() : null;
        var program = fileManager.GetProgram(path);
        return new Evaluator(parent, fileManager, program.Root, @class: null);
    }

    public void Evaluate()
    {
        LinkImports();
        InitializeProperties();

        // The return value from this evaluate statement call will always be null 
        // as the root statement is a block statement without any expected return value.
        _ = EvaluateStatement(_data.Root.Statement);
    }

    private void LinkImports()
    {
        var importComponents = _data.Root.ImportComponents;
        if (importComponents.Count == 0)
        {
            return;
        }

        foreach (var importComponent in importComponents)
        {
            var import = importComponent.Value.Import;
            var path = import.Path;
            var evaluator = new Evaluator(_data.FileManager.GetEvaluator(path));
            evaluator.Evaluate();

            _data.SetGlobalVariable(import.Name, evaluator);
        }
    }

    private void InitializeProperties()
    {
        foreach (var propertyComponent in _data.Root.PropertyComponents.Values)
        {
            var property = propertyComponent.Property;
            var value = EvaluateExpression(propertyComponent.SourceExpression);
            _data.SetPropertyVariable(property.Name, value);
        }
    }

    private object? EvaluateStatement(BoundBlockStatement root)
    {
        var labelToIndex = new Dictionary<BoundLabel, int>();

        for (var i = 0; i < root.Statements.Length; i++)
        {
            var statement = root.Statements[i];
            if (statement is BoundLabelStatement labelStatement)
            {
                labelToIndex.Add(labelStatement.Label, i);
            }
        }

        var statements = root.Statements;

        var index = 0;
        while (index < statements.Length)
        {
            var statement = statements[index];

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
                    var label = gotoStatement.Label;
                    index = labelToIndex[label];
                    break;
                case BoundConditionalGotoStatement conditionalGotoStatement:
                    var conditionExpression = conditionalGotoStatement.ConditionExpression;
                    var conditionValue = EvaluateExpression(conditionExpression, typeof(bool));
                    if (conditionValue == true)
                    {
                        label = conditionalGotoStatement.Label;
                        index = labelToIndex[label];
                    }
                    else
                    {
                        index++;
                    }

                    break;
                case BoundReturnStatement returnStatement:
                    return returnStatement?.Expression != null ? EvaluateExpression(returnStatement.Expression) : null;
                default:
                    throw new Exception($"Unexpected bound statement kind: <{statement.Kind}>.");
            }
        }

        return null;
    }

    private void EvaluateExpressionStatement(BoundExpressionStatement statement)
    {
        var expression = statement.Expression;
        EvaluateExpression(expression);
    }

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

    private object? EvaluateExpression(BoundExpression expression)
    {
        return expression switch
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
    }

    private dynamic EvaluateExpression(BoundExpression expression, dynamic expectedType)
    {
        var value = EvaluateExpression(expression);
        if (value == null)
        {
            throw new Exception("Could not a valid value from the expression.");
        }
        else if (value is Evaluator evaluator)
        {
            if (evaluator._data._class?.Type != expectedType)
            {
                throw new Exception($"The evaluated value is not of the expected type <{expectedType}>.");
            }
        }
        else if (value is ArrayData arrayData)
        {
            if (arrayData.Type != expectedType)
            {
                throw new Exception($"The evaluated value is not of the expected type <{expectedType}>.");
            }
        }
        else if (expectedType != typeof(object) && value.GetType() != expectedType)
        {
            throw new Exception($"The evaluated value is not of the expected type <{expectedType}>.");
        }

        return value;
    }

    private static object? EvaluateLiteralExpression(BoundLiteralExpression expression)
    {
        return expression.Value;
    }

    private object? EvaluateVariableExpression(BoundVariableExpression expression)
    {
        GetVariableAndIndices(expression, out VariableSymbol variable, out ImmutableArray<int> indices);

        return variable.Kind is SymbolKind.PropertyVariable
            ? _data.GetPropertyVariable(variable.Name, indices)
            : variable.Kind is SymbolKind.GlobalVariable
            ? _data.GetGlobalVariable(variable.Name, indices)
            : _data.GetLocalVariable(variable.Name, indices);
    }

    private object? EvaluateAssignmentExpression(BoundAssignmentExpression expression)
    {
        var variableExpression = expression.VariableExpression;
        GetVariableAndIndices(variableExpression, out VariableSymbol variable, out ImmutableArray<int> indices);

        var value = EvaluateExpression(expression.SourceExpression, GetType(variableExpression.Type));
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

    private object? EvaluateUnaryExpression(BoundUnaryExpression expression)
    {
        var operand = EvaluateExpression(expression.Operand);

        if (operand is int integer)
        {
            return expression.Operator.OperatorKind switch
            {
                BoundUnaryOperatorKind.BitwiseNegation => ~integer,
                _ => EvaluateNumber(expression, integer)
            };
        }
        if (operand is double number)
        {
            return expression.Operator.OperatorKind switch
            {
                _ => EvaluateNumber(expression, number, roundValue: true)
            };
        }
        else if (operand is bool boolean)
        {
            return expression.Operator.OperatorKind switch
            {
                BoundUnaryOperatorKind.LogicalNegation => !boolean,
                _ => throw new Exception($"Unexpected unary operator: '{expression.Operator.SyntaxKind}'.")
            };
        }

        throw new Exception($"Unexpected unary operator: '{expression.Operator.SyntaxKind}'.");

        static object EvaluateNumber(BoundUnaryExpression expression, dynamic number, bool roundValue = false)
        {
            var value = expression.Operator.OperatorKind switch
            {

                BoundUnaryOperatorKind.Identity => number,
                BoundUnaryOperatorKind.Negation => -number,
                _ => throw new Exception($"Unexpected unary operator: '{expression.Operator.SyntaxKind}'.")
            };

            return roundValue && value is double returnNumber ? Math.Round(returnNumber, 2) : value;
        }
    }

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

        throw new Exception($"Unexpected binary operator: '{expression.Operator.SyntaxKind}'.");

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

            return roundValue && value is double returnNumber ? Math.Round(returnNumber, 2) : value;
        }
    }

    private ArrayData EvaluateArrayExpression(BoundArrayExpression expression)
    {
        var elements = new List<object?>();
        foreach (var elementExpression in expression.ElementExpressions)
        {
            var elementValue = EvaluateExpression(elementExpression);
            elements.Add(elementValue);
        }

        return new ArrayData(expression.Type, [.. elements]);
    }

    internal object? EvaluateCallExpression(BoundCallExpression expression)
    {
        FunctionSymbol function = expression.Function;

        var argumentEvaluator = _base ?? this;

        // Only the first call from the base will have arguments that needs to be evaluated in the base.
        // The base needs to be set to null to ensure any subsequent call uses the current evaluator for the arguments.
        _base = null;

        var arguments = ImmutableArray.CreateBuilder<Tuple<ParameterVariableSymbol, object>>();
        for (int i = 0; i < function.Parameters.Length; i++)
        {
            var parameter = function.Parameters[i];
            var argumentExpression = expression.ArgumentExpressions[i];

            var argumentValue = argumentEvaluator.EvaluateExpression(argumentExpression, GetType(parameter.Type));
            arguments.Add(new(parameter, argumentValue));
        }

        if (function is IBuiltInFunction builtInFunction)
        {
            builtInFunction.Invoke([.. arguments.Select(static x => x.Item2)]);
            return null;
        }
        else
        {
            var bodyStatement = _data.GetFunctionBody(function.Name, out var evaluator);

            evaluator ??= this;

            var argumentPairs = arguments.Select(static x => new KeyValuePair<string, object?>(x.Item1.Name, x.Item2));
            var locals = new Dictionary<string, object?>(argumentPairs);
            evaluator._data.PushToLocalStack(locals);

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

        throw new Exception($"Unexpected function: '{function.Name}'.");
    }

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
        {
            classEvaluator._data.SetGlobalVariable(variablePair.Key, variablePair.Value);
        }

        classEvaluator.Evaluate();
        return classEvaluator;
    }

    private object? EvaluateAccessExpression(BoundAccessExpression expression)
    {
        Evaluator evaluator = this;
        foreach (var accessExpression in expression.AccessExpressions)
        {
            evaluator._base = this;
            var value = evaluator.EvaluateExpression(accessExpression);

            if (value is null or not Evaluator)
            {
                throw new Exception($"Unexpected class instance.");
            }

            evaluator._base = null;
            evaluator = (Evaluator)value;
        }

        if (evaluator == null)
        {
            throw new Exception("Could not get the evaluator for the access expression.");
        }

        if (evaluator != this
            && (expression.MemberExpression is BoundCallExpression
                || expression.MemberExpression is BoundNewObjectExpression))
        {
            evaluator._base = this;
        }

        return evaluator.EvaluateExpression(expression.MemberExpression);
    }

    private object? EvaluateConversionExpression(BoundConversionExpression expression)
    {
        var value = EvaluateExpression(expression.Expression);

        if (expression.Type == BuiltInTypes.Any)
        {
            return value;
        }
        else if (expression.Type == BuiltInTypes.Bool)
        {
            return Convert.ToBoolean(value);
        }
        else if (expression.Type == BuiltInTypes.Int)
        {
            return Convert.ToInt32(value);
        }
        else if (expression.Type == BuiltInTypes.Double)
        {
            return Convert.ToDouble(value);
        }
        else if (expression.Type == BuiltInTypes.String)
        {
            return value?.ToString();
        }

        throw new Exception($"Unexpected type: '{expression.Type}'.");
    }

    private static dynamic GetType(TypeSymbol typeSymbol)
    {
        return typeSymbol == BuiltInTypes.Any
            ? typeof(object)
            : typeSymbol == BuiltInTypes.Bool
            ? typeof(bool)
            : typeSymbol == BuiltInTypes.Int
            ? typeof(int)
            : typeSymbol == BuiltInTypes.Double
            ? typeof(double)
            : typeSymbol == BuiltInTypes.String
            ? typeof(string)
            : typeSymbol;
    }

    private void GetVariableAndIndices(BoundVariableExpression expression, out VariableSymbol variable,
        out ImmutableArray<int> indices)
    {
        variable = expression.Variable;
        indices = GetIndices(expression.IndexExpressions);
    }

    private ImmutableArray<int> GetIndices(ImmutableArray<BoundExpression> indexExpressions)
    {
        ImmutableArray<int> indices;
        var indexBuilder = ImmutableArray.CreateBuilder<int>();
        foreach (var indexExpression in indexExpressions)
        {
            var index = EvaluateExpression(indexExpression, typeof(int)) as int?
                ?? throw new Exception($"The evaluated value is not of the type <{BuiltInTypes.Int}>.");

            indexBuilder.Add(index);
        }

        indices = indexBuilder.ToImmutableArray();
        return indices;
    }
}