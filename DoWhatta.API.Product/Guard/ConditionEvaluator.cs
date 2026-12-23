using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace DoWhatta.API.Product.Guard
{
    /// <summary>
    /// Evaluates a field's RenderConditionExpression against the posted values, with the same small language the web
    /// uses: <c>{{Fields.Name}}</c> values, 'text' / number / true / false / null literals, == != &lt; &gt; &lt;= &gt;=,
    /// and/&amp;&amp;, or/||, not/!, and parentheses. Returns null when the expression cannot be understood (other
    /// scopes such as {{Session.x}}, bad syntax), so the caller can skip the rule instead of guessing.
    /// </summary>
    public static class ConditionEvaluator
    {
        private static readonly Regex Token = new(
            @"\s*(?:(?<ref>\{\{\s*[A-Za-z_][\w]*\.[\w.]+\s*\}\})|(?<str>'(?:[^']|'')*')|(?<num>-?\d+(?:\.\d+)?)|(?<op>==|!=|<=|>=|&&|\|\||<|>|!|\(|\))|(?<word>[A-Za-z_]\w*))",
            RegexOptions.Compiled);

        public static bool? Evaluate(string? expression, JsonObject values)
        {
            if (string.IsNullOrWhiteSpace(expression)) return true;
            try
            {
                var tokens = new List<(string kind, string text)>();
                var pos = 0;
                while (pos < expression.Length)
                {
                    var m = Token.Match(expression, pos);
                    if (!m.Success || m.Index != pos)
                    {
                        if (expression[pos..].Trim().Length == 0) break;
                        return null;
                    }
                    var kind = new[] { "ref", "str", "num", "op", "word" }.First(k => m.Groups[k].Success);
                    tokens.Add((kind, m.Groups[kind].Value.Trim()));
                    pos = m.Index + m.Length;
                }
                var p = new Parser(tokens, values);
                var result = p.ParseOr();
                return p.AtEnd ? Truthy(result) : null;
            }
            catch (FormatException) { return null; }
        }

        private static bool Truthy(object? v) => v switch
        {
            null => false, bool b => b, string s => s.Length > 0, double d => d != 0, _ => true
        };

        private sealed class Parser(List<(string kind, string text)> t, JsonObject values)
        {
            private int _i;
            public bool AtEnd => _i >= t.Count;
            private (string kind, string text)? Peek => _i < t.Count ? t[_i] : null;
            private bool Take(params string[] ops)
            {
                if (Peek is { } x && (x.kind == "op" || x.kind == "word") && ops.Contains(x.text, StringComparer.OrdinalIgnoreCase)) { _i++; return true; }
                return false;
            }

            public object? ParseOr()
            {
                var left = ParseAnd();
                while (Take("||", "or")) { var r = ParseAnd(); left = Truthy(left) || Truthy(r); }
                return left;
            }

            private object? ParseAnd()
            {
                var left = ParseNot();
                while (Take("&&", "and")) { var r = ParseNot(); left = Truthy(left) && Truthy(r); }
                return left;
            }

            private object? ParseNot() => Take("!", "not") ? !Truthy(ParseNot()) : ParseCompare();

            private object? ParseCompare()
            {
                var left = ParseAtom();
                foreach (var op in new[] { "==", "!=", "<=", ">=", "<", ">" })
                    if (Take(op)) return Compare(op, left, ParseAtom());
                return left;
            }

            private object? ParseAtom()
            {
                if (Take("(")) { var v = ParseOr(); if (!Take(")")) throw new FormatException(); return v; }
                if (Peek is not { } x) throw new FormatException();
                _i++;
                switch (x.kind)
                {
                    case "str": return x.text[1..^1].Replace("''", "'");
                    case "num": return double.Parse(x.text, CultureInfo.InvariantCulture);
                    case "word":
                        return x.text.ToLowerInvariant() switch { "true" => true, "false" => false, "null" => null, _ => throw new FormatException() };
                    case "ref":
                        var path = x.text.Trim('{', '}', ' ').Split('.');
                        if (!path[0].Equals("Fields", StringComparison.OrdinalIgnoreCase)) throw new FormatException();
                        var node = values.FirstOrDefault(kv => string.Equals(kv.Key, path[1], StringComparison.OrdinalIgnoreCase)).Value;
                        return node is JsonValue jv
                            ? jv.TryGetValue<bool>(out var b) ? b
                              : jv.TryGetValue<double>(out var d) ? d
                              : jv.TryGetValue<string>(out var s) ? s : null
                            : null;
                    default: throw new FormatException();
                }
            }

            private static bool Compare(string op, object? a, object? b)
            {
                if (a is string sa && b is double && double.TryParse(sa, NumberStyles.Float, CultureInfo.InvariantCulture, out var da)) a = da;
                if (b is string sb && a is double && double.TryParse(sb, NumberStyles.Float, CultureInfo.InvariantCulture, out var db)) b = db;
                if (op is "==" or "!=")
                {
                    var eq = a is string x && b is string y ? string.Equals(x, y, StringComparison.OrdinalIgnoreCase) : Equals(a, b);
                    return op == "==" ? eq : !eq;
                }
                if (a is double l && b is double r)
                    return op switch { "<" => l < r, ">" => l > r, "<=" => l <= r, _ => l >= r };
                return false;
            }
        }
    }
}
