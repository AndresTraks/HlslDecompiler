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
}
