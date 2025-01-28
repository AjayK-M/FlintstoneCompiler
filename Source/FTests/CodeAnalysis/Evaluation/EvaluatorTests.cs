using FInterpreter.CodeAnalysis;
using FInterpreter.CodeAnalysis.Evaluating;
using FInterpreter.CodeAnalysis.Syntax;
using Xunit;

namespace FTests.CodeAnalysis.Evaluation;

public class EvaluatorTests
{
    internal record struct Result(string Text, object Expected, object Actual)
    {
        public static implicit operator (string, object, object)(Result value)
        {
            return (value.Text, value.Expected, value.Actual);
        }

        public static implicit operator Result((string, object, object) value)
        {
            return new Result(value.Item1, value.Item2, value.Item3);
        }
    }

    private static readonly string testPath = @"..\..\..\CodeAnalysis\Evaluation\Code\";

    [Theory]
    [MemberData(nameof(GetFiles))]
    internal static void AssertValue(string name)
    {
        var files = Directory.GetFiles(testPath, "*", SearchOption.AllDirectories);
        var file = files.First(x => x.Contains(name));
        file = Path.GetFullPath(file);

        var results = RunTests(file);

        foreach (var result in results)
        {
            var text = result.Text.ToString();
            var expected = result.Expected;
            var actual = result.Actual;

            Assert.True(expected.Equals(actual), $"Failed: {text}, Expected: {expected}, Actual: {actual}");
        }
    }

    public static IEnumerable<object[]> GetFiles()
    {
        var files = Directory.GetFiles(testPath, "*", SearchOption.AllDirectories);
        foreach (var file in files)
        {
            yield return new object[] { Path.GetFileName(file) };
        }
    }

    private static IEnumerable<Result> RunTests(string file)
    {
        var tree = SyntaxTree.Load(file, isScript: false);
        var interpreter = new Interpreter(tree);
        var result = interpreter.Interpret(isTest: true);

        if (result.Diagnostics.Any() || result.TriggerFunction("Run", []) is not ArrayData resultArrayData)
        {
            string errorText = $"{result.Diagnostics.First().Location}: {result.Diagnostics.First().Message}";
            yield return (errorText, true, false);

            yield break;
        }

        foreach (var testData in resultArrayData.GetValues())
        {
            if (testData == null || testData is not ArrayData testArrayData)
            {
                throw new Exception("Test data is not an array.");
            }

            var arrayElements = testArrayData.GetValues();
            var text = (string)(arrayElements[0] ?? throw new Exception("Array element missing."));
            var expected = arrayElements[1] ?? throw new Exception("Array element missing.");
            var actual = arrayElements[2] ?? throw new Exception("Array element missing.");

            yield return (text, expected, actual);
        }
    }
}