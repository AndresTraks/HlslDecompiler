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
    public LiteralTable(string name, IReadOnlyList<float> values)
    {
        Name = name;
        Values = values;
    }

    public string Name { get; set; }

    public IReadOnlyList<float> Values { get; }

    // In the layout WithoutUnreadTables recognizes, so a table no loop kept is dropped.
    public string Declaration => $"static const float {Name}[{Values.Count}] =\r\n{{\r\n"
        + $"\t{string.Join(", ", Values.Select(Util.ConstantFormatter.FormatLiteral))}\r\n}};\r\n\r\n";
}

/// <summary>
/// An element of a <see cref="LiteralTable"/>: `weights[i + 4]`.
/// </summary>
public sealed class LiteralTableNode : HlslTreeNode, IHasComponentIndex
{
    public LiteralTableNode(LiteralTable table, HlslTreeNode index)
    {
        Table = table;
        AddInput(index);
    }

    public LiteralTable Table { get; }

    public HlslTreeNode Index => Inputs[0];

    public int ComponentIndex => 0;

    public override string ToString()
    {
        return $"{Table.Name}[{Index}]";
    }
}
