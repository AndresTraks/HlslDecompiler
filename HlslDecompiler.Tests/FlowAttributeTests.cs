using HlslDecompiler.DirectXShaderModel;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HlslDecompiler.Tests;

/// <summary>
/// With <see cref="HlslWriter.WritesFlowAttributes"/>, the recompile has as many
/// ifs and loops as the original; without, fxc may flatten and unroll.
/// </summary>
[TestFixture]
[Category("Recompile")]
// Each case writes to its own path and shares nothing.
[Parallelizable(ParallelScope.All)]
public class FlowAttributeTests
{
    private static readonly Dictionary<string, (string Writer, string Reason)[]> KnownDifferences = new()
    {
        ["ps_3_0/lights_skipped_up_to_a_uniform_count"] = [("instruction",
            "One if more: the instruction writer writes the rep as a for over count "
            + "and the break_ge opening it as an if around a break, which fxc "
            + "compiles as written. The AST writer joins the break to the loop as "
            + "its while condition, one break_ge again.")],
        ["ps_4_0/conditional_return"] = [("ast",
            "One if more, which is one early return spelled the other way: the "
            + "original moves its colour into the output and then returns with "
            + "retc_nz, and `if (t < texcoord.x) return a;` recompiles as an if around "
            + "the move and a ret. The same return either way; the if this test "
            + "counts as a branch has a move in it besides the ret."),
            ("instruction",
            "The same early return: the instruction writer keeps the move in front "
            + "of `if (r0.x != 0) return o;`, and fxc puts it inside the if it "
            + "compiles the return to all the same.")],
        ["ps_5_0/call_switch_case_returning_early"] = [("ast",
            "One if more, the early return of ps_4_0/conditional_return: a case "
            + "returning from its subroutine leaves the original's main to return "
            + "with retc_nz, and `if (t1 != 0) return ...;` recompiles as an if "
            + "around the ret. The subroutine's own if is the one the original has."),
            ("instruction",
            "The same early return, from the instruction writer.")],
        ["cs_5_0/compare_exchange_retried_until_it_lands"] = [("ast",
            "One if fewer, on purpose: the original copies the value it got back "
            + "into the expected one before its break, `if_nz ... mov r0.w, r2.x; "
            + "break; endif`, a copy of what the if just tested equal. Left out, "
            + "`if (t2 == t4) { break; }` recompiles as one breakc_nz, an "
            + "instruction under the original.")],
        ["cs_5_0/one_sided_value_read_in_else"] = [("ast",
            "Two ifs fewer, on purpose: the original tests each case twice, "
            + "`if_nz c ... endif` and then `if_z c ... else ... endif`, and the "
            + "decompilation joins each pair into one `if (c) ... else ...`, "
            + "which recompiles one instruction under the original.")],
        ["cs_5_0/double_accumulated_in_place"] = [("instruction",
            "One if more: the instruction writer spells the breakc_nz as `if (r0.w != 0) "
            + "break;` in a loop that adds to a double d0, and fxc copies the double "
            + "through a second register, moving it back inside that if (two dmovs) "
            + "before the break, so the if stays. The AST writer makes it the for "
            + "loop's condition, one breakc_nz again.")],
        ["ps_3_0/while_condition"] = [("instruction",
            "One if more: the instruction writer spells the loop's break_ge as "
            + "`if (r2.x >= params.x) break;` at the top of the rep, and fxc compiles "
            + "a break in an if as if_ge/break_ne. Only a loop condition comes back "
            + "as the one break_ge; the AST writer makes it `while (t1 < params.x)`.")],
        ["ps_3_0/gaussian_weight_by_scaled_exp"] = [("instruction",
            "The break_lt of ps_3_0/while_condition, spelled as an if around a "
            + "break at the top of the rep; the AST writer makes it the while "
            + "loop's condition.")],
        ["ps_3_0/parallax_while_two_tests"] = [("instruction",
            "The break_ne of the mask fxc builds for `a < b && c < d`, spelled as "
            + "`if (r1.z != -r1.z) break;`, an if around a break; the AST writer "
            + "makes the two tests the while loop's condition.")],
        ["ps_3_0/counted_loop_condition"] = [("instruction",
            "The same break_ge as ps_3_0/while_condition, spelled as an if around "
            + "a break in a loop of twelve; the AST writer makes it the for loop's "
            + "second condition.")],
        ["cs_5_0/double_loop_carry"] = [("instruction",
            "fxc's: the instruction writer keeps the loop's double in its own "
            + "`double d0`, and fxc carries a double variable out of a loop by "
            + "copying it at the break, so `if (r0.w != 0) break;` becomes "
            + "if_nz/dmov/dmov/break instead of a breakc.")],
        ["cs_5_0/loop_flag_declared_before"] = [("instruction",
            "fxc's, as in cs_5_0/double_loop_carry: the instruction writer keeps "
            + "`r2.x = 0; if (r2.y != 0) break;` as the original has it, and fxc "
            + "carries the flag out of the loop by setting it at the break, so the "
            + "breakc becomes if_nz/mov/break.")],
        ["ps_4_0/early_return_flag_in_loop_is_bool"] = [("instruction",
            "fxc's, as in cs_5_0/loop_flag_declared_before: a function's early "
            + "return in a loop leaves `r1.y = 0; if (r1.z != 0) break;`, which fxc "
            + "recompiles as if_nz/mov/break, twice.")],
    };

