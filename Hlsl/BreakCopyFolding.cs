using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// A loop's last value computed in one variable and copied into the one the loop
/// carries on both ways out, the break and the next round: fxc's `mad r2, ...;
/// if_nz ... mov r1, r2; break; endif; mov r1, r2`, written from the text
/// <code>
/// t2 = t2 * (1 - t0.w) + t0;
/// if (t2.w &gt; 0.99) {
///     t0 = t2;
///     break;
/// }
/// t0 = t2;
/// </code>
/// is the carried variable assigned and tested: `t0 = t2 * (1 - t0.w) + t0; if
/// (t0.w &gt; 0.99) { break; }`. fxc compiles both alike. Only at the end of a
/// loop's body, with the copied variable declared in it, so nothing after the
/// loop reads it, and a test that does not read the carried one.
/// </summary>
public static class BreakCopyFolding
{
    private static readonly Regex Assignment = new(@"^(\s*)([A-Za-z_]\w*) = (.+);$", RegexOptions.Compiled);
    private static readonly Regex If = new(@"^(\s*)if \((.+)\) \{$", RegexOptions.Compiled);
    private static readonly Regex LoopHeader = new(@"^\s*(for|while) \(.*\) \{$|^\s*do \{$", RegexOptions.Compiled);

    public static string Fold(string text)
    {
        List<string> lines = [.. text.Split("\r\n")];
        for (int i = 0; i + 6 < lines.Count; i++)
        {
            if (Assignment.Match(lines[i]) is not { Success: true } computed)
            {
                continue;
            }
            string indent = computed.Groups[1].Value;
            string copied = computed.Groups[2].Value;
            if (indent.Length == 0
                || If.Match(lines[i + 1]) is not { Success: true } test || test.Groups[1].Value != indent
                || Assignment.Match(lines[i + 2]) is not { Success: true } breakCopy
                || breakCopy.Groups[1].Value != indent + "\t" || breakCopy.Groups[3].Value != copied
                || lines[i + 3] != indent + "\tbreak;"
                || lines[i + 4] != indent + "}"
                || lines[i + 5] != $"{indent}{breakCopy.Groups[2].Value} = {copied};"
                || lines[i + 6] != indent[..^1] + "}")
            {
                continue;
            }
            string carried = breakCopy.Groups[2].Value;
            string condition = test.Groups[2].Value;
            var copiedName = new Regex($@"\b{Regex.Escape(copied)}\b");
            if (carried == copied
                || Regex.IsMatch(condition, $@"\b{Regex.Escape(carried)}\b")
                || !copiedName.IsMatch(condition)
                || DeclaringLoop(lines, i, indent, copied) is not int header
                || copiedName.IsMatch(lines[header]))
            {
                continue;
            }
            lines[i] = $"{indent}{carried} = {computed.Groups[3].Value};";
            lines[i + 1] = $"{indent}if ({copiedName.Replace(condition, carried)}) {{";
            lines.RemoveAt(i + 5);
            lines.RemoveAt(i + 2);
        }
        return string.Join("\r\n", lines);
    }

    // The header of the loop whose body, at this indent, declares the variable
    // above the line; null if the body is not a loop's or declares it nowhere.
    private static int? DeclaringLoop(List<string> lines, int line, string indent, string name)
    {
        var declaration = new Regex($@"^{Regex.Escape(indent)}[A-Za-z_]\w* {Regex.Escape(name)}( =|;)");
        bool declared = false;
        for (int k = line - 1; k >= 0; k--)
        {
            if (lines[k].StartsWith(indent, System.StringComparison.Ordinal) || lines[k].Length == 0)
            {
                declared |= declaration.IsMatch(lines[k]);
                continue;
            }
            return declared && LoopHeader.IsMatch(lines[k])
                && lines[k].StartsWith(indent[..^1], System.StringComparison.Ordinal)
                ? k
                : null;
        }
        return null;
    }
}
