using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// Writes statements fxc unrolled from a loop as the loop again, from the text:
/// a run of statements alike but for whole-number literals stepping together,
/// such as a reduction's halving rounds (`if (gi &lt; 64) { g0[gi] += g0[gi + 64]; }
/// GroupMemoryBarrierWithGroupSync();` for 64, 32, ... 2), is `[unroll] for (int
/// k = 64; k >= 2; k >>= 1) { ... }`. fxc unrolls it again, as it did the
/// original. Only function bodies are read, and only literals vary: names,
/// swizzles and float literals must match, so each round computes what it did.
/// </summary>
public static class StatementRerolling
{
    private const int MinimumRepeats = 3;
    // Statements a round: a geometry shader's emitted vertex is a line per
    // output, an Append and a RestartStrip.
    private const int MaximumPeriod = 12;
    // Rounds of rounds: a shell of three vertices, each a line per output and
    // an Append, and its RestartStrip.
    private const int NestedMaximumPeriod = 24;

    private static readonly Regex Token = new(
        @"0[xX][0-9a-fA-F]+u?|[A-Za-z_][A-Za-z_0-9]*|\d+\.\d*(?:[eE][+-]?\d+)?f?|\d+(?:[eE][+-]?\d+)f?|\d+u?|\S",
        RegexOptions.Compiled);

    private static readonly Regex WholeNumber = new(@"^\d+$", RegexOptions.Compiled);

    private static readonly Regex Decimal = new(@"^\d+\.\d*$", RegexOptions.Compiled);

    public static string Reroll(string text)
    {
        List<string> lines = [.. text.Split("\r\n")];
        HashSet<string> names = [.. Token.Matches(text).Select(m => m.Value)];
        for (int i = 1; i < lines.Count; i++)
        {
            // A function body: `{` at column 0 after its signature.
            if (lines[i] != "{" || !lines[i - 1].Contains('('))
            {
                continue;
            }
            int end = lines.FindIndex(i + 1, line => line == "}");
            if (end < 0)
            {
                break;
            }
            List<string> body = lines.GetRange(i + 1, end - i - 1);
            HashSet<string> taken = [.. names];
            List<string> rerolled = RerollBody(body, taken);
            // Rounds fxc wrote apart are taken as one round reads where that
            // rerolls more.
            foreach ((List<string> alike, bool nested) in new[]
                {
                    (RoundsWrittenAlike.Write(body), false),
                    // Values written out where read, so rounds of rounds fxc
                    // shared work between read alike: a fur shell's offset
                    // `0.25 * (n * len)`, the next `0.5 * (n * len)`.
                    (RoundsWrittenAlike.Inlined(body), true),
                })
            {
                if (alike.SequenceEqual(body))
                {
                    continue;
                }
                HashSet<string> alikeTaken = [.. names];
                List<string> alikeRerolled = RerollBody(alike, alikeTaken, nested);
                if (Loops(alikeRerolled) > Loops(rerolled) && !(nested && RepeatsAGroup(alikeRerolled)))
                {
                    (rerolled, taken) = (alikeRerolled, alikeTaken);
                }
            }
            names.UnionWith(taken);
            lines.RemoveRange(i + 1, end - i - 1);
            lines.InsertRange(i + 1, rerolled);
            i += rerolled.Count;
        }
        return string.Join("\r\n", lines);
    }