    public static IEnumerable<TestCaseData> Shaders()
    {
        foreach (TestCaseData data in RecompileTests.Shaders())
        {
            yield return new TestCaseData(data.Arguments)
                .SetName($"KeepsFlow({data.Arguments[0]},{data.Arguments[1]})");
        }
    }

    [TestCaseSource(nameof(Shaders))]
    public void FlowAttributesKeepTheBranchesAndLoops(string profile, string baseFilename)
    {
        if (!ShaderCompiler.IsAvailable)
        {
            Assert.Ignore(ShaderCompiler.UnavailableMessage);
        }

        ShaderModel original = RecompileTests.ReadShaderModel(
            Path.Combine("CompiledShaders", profile, baseFilename + ".fxc"));
        (int ifs, int loops) expected = CountFlow(original);
        if (expected == (0, 0))
        {
            Assert.Ignore("Neither branches nor loops.");
        }

        var differences = new List<(string Writer, string Message)>();
        foreach ((string writer, Func<ShaderModel, HlslWriter> create) in Writers())
        {
            string hlslFilename = Path.Combine("FlowAttributes", profile + "_" + writer, baseFilename + ".fx");
            string objectFilename = Path.ChangeExtension(hlslFilename, ".fxo");
            FileUtil.MakeFolder(hlslFilename);
            create(original).Write(hlslFilename);
            string failure = RecompileTests.RunFxc(profile, hlslFilename, objectFilename);
            if (failure != null)
            {
                differences.Add((writer, $"The {writer} writer's output does not compile:\n{failure}"));
                continue;
            }
            (int ifs, int loops) actual = CountFlow(RecompileTests.ReadShaderModel(objectFilename));
            if (actual != expected)
            {
                differences.Add((writer, $"The {writer} writer's recompile has {actual.ifs} ifs and "
                    + $"{actual.loops} loops where the original has {expected.ifs} and {expected.loops}."));
            }
        }

        string key = $"{profile}/{baseFilename}";
        List<string> unexpected = [.. differences.Select(d => d.Message)];
        if (KnownDifferences.TryGetValue(key, out (string Writer, string Reason)[] known))
        {
            foreach ((string writer, _) in known)
            {
                Assert.That(differences.Any(d => d.Writer == writer), Is.True,
                    $"The {writer} writer now keeps {key}'s flow. Remove it from {nameof(KnownDifferences)}.");
            }
            unexpected = [.. differences.Where(d => !known.Any(k => k.Writer == d.Writer)).Select(d => d.Message)];
        }
        Assert.That(unexpected, Is.Empty, string.Join(Environment.NewLine, unexpected));
        if (known != null)
        {
            Assert.Ignore(string.Join(" ", known.Select(k => $"Known in the {k.Writer} writer: {k.Reason}")));
        }
    }

