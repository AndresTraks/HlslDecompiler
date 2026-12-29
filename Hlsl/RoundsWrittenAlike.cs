using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// Rounds of an unrolled loop as one round reads, where fxc wrote them apart,
/// for StatementRerolling to try: a prefix sum's `gi >= offset ? temp[gi -
/// offset] : 0` per offset 1, 2, 4, ... fxc computed four rounds at a time,
/// `uint3 t1 = gi - uint3(2, 4, 8)` read as `t1.x` and so on, and loaded some
/// rounds' element before their barrier to add it after. Each lane is written
/// in its round, `gi - 2`, and a load added after the barrier that follows it
/// is added before, where it is loaded; only registers are read by the add.
/// </summary>
public static class RoundsWrittenAlike
{
    private static readonly Regex Lanes = new(
        @"^\t+(?:uint|int|bool)[234] (t\d+) = ([A-Za-z_][\w.]*) (-|\+|>=|<=|<|>|==|!=) u?int[234]\((\d+(?:, \d+)+)\);$",
        RegexOptions.Compiled);

    private static readonly Regex Loaded = new(@"^(\t+)(?:uint|int|float) (t\d+) = (g\d+\[[^\[\]]*\](?:\[[^\[\]]*\])?);$",
        RegexOptions.Compiled);

    private static readonly Regex Barrier = new(@"^\t+GroupMemoryBarrierWithGroupSync\(\);$", RegexOptions.Compiled);

    // A register's arithmetic: `t0 += c ? t2 : 0;`, no subscript or call.
    private static readonly Regex RegisterAdd = new(@"^\t+t\d+ (?:\+|-|\*|\||&|\^)?= [^\[\];]*;$", RegexOptions.Compiled);

    private const string Swizzle = "xyzw";

    public static List<string> Write(List<string> body)
    {
        List<string> lines = [.. body];
        string text = string.Join("\n", lines);
        for (int l = 0; l < lines.Count; l++)
        {
            if (Lanes.Match(lines[l]) is not { Success: true } lanes)
            {
                continue;
            }
            string name = lanes.Groups[1].Value;
            string value = lanes.Groups[2].Value;
            string op = lanes.Groups[3].Value;
            string[] literals = lanes.Groups[4].Value.Split(", ");
            // The value read is the same wherever a lane is: not assigned.
            if (Regex.IsMatch(text, $@"(?<![\w.]){Regex.Escape(value)}(?:\.[xyzw]+)? *(?:[-+*/|&^]?=(?!=)|\+\+|--)")
                || Regex.Matches(text, $@"\b{name}\b(?!\.[xyzw]\b)").Count != 1)
            {
                continue;
            }
            var lane = new Regex($@"(\[|\(|= |\? )?\b{name}\.([xyzw])\b(\]| \?)?");
            for (int k = l + 1; k < lines.Count; k++)
            {
                lines[k] = lane.Replace(lines[k], m =>
                {
                    string literal = literals[Swizzle.IndexOf(m.Groups[2].Value[0])];
                    string expression = $"{value} {op} {literal}";
                    bool plain = m.Groups[1].Value == "[" && m.Groups[3].Value == "]"
                        || m.Groups[1].Success && m.Groups[3].Value == " ?";
                    return m.Groups[1].Value + (plain ? expression : $"({expression})") + m.Groups[3].Value;
                });
            }
            lines.RemoveAt(l);
            l--;
            text = string.Join("\n", lines);
        }
        for (int l = 0; l + 2 < lines.Count; l++)
        {
            if (Loaded.Match(lines[l]) is not { Success: true } loaded || !Barrier.IsMatch(lines[l + 1]))
            {
                continue;
            }
            string indent = loaded.Groups[1].Value;
            string name = loaded.Groups[2].Value;
            var read = new Regex($@"\b{name}\b");
            int add = l + 2;
            if (!lines[add].StartsWith(indent, System.StringComparison.Ordinal) || lines[add].Length > indent.Length
                    && lines[add][indent.Length] == '\t'
                || !RegisterAdd.IsMatch(lines[add]) || read.Matches(lines[add]).Count != 1
                || lines.Skip(add + 1).Any(line => read.IsMatch(line)))
            {
                continue;
            }
            string moved = read.Replace(lines[add], loaded.Groups[3].Value);
            lines.RemoveAt(add);
            lines[l] = moved;
        }
        return lines;
    }

    private static readonly Regex Declared = new(@"^(\t+)(?:[a-z]+[1-4]?(?:x[1-4])? )?(t\d+) = (.+);$", RegexOptions.Compiled);
    private static readonly Regex Assigned = new(@"^\s*(?:(?:min16|)(?:float|int|uint|bool|half|double)[1-4]?(?:x[1-4])? )?([A-Za-z_]\w*)\b[^=;(]*?(?<![=!<>])[-+*/%|&^]?=(?!=)", RegexOptions.Compiled);
    private static readonly Regex Name = new(@"(?<![\w.])[A-Za-z_]\w*\b", RegexOptions.Compiled);
    private const int MaximumInlined = 160;

