using HlslDecompiler.DirectXShaderModel;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl.FlowControl;

public class LoopStatement : IStatement
{
    // Null if unbounded
    public uint? RepeatCount { get; }

    // Run-time trip count: `loop aL, iN` where iN is a uniform, not a defi.
    public HlslTreeNode RepeatCountNode { get; set; }

    // Only `loop aL, iN` has a counter register the body can index constants by.
    public bool HasLoopCounter { get; set; }

    /// <summary>
    /// Whether the counter the header declares runs 0, 1, 2...: a rep's, or a
    /// `loop aL` whose defi starts it at 0 and steps by 1.
    /// </summary>
    public bool CountsFromZeroByOne { get; set; }

    /// <summary>The body reads the header's counter as a value (LoopCounterNode).</summary>
    public bool ReadsCounter { get; set; }

    /// <summary>Written [loop]: see <see cref="DirectXShaderModel.D3D9Instruction.HasFlowAttribute"/>.</summary>
    public bool HasLoopAttribute { get; init; }

    /// <summary>
    /// A loop over an instanced hull phase's instances: written [unroll], from which
    /// fxc makes the instanced phase again ([loop] it rejects, X3531).
    /// </summary>
    public bool IsOverInstances { get; init; }
    public IList<IStatement> Body { get; } = [];
    public IDictionary<RegisterComponentKey, HlslTreeNode> Inputs { get; }
    public IDictionary<RegisterComponentKey, HlslTreeNode> Outputs { get; }

    public bool IsParsed { get; set; } = false;

    public TempAssignmentNode Initializer { get; set; }
    public HlslTreeNode ContinueCondition { get; set; }
    public TempAssignmentNode Increment { get; set; }

    public bool IsCountedLoop => Initializer != null;

    public LoopStatement(uint? repeatCount, IDictionary<RegisterComponentKey, HlslTreeNode> inputs)
    {
        RepeatCount = repeatCount;
        Inputs = inputs.ToDictionary();
        Outputs = inputs.ToDictionary();
    }

    /// <summary>
    /// None are named: initializer and increment are assignments themselves, the
    /// condition is a predicate (<see cref="IStatement.NamedHeldNodes"/>), and the
    /// trip count is read by the loop before it starts.
    /// </summary>
    public IEnumerable<HeldSlot> HeldSlots =>
    [
        HeldSlot.WrittenAgain(() => Initializer),
        HeldSlot.WrittenAgain(() => ContinueCondition),
        HeldSlot.WrittenAgain(() => Increment),
        HeldSlot.WrittenAgain(() => RepeatCountNode),
    ];
}
