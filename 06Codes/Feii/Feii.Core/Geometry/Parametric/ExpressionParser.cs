namespace Feii.Core.Geometry.Parametric
{
    public static class ExpressionParser
    {
        private enum TokenType
        {
            End, Number, String, Boolean, Identifier,
            Plus, Minus, Star, Slash, Percent, Caret,
            LParen, RParen, Comma, Dot, Hash,
            Eq, Neq, Lt, Gt, Le, Ge,
            And, Or, Not, Question, Colon,
            LShift, RShift
        }

        private readonly struct Token
        {
            public TokenType Type { get; }
            public string Text { get; }
            public object? Value { get; }

            public Token(TokenType type, string text, object? value = null)
            {
                Type = type;
                Text = text;
                Value = value;
            }
        }

        public static Expression Parse(string? ownerObjectName, string buffer)
        {
            if (string.IsNullOrWhiteSpace(buffer))
                throw new ArgumentException("Expression cannot be empty", nameof(buffer));

            var tokens = Tokenize(buffer);
            var pos = 0;
            var expr = ParseConditional(tokens, ref pos, ownerObjectName);

            if (pos < tokens.Count && tokens[pos].Type != TokenType.End)
                throw new FormatException($"Expression parse error: unexpected token '{tokens[pos].Text}' at position {pos}");

            return expr;
        }

        private static List<Token> Tokenize(string buffer)
        {
            var tokens = new List<Token>();
            var i = 0;

            while (i < buffer.Length)
            {
                char c = buffer[i];

                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                if (c == '<' && i + 1 < buffer.Length && buffer[i + 1] == '<')
                {
                    i += 2;
                    var start = i;
                    while (i < buffer.Length && !(buffer[i] == '>' && i + 1 < buffer.Length && buffer[i + 1] == '>'))
                        i++;
                    if (i >= buffer.Length)
                        throw new FormatException("Unclosed string literal");
                    var strValue = buffer[start..i];
                    i += 2;
                    tokens.Add(new Token(TokenType.String, $"<<{strValue}>>", strValue));
                    continue;
                }

                if (char.IsDigit(c) || (c == '.' && i + 1 < buffer.Length && char.IsDigit(buffer[i + 1])))
                {
                    var start = i;
                    while (i < buffer.Length && (char.IsDigit(buffer[i]) || buffer[i] == '.'))
                        i++;
                    if (i < buffer.Length && (buffer[i] == 'e' || buffer[i] == 'E'))
                    {
                        i++;
                        if (i < buffer.Length && (buffer[i] == '+' || buffer[i] == '-'))
                            i++;
                        while (i < buffer.Length && char.IsDigit(buffer[i]))
                            i++;
                    }
                    var numText = buffer[start..i];
                    if (double.TryParse(numText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var numVal))
                        tokens.Add(new Token(TokenType.Number, numText, numVal));
                    else
                        throw new FormatException($"Invalid number literal: {numText}");
                    continue;
                }

                if (char.IsLetter(c) || c == '_')
                {
                    var start = i;
                    while (i < buffer.Length && (char.IsLetterOrDigit(buffer[i]) || buffer[i] == '_'))
                        i++;
                    var word = buffer[start..i];
                    switch (word.ToLowerInvariant())
                    {
                        case "and": tokens.Add(new Token(TokenType.And, word)); break;
                        case "or": tokens.Add(new Token(TokenType.Or, word)); break;
                        case "not": tokens.Add(new Token(TokenType.Not, word)); break;
                        case "true": tokens.Add(new Token(TokenType.Boolean, word, true)); break;
                        case "false": tokens.Add(new Token(TokenType.Boolean, word, false)); break;
                        default: tokens.Add(new Token(TokenType.Identifier, word)); break;
                    }
                    continue;
                }

                switch (c)
                {
                    case '+': tokens.Add(new Token(TokenType.Plus, "+")); i++; break;
                    case '-': tokens.Add(new Token(TokenType.Minus, "-")); i++; break;
                    case '*': tokens.Add(new Token(TokenType.Star, "*")); i++; break;
                    case '/': tokens.Add(new Token(TokenType.Slash, "/")); i++; break;
                    case '%': tokens.Add(new Token(TokenType.Percent, "%")); i++; break;
                    case '^': tokens.Add(new Token(TokenType.Caret, "^")); i++; break;
                    case '(': tokens.Add(new Token(TokenType.LParen, "(")); i++; break;
                    case ')': tokens.Add(new Token(TokenType.RParen, ")")); i++; break;
                    case ',': tokens.Add(new Token(TokenType.Comma, ",")); i++; break;
                    case '.': tokens.Add(new Token(TokenType.Dot, ".")); i++; break;
                    case '#': tokens.Add(new Token(TokenType.Hash, "#")); i++; break;
                    case '?': tokens.Add(new Token(TokenType.Question, "?")); i++; break;
                    case ':': tokens.Add(new Token(TokenType.Colon, ":")); i++; break;
                    case '=':
                        if (i + 1 < buffer.Length && buffer[i + 1] == '=')
                        {
                            tokens.Add(new Token(TokenType.Eq, "==")); i += 2;
                        }
                        else throw new FormatException($"Unexpected character '=' at position {i}");
                        break;
                    case '!':
                        if (i + 1 < buffer.Length && buffer[i + 1] == '=')
                        {
                            tokens.Add(new Token(TokenType.Neq, "!=")); i += 2;
                        }
                        else throw new FormatException($"Unexpected character '!' at position {i}");
                        break;
                    case '<':
                        if (i + 1 < buffer.Length && buffer[i + 1] == '=')
                        {
                            tokens.Add(new Token(TokenType.Le, "<=")); i += 2;
                        }
                        else if (i + 1 < buffer.Length && buffer[i + 1] == '<')
                        {
                            tokens.Add(new Token(TokenType.LShift, "<<")); i += 2;
                        }
                        else
                        {
                            tokens.Add(new Token(TokenType.Lt, "<")); i++;
                        }
                        break;
                    case '>':
                        if (i + 1 < buffer.Length && buffer[i + 1] == '=')
                        {
                            tokens.Add(new Token(TokenType.Ge, ">=")); i += 2;
                        }
                        else if (i + 1 < buffer.Length && buffer[i + 1] == '>')
                        {
                            tokens.Add(new Token(TokenType.RShift, ">>")); i += 2;
                        }
                        else
                        {
                            tokens.Add(new Token(TokenType.Gt, ">")); i++;
                        }
                        break;
                    default:
                        throw new FormatException($"Unexpected character '{c}' at position {i}");
                }
            }

            tokens.Add(new Token(TokenType.End, ""));
            return tokens;
        }

        private static Expression ParseConditional(List<Token> tokens, ref int pos, string? owner)
        {
            var expr = ParseOr(tokens, ref pos, owner);

            if (pos < tokens.Count && tokens[pos].Type == TokenType.Question)
            {
                pos++;
                var trueExpr = ParseConditional(tokens, ref pos, owner);
                ExpectToken(tokens, ref pos, TokenType.Colon);
                var falseExpr = ParseConditional(tokens, ref pos, owner);
                return new ConditionalExpression(expr, trueExpr, falseExpr, owner);
            }

            return expr;
        }

        private static Expression ParseOr(List<Token> tokens, ref int pos, string? owner)
        {
            var left = ParseAnd(tokens, ref pos, owner);
            while (pos < tokens.Count && tokens[pos].Type == TokenType.Or)
            {
                pos++;
                var right = ParseAnd(tokens, ref pos, owner);
                left = new BinaryExpression(BinaryExpression.BinaryOp.Or, left, right, owner);
            }
            return left;
        }

        private static Expression ParseAnd(List<Token> tokens, ref int pos, string? owner)
        {
            var left = ParseComparison(tokens, ref pos, owner);
            while (pos < tokens.Count && tokens[pos].Type == TokenType.And)
            {
                pos++;
                var right = ParseComparison(tokens, ref pos, owner);
                left = new BinaryExpression(BinaryExpression.BinaryOp.And, left, right, owner);
            }
            return left;
        }

        private static Expression ParseComparison(List<Token> tokens, ref int pos, string? owner)
        {
            var left = ParseAddSub(tokens, ref pos, owner);
            while (pos < tokens.Count)
            {
                var op = tokens[pos].Type switch
                {
                    TokenType.Eq => BinaryExpression.BinaryOp.Eq,
                    TokenType.Neq => BinaryExpression.BinaryOp.Neq,
                    TokenType.Lt => BinaryExpression.BinaryOp.Lt,
                    TokenType.Gt => BinaryExpression.BinaryOp.Gt,
                    TokenType.Le => BinaryExpression.BinaryOp.Le,
                    TokenType.Ge => BinaryExpression.BinaryOp.Ge,
                    _ => (BinaryExpression.BinaryOp?)null
                };
                if (op == null) break;
                pos++;
                var right = ParseAddSub(tokens, ref pos, owner);
                left = new BinaryExpression(op.Value, left, right, owner);
            }
            return left;
        }

        private static Expression ParseAddSub(List<Token> tokens, ref int pos, string? owner)
        {
            var left = ParseMulDivMod(tokens, ref pos, owner);
            while (pos < tokens.Count && (tokens[pos].Type == TokenType.Plus || tokens[pos].Type == TokenType.Minus))
            {
                var op = tokens[pos].Type == TokenType.Plus ? BinaryExpression.BinaryOp.Add : BinaryExpression.BinaryOp.Sub;
                pos++;
                var right = ParseMulDivMod(tokens, ref pos, owner);
                left = new BinaryExpression(op, left, right, owner);
            }
            return left;
        }

        private static Expression ParseMulDivMod(List<Token> tokens, ref int pos, string? owner)
        {
            var left = ParsePower(tokens, ref pos, owner);
            while (pos < tokens.Count && (tokens[pos].Type == TokenType.Star || tokens[pos].Type == TokenType.Slash || tokens[pos].Type == TokenType.Percent))
            {
                var op = tokens[pos].Type switch
                {
                    TokenType.Star => BinaryExpression.BinaryOp.Mul,
                    TokenType.Slash => BinaryExpression.BinaryOp.Div,
                    TokenType.Percent => BinaryExpression.BinaryOp.Mod,
                    _ => BinaryExpression.BinaryOp.Mul
                };
                pos++;
                var right = ParsePower(tokens, ref pos, owner);
                left = new BinaryExpression(op, left, right, owner);
            }
            return left;
        }

        private static Expression ParsePower(List<Token> tokens, ref int pos, string? owner)
        {
            var left = ParseUnary(tokens, ref pos, owner);
            if (pos < tokens.Count && tokens[pos].Type == TokenType.Caret)
            {
                pos++;
                var right = ParseUnary(tokens, ref pos, owner);
                return new BinaryExpression(BinaryExpression.BinaryOp.Pow, left, right, owner);
            }
            return left;
        }

        private static Expression ParseUnary(List<Token> tokens, ref int pos, string? owner)
        {
            if (pos < tokens.Count)
            {
                if (tokens[pos].Type == TokenType.Minus)
                {
                    pos++;
                    var operand = ParseUnary(tokens, ref pos, owner);
                    return new UnaryExpression(UnaryExpression.UnaryOp.Negate, operand, owner);
                }
                if (tokens[pos].Type == TokenType.Plus)
                {
                    pos++;
                    return ParseUnary(tokens, ref pos, owner);
                }
                if (tokens[pos].Type == TokenType.Not)
                {
                    pos++;
                    var operand = ParseUnary(tokens, ref pos, owner);
                    return new UnaryExpression(UnaryExpression.UnaryOp.Not, operand, owner);
                }
            }
            return ParsePrimary(tokens, ref pos, owner);
        }

        private static Expression ParsePrimary(List<Token> tokens, ref int pos, string? owner)
        {
            if (pos >= tokens.Count)
                throw new FormatException("Expression ended unexpectedly");

            var token = tokens[pos];

            switch (token.Type)
            {
                case TokenType.Number:
                    pos++;
                    return new NumberExpression((double)token.Value!, owner);

                case TokenType.String:
                    pos++;
                    return new StringExpression((string)token.Value!, owner);

                case TokenType.Boolean:
                    pos++;
                    return new BooleanExpression((bool)token.Value!, owner);

                case TokenType.LParen:
                    pos++;
                    var inner = ParseConditional(tokens, ref pos, owner);
                    ExpectToken(tokens, ref pos, TokenType.RParen);
                    return inner;

                case TokenType.Identifier:
                    return ParseIdentifierOrFunction(tokens, ref pos, owner);

                default:
                    throw new FormatException($"Unexpected token '{token.Text}' at position {pos}");
            }
        }

        private static Expression ParseIdentifierOrFunction(List<Token> tokens, ref int pos, string? owner)
        {
            var nameToken = tokens[pos];
            pos++;

            if (pos < tokens.Count && tokens[pos].Type == TokenType.LParen)
            {
                pos++;
                var args = new List<Expression>();
                if (pos < tokens.Count && tokens[pos].Type != TokenType.RParen)
                {
                    args.Add(ParseConditional(tokens, ref pos, owner));
                    while (pos < tokens.Count && tokens[pos].Type == TokenType.Comma)
                    {
                        pos++;
                        args.Add(ParseConditional(tokens, ref pos, owner));
                    }
                }
                ExpectToken(tokens, ref pos, TokenType.RParen);
                return new FunctionExpression(nameToken.Text, args, owner);
            }

            string? docName = null;
            string objName = nameToken.Text;
            string? propName = null;
            string? subPropName = null;

            if (pos < tokens.Count && tokens[pos].Type == TokenType.Hash)
            {
                pos++;
                if (pos < tokens.Count && tokens[pos].Type == TokenType.Identifier)
                {
                    docName = objName;
                    objName = tokens[pos].Text;
                    pos++;
                }
            }

            if (pos < tokens.Count && tokens[pos].Type == TokenType.Dot)
            {
                pos++;
                if (pos < tokens.Count && tokens[pos].Type == TokenType.Identifier)
                {
                    propName = tokens[pos].Text;
                    pos++;
                }
                else
                {
                    throw new FormatException("Property name missing");
                }

                if (pos < tokens.Count && tokens[pos].Type == TokenType.Dot)
                {
                    pos++;
                    if (pos < tokens.Count && tokens[pos].Type == TokenType.Identifier)
                    {
                        subPropName = tokens[pos].Text;
                        pos++;
                    }
                }
            }

            if (propName != null)
            {
                var identifier = new ObjectIdentifier(docName ?? string.Empty, objName, propName, subPropName);
                return new IdentifierExpression(identifier, false, owner);
            }

            return new IdentifierExpression(ObjectIdentifier.Local(objName, "Value"), false, owner);
        }

        private static void ExpectToken(List<Token> tokens, ref int pos, TokenType expected)
        {
            if (pos >= tokens.Count || tokens[pos].Type != expected)
                throw new FormatException($"Expected '{expected}' but got '{(pos < tokens.Count ? tokens[pos].Text : "EOF")}'");
            pos++;
        }
    }
}
