using NUnit.Framework;

namespace HlslDecompiler.Tests.Interpreter;

[TestFixture]
public class TextureTests
{
    // A long reflection vector met a one-ulp difference in its coordinate with a
    // different sample, though hardware reads only the direction.
    [Test]
    public void ACubeMapReadsOnlyTheDirection()
    {
        float[] near = Texture.Sample(3, [0.25f, -0.5f, 1, 0], 3, cube: true);
        float[] far = Texture.Sample(3, [11914.6475f, -23829.295f, 47658.59f, 0], 3, cube: true);
        float[] opposite = Texture.Sample(3, [-0.25f, 0.5f, -1, 0], 3, cube: true);

        Assert.That(far, Is.EqualTo(near).Within(1e-6f));
        Assert.That(opposite, Is.Not.EqualTo(near).Within(1e-3f));
    }

    [Test]
    public void AVolumeTextureReadsTheCoordinate()
    {
        Assert.That(Texture.Sample(3, [0.5f, 0.5f, 0.5f, 0], 3),
            Is.Not.EqualTo(Texture.Sample(3, [1, 1, 1, 0], 3)).Within(1e-3f));
    }
}
