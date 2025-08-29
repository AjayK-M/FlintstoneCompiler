using System.Text;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class Lexer(SourceText text)
{
    private readonly SourceText _text = text;
    private int _start;
    private int _position;
    private SyntaxKind _kind;
    private object? _value;

    private char Current => Peek(0);
    private char Lookahead => Peek(1);

    /// <summary>
    /// Gets the diagnostic bag containing lexer errors and warnings.
    /// </summary>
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

    /// <summary>
    /// Lexes the next token from the source text.
    /// </summary>
    /// <returns>
    /// The next <see cref="SyntaxToken"/> found in the source text.
    /// </returns>
    public SyntaxToken Lex()
    {
        _start = _position;
        _kind = SyntaxKind.BadToken;
        _value = null;

        ReadToken();

        var text = SyntaxFacts.GetText(_kind);
        if (_kind is SyntaxKind.EndOfFileToken)
        {
            text ??= "";
        }
        else
        {
            text ??= (_text.ToString(_start, _position - _start));
        }

        return new SyntaxToken(_text, _kind, _start, text, _value);
    }

    private void ReadToken()
    {
        // Single-character tokens
        switch (Current)
        {
            case '\0': _kind = SyntaxKind.EndOfFileToken; Next(); return;
            case ';': _kind = SyntaxKind.EndOfLineToken; Next(); return;
            case '+': _kind = SyntaxKind.PlusToken; Next(); return;
            case '-': _kind = SyntaxKind.MinusToken; Next(); return;
            case '*': _kind = SyntaxKind.StarToken; Next(); return;
            case '/': _kind = SyntaxKind.ForwardSlashToken; Next(); return;
            case '%': _kind = SyntaxKind.PercentageToken; Next(); return;
            case '(': _kind = SyntaxKind.OpenParenthesisToken; Next(); return;
            case ')': _kind = SyntaxKind.CloseParenthesisToken; Next(); return;
            case '{': _kind = SyntaxKind.OpenBraceToken; Next(); return;
            case '}': _kind = SyntaxKind.CloseBraceToken; Next(); return;
            case '[': _kind = SyntaxKind.OpenSquareBracketToken; Next(); return;
            case ']': _kind = SyntaxKind.CloseSquareBracketToken; Next(); return;
            case ':': _kind = SyntaxKind.ColonToken; Next(); return;
            case ',': _kind = SyntaxKind.CommaToken; Next(); return;
            case '~': _kind = SyntaxKind.TildeToken; Next(); return;
            case '^': _kind = SyntaxKind.CaretToken; Next(); return;
        }

        // Two-character tokens
        if (Current == '&' && Lookahead == '&')
        {
            _kind = SyntaxKind.AmpersandAmpersandToken;
            Next(2);
            return;
        }
        if (Current == '|' && Lookahead == '|')
        {
            _kind = SyntaxKind.PipePipeToken;
            Next(2);
            return;
        }
        if (Current == '=' && Lookahead == '=')
        {
            _kind = SyntaxKind.EqualsEqualsToken;
            Next(2);
            return;
        }
        if (Current == '!' && Lookahead == '=')
        {
            _kind = SyntaxKind.BangEqualsToken;
            Next(2);
            return;
        }
        if (Current == '<' && Lookahead == '=')
        {
            _kind = SyntaxKind.LessThanOrEqualToToken;
            Next(2);
            return;
        }
        if (Current == '>' && Lookahead == '=')
        {
            _kind = SyntaxKind.GreaterThanOrEqualToToken;
            Next(2);
            return;
        }

        // Numbers (integer and double)
        if (char.IsDigit(Current) || (Current == '.' && char.IsDigit(Lookahead)))
        {
            ReadNumber();
            return;
        }

        // Single-character tokens that can also be part of two-character tokens or numbers
        switch (Current)
        {
            case '&': _kind = SyntaxKind.AmpersandToken; Next(); return;
            case '|': _kind = SyntaxKind.PipeToken; Next(); return;
            case '=': _kind = SyntaxKind.EqualsToken; Next(); return;
            case '!': _kind = SyntaxKind.BangToken; Next(); return;
            case '<': _kind = SyntaxKind.LessThanToken; Next(); return;
            case '>': _kind = SyntaxKind.GreaterThanToken; Next(); return;
            case '.': _kind = SyntaxKind.PeriodToken; Next(); return;
            case '"': ReadString(); return;
        }

        // Identifiers and keywords
        if (char.IsWhiteSpace(Current))
        {
            ReadWhitespace();
            return;
        }
        if (char.IsLetter(Current))
        {
            ReadIdentifierOrKeyword();
            return;
        }

        // Bad token
        var location = new TextLocation(_text, _position, 1);
        Diagnostics.ReportBadCharacter(location, Current);
        Next();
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

        TextLocation location = new(_text, _start, length);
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
                    Diagnostics.ReportUnterminatedString(new TextLocation(_text, _start, 1));
                    done = true;
                    break;
                case '"':
                    Next();
                    done = true;
                    break;
                case '\\':
                    Next();
                    switch (Current)
                    {
                        case 'n': stringBuilder.Append('\n'); Next(); break;
                        case 'r': stringBuilder.Append('\r'); Next(); break;
                        case 't': stringBuilder.Append('\t'); Next(); break;
                        case '\\': stringBuilder.Append('\\'); Next(); break;
                        case '"': stringBuilder.Append('\"'); Next(); break;
                        case '0': stringBuilder.Append('\0'); Next(); break;
                        default:
                            // Unknown escape, treat as literal
                            stringBuilder.Append('\\');
                            if (Current != '\0') stringBuilder.Append(Current);
                            Next();
                            break;
                    }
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