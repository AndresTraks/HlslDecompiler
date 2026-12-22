using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// Writes a run of declarations that select on one condition,
/// `float3 a = c ? x : y; float3 b = c ? z : w;`, as one if/else.
/// Assignments too, where a side keeping a variable's own value is no
/// assignment: `lo = c ? mid + 1 : lo; hi = c ? hi : mid;` is
/// `if (c) lo = mid + 1; else hi = mid;`.
/// fxc flattens an if/else into movcs; the movcs written back as selects are
/// the same values, but fxc lays out what they read differently (a cross
/// product's lanes rotated, so the dot normalizing it adds in another order),
/// which rounds differently from the original.
/// </summary>
public sealed partial class SelectRunWriter : TextWriter
{
    private readonly TextWriter _inner;
    private readonly StringBuilder _line = new();
    private readonly List<(string Line, string Indent, string Type, string Name, string Condition, string Then, string Else)> _run = [];

    public SelectRunWriter(TextWriter inner)
    {
        _inner = inner;
    }

    public override Encoding Encoding => _inner.Encoding;

    public override void Write(char value)
    {
        if (value == '\n')
        {
            string line = _line.ToString().TrimEnd('\r');
            _line.Clear();
            WriteWholeLine(line);
        }
        else
        {
            _line.Append(value);
        }
    }

    public override void Flush()
    {
        WriteRun();
        if (_line.Length != 0)
        {
            _inner.Write(_line.ToString());
            _line.Clear();
        }
        _inner.Flush();
    }

    private void WriteWholeLine(string line)
    {
        var select = AsSelect(line);
        if (select == null)
        {
            WriteRun();
            _inner.WriteLine(line);
            return;
        }
        if (_run.Count != 0
            && (_run[0].Indent != select.Value.Indent
                || _run[0].Condition != select.Value.Condition
                // A select reading one declared in the run reads its value: it stays after it.
                || _run.Any(earlier => Regex.IsMatch(select.Value.Condition + " " + select.Value.Then + " " + select.Value.Else,
                    $@"\b{earlier.Name}\b"))))
        {
            WriteRun();
        }
        _run.Add(select.Value);
    }

    private void WriteRun()
    {
        if (_run.Count == 1)
        {
            _inner.WriteLine(_run[0].Line);
        }
        else if (_run.Count > 1)
        {
            string indent = _run[0].Indent;
            var thenSide = _run.Where(select => select.Then != select.Name).ToList();
            var elseSide = _run.Where(select => select.Else != select.Name).ToList();
            // Only else assigns: left as selects rather than a negated condition.
            if (thenSide.Count == 0)
            {
                foreach (var select in _run)
                {
                    _inner.WriteLine(select.Line);
                }
                _run.Clear();
                return;
            }
            foreach (var select in _run.Where(select => select.Type != null))
            {
                _inner.WriteLine($"{indent}{select.Type} {select.Name};");
            }
            _inner.WriteLine($"{indent}if ({_run[0].Condition}) {{");
            foreach (var select in thenSide)
            {
                _inner.WriteLine($"{indent}\t{Assignment(select.Name, select.Then)};");
            }
            if (elseSide.Count != 0)
            {
                _inner.WriteLine($"{indent}}} else {{");
                foreach (var select in elseSide)
                {
                    _inner.WriteLine($"{indent}\t{Assignment(select.Name, select.Else)};");
                }
            }
            _inner.WriteLine($"{indent}}}");
        }
        _run.Clear();
    }

    private static (string Line, string Indent, string Type, string Name, string Condition, string Then, string Else)? AsSelect(string line)
    {
        Match declaration = DeclarationPattern().Match(line);
        Match assignment = declaration.Success ? null : AssignmentPattern().Match(line);
        if (!declaration.Success && !assignment.Success)
        {
            return null;
        }
        // A reassignment has no type: nothing to declare.
        string type = declaration.Success ? declaration.Groups[2].Value : null;
        Match match = declaration.Success ? declaration : assignment;
        string name = match.Groups[3].Value;
        string value = match.Groups[4].Value;
        // Under an if, an arm runs in non-uniform control flow, where implicit
        // derivatives and wave operations are undefined.
        if (UniformFlowPattern().IsMatch(value) || SplitSelect(value) is not var (condition, then, otherwise))
        {
            return null;
        }
        return (line, match.Groups[1].Value, type, name, condition, then, otherwise);
    }

    // An arm as a statement: a select's operand lost its parentheses, and
    // `t = t + x` is `t += x` where x binds tighter than the + (`t + a < b` is
    // no sum, and `t + a + b` adds in another order as `t += a + b`).
    private static string Assignment(string name, string value)
    {
        if (value.StartsWith('(') && value.EndsWith(')') && ClosingParenthesis(value) == value.Length - 1)
        {
            value = value[1..^1];
        }
        foreach (string op in new[] { "+", "-" })
        {
            string prefix = $"{name} {op} ";
            if (!value.StartsWith(prefix))
            {
                continue;
            }
            string rest = value[prefix.Length..];
            if (rest == "1")
            {
                return $"{name}{op}{op}";
            }
            if (!HasLooseOperator(rest))
            {
                return $"{name} {op}= {rest}";
            }
        }
        return $"{name} = {value}";
    }

    // The parenthesis closing the one opening the text.
    private static int ClosingParenthesis(string text)
    {
        int depth = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '(')
            {
                depth++;
            }
            else if (text[i] == ')' && --depth == 0)
            {
                return i;
            }
        }
        return -1;
    }

    // A binary operator at the top level binding no tighter than + (all but * / %).
    private static bool HasLooseOperator(string expression)
    {
        int depth = 0;
        for (int i = 0; i < expression.Length; i++)
        {
            char c = expression[i];
            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                depth--;
            }
            else if (depth == 0 && c == ' ' && i + 2 < expression.Length
                && expression.IndexOf(' ', i + 1) is int end and > 0
                && expression[(i + 1)..end] is string op
                && op.Length != 0 && op.All(ch => "+-<>=!&|^?:".Contains(ch)))
            {
                return true;
            }
        }
        return false;
    }

    // `c ? x : y` at the top level, as (c, x, y).
    private static (string, string, string)? SplitSelect(string expression)
    {
        int depth = 0;
        int question = -1;
        int nested = 0;
        for (int i = 0; i < expression.Length; i++)
        {
            char c = expression[i];
            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                depth--;
            }
            else if (depth == 0 && c == '?')
            {
                if (question < 0)
                {
                    question = i;
                }
                else
                {
                    nested++;
                }
            }
            else if (depth == 0 && c == ':' && question >= 0)
            {
                if (nested != 0)
                {
                    nested--;
                    continue;
                }
                return (expression[..question].Trim(), expression[(question + 1)..i].Trim(), expression[(i + 1)..].Trim());
            }
        }
        return null;
    }

    [GeneratedRegex(@"^(\s*)((?:min16|min10|min12)?(?:float|int|uint|bool|half|double)[1-4]?(?:x[1-4])?) (\w+) = (.*);$")]
    private static partial Regex DeclarationPattern();

    // Group 2 is empty, so the groups number as a declaration's.
    [GeneratedRegex(@"^(\s*)()(\w+) = (.*);$")]
    private static partial Regex AssignmentPattern();

    [GeneratedRegex(@"\.(Sample|SampleBias|SampleCmp|CalculateLevelOfDetail\w*)\(|\b(ddx\w*|ddy\w*|fwidth|EvaluateAttribute\w*|Wave\w+|Quad\w+)\(")]
    private static partial Regex UniformFlowPattern();
}