    private static IEnumerable<(string Name, Func<ShaderModel, HlslWriter> Create)> Writers()
    {
        yield return ("ast", s => new Hlsl.HlslAstWriter(s) { WritesFlowAttributes = true });
        yield return ("instruction", s => new HlslSimpleWriter(s) { WritesFlowAttributes = true });
    }

    // An if around a lone break/continue/ret/discard is a conditional jump, not a
    // branch: fxc writes `if (c) break;` as breakc or as if/break/endif at will.
    private static (int Ifs, int Loops) CountFlow(ShaderModel shader)
    {
        IList<Instruction> instructions = shader.Instructions;
        int ifs = 0, loops = 0;
        for (int i = 0; i < instructions.Count; i++)
        {
            switch (instructions[i])
            {
                case D3D9Instruction d3d9:
                    if (d3d9.Opcode is Opcode.If or Opcode.IfC && !IsJump(instructions, i)) ifs++;
                    if (d3d9.Opcode is Opcode.Loop or Opcode.Rep) loops++;
                    break;
                case D3D10Instruction d3d10:
                    if (d3d10.Opcode == D3D10Opcode.If && !IsJump(instructions, i) && !IsPairedElse(instructions, i)) ifs++;
                    if (d3d10.Opcode == D3D10Opcode.Loop) loops++;
                    break;
            }
        }
        return (ifs, loops);
    }

    // fxc writes an else after an early return as `if_nz c … endif if_z c`: the
    // second if is the first's else, and comes back as one.
    private static bool IsPairedElse(IList<Instruction> instructions, int ifIndex)
    {
        if (ifIndex < 1 || instructions[ifIndex - 1] is not D3D10Instruction { Opcode: D3D10Opcode.EndIf })
        {
            return false;
        }
        var second = (D3D10Instruction)instructions[ifIndex];
        int depth = 0;
        for (int i = ifIndex - 2; i >= 0; i--)
        {
            if (instructions[i] is not D3D10Instruction instruction)
            {
                continue;
            }
            if (instruction.Opcode is D3D10Opcode.EndIf or D3D10Opcode.EndLoop or D3D10Opcode.EndSwitch)
            {
                depth++;
            }
            else if (instruction.Opcode is D3D10Opcode.If or D3D10Opcode.Loop or D3D10Opcode.Swtich && depth-- == 0)
            {
                return instruction.Opcode == D3D10Opcode.If
                    && instruction.TestNonZero != second.TestNonZero
                    && instruction.OperandTokens.GetSpan(0).SequenceEqual(second.OperandTokens.GetSpan(0))
                    && !HasElse(instructions, ifIndex);
            }
            else if (instruction.Opcode == D3D10Opcode.Else && depth == 0)
            {
                return false;
            }
        }
        return false;
    }

    // The second if's own else runs after the first's body, so that pair is no if/else.
    private static bool HasElse(IList<Instruction> instructions, int ifIndex)
    {
        int depth = 0;
        for (int i = ifIndex + 1; i < instructions.Count; i++)
        {
            if (instructions[i] is not D3D10Instruction instruction)
            {
                continue;
            }
            if (instruction.Opcode is D3D10Opcode.If or D3D10Opcode.Loop or D3D10Opcode.Swtich)
            {
                depth++;
            }
            else if (instruction.Opcode is D3D10Opcode.EndIf or D3D10Opcode.EndLoop or D3D10Opcode.EndSwitch && depth-- == 0)
            {
                return false;
            }
            else if (instruction.Opcode == D3D10Opcode.Else && depth == 0)
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsJump(IList<Instruction> instructions, int ifIndex)
    {
        if (ifIndex + 2 >= instructions.Count)
        {
            return false;
        }
        return (instructions[ifIndex + 1], instructions[ifIndex + 2]) switch
        {
            (D3D9Instruction body, D3D9Instruction end) =>
                body.Opcode is Opcode.Break or Opcode.Ret or Opcode.TexKill && end.Opcode == Opcode.Endif,
            (D3D10Instruction body, D3D10Instruction end) =>
                body.Opcode is D3D10Opcode.Break or D3D10Opcode.Continue or D3D10Opcode.Ret
                    or D3D10Opcode.Discard
                && end.Opcode == D3D10Opcode.EndIf,
            _ => false,
        };
    }
}
