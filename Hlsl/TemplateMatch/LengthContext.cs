namespace HlslDecompiler.Hlsl.TemplateMatch;

public class LengthContext : IGroupContext
{
    public LengthContext(GroupNode value)
    {
        Value = value;
    }

    public GroupNode Value { get; private set; }

    public bool IsReciprocalRoot { get; init; }

    public HlslTreeNode FoldedRadicand { get; init; }
}
