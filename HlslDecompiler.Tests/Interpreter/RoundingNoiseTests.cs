using HlslDecompiler.DirectXShaderModel;
using NUnit.Framework;
using static HlslDecompiler.Tests.ShaderAssembler;

namespace HlslDecompiler.Tests.Interpreter;

// A spline through four equal control points has a tangent of rounding noise, and
// the direction a normalize gives it is any one: two correct compilations differ.
[TestFixture]
public class RoundingNoiseTests
{
    private static ShaderModel ReciprocalSquareRootOf(float value) => Assemble(ShaderType.Vertex, 3, [
        Constant(0, value, 0f, 0f, 0f),
        Declaration(DeclUsage.Position, RegisterType.Output, 0),
        Instruction(Opcode.Rsq, Destination(RegisterType.Output, 0), C(0, 0x00)),
        Instruction(Opcode.End),
    ]);

    [Test]
    public void ANormalizeOfRoundingNoiseLeavesTheTrialUndefined()
    {
        Assert.Throws<D3D10Machine.UndefinedTrialException>(() => D3D9Machine.Run(ReciprocalSquareRootOf(1e-18f), 0));
    }

    [Test]
    public void ANormalizeOfZeroStillRuns()
    {
        Assert.That(D3D9Machine.Run(ReciprocalSquareRootOf(0f), 0)["POSITION"][0], Is.EqualTo(float.PositiveInfinity));
    }
}
