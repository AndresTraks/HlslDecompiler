using System.Linq;
using System.Text.RegularExpressions;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// A vector built of one matrix row's elements, `float4(dq[i][0][3], dq[i][0][0],
/// dq[i][0][1], dq[i][0][2])`, is that row swizzled: `dq[i][0].wxyz`. A column
/// major matrix keeps a row's elements in registers of their own, so fxc reads
/// them lane by lane, and the lanes come back as elements. Indexing a matrix
/// takes a row whatever its packing, so the swizzle reads the same elements.
/// </summary>
public static class MatrixRowSwizzles
{
    // A matrix name, an index of it (without nested brackets), a literal row and
    // a literal column.
    private const string Element = @"([A-Za-z_][\w.]*(?:\[[^\[\]]+\])?)\[(\d)\]\[(\d)\]";

    private static readonly Regex Constructor = new(
        $@"\b(float|int|uint|half|double)([234])\(({Element}(?:, {Element})+)\)", RegexOptions.Compiled);

    private static readonly Regex OneElement = new($"^{Element}$", RegexOptions.Compiled);

    public static string Swizzle(string text)
    {
        return Constructor.Replace(text, match =>
        {
            int width = int.Parse(match.Groups[2].Value);
            string[] lanes = match.Groups[3].Value.Split(", ");
            Match[] elements = [.. lanes.Select(lane => OneElement.Match(lane))];
            if (lanes.Length != width || elements.Any(e => !e.Success)
                || elements.Any(e => e.Groups[1].Value != elements[0].Groups[1].Value
                    || e.Groups[2].Value != elements[0].Groups[2].Value))
            {
                return match.Value;
            }
            string swizzle = string.Concat(elements.Select(e => "xyzw"[int.Parse(e.Groups[3].Value)]));
            return $"{elements[0].Groups[1].Value}[{elements[0].Groups[2].Value}].{swizzle}";
        });
    }
}
