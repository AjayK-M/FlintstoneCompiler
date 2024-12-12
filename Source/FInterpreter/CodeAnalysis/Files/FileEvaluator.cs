using FInterpreter.CodeAnalysis.Evaluating;

namespace FInterpreter.CodeAnalysis.Files;

internal partial class FileManager
{
    private record struct FileEvaluator(string Path, Evaluator Evaluator)
    {
        public static implicit operator (string, Evaluator)(FileEvaluator value)
        {
            return (value.Path, value.Evaluator);
        }

        public static implicit operator FileEvaluator((string, Evaluator) value)
        {
            return new FileEvaluator(value.Item1, value.Item2);
        }
    }
}