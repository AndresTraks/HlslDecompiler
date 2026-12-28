using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// A structured element's matrix multiplied in more than one statement, named
/// once after its member: `float4x4 world = instances[i.sv_instanceid].world;`.
/// fxc loads the matrix again for each `mul` that names the element, where the
/// source read it once into a local (an instance's position and normal). A
/// buffer of matrices names its element after the buffer: `instance`.
/// </summary>
internal static class StructuredMatrixNaming
{
    private static readonly Regex Struct = new(
        @"^struct (\w+)\r\n\{\r\n((?:\t[^\r\n]*\r\n)*)\};", RegexOptions.Multiline);
    private static readonly Regex MatrixMember = new(
        @"^\t(?:row_major |column_major )?((?:float|half|min16float|double)[1-4]x[1-4]) (\w+);", RegexOptions.Multiline);
    private static readonly Regex MatrixType = new(@"^(?:row_major |column_major )?((?:float|half|min16float|double)[1-4]x[1-4])$");
    // Only read-only buffers: a store into the element between reads changes it.
    private static readonly Regex Buffer = new(@"(?<!RW)\bStructuredBuffer<([\w ]+)> (\w+)\b");
    private static readonly Regex Identifier = new(@"(?<![.\w])[A-Za-z_]\w*");

    public static string Name(string text)
    {
        var members = new Dictionary<string, List<(string Type, string Name)>>();
        foreach (Match match in Struct.Matches(text))
        {
            members[match.Groups[1].Value] = [.. MatrixMember.Matches(match.Groups[2].Value)
                .Select(member => (member.Groups[1].Value, member.Groups[2].Value))];
        }
        foreach (Match buffer in Buffer.Matches(text))
        {
            string bufferName = buffer.Groups[2].Value;
            if (MatrixType.Match(buffer.Groups[1].Value) is { Success: true } matrix)
            {
                string singular = bufferName.Length > 1 && bufferName.EndsWith('s') ? bufferName[..^1] : bufferName + "Element";
                text = NameReads(text, bufferName, matrix.Groups[1].Value, null, singular);
                continue;
            }
            if (!members.TryGetValue(buffer.Groups[1].Value, out var matrices))
            {
                continue;
            }
            foreach ((string type, string member) in matrices)
            {
                text = NameReads(text, bufferName, type, member, member);
            }
        }
        return text;
    }

    private static string NameReads(string text, string buffer, string type, string member, string name)
    {
        // An element at an index of one level of brackets: `instances[ids[i]]`.
        string memberPath = member == null ? "" : $@"\.{Regex.Escape(member)}\b";
        var read = new Regex($@"(?<![.\w]){Regex.Escape(buffer)}\[((?:[^\[\]]|\[[^\[\]]*\])*)\]{memberPath}(?![.\w])");
        // The name is free outside the structs' members and away from a `.`.
        if (Regex.IsMatch(Struct.Replace(text, ""), $@"(?<![.\w]){Regex.Escape(name)}\b"))
        {
            return text;
        }
        List<string> lines = [.. text.Split("\r\n")];
        foreach (string element in lines.SelectMany(line => read.Matches(line).Select(m => m.Value)).Distinct().ToList())
        {
            int[] uses = [.. Enumerable.Range(0, lines.Count).Where(k => lines[k].Contains(element, StringComparison.Ordinal))];
            if (uses.Length < 2)
            {
                continue;
            }
            // Read as a whole matrix at least twice, not only by rows or lanes
            // (`transpose(m)[1]`, `m._m00_m10`): each of those is a load of its own,
            // named or not.
            var whole = new Regex($@"(?<!transpose\(){Regex.Escape(element)}(?![\[.])");
            if (uses.Sum(k => whole.Matches(lines[k]).Count) < 2)
            {
                continue;
            }
            int first = uses[0];
            int last = uses[^1];
            int depth = Depth(lines[first]);
            // In one block: no line between leaves it, so the name is in scope at each.
            if (depth == 0 || Enumerable.Range(first, last - first + 1).Any(k => lines[k].Length != 0 && Depth(lines[k]) < depth)
                || Enumerable.Range(first, last - first + 1).Any(k => lines[k].TrimStart('\t').StartsWith('}')
                    && Depth(lines[k]) <= depth))
            {
                continue;
            }
            // Nor is what indexes it written in between.
            string index = read.Match(element).Groups[1].Value;
            string[] names = [.. Identifier.Matches(index).Select(m => m.Value).Distinct()];
            if (Enumerable.Range(first, last - first + 1).Any(k => names.Any(n => Assigns(lines[k], n))))
            {
                continue;
            }
            for (int k = first; k <= last; k++)
            {
                lines[k] = lines[k].Replace(element, name, StringComparison.Ordinal);
            }
            lines.Insert(first, $"{new string('\t', depth)}{type} {name} = {element};");
            return string.Join("\r\n", lines);
        }
        return text;
    }

    private static int Depth(string line) => line.Length - line.TrimStart('\t').Length;

    private static bool Assigns(string line, string name) =>
        Regex.IsMatch(line, $@"(?<![.\w]){Regex.Escape(name)}(?:\.\w+|\[[^\]]*\])?\s*(?:[-+*/%&|^]|<<|>>)?=(?!=)")
        || Regex.IsMatch(line, $@"(?<![.\w]){Regex.Escape(name)}\s*(?:\+\+|--)|(?:\+\+|--)\s*{Regex.Escape(name)}\b");
}