    private static readonly Regex Simple = new(@"^[\w.\[\]]+$", RegexOptions.Compiled);

    /// <summary>
    /// The body with each variable computed only from what the body never
    /// assigns (inputs, constants) written out where it is read, as each round
    /// of an unrolled loop would compute it: a fur shell's `float3 t0 =
    /// i[0].normal * shellLength;` read as `0.25 * t0` there and `0.5 * t0` in
    /// the next shell, then `t0 = 0.75 * t0 + i[0].position;` for the one
    /// after. Only variables assigned whole at the body's top level and read
    /// nowhere they are assigned again in a nested block.
    /// </summary>
    public static List<string> Inlined(List<string> body)
    {
        if (body.Count == 0)
        {
            return body;
        }
        string top = body.FirstOrDefault(line => line.Trim().Length != 0) is string first
            ? first[..(first.Length - first.TrimStart('\t').Length)]
            : "\t";
        // Roots written anywhere in the body: what reads them is not pure.
        HashSet<string> written = [];
        HashSet<string> stepping = [];
        foreach (string line in body)
        {
            if (Assigned.Match(line) is { Success: true } assigned)
            {
                written.Add(assigned.Groups[1].Value);
            }
            foreach (Match stepped in Regex.Matches(line, @"\b(t\d+)\s*(?:\+\+|--)|(?:\+\+|--)\s*(t\d+)\b"))
            {
                written.Add(stepped.Groups[1].Success ? stepped.Groups[1].Value : stepped.Groups[2].Value);
                stepping.Add(stepped.Groups[1].Success ? stepped.Groups[1].Value : stepped.Groups[2].Value);
            }
        }
        // Variables assigned only whole, at the top level.
        HashSet<string> candidates = [];
        foreach (string name in written.Where(name => Regex.IsMatch(name, @"^t\d+$") && !stepping.Contains(name)))
        {
            var whole = new Regex($@"^{top}(?:[a-z]+[1-4]?(?:x[1-4])? )?{name} = ");
            var any = new Regex($@"^\s*{name}\b[^=;]*?(?<![=!<>])[-+*/%|&^]?=(?!=)");
            if (body.All(line => !any.IsMatch(line) || whole.IsMatch(line)))
            {
                candidates.Add(name);
            }
        }
        var values = new Dictionary<string, string>();
        var result = new List<string>();
        bool changed = false;
        foreach (string line in body)
        {
            string current = Substitute(line, values);
            if (Declared.Match(current) is { Success: true } declared && declared.Groups[1].Value == top
                && candidates.Contains(declared.Groups[2].Value))
            {
                string value = declared.Groups[3].Value;
                // Not a chain written out into one long line: each link read twice
                // would double it.
                if (value.Length <= MaximumInlined && Name.Matches(value).All(m => !written.Contains(m.Value)))
                {
                    values[declared.Groups[2].Value] = value;
                    changed = true;
                    continue;
                }
                values.Remove(declared.Groups[2].Value);
            }
            result.Add(current);
        }
        // A variable left read where it no longer has a value: as it was.
        return changed
            && !result.Any(line => Name.Matches(line).Any(m => candidates.Contains(m.Value) && !IsDeclaredIn(result, m.Value)
                && !values.ContainsKey(m.Value)))
            ? result
            : body;
    }

    private static bool IsDeclaredIn(List<string> lines, string name) =>
        lines.Any(line => Regex.IsMatch(line, $@"^\s*(?:[a-z]+[1-4]?(?:x[1-4])? )?{name} = "));

    // Each known variable written as its value, bracketed unless it is one name
    // or a whole argument or right-hand side.
    private static string Substitute(string line, Dictionary<string, string> values)
    {
        if (values.Count == 0)
        {
            return line;
        }
        // Not the assigned name itself.
        int start = 0;
        if (Assigned.Match(line) is { Success: true } assigned && values.ContainsKey(assigned.Groups[1].Value))
        {
            start = assigned.Length;
        }
        string head = line[..start];
        string rest = Name.Replace(line[start..], m =>
        {
            if (!values.TryGetValue(m.Value, out string value))
            {
                return m.Value;
            }
            return Simple.IsMatch(value) ? value : $"({value})";
        });
        // `(x)` as a whole argument or right-hand side: `float4((a + b), 1)`.
        rest = Regex.Replace(rest, @"(?<=(?:^|[(,=]\s?))\(([^()]*(?:\([^()]*\)[^()]*)*)\)(?=\s*[,);])", "$1");
        return head + rest;
    }
}