    // A bracketed expression written twice: a value written out where it is read
    // that a round reads twice, `(c ? a : b) ^ m` beside `(c ? a : b) >> 30`,
    // reads better named.
    private static bool RepeatsAGroup(List<string> lines)
    {
        HashSet<string> seen = [];
        foreach (string line in lines)
        {
            var open = new Stack<int>();
            for (int c = 0; c < line.Length; c++)
            {
                if (line[c] == '(')
                {
                    open.Push(c);
                }
                else if (line[c] == ')' && open.Count != 0)
                {
                    int start = open.Pop();
                    // Grouping, not a call's or a statement's brackets.
                    if (start > 0 && (char.IsLetterOrDigit(line[start - 1]) || line[start - 1] == '_'))
                    {
                        continue;
                    }
                    string group = line[start..(c + 1)];
                    if (group.Length >= 12 && !seen.Add(group))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    // Loops written, rerolled or not.
    private static int Loops(List<string> lines) =>
        lines.Count(line => line.TrimStart('\t').StartsWith("for (", System.StringComparison.Ordinal));

    // A body rerolled, each part a blank line parts alone.
    private static List<string> RerollBody(List<string> body, HashSet<string> names, bool nested = false)
    {
        // A blank line parts a body (`GS_OUT o;`, then the work): each part
        // is rerolled alone.
        List<string> rerolled = [];
        int start = 0;
        for (int b = 0; b <= body.Count; b++)
        {
            if (b < body.Count && body[b].Trim().Length != 0)
            {
                continue;
            }
            if (b > start)
            {
                List<string> part = RerollBlock(body.GetRange(start, b - start), names, nested);
                // Nested: a run of rounds is rolled whole first, then its body again.
                rerolled.AddRange(nested ? RerollBlock(part, names, nested) : part);
            }
            if (b < body.Count)
            {
                rerolled.Add(body[b]);
            }
            start = b + 1;
        }
        return rerolled;
    }

    // The statements of one block, each its lines (a braced one with its body),
    // with their nested blocks rerolled first.
    private static List<string> RerollBlock(List<string> lines, HashSet<string> names, bool nested = false)
    {
        List<List<string>> statements = Statements(lines);
        if (statements == null)
        {
            return lines;
        }
        // Inner blocks first: a loop body's own runs.
        for (int s = 0; s < statements.Count; s++)
        {
            List<string> statement = statements[s];
            if (statement.Count > 2)
            {
                List<string> inner = RerollBlock(statement.GetRange(1, statement.Count - 2), names, nested);
                statements[s] = [statement[0], .. inner, statement[^1]];
            }
        }
        // The rounds as fxc left them at the ends of a run, written as the rest:
        // taken only where a run takes them in.
        List<List<string>> rounds = [.. statements.Select((statement, s) => AsRound(statements, s))];
        var result = new List<string>();
        int index = 0;
        while (index < statements.Count)
        {
            if (TryRun(rounds, index, names, nested) is var (consumed, loop))
            {
                // A round may end with what the run began with (a barrier): the
                // loop then starts at the work, `if (...) {...} Barrier();`.
                if (TryRun(rounds, index + 1, names, nested) is var (later, laterLoop) && later == consumed)
                {
                    result.AddRange(statements[index]);
                    (consumed, loop) = (later + 1, laterLoop);
                }
                // Its counter's name is taken from here on.
                names.Add(Regex.Match(loop[1], @"for \(int (\w+)").Groups[1].Value);
                result.AddRange(loop);
                index += consumed;
                continue;
            }
            result.AddRange(statements[index]);
            index++;
        }
        return result;
    }

    private static readonly Regex GuardedByOne = new(@"^(\s*)if \(((?:\w+\.)?sv_\w+(?:\.[xyzw])?) < 1\) \{$", RegexOptions.Compiled);
    private static readonly Regex AddedToStored = new(@"^(\s*)(.+) = (\w+) \+ (.+);$", RegexOptions.Compiled);

    /// <summary>
    /// A statement as a round of a loop reads it, where fxc wrote that round
    /// otherwise. Under `if (sv_x &lt; 1)` a system value, a uint, is 0, and fxc
    /// wrote `g0[0] += g0[1]` for `g0[gi] += g0[gi + 1]`. And a value it had just
    /// stored, `g0[gi] = t0;`, it added from the register: `g0[gi] = t0 +
    /// g0[gi + 128]` is `g0[gi] += g0[gi + 128]`.
    /// </summary>
    private static List<string> AsRound(List<List<string>> statements, int index)
    {
        List<string> statement = statements[index];
        if (statement.Count < 3 || !statement[0].EndsWith('{') || !statement[^1].TrimStart().Equals("}"))
        {
            return statement;
        }
        var body = statement.GetRange(1, statement.Count - 2);
        if (GuardedByOne.Match(statement[0]) is { Success: true } guard)
        {
            string value = guard.Groups[2].Value;
            body = [.. body.Select(line => line.Replace("[0]", $"[{value}]").Replace("[1]", $"[{value} + 1]"))];
        }
        else
        {
            body = [.. body.Select(line =>
                AddedToStored.Match(line) is { Success: true } added
                    && IsLastStored(statements, index, added.Groups[2].Value, added.Groups[3].Value)
                    ? $"{added.Groups[1].Value}{added.Groups[2].Value} += {added.Groups[4].Value};"
                    : line)];
        }
        return [statement[0], .. body, statement[^1]];
    }

    // Whether `place = value;` is the block's last write before index of either.
    private static bool IsLastStored(List<List<string>> statements, int index, string place, string value)
    {
        string stored = $"{place} = {value};";
        bool Writes(string line, string name) => line.TrimStart().StartsWith(name + " ", StringComparison.Ordinal)
            && Regex.IsMatch(line.TrimStart()[name.Length..], @"^ [-+*/|&^]?=");
        for (int s = index - 1; s >= 0; s--)
        {
            if (statements[s] is [string only] && only.Trim() == stored)
            {
                return true;
            }
            if (statements[s].Any(line => Writes(line, place) || Writes(line, value)))
            {
                return false;
            }
        }
        return false;
    }

    // Splits lines at one indent into statements; null where the block is not
    // laid out so (a blank line, a label).
    private static List<List<string>> Statements(List<string> lines)
    {
        if (lines.Count == 0)
        {
            return null;
        }
        string indent = IndentOf(lines[0]);
        var statements = new List<List<string>>();
        for (int i = 0; i < lines.Count;)
        {
            string line = lines[i];
            if (line.Trim().Length == 0 || IndentOf(line) != indent)
            {
                return null;
            }
            var statement = new List<string> { line };
            i++;
            if (line.EndsWith('{'))
            {
                // To the closing brace at this indent; an else continues it.
                while (i < lines.Count)
                {
                    string next = lines[i];
                    statement.Add(next);
                    i++;
                    if (IndentOf(next) == indent && next.TrimStart().StartsWith('}'))
                    {
                        if (!next.EndsWith('{'))
                        {
                            break;
                        }
                    }
                }
                if (!statement[^1].TrimStart().StartsWith('}'))
                {
                    return null;
                }
            }
            statements.Add(statement);
        }
        return statements;
    }

    private static string IndentOf(string line) => line[..(line.Length - line.TrimStart('\t').Length)];

    // A run starting at index: a period of statements repeated with literals
    // stepping, and the loop written for it.
    private static (int Consumed, List<string> Loop)? TryRun(List<List<string>> statements, int index, HashSet<string> names,
        bool nested = false)
    {
        // Nested, the run taking in the most statements: a shell of vertices,
        // whose vertices are rolled after.
        (int Consumed, List<string> Loop)? longest = null;
        int maximumPeriod = nested ? NestedMaximumPeriod : MaximumPeriod;
        for (int period = 1; period <= maximumPeriod && index + period * MinimumRepeats <= statements.Count; period++)
        {
            List<string>[] tokens = [.. Enumerable.Range(0, (statements.Count - index) / period)
                .Select(r => TokensOf(statements.Skip(index + r * period).Take(period)))];
            // As many rounds as match the first in all but whole numbers.
            int repeats = 1;
            while (repeats < tokens.Length && IsAlike(tokens[0], tokens[repeats], nested))
            {
                repeats++;
            }
            // The longest prefix whose literals step together.
            // A one-line round three times (`o.edges[0] = t0;` ...) reads better
            // as it is than as a loop.
            int minimum = period == 1 && statements[index].Count == 1 ? MinimumRepeats + 1 : MinimumRepeats;
            for (int count = repeats; count >= minimum; count--)
            {
                // Decimals differing are stepped by the counter or not at all.
                bool decimalsDiffer = nested && Enumerable.Range(0, tokens[0].Count).Any(p => Decimal.IsMatch(tokens[0][p])
                    && Enumerable.Range(1, count - 1).Any(r => tokens[r][p] != tokens[0][p]));
                if ((decimalsDiffer ? FloatProgression(tokens, count) : Progression(tokens, count))
                    is var (positions, driver, step, geometric, fits))
                {
                    List<string> loop = Write(statements.Skip(index).Take(period).SelectMany(s => s).ToList(),
                        positions, driver, step, geometric, fits, count, names);
                    // A one-line round is a loop where it reads by the counter too
                    // (`o.corner[k] = patch[k].wpos - eye`), not where the counter
                    // only picks what is filled (`o.edges[k] = factor`).
                    if (loop != null && minimum > MinimumRepeats
                        && !ReadsCounter(loop))
                    {
                        continue;
                    }
                    if (loop != null)
                    {
                        if (!nested)
                        {
                            return (period * count, loop);
                        }
                        if (longest == null || period * count > longest.Value.Consumed)
                        {
                            longest = (period * count, loop);
                        }
                        break;
                    }
                }
            }
        }
        return longest;
    }

    private static bool ReadsCounter(List<string> loop)
    {
        string counter = Regex.Match(string.Join("\n", loop), @"for \(int (\w+)").Groups[1].Value;
        string body = loop.FirstOrDefault(line => line.Contains(" = ") && !line.Contains("for ("));
        return body != null && Regex.IsMatch(body[(body.IndexOf(" = ") + 3)..], $@"\b{counter}\b");
    }

    private static List<string> TokensOf(IEnumerable<List<string>> statements) =>
        [.. statements.SelectMany(s => s).SelectMany(line => Token.Matches(line).Select(m => m.Value).Append("\n"))];

    private static bool IsAlike(List<string> a, List<string> b, bool floats = false)
    {
        if (a.Count != b.Count)
        {
            return false;
        }
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i] && !(WholeNumber.IsMatch(a[i]) && WholeNumber.IsMatch(b[i]))
                && !(floats && Decimal.IsMatch(a[i]) && Decimal.IsMatch(b[i])))
            {
                return false;
            }
        }
        return true;
    }

    // The token positions whose numbers vary, the first's values, the step (an
    // amount, or a factor of 2 or 1/2 as geometric +1 / -1), and per position
    // its multiple and addend of the first.
    private static (int[] Positions, long[] Driver, long Step, int Geometric, (long A, long B)[] Fits)? Progression(
        List<string>[] tokens, int count)
    {
        long Value(int round, int position) => long.Parse(tokens[round][position], CultureInfo.InvariantCulture);
        int[] positions = [.. Enumerable.Range(0, tokens[0].Count)
            .Where(p => WholeNumber.IsMatch(tokens[0][p])
                && Enumerable.Range(1, count - 1).Any(r => tokens[r][p] != tokens[0][p]))];
        if (positions.Length == 0)
        {
            return null;
        }
        long[] driver = [.. Enumerable.Range(0, count).Select(r => Value(r, positions[0]))];
        long step = driver[1] - driver[0];
        int geometric = 0;
        if (Enumerable.Range(1, count - 1).All(r => driver[r] - driver[r - 1] == step) && step != 0)
        {
        }
        else if (driver[0] > 0 && Enumerable.Range(1, count - 1).All(r => driver[r] == driver[r - 1] * 2))
        {
            geometric = 1;
        }
        else if (driver[^1] > 0 && Enumerable.Range(1, count - 1).All(r => driver[r - 1] == driver[r] * 2))
        {
            geometric = -1;
        }
        else
        {
            return null;
        }
        var fits = new (long A, long B)[positions.Length];
        for (int p = 0; p < positions.Length; p++)
        {
            long[] values = [.. Enumerable.Range(0, count).Select(r => Value(r, positions[p]))];
            long d = driver[1] - driver[0];
            if ((values[1] - values[0]) % d != 0)
            {
                return null;
            }
            long a = (values[1] - values[0]) / d;
            long b = values[0] - a * driver[0];
            if (a == 0 || Enumerable.Range(0, count).Any(r => values[r] != a * driver[r] + b))
            {
                return null;
            }
            fits[p] = (a, b);
        }
        return (positions, driver, step, geometric, fits);
    }

    // Rounds differing only in decimals that are one step's multiples in turn,
    // `0.25`, `0.5`, `0.75`: the counter counts the multiples, from the first's,
    // and each decimal is its own multiple of the counter (geometric 2, its A
    // the multiple's bits). Whole numbers must not vary.
    private static (int[] Positions, long[] Driver, long Step, int Geometric, (long A, long B)[] Fits)? FloatProgression(
        List<string>[] tokens, int count)
    {
        float Value(int round, int position) => float.Parse(tokens[round][position], CultureInfo.InvariantCulture);
        List<int> varying = [.. Enumerable.Range(0, tokens[0].Count)
            .Where(p => Enumerable.Range(1, count - 1).Any(r => tokens[r][p] != tokens[0][p]))];
        if (varying.Count == 0 || !varying.All(p => Decimal.IsMatch(tokens[0][p])))
        {
            return null;
        }
        float stride = Value(1, varying[0]) - Value(0, varying[0]);
        float start = Value(0, varying[0]) / stride;
        if (!(stride > 0) || start != MathF.Round(start) || start < 0 || start > 64)
        {
            return null;
        }
        long[] driver = [.. Enumerable.Range(0, count).Select(r => (long)start + r)];
        var fits = new (long A, long B)[varying.Count];
        for (int v = 0; v < varying.Count; v++)
        {
            int p = varying[v];
            float multiple = Value(0, p) / driver[0];
            if (driver[0] == 0 || multiple == 1
                || Enumerable.Range(0, count).Any(r => multiple * driver[r] != Value(r, p)))
            {
                return null;
            }
            fits[v] = (BitConverter.SingleToInt32Bits(multiple), 0);
        }
        return ([.. varying], driver, 1, 2, fits);
    }

    private static string FloatLiteral(float value)
    {
        string text = value.ToString(CultureInfo.InvariantCulture);
        return text.Contains('.') || text.Contains('E') ? text : text + ".0";
    }

    private static List<string> Write(List<string> first, int[] positions, long[] driver, long step, int geometric,
        (long A, long B)[] fits, int count, HashSet<string> names)
    {
        string name = new[] { "k", "n", "s", "k_", "n_", "s_" }.FirstOrDefault(n => !names.Contains(n));
        if (name == null)
        {
            return null;
        }
        // An int, as the literals were: a uint would make signed arithmetic unsigned.
        const string type = "int";
        long last = driver[count - 1];
        string Literal(long v) => v.ToString(CultureInfo.InvariantCulture);
        (string condition, string update) = geometric switch
        {
            2 => ($"{name} <= {Literal(last)}", $"{name}++"),
            1 => ($"{name} <= {Literal(last)}", $"{name} <<= 1"),
            -1 => ($"{name} >= {Literal(last)}", $"{name} >>= 1"),
            _ when step == 1 => ($"{name} <= {Literal(last)}", $"{name}++"),
            _ when step == -1 => ($"{name} >= {Literal(last)}", $"{name}--"),
            _ when step > 0 => ($"{name} <= {Literal(last)}", $"{name} += {Literal(step)}"),
            _ => ($"{name} >= {Literal(last)}", $"{name} -= {Literal(-step)}"),
        };
        // Rewrite the first round's lines, its varying numbers as the counter.
        int position = 0;
        int next = 0;
        var body = new List<string>();
        string indent = IndentOf(first[0]);
        foreach (string line in first)
        {
            var rebuilt = new System.Text.StringBuilder();
            int at = 0;
            foreach (Match match in Token.Matches(line))
            {
                rebuilt.Append(line, at, match.Index - at);
                at = match.Index + match.Length;
                if (next < positions.Length && positions[next] == position)
                {
                    (long a, long b) = fits[next];
                    string term = geometric == 2
                        ? $"{FloatLiteral(BitConverter.Int32BitsToSingle((int)a))} * {name}"
                        : a == 1 ? name : $"{Literal(a)} * {name}";
                    // An addend is bracketed where it could bind to what is around.
                    term = b == 0 ? term : b > 0 ? $"({term} + {Literal(b)})" : $"({term} - {Literal(-b)})";
                    rebuilt.Append(term);
                    next++;
                }
                else
                {
                    rebuilt.Append(match.Value);
                }
                position++;
            }
            rebuilt.Append(line, at, line.Length - at);
            position++;
            body.Add("\t" + rebuilt.ToString());
        }
        return [$"{indent}[unroll]", $"{indent}for ({type} {name} = {Literal(driver[0])}; {condition}; {update}) {{", .. body, $"{indent}}}"];
    }
}
