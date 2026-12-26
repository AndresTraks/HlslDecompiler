using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HlslDecompiler.Tests;

/// <summary>
/// The recompiled decompilation declares what the original does: buffer layout,
/// bindings, signatures, interfaces, and declarations like interpolation and thread
/// groups. The equivalence machine names inputs, so it cannot see these.
/// </summary>
[TestFixture]
[Category("Recompile")]
// Each case writes to its own path and shares nothing.
[Parallelizable(ParallelScope.All)]
public class ReflectionEquivalenceTests
{
    // A listed writer that starts declaring the same fails, so its entry gets removed.
    private static readonly Dictionary<string, (string Writer, string Reason)[]> KnownDifferences = new()
    {
        ["ps_3_0/lights_skipped_up_to_a_uniform_count"] = [("ast",
            "count is reflected as the float it is compared with alone, not also "
            + "as the int the loop's rep counts by: written `while (t0 < count)`, "
            + "the counter its continues step twice, fxc cannot count the loop by "
            + "count and gives its rep 255, which ends it no sooner. With its own "
            + "counter in the header, the break the original has as one break_ge "
            + "costs an if and two instructions more.")],
        ["ps_5_0/resource_in_struct_and_namespace"] = [("ast",
            "The struct's reflected type counts the texture it held as a member (1x2); "
            + "the texture is declared outside, as material_albedo, since the "
            + "reflected path material.albedo is no identifier, so the struct keeps "
            + "only its float (1x1). Its offset, size and members are the same."),
            ("instruction", "As for the AST writer: the texture is declared outside the struct.")],
        ["ps_2_0/partial_precision_output_copy"] = [("instruction",
            "The inputs t1-t3 are declared dcl where the original's were dcl_pp. The "
            + "instruction writer declares r0 a float4, as the texture fetch into it is "
            + "full precision, and multiplies the inputs by its lanes; fxc, finding a "
            + "full-precision use of each input, declares them full precision. The AST "
            + "writer names the half values and declares the same.")],
        ["ps_3_0/partial_precision_input"] = [("instruction",
            "The input t1 is declared dcl_texcoord1 where the original's was "
            + "dcl_texcoord1_pp. Its one read is a dp3_pp against a constant, which "
            + "the original cast half; the instruction writer writes the constant "
            + "as it is, and fxc, finding a full-precision read of the input, "
            + "declares it full precision. The AST writer casts the constant and "
            + "declares the same.")],
        ["ps_3_0/half_view_shared"] = [("instruction",
            "The input t1 is declared dcl_texcoord1 where the original's was "
            + "dcl_texcoord1_pp. Its reads are _pp dot products against r0 and r2, "
            + "which the instruction writer declares float4 for their full-precision "
            + "lanes, so fxc finds full-precision reads of the input. The AST writer "
            + "declares the normalized vectors half and keeps the dcl_pp.")],
        ["ps_3_0/half_normals_full_dot"] = [("instruction",
            "The inputs t1-t3 are declared dcl where the original's were dcl_pp. "
            + "Each is multiplied by a lane of r0, which the instruction writer "
            + "declares float4 as the texture fetch into it is full precision, so fxc "
            + "finds full-precision reads of them. The AST writer names the half "
            + "bump vector and keeps the dcl_pp.")],
        ["ps_3_0/half_vector_of_half_view"] = [("instruction",
            "The input t1 is declared dcl_texcoord1 where the original's was "
            + "dcl_texcoord1_pp. It is multiplied by a lane of r0 and added to a "
            + "constant, and the instruction writer declares r0 float4, so fxc finds a "
            + "full-precision read of it. The AST writer normalizes the half input and "
            + "keeps the dcl_pp.")],
        ["hs_5_0/patch_semantic_index"] = [("ast",
            "Two fork phases where the original had six. The patch constants b210 and "
            + "b120 are a weighted sum of two control points each, written as one "
            + "vector expression apiece, and fxc compiles the pair as one phase run "
            + "twice - dcl_hs_fork_phase_instance_count 2, the second point indexed by "
            + "the instance - where the original had a phase per component. The "
            + "equivalence tier shows the same values come out."),
            ("instruction",
            "The same merge of the b210 and b120 phases, from the instruction writer's "
            + "phase-by-phase copy of them: fxc finds the six alike and runs one "
            + "phase per component twice.")],
    };

