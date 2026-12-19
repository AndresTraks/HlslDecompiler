using System.Collections.Generic;

namespace HlslDecompiler.Hlsl;

public class TempAssignmentNode : HlslTreeNode, IHasComponentIndex
{
    public TempAssignmentNode(TempVariableNode tempVariable, HlslTreeNode value)
    {
        AddInput(value);
        TempVariable = tempVariable;
    }

    public TempVariableNode TempVariable
    {
        get => _tempVariable;
        set
        {
            _tempVariable = value;
            value?.WritingInstructions.Add(Value.SourceInstruction);
        }
    }

    private TempVariableNode _tempVariable;

    public HlslTreeNode Value => Inputs[0];
    public int ComponentIndex => TempVariable.ComponentIndex;

    public bool IsReassignment { get; set; } = false;
    
    /// <summary>
    /// Assignments whose new value this one reads, rather than the register's old
    /// value. Recorded before lowering, the only time the two are distinguishable.
    /// </summary>
    public List<TempAssignmentNode> DependsOnNewValueOf { get; } = [];

    /// <summary>
    /// The nodes that read this assignment's new value through its variable,
    /// recorded as they are rewired: a name the writer takes for one of them later
    /// wants the assignment first, which the variable alone cannot tell.
    /// </summary>
    public HashSet<HlslTreeNode> NewValueReaders { get; } = NewNodeSet();

    /// <summary>
    /// For a loop's backedge assignment, the body's reads of the value before it:
    /// one statement can read both (`s = 0.5 * s; d = c * s_old + d - s`), and no
    /// order of the two assignments gives each read its value.
    /// </summary>
    public HashSet<HlslTreeNode> OldValueReaders { get; } = NewNodeSet();

    public override string ToString()
    {
        return $"{TempVariable} = {Value}";
    }
}
