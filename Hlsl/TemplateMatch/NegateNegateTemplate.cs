namespace HlslDecompiler.Hlsl.TemplateMatch;

public class NegateNegateTemplate : NodeTemplate<NegateOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is NegateOperation negate && negate.Value is NegateOperation;
    }

    public override HlslTreeNode Reduce(NegateOperation node)
    {
        // Negate(Negate(x)) is x: unwrap both negations, not one.
        return ((NegateOperation)node.Value).Value;
    }
}