    public static IEnumerable<TestCaseData> Shaders()
    {
        foreach (TestCaseData data in RecompileTests.Shaders())
        {
            yield return new TestCaseData(data.Arguments)
                .SetName($"ReflectionEquivalent({data.Arguments[0]},{data.Arguments[1]})");
        }
    }

    [TestCaseSource(nameof(Shaders))]
    public void DecompiledOutputDeclaresTheSame(string profile, string baseFilename)
    {
        if (!ShaderCompiler.IsAvailable)
        {
            Assert.Ignore(ShaderCompiler.UnavailableMessage);
        }
        if (profile.StartsWith("ps_1_"))
        {
            Assert.Ignore("A ps_1_x shader declares nothing to compare against its ps_2_0 recompile.");
        }

        ShaderModel original = RecompileTests.ReadShaderModel(
            Path.Combine("CompiledShaders", profile, baseFilename + ".fxc"));
        List<string> expected = ReflectionSnapshot.Lines(original);

        var differences = new List<(string Writer, string Message)>();
        int compared = 0;
        foreach ((string writer, Func<ShaderModel, HlslWriter> create) in Writers())
        {
            ShaderModel recompiled = Recompile(profile, baseFilename, writer, create, original);
            if (recompiled == null)
            {
                continue;
            }
            compared++;
            List<string> actual = ReflectionSnapshot.Lines(recompiled);
            foreach (string missing in Except(expected, actual))
            {
                differences.Add((writer, $"The {writer} writer's output lacks: {missing}"));
            }
            foreach (string extra in Except(actual, expected))
            {
                differences.Add((writer, $"The {writer} writer's output adds: {extra}"));
            }
        }

        if (compared == 0)
        {
            Assert.Ignore("Neither writer's output could be recompiled.");
        }

        string key = $"{profile}/{baseFilename}";
        List<string> unexpected = [.. differences.Select(d => d.Message)];
        if (KnownDifferences.TryGetValue(key, out (string Writer, string Reason)[] known))
        {
            foreach ((string writer, _) in known)
            {
                Assert.That(differences.Any(d => d.Writer == writer), Is.True,
                    $"The {writer} writer's output for {key} now declares the same. "
                    + $"Remove it from {nameof(KnownDifferences)}.");
            }
            unexpected = [.. differences
                .Where(d => !known.Any(k => k.Writer == d.Writer))
                .Select(d => d.Message)];
        }

        Assert.That(unexpected, Is.Empty, string.Join(Environment.NewLine, unexpected));

        if (known != null)
        {
            Assert.Ignore(string.Join(" ",
                known.Select(k => $"Known difference in the {k.Writer} writer: {k.Reason}")));
        }
    }

    // Multiset difference.
    internal static IEnumerable<string> Except(List<string> lines, List<string> other)
    {
        var remaining = other.GroupBy(l => l).ToDictionary(g => g.Key, g => g.Count());
        foreach (string line in lines)
        {
            if (remaining.TryGetValue(line, out int count) && count > 0)
            {
                remaining[line] = count - 1;
                continue;
            }
            yield return line;
        }
    }

    private static IEnumerable<(string Name, Func<ShaderModel, HlslWriter> Create)> Writers()
    {
        yield return ("ast", s => new HlslAstWriter(s));
        yield return ("instruction", s => new HlslSimpleWriter(s));
    }

    /// <returns>The recompiled shader, or null if this writer's output is not usable.</returns>
    private static ShaderModel Recompile(string profile, string baseFilename, string writer,
        Func<ShaderModel, HlslWriter> create, ShaderModel original)
    {
        string hlslFilename = Path.Combine("ReflectionEquivalence", profile + "_" + writer, baseFilename + ".fx");
        string objectFilename = Path.ChangeExtension(hlslFilename, ".fxo");
        FileUtil.MakeFolder(hlslFilename);
        try
        {
            create(original).Write(hlslFilename);
        }
        catch (Exception)
        {
            // Decompilation failures are the other tests' business.
            return null;
        }
        if (RecompileTests.RunFxc(profile, hlslFilename, objectFilename) != null)
        {
            return null;
        }
        return RecompileTests.ReadShaderModel(objectFilename);
    }
}
