using HlslDecompiler.DirectXShaderModel;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl.FlowControl;

/// <summary>
/// `buffer.IncrementCounter();` whose result nothing reads: the call still moves
/// the counter, so it is written for itself where the bytecode made it.
/// </summary>
public class CounterCallStatement : IStatement
{
    public BufferCounterNode Counter { get; }
    public IDictionary<RegisterComponentKey, HlslTreeNode> Inputs { get; }
    public IDictionary<RegisterComponentKey, HlslTreeNode> Outputs { get; }

    public CounterCallStatement(BufferCounterNode counter, IDictionary<RegisterComponentKey, HlslTreeNode> inputs)
    {
        Counter = counter;
        Inputs = inputs.ToDictionary();
        Outputs = inputs.ToDictionary();
    }

    public IEnumerable<HeldSlot> HeldSlots => [HeldSlot.WrittenAgain(() => Counter)];
}
