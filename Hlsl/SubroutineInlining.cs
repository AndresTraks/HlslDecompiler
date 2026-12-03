using HlslDecompiler.DirectXShaderModel;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// Inlines subroutines (`call label0` ... `label label0` ... `ret`) at their calls.
/// fxc makes them for a `[call]` switch, each case a subroutine; HLSL has no
/// spelling for one but the attribute, so the cases are written in place.
/// Interface function bodies (dcl_function_body) are left to the linkage model.
/// </summary>
public static class SubroutineInlining
{
    public static ShaderModel Inline(ShaderModel shader)
    {
        if (shader.Instructions.Count == 0 || shader.Instructions[0] is not D3D10Instruction)
        {
            return shader;
        }
        List<D3D10Instruction> instructions = [.. shader.Instructions.Cast<D3D10Instruction>()];
        if (instructions.Any(i => i.Opcode == D3D10Opcode.DclFunctionBody))
        {
            return shader;
        }
        List<int> labels = [.. Enumerable.Range(0, instructions.Count)
            .Where(i => instructions[i].Opcode == D3D10Opcode.Label)];
        if (labels.Count == 0)
        {
            return shader;
        }

        // A body runs from its label to the next, ending in its only ret.
        var bodies = new Dictionary<int, List<D3D10Instruction>>();
        for (int i = 0; i < labels.Count; i++)
        {
            int end = i + 1 < labels.Count ? labels[i + 1] : instructions.Count;
            List<D3D10Instruction> body = instructions[(labels[i] + 1)..end];
            if (body.Count == 0 || body[^1].Opcode != D3D10Opcode.Ret)
            {
                throw new NotImplementedException("a subroutine that does not end in ret");
            }
            body = WithoutEarlyReturns(body[..^1]);
            bodies[instructions[labels[i]].GetParamRegisterNumber(0)] = body;
        }

        var inlined = new List<Instruction>();
        var called = new HashSet<int>();
        foreach (D3D10Instruction instruction in instructions.Take(labels[0]))
        {
            Append(instruction, bodies, called, inlined);
        }
        return new ShaderModel(
            shader.MajorVersion,
            shader.MinorVersion,
            shader.Type,
            shader.InputSignatures,
            shader.OutputSignatures,
            shader.PatchConstantSignatures,
            shader.ConstantDeclarations,
            shader.ResourceDefinitions,
            inlined)
        {
            Interfaces = shader.Interfaces,
            ControlPointSignatures = shader.ControlPointSignatures,
            CentroidInSemantic = shader.CentroidInSemantic,
            IsTranslated = shader.IsTranslated,
        };
    }

    /// <summary>
    /// `if_nz c; A; ret; endif; B` returns from the if: inlined, the rest is its
    /// else, `if_nz c; A; else; B; endif`. Only a ret closing an if of the body's
    /// own level with no else; any other early return throws.
    /// </summary>
    private static List<D3D10Instruction> WithoutEarlyReturns(List<D3D10Instruction> body)
    {
        while (body.FindIndex(b => b.Opcode is D3D10Opcode.Ret or D3D10Opcode.RetC) is int ret and >= 0)
        {
            int depth = 0;
            int ifIndex = -1;
            bool hasElse = false;
            for (int i = 0; i < ret; i++)
            {
                switch (body[i].Opcode)
                {
                    case D3D10Opcode.If:
                        depth++;
                        if (depth == 1)
                        {
                            ifIndex = i;
                            hasElse = false;
                        }
                        break;
                    case D3D10Opcode.Else when depth == 1:
                        hasElse = true;
                        break;
                    case D3D10Opcode.EndIf:
                        depth--;
                        break;
                    case D3D10Opcode.Loop or D3D10Opcode.Swtich:
                        depth += 100;
                        break;
                    case D3D10Opcode.EndLoop or D3D10Opcode.EndSwitch:
                        depth -= 100;
                        break;
                }
            }
            if (body[ret].Opcode != D3D10Opcode.Ret || depth != 1 || ifIndex < 0 || hasElse
                || ret + 1 >= body.Count || body[ret + 1].Opcode != D3D10Opcode.EndIf)
            {
                throw new NotImplementedException("a subroutine that returns before its end");
            }
            D3D10Instruction endIf = body[ret + 1];
            var elseInstruction = new D3D10Instruction(D3D10Opcode.Else, [], false);
            body = [.. body[..ret], elseInstruction, .. body[(ret + 2)..], endIf];
        }
        return body;
    }

    // fxc gives each [call] case a subroutine of its own; one called twice would put
    // the same instructions twice, which analyses keyed by instruction cannot tell.
    private static void Append(D3D10Instruction instruction, Dictionary<int, List<D3D10Instruction>> bodies,
        HashSet<int> called, List<Instruction> inlined)
    {
        if (instruction.Opcode == D3D10Opcode.CallC)
        {
            throw new NotImplementedException("a conditional subroutine call");
        }
        if (instruction.Opcode != D3D10Opcode.Call)
        {
            inlined.Add(instruction);
            return;
        }
        int label = instruction.GetParamRegisterNumber(0);
        if (!called.Add(label))
        {
            throw new NotImplementedException("a subroutine called more than once");
        }
        foreach (D3D10Instruction bodyInstruction in bodies[label])
        {
            Append(bodyInstruction, bodies, called, inlined);
        }
    }
}
