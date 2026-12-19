using HlslDecompiler.DirectXShaderModel;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl.FlowControl;

public class IfStatement : IStatement
{
    public HlslTreeNode[] Comparison { get; }
    public IList<IStatement> TrueBody { get; set; } = [];
    public IList<IStatement> FalseBody { get; set; }
    public IDictionary<RegisterComponentKey, HlslTreeNode> Inputs { get; }
    public IDictionary<RegisterComponentKey, HlslTreeNode> Outputs { get; }

    /// <summary>Written [branch]: see <see cref="DirectXShaderModel.D3D9Instruction.HasFlowAttribute"/>.</summary>
    public bool HasBranchAttribute { get; init; }

    public bool IsTrueParsed { get; set; } = false;

    /// <summary>
    /// The else holds only the zero an `if_nz` register holds where the body is
    /// skipped; dropped where nothing reads it.
    /// </summary>
    public bool IsZeroElse { get; set; }
    public bool IsParsed { get; set; } = false;

    public IfStatement(HlslTreeNode[] comparison, IDictionary<RegisterComponentKey, HlslTreeNode> inputs)
    {
        Comparison = comparison;
        Inputs = inputs.ToDictionary();
        Outputs = inputs.ToDictionary();
    }

    public override string ToString()
    {
        return "if (" + string.Join(", ", Comparison.Select(c => c.ToString())) + ")";
    }

    /// <summary>A predicate is written out again rather than named: see <see
    /// cref="IStatement.NamedHeldNodes"/>.</summary>
    public IEnumerable<HeldSlot> HeldSlots => [HeldSlot.WrittenAgain(() => Comparison)];
}
