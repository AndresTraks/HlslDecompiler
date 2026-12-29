using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// A loop summing into a copy of a variable that the copy is then written back to:
/// a rerolled sum started from a value an outer loop carries,
/// <code>
/// float4 t2 = t0;
/// [unroll]
/// for (int j = 0; j &lt; 8; j++) {
///     t2 += a[j] * b[j];
/// }
/// t0 = t2;
/// </code>
/// is the loop summing into the variable itself: `for (...) { t0 += a[j] * b[j]; }`.
/// Only where the loop does not read the variable, and nothing after it reads
/// the copy.
/// </summary>
public static class AccumulatorFolding
{
    private static readonly Regex Copy = new(@"^(\t+)[A-Za-z_]\w* ([A-Za-z_]\w*) = ([A-Za-z_]\w*);$", RegexOptions.Compiled);
    private static readonly Regex LoopHeader = new(@"^(for|while) \(.*\) \{$", RegexOptions.Compiled);

    public static string Fold(string text)
    {
        List<string> lines = [.. text.Split("\r\n")];
        for (int i = 0; i < lines.Count; i++)
        {
            if (Copy.Match(lines[i]) is not { Success: true } copy)
            {
                continue;
            }
            string indent = copy.Groups[1].Value;
            string sum = copy.Groups[2].Value;
            string carried = copy.Groups[3].Value;
            int header = i + 1;
            if (header < lines.Count && lines[header].StartsWith(indent + "[", System.StringComparison.Ordinal))
            {
                header++;
            }
            if (header >= lines.Count || !lines[header].StartsWith(indent, System.StringComparison.Ordinal)
                || !LoopHeader.IsMatch(lines[header][indent.Length..]))
            {
                continue;
            }
            int close = lines.FindIndex(header + 1, line => line == indent + "}"
                || line.Length <= indent.Length || !line.StartsWith(indent + "\t", System.StringComparison.Ordinal));
            if (close < 0 || lines[close] != indent + "}" || close + 1 >= lines.Count
                || lines[close + 1] != $"{indent}{carried} = {sum};")
            {
                continue;
            }
            var sumName = new Regex($@"\b{Regex.Escape(sum)}\b");
            var carriedName = new Regex($@"\b{Regex.Escape(carried)}\b");
            bool readsCarried = false;
            for (int k = header; k < close && !readsCarried; k++)
            {
                readsCarried = carriedName.IsMatch(lines[k]);
            }
            bool readAfter = false;
            for (int k = close + 2; k < lines.Count && !readAfter; k++)
            {
                readAfter = sumName.IsMatch(lines[k]);
            }
            if (readsCarried || readAfter || sum == carried)
            {
                continue;
            }
            for (int k = header; k < close; k++)
            {
                lines[k] = sumName.Replace(lines[k], carried);
            }
            lines.RemoveAt(close + 1);
            lines.RemoveAt(i);
        }
        return string.Join("\r\n", lines);
    }
}
