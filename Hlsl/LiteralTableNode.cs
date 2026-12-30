using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// A table of literals the writer declares for a rerolled loop: the weights fxc
/// folded into each unrolled iteration, `static const float weights[5]`.
/// </summary>
public sealed class LiteralTable
{
    public LiteralTable(string name, IReadOnlyList<float> values, int width = 1)
    {
        Name = name;
        Values = values;
        Width = width;
    }

    public string Name { get; set; }

    public IReadOnlyList<float> Values { get; }

    // Literals to an element: a table of float2 offsets has 2, row after row in Values.
    public int Width { get; }

    // In the layout WithoutUnreadTables recognizes, so a table no loop kept is dropped.
    public string Declaration => Width == 1
        ? $"static const float {Name}[{Values.Count}] =\r\n{{\r\n"
            + $"\t{string.Join(", ", Values.Select(Util.ConstantFormatter.FormatLiteral))}\r\n}};\r\n\r\n"
        : $"static const float{Width} {Name}[{Values.Count / Width}] =\r\n{{\r\n"
            + string.Concat(Enumerable.Range(0, Values.Count / Width).Select(row => $"\tfloat{Width}("
                + string.Join(", ", Values.Skip(row * Width).Take(Width).Select(Util.ConstantFormatter.FormatLiteral))
                + (row == Values.Count / Width - 1 ? ")\r\n" : "),\r\n")))
            + "};\r\n\r\n";
}

/// <summary>
/// An element of a <see cref="LiteralTable"/>: `weights[i + 4]`.
/// </summary>
public sealed class LiteralTableNode : HlslTreeNode, IHasComponentIndex
{
    public LiteralTableNode(LiteralTable table, HlslTreeNode index, int component = 0)
    {
        Table = table;
        ComponentIndex = component;
        AddInput(index);
    }

    public LiteralTable Table { get; }

    public HlslTreeNode Index => Inputs[0];

    // The element's component, in a table of vectors.
    public int ComponentIndex { get; }

    public override string ToString()
    {
        return $"{Table.Name}[{Index}]";
    }
}
