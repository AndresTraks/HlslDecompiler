using HlslDecompiler.Hlsl;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Tests;

[TestFixture]
public class TempAssignmentOrderTests
{
    private static TempVariableNode Variable(int index)
    {
        return new TempVariableNode { DeclarationIndex = index, ComponentIndex = 0, VariableSize = 1 };
    }

    [TestCase(4)]
    [TestCase(8)]
    [TestCase(20)]
    [TestCase(40)]
    public void SortRespectsOneDependencyAmongManyUnrelated(int count)
    {
        // Unrelated pairs compare equal, so "equal" is non-transitive and a
        // comparison sort may misplace the one real dependency.
        var shared = Variable(0);
        var producer = new TempAssignmentNode(shared, new AddOperation(new ConstantNode(1), new ConstantNode(2)));
        var consumer = new TempAssignmentNode(Variable(count - 1), new MultiplyOperation(shared, new ConstantNode(5)));

        var all = new List<TempAssignmentNode> { consumer };
        for (int i = 1; i < count - 1; i++)
        {
            all.Add(new TempAssignmentNode(Variable(i), new AddOperation(new ConstantNode(i), new ConstantNode(i))));
        }
        all.Add(producer);

        var list = TempAssignmentOrder.Sort(all.Select(n => new HlslTreeNode[] { n }));

        int producerAt = list.FindIndex(g => ReferenceEquals(g[0], producer));
        int consumerAt = list.FindIndex(g => ReferenceEquals(g[0], consumer));
        TestContext.Out.WriteLine($"count {count}: producer at {producerAt}, consumer at {consumerAt}");
        Assert.That(producerAt, Is.LessThan(consumerAt),
            $"count {count}: the assignment defining the variable must be written first");
    }

    [Test]
    public void LaneReadingTheOldValueIsStaleBesideALaneWantingTheNew()
    {
        // `x = n; u = uint2(j - x, m - n);` where u.x wants x before the step and
        // u.y the step itself: u.x is stale, though the group wants the new value.
        var x = Variable(0);
        var step = new TempAssignmentNode(x, new AddOperation(x, new ConstantNode(1))) { IsReassignment = true };
        var oldLane = new TempAssignmentNode(Variable(1), new SubtractOperation(Variable(2), x));
        var newLane = new TempAssignmentNode(Variable(3), new SubtractOperation(Variable(4), x));
        newLane.DependsOnNewValueOf.Add(step);

        Assert.That(TempAssignmentOrder.ReadsStale([oldLane, newLane], [step]), Is.True);
        Assert.That(TempAssignmentOrder.ReadsStale([newLane], [step]), Is.False);
    }
}
