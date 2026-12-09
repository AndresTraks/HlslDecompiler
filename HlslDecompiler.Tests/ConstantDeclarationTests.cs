using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl;
using NUnit.Framework;

namespace HlslDecompiler.Tests;

/// <summary>
/// A constant array's declared length is its element count. Its window can be
/// shorter: a compiler trims the registers nothing reads off its end.
/// </summary>
[TestFixture]
public class ConstantDeclarationTests
{
    private static ShaderTypeInfo Float4Array(int elements) =>
        new(ParameterClass.Vector, ParameterType.Float, 1, 4, elements, null);

    private static string Compile(short registerCount, int elements, short registerIndex = 176) =>
        new ConstantDeclarationCompiler().Compile(new D3D9ConstantDeclaration(
            "g_Items", RegisterSet.Float4, registerIndex, registerCount, Float4Array(elements)));

    // Five elements of four registers each, the last of which reads only its
    // first: a window of 17, not 20, which would divide into elements of three.
    [Test]
    public void AWindowThatStopsInsideTheLastElementKeepsItsStrideAndLength()
    {
        var float4 = Float4Array(1);
        var element = new ShaderTypeInfo(ParameterClass.Struct, ParameterType.Void, 1, 16, 5, [
            new ShaderStructMemberInfo("a", float4),
            new ShaderStructMemberInfo("b", float4),
            new ShaderStructMemberInfo("c", float4),
            new ShaderStructMemberInfo("d", float4),
        ]);
        var declaration = new D3D9ConstantDeclaration("g_Items", RegisterSet.Float4, 176, 17, element);
        var compiler = new ConstantDeclarationCompiler();
        compiler.SetStructOrder(declaration);

        Assert.That(declaration.RegistersPerElement, Is.EqualTo(4));
        Assert.That(compiler.Compile(declaration), Is.EqualTo("struct1 g_Items[5] : register(c176);"));
    }

    [Test]
    public void ASingleRegisterArrayWindowNeedsNoExtension()
    {
        // Four elements in four registers: one register each, and the window
        // is exactly them.
        Assert.That(Compile(4, 4), Is.EqualTo("float4 g_Items[4] : register(c176);"));
    }

    [Test]
    public void AWindowOfOneElementIsNoArray()
    {
        Assert.That(Compile(4, 1, 216), Is.EqualTo("float4 g_Items : register(c216);"));
    }
}
