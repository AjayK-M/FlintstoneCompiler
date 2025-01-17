using System.Text;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class Lexer(SyntaxTree tree)
{
    private readonly SyntaxTree _tree = tree;
    private readonly SourceText _text = tree.Text;
    private int _start;
    private int _position;
    private SyntaxKind _kind;
    private object? _value;

    private char Current => Peek(0);
    private char Lookahead => Peek(1);
    public DiagnosticBag Diagnostics { get; } = new();

    private char Peek(int offset)
    {
        int index = _position + offset;
        return index >= _text.Length ? '\0' : _text[index];
    }

    private int Next(int offset = 1)
    {
        int current = _position;
        _position += offset;

        return current;
    }

    public SyntaxToken Lex()
    {
        _start = _position;
        _kind = SyntaxKind.BadToken;
        _value = null;

        switch (Current)
        {
            case '\0':
                _kind = SyntaxKind.EndOfFileToken;
                Next();
                break;
            case ';':
                _kind = SyntaxKind.EndOfLineToken;
                Next();
                break;
            case '+':
                _kind = SyntaxKind.PlusToken;
                Next();
                break;
            case '-':
                _kind = SyntaxKind.MinusToken;
                Next();
                break;
            case '*':
                _kind = SyntaxKind.StarToken;
                Next();
                break;
            case '/':
                _kind = SyntaxKind.ForwardSlashToken;
                Next();
                break;
            case '%':
                _kind = SyntaxKind.PercentageToken;
                Next();
                break;
            case '(':
                _kind = SyntaxKind.OpenParenthesisToken;
                Next();
                break;
            case ')':
                _kind = SyntaxKind.CloseParenthesisToken;
                Next();
                break;
            case '{':
                _kind = SyntaxKind.OpenBraceToken;
                Next();
                break;
            case '}':
                _kind = SyntaxKind.CloseBraceToken;
                Next();
                break;
            case '[':
                _kind = SyntaxKind.OpenSquareBracketToken;
                Next();
                break;
            case ']':
                _kind = SyntaxKind.CloseSquareBracketToken;
                Next();
                break;
            case ':':
                _kind = SyntaxKind.ColonToken;
                Next();
                break;
            case ',':
                _kind = SyntaxKind.CommaToken;
                Next();
                break;
            case '~':
                _kind = SyntaxKind.TildeToken;
                Next();
                break;
            case '^':
                _kind = SyntaxKind.CaretToken;
                Next();
                break;
            case '&':
                if (Lookahead == '&')
                {
                    _kind = SyntaxKind.AmpersandAmpersandToken;
                    Next(2);
                }
                else
                {
                    _kind = SyntaxKind.AmpersandToken;
                    Next();
                }
                break;
            case '|':
                if (Lookahead == '|')
                {
                    _kind = SyntaxKind.PipePipeToken;
                    Next(2);
                }
                else
                {
                    _kind = SyntaxKind.PipeToken;
                    Next();
                }
                break;
            case '=':
                if (Lookahead == '=')
                {
                    _kind = SyntaxKind.EqualsEqualsToken;
                    Next(2);
                }
                else
                {
                    _kind = SyntaxKind.EqualsToken;
                    Next();
                }
                break;
            case '!':
                if (Lookahead == '=')
                {
                    _kind = SyntaxKind.BangEqualsToken;
                    Next(2);
                }
                else
                {
                    _kind = SyntaxKind.BangToken;
                    Next();
                }
                break;
            case '<':
                if (Lookahead == '=')
                {
                    _kind = SyntaxKind.LessThanOrEqualToToken;
                    Next(2);
                }
                else
                {
                    _kind = SyntaxKind.LessThanToken;
                    Next();
                }
                break;
            case '>':
                if (Lookahead == '=')
                {
                    _kind = SyntaxKind.GreaterThanOrEqualToToken;
                    Next(2);
                }
                else
                {
                    _kind = SyntaxKind.GreaterThanToken;
                    Next();
                }
                break;
            case '.':
                _kind = SyntaxKind.PeriodToken;
                Next();
                break;
            case '"':
                ReadString();
                break;
            default:
                if (char.IsWhiteSpace(Current))
                {
                    ReadWhitespace();
                }
                else if (char.IsDigit(Current))
                {
                    ReadNumber();
                }
                else if (char.IsLetter(Current))
                {
                    ReadIdentifierOrKeyword();
                }
                else
                {
                    var location = new TextLocation(_tree, _position, 1);
                    Diagnostics.ReportBadCharacter(location, Current);
                    Next();
                }
                break;
        }

        var text = SyntaxFacts.GetText(_kind);
        if (_kind is SyntaxKind.EndOfLineToken or SyntaxKind.EndOfFileToken)
        {
            text ??= "";
        }
        else
        {
            text ??= (_text.ToString(_start, _position - _start));
        }

        return new SyntaxToken(_tree, _kind, _start, text, _value);
    }

    private void ReadWhitespace()
    {
        while (char.IsWhiteSpace(Current))
        {
            Next();
        }

        _kind = SyntaxKind.WhitespaceToken;
    }

    private void ReadNumber()
    {
        var isDouble = false;

        LoopDigits();
        if (Current.Equals('.'))
        {
            Next();
            LoopDigits();

            isDouble = true;
        }

        var length = _position - _start;
        var text = _text.ToString(_start, length);

        TextLocation location = new(_tree, _start, length);
        if (!isDouble)
        {
            if (!int.TryParse(text, out var value))
            {
                Diagnostics.ReportInvalidValue(location, text, BuiltInTypes.Int.Name);
            }
            else
            {
                _kind = SyntaxKind.IntegerToken;
                _value = value;
            }
        }
        else
        {
            if (text.Last() == '.' || !double.TryParse(text, out var value))
            {
                Diagnostics.ReportInvalidValue(location, text, BuiltInTypes.Double.Name);
            }
            else
            {
                _kind = SyntaxKind.DoubleToken;
                _value = value;
            }
        }

        void LoopDigits()
        {
            while (char.IsDigit(Current))
            {
                Next();
            }
        }
    }

    private void ReadIdentifierOrKeyword()
    {
        while (char.IsLetterOrDigit(Current) || Current.Equals('_'))
        {
            Next();
        }

        var length = _position - _start;
        var text = _text.ToString(_start, length);

        _kind = SyntaxFacts.GetKeywordKind(text);
        _value = text;
    }

    private void ReadString()
    {
        Next();
        var stringBuilder = new StringBuilder();

        var done = false;
        while (!done)
        {
            switch (Current)
            {
                case '\0':
                case '\r':
                case '\n':
                    Diagnostics.ReportUnterminatedString(new TextLocation(_tree, _start, 1));
                    done = true;

                    break;
                case '"':
                    Next();
                    done = true;

                    break;
                default:
                    stringBuilder.Append(Current);
                    Next();

                    break;
            }
        }

        _kind = SyntaxKind.StringToken;
        _value = stringBuilder.ToString();
    }
}