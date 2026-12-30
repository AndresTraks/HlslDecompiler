using System.Text.RegularExpressions;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// A loop counted in a temp register declares the register's name in its header
/// (an int's or a uint's),
/// <code>
/// for (int t0 = 0; t0 &lt; 3; t0++) {
///     stream.Append(i[t0]);
/// }
/// </code>
/// where a loop counter reads as i, j or k (n or m where those are taken): `for (int j = 0; j &lt; 3; j++)`.
/// Only a counter nothing outside its loop names, as the first of those names
/// that nothing in the shader names yet: so an outer loop's counter is i and an
/// inner one's j, and none shadows the input struct `i`.
/// </summary>
public static class CounterNaming
{
    private static readonly Regex Binding = new(@"\bregister\([^)]*\)", RegexOptions.Compiled);
    private static readonly Regex Header = new(@"for \((?:int|uint) (t\d+) = ", RegexOptions.Compiled);

    public static string Name(string text)
    {
        for (int from = 0; Header.Match(text, from) is { Success: true } header; )
        {
            string counter = header.Groups[1].Value;
            int end = LoopEnd(text, header.Index);
            if (end < 0)
            {
                break;
            }
            Regex named = Word(counter);
            string loop = text[header.Index..end];
            // A binding names registers, not variables: `register(t0)` is no read.
            string variables = Binding.Replace(text, binding => new string(' ', binding.Length));
            if (named.IsMatch(variables[..header.Index]) || named.IsMatch(variables, end))
            {
                from = header.Index + header.Length;
                continue;
            }
            string name = FreeName(text);
            text = text[..header.Index] + named.Replace(loop, name) + text[end..];
            from = header.Index + header.Length;
        }
        return text;
    }

    // Past the brace closing the loop's body.
    private static int LoopEnd(string text, int header)
    {
        int open = text.IndexOf('{', header);
        if (open < 0)
        {
            return -1;
        }
        int depth = 0;
        for (int i = open; i < text.Length; i++)
        {
            if (text[i] == '{')
            {
                depth++;
            }
            else if (text[i] == '}' && --depth == 0)
            {
                return i + 1;
            }
        }
        return -1;
    }

    // Past i, j and k, the names of a count; a numbered i only past those.
    private static readonly string[] Names = ["i", "j", "k", "n", "m"];

    private static string FreeName(string text)
    {
        for (int depth = 0; ; depth++)
        {
            string name = depth < Names.Length ? Names[depth] : $"i{depth}";
            if (!Word(name).IsMatch(text))
            {
                return name;
            }
        }
    }

    private static Regex Word(string name) => new($@"\b{name}\b");
}
