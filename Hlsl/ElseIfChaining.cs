using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// An else whose block is one if and its own else branches,
/// <code>
/// } else {
///     if (t0 == 2) {
///         ...
///     } else {
///         ...
///     }
/// }
/// </code>
/// is `} else if (t0 == 2) {`, the inner chain a level out: fxc's nested
/// if_z/else of a switch or a run of tests reads as one flat chain. The same
/// program to fxc; only where nothing (an attribute) stands before the if.
/// </summary>
public static class ElseIfChaining
{
    private static readonly Regex Else = new(@"^(\t*)\} else \{$", RegexOptions.Compiled);
    private static readonly Regex If = new(@"^(\t*)if \(.*\) \{$", RegexOptions.Compiled);

    public static string Chain(string text)
    {
        List<string> lines = [.. text.Split("\r\n")];
        for (int i = 0; i + 1 < lines.Count; i++)
        {
            if (Else.Match(lines[i]) is not { Success: true } opening)
            {
                continue;
            }
            string indent = opening.Groups[1].Value;
            string inner = indent + "\t";
            if (If.Match(lines[i + 1]) is not { Success: true } test || test.Groups[1].Value != inner)
            {
                continue;
            }
            // The inner chain ends at the first line at its indent that closes it;
            // the outer else's brace must come right after.
            int end = -1;
            for (int j = i + 2; j < lines.Count; j++)
            {
                if (lines[j] == inner + "}")
                {
                    end = j;
                    break;
                }
                if (!lines[j].StartsWith(inner + "\t", System.StringComparison.Ordinal)
                    && !lines[j].StartsWith(inner + "} else", System.StringComparison.Ordinal)
                    && lines[j].Length != 0)
                {
                    break;
                }
            }
            if (end < 0 || end + 1 >= lines.Count || lines[end + 1] != indent + "}")
            {
                continue;
            }
            lines[i] = indent + "} else " + lines[i + 1][inner.Length..];
            for (int j = i + 2; j <= end; j++)
            {
                if (lines[j].StartsWith('\t'))
                {
                    lines[j] = lines[j][1..];
                }
            }
            lines.RemoveAt(end + 1);
            lines.RemoveAt(i + 1);
            // The chain just made may itself end in an else to chain.
            i--;
        }
        return string.Join("\r\n", lines);
    }
}
