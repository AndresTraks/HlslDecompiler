namespace HlslDecompiler.Tests.Interpreter;

/// <summary>
/// The machines run one pixel, with no neighbours to take a difference from, so a
/// derivative is modelled as a fixed multiple of its operand, a different one
/// across and down. That keeps what fxc may rely on - the derivative of a sum
/// is the sum of the derivatives, a uniform factor moves out - while ddx, ddy,
/// fwidth and their mistakes for one another give different values, which a
/// zero did not: every derivative agreed with every other. Coarse and fine are
/// modelled alike.
/// </summary>
public static class Derivatives
{
    public static float AcrossOf(float value) => 0.375f * value;

    public static float DownOf(float value) => -0.625f * value;
}
