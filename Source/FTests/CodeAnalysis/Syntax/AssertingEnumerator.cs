using FInterpreter.CodeAnalysis.Syntax;
using Xunit;

namespace FTests.CodeAnalysis.Syntax;

internal sealed class AssertingEnumerator(SyntaxNode node) 
: IDisposable
{
    private bool _hasErrors;
    private readonly IEnumerator<SyntaxNode> _enumerator = Flatten(node).GetEnumerator();

    private bool MarkFailed()
    {
        _hasErrors = true;
        return false;
    }

    public void Dispose()
    {
        if (!_hasErrors)
        {
            Assert.False(_enumerator.MoveNext());
        }

        _enumerator.Dispose();
    }

    private static IEnumerable<SyntaxNode> Flatten(SyntaxNode node)
    {
        var stack = new Stack<SyntaxNode>();
        stack.Push(node);

        while (stack.Count > 0)
        {
            var currentNode = stack.Pop();
            yield return currentNode;

            foreach (var childNode in currentNode.GetChildren().Reverse())
            {
                stack.Push(childNode);
            }
        }
    }

    public void AssertNode(SyntaxKind kind)
    {
        try
        {
            Assert.True(_enumerator.MoveNext());
            Assert.Equal(kind, _enumerator.Current.Kind);
            Assert.IsNotType<SyntaxToken>(_enumerator.Current);
        }
        catch when (MarkFailed())
        {
            throw;
        }
    }

    public void AssertToken(SyntaxKind kind, string? text)
    {
        try
        {
            Assert.True(_enumerator.MoveNext());
            Assert.Equal(kind, _enumerator.Current.Kind);

            var token = Assert.IsType<SyntaxToken>(_enumerator.Current);
            Assert.Equal(text, token.Text);
        }
        catch when (MarkFailed())
        {
            throw;
        }
    }
}