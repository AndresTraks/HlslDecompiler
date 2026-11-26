using HlslDecompiler.DirectXShaderModel;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl.FlowControl;

public class AssignmentStatement : IStatement
{
    public IDictionary<RegisterComponentKey, HlslTreeNode> Inputs { get; }
    public IDictionary<RegisterComponentKey, HlslTreeNode> Outputs { get; }

    /// <summary>
    /// Per output, the temp assignments whose new value it reads, as in
    /// TempAssignmentNode.DependsOnNewValueOf. Taken at lowering, after which old and
    /// new value read as the same name.
    /// </summary>
    public Dictionary<RegisterComponentKey, List<TempAssignmentNode>> OutputDependsOnNewValueOf { get; } = [];

    /// <summary>
    /// Values read of a variable this statement reassigns, by a statement after it:
    /// named before it, or they would read the new value.
    /// </summary>
    public List<HlslTreeNode> OldValueReadsAfter { get; } = [];

    public AssignmentStatement(IDictionary<RegisterComponentKey, HlslTreeNode> inputs)
    {
        Inputs = inputs.ToDictionary();
        Outputs = inputs.ToDictionary();
    }

    public override string ToString()
    {
        string keys = "";
        string values = "";
        foreach (var output in Outputs)
        {
            if (keys.Length != 0) keys += ", ";
            keys += output.Key.ToString();
            if (values.Length != 0) values += ", ";
            values += output.Value.ToString();
        }
        return keys + " = " + values;
    }

    public IEnumerable<HeldSlot> HeldSlots => [];
}
