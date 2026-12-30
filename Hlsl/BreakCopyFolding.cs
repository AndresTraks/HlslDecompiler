using System.Collections.Generic;
using System.Linq;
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
        FoldDeclaredCopies(lines);
        return string.Join("\r\n", lines);
    }

    /// <summary>
    /// The same copies of a value the body declares, where the test does not read
    /// it: a march's step,
    /// <code>
    /// float2 t6 = t5 - t0;
    /// ...
    /// if (t4 &gt;= 1) {
    ///     t5 = t6;
    ///     break;
    /// }
    /// t5 = t6;
    /// </code>
    /// is the carried variable stepped where the value is declared, `t5 -= t0;`,
    /// and read by its own name after. Only where nothing between reads the
    /// carried variable, which by then holds the new value.
    /// </summary>
    private static void FoldDeclaredCopies(List<string> lines)
    {
        for (int i = 0; i + 5 < lines.Count; i++)
        {
            if (If.Match(lines[i]) is not { Success: true } test
                || test.Groups[1].Value.Length == 0
                || Assignment.Match(lines[i + 1]) is not { Success: true } breakCopy)
            {
                continue;
            }
            string indent = test.Groups[1].Value;
            string carried = breakCopy.Groups[2].Value;
            string copied = breakCopy.Groups[3].Value;
            if (breakCopy.Groups[1].Value != indent + "\t"
                || !Regex.IsMatch(copied, @"^[A-Za-z_]\w*$") || carried == copied
                || lines[i + 2] != indent + "\tbreak;"
                || lines[i + 3] != indent + "}"
                || lines[i + 4] != $"{indent}{carried} = {copied};"
                || lines[i + 5] != indent[..^1] + "}")
            {
                continue;
            }
            var declaration = new Regex($@"^{Regex.Escape(indent)}[A-Za-z_]\w* {Regex.Escape(copied)} = (.+);$");
            int declared = -1;
            for (int k = i - 1; k >= 0 && lines[k].StartsWith(indent, System.StringComparison.Ordinal); k--)
            {
                if (declaration.Match(lines[k]) is { Success: true })
                {
                    declared = k;
                }
            }
            var carriedName = new Regex($@"\b{Regex.Escape(carried)}\b");
            var copiedName = new Regex($@"\b{Regex.Escape(copied)}\b");
            if (declared < 0
                || DeclaringLoop(lines, i, indent, copied) is not int header
                || copiedName.IsMatch(lines[header])
                || Enumerable(lines, declared + 1, i + 1).Any(carriedName.IsMatch))
            {
                continue;
            }
            string value = declaration.Match(lines[declared]).Groups[1].Value;
            Match step = Regex.Match(value, $@"^{Regex.Escape(carried)} ([-+*/]) (.+)$");
            lines[declared] = step.Success && IsOperand(step.Groups[2].Value)
                ? $"{indent}{carried} {step.Groups[1].Value}= {step.Groups[2].Value};"
                : $"{indent}{carried} = {value};";
            for (int k = declared + 1; k <= i; k++)
            {
                lines[k] = copiedName.Replace(lines[k], carried);
            }
            lines.RemoveAt(i + 4);
            lines.RemoveAt(i + 1);
        }
    }

    private static IEnumerable<string> Enumerable(List<string> lines, int from, int to)
    {
        for (int k = from; k < to; k++)
        {
            yield return lines[k];
        }
    }

    // Nothing an operator in front could split: `t0`, `t0.xy`, `a[i].b`, `f(x)`.
    private static bool IsOperand(string text)
    {
        return Regex.IsMatch(text, @"^[A-Za-z_]\w*(\.\w+|\[[^\[\]]*\])*$")
            || Regex.IsMatch(text, @"^[A-Za-z_]\w*\([^()]*\)$")
            || Regex.IsMatch(text, @"^\d+(\.\d+)?$");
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
