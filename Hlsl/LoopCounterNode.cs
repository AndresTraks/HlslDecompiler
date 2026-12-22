namespace HlslDecompiler.Hlsl;

// The aL loop register; its name is the enclosing loop's variable, supplied by
// the writer when compiling.
public class LoopCounterNode : HlslTreeNode, IHasComponentIndex
{
    public int ComponentIndex => 0;

    /// <summary>
    /// The rerolled loop this counts, named by it: a grid's rows and columns
    /// are two counters in one body. Null for the enclosing loop's variable.
    /// </summary>
    public RerolledLoop Loop { get; init; }

    public override string ToString()
    {
        return "aL";
    }
}
