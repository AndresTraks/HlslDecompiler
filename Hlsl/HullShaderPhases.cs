using HlslDecompiler.DirectXShaderModel;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// Splits a hull shader into its control point phase and its patch constant
/// (fork/join) phases, each as a standalone shader model with the shared
/// declarations in front.
/// </summary>
public static class HullShaderPhases
{
    /// <summary>
    /// Either phase is null where absent; fxc omits a pass-through control point phase.
    /// </summary>
    public static (ShaderModel ControlPoint, ShaderModel PatchConstant) Split(ShaderModel shader,
        bool loopsOverInstances = false)
    {
        int phaseStart = shader.Instructions.Count;
        for (int i = 0; i < shader.Instructions.Count; i++)
        {
            if (IsPhaseStart(shader.Instructions[i]))
            {
                phaseStart = i;
                break;
            }
        }
        IList<Instruction> declarations = [.. shader.Instructions.Take(phaseStart)];
        // Output lanes by the phases declaring them, as register * 4 + lane: a range
        // two phases pack the same lanes of (o0.yzw in two ranges) is no array of
        // one name. Others packed beside the factors in .yzw are fields of their own.
        List<HashSet<int>> phaseOutputs = [];
        foreach (Instruction instruction in shader.Instructions.Skip(phaseStart))
        {
            if (IsPhaseStart(instruction))
            {
                phaseOutputs.Add([]);
            }
            // The control point phase's o0 is a control point's, not a patch constant.
            else if (phaseOutputs.Count != 0 && !InControlPointPhase(shader, instruction)
                && instruction is D3D10Instruction { Opcode: D3D10Opcode.DclOutput or D3D10Opcode.DclOutputSiv
                    or D3D10Opcode.DclOutputSgv } output
                && output.GetOperandType(0) == OperandType.Output)
            {
                int register = output.GetParamRegisterNumber(0);
                int mask = output.GetWriteMask(0);
                phaseOutputs[^1].UnionWith(Enumerable.Range(0, 4)
                    .Where(lane => (mask & (1 << lane)) != 0)
                    .Select(lane => register * 4 + lane));
            }
        }
        bool LoopsOver(List<Instruction> phase) => loopsOverInstances && IsLoopedOver(phase)
            && OwnRanges(phase).Any()
            && OwnRanges(phase).All(register => TessFactors(phase).Contains(register)
                && phaseOutputs.Count(outputs => outputs.Contains(register * 4)) == 1);

        // fxc splits the patch constant function into straight-line fork/join phases;
        // concatenated in order they are that function again.
        List<Instruction> controlPoint = null;
        List<Instruction> patchConstant = null;
        List<Instruction> current = null;
        List<Instruction> phase = [];
        foreach (Instruction instruction in shader.Instructions.Skip(phaseStart))
        {
            if (instruction is D3D10Instruction { Opcode: D3D10Opcode.HsControlPointPhase })
            {
                controlPoint ??= [];
                current = controlPoint;
                continue;
            }
            if (instruction is D3D10Instruction
                { Opcode: D3D10Opcode.HsForkPhase or D3D10Opcode.HsJoinPhase })
            {
                patchConstant ??= [];
                UnrollInstances(phase, patchConstant, LoopsOver(phase));
                phase = [];
                // Only the last phase's ret may end the concatenated function.
                if (patchConstant.Count != 0
                    && patchConstant[^1] is D3D10Instruction { Opcode: D3D10Opcode.Ret })
                {
                    patchConstant.RemoveAt(patchConstant.Count - 1);
                }
                current = patchConstant;
                continue;
            }
            // Gathered separately so an instanced phase can be unrolled first.
            if (ReferenceEquals(current, patchConstant))
            {
                phase.Add(instruction);
                continue;
            }
            current?.Add(instruction);
        }
        if (patchConstant != null)
        {
            UnrollInstances(phase, patchConstant, LoopsOver(phase));
        }

        CoalesceTempDeclarations(patchConstant);

        return (
            controlPoint == null
                ? null
                : Phase(shader, declarations, controlPoint, shader.OutputSignatures),
            patchConstant == null
                ? null
                : Phase(shader, declarations, patchConstant,
                    [.. shader.PatchConstantSignatures.Select(s => s.AsOutput())],
                    shader.OutputSignatures));
    }

    /// <summary>
    /// Unrolls a phase with an instance count into one body copy per instance, each
    /// with its own vForkInstanceID. HLSL has no instanced phase.
    /// </summary>
    /// <param name="loops">Written once, as a loop over the instances, instead.</param>
    private static void UnrollInstances(List<Instruction> phase, List<Instruction> into, bool loops)
    {
        int instances = 1;
        foreach (Instruction instruction in phase)
        {
            if (instruction is D3D10Instruction
                { Opcode: D3D10Opcode.DclHSForkPhaseInstanceCount
                    or D3D10Opcode.DclHSJoinPhaseInstanceCount } count)
            {
                instances = count.GetParamInt(0);
            }
        }
        List<Instruction> declarations = [.. phase
            .TakeWhile(i => i is D3D10Instruction d && d.Opcode.IsDeclaration())];
        into.AddRange(declarations);
        List<Instruction> body = [.. phase.Skip(declarations.Count)];
        if (instances <= 1)
        {
            into.AddRange(body);
            return;
        }
        // The ret ends the phase, not each instance.
        Instruction end = null;
        if (body.Count != 0 && body[^1] is D3D10Instruction { Opcode: D3D10Opcode.Ret })
        {
            end = body[^1];
            body.RemoveAt(body.Count - 1);
        }
        if (loops)
        {
            into.Add(new D3D10Instruction(D3D10Opcode.Loop, [], false) { InstanceCount = instances });
            into.AddRange(body);
            into.Add(new D3D10Instruction(D3D10Opcode.EndLoop, [], false));
            if (end != null)
            {
                into.Add(end);
            }
            return;
        }
        for (int instance = 0; instance < instances; instance++)
        {
            foreach (Instruction instruction in body)
            {
                into.Add(instruction is D3D10Instruction d3d10
                    ? d3d10.ForInstance(instance)
                    : instruction);
            }
        }
        if (end != null)
        {
            into.Add(end);
        }
    }

    /// <summary>
    /// An instanced phase whose instance picks the control points it reads is a
    /// loop over the instances: `o.edges[i] = f(patch[(i + 1) % 3])`, where one
    /// copy per instance repeats the work under other indices. One that only
    /// stores at its instance reads as plainly unrolled (`o.edges[1] = factor`).
    /// </summary>
    // Tess factors, the one range a struct always declares as an array
    // (`edges[3]`); fxc ranges fields of their own too (POSITION7, POSITION8),
    // and fields packed beside the factors (`o[r0.x].yzw`).
    private static HashSet<int> TessFactors(List<Instruction> phase)
    {
        return [.. phase.OfType<D3D10Instruction>()
            .Where(instruction => instruction.Opcode == D3D10Opcode.DclOutputSiv)
            .Select(instruction => instruction.GetParamRegisterNumber(0))];
    }

    // The registers of the phase's output index ranges.
    private static IEnumerable<int> OwnRanges(List<Instruction> phase)
    {
        return phase.OfType<D3D10Instruction>()
            .Where(instruction => instruction.Opcode == D3D10Opcode.DclIndexRange
                && instruction.GetOperandType(0) == OperandType.Output)
            .SelectMany(range => Enumerable.Range(range.GetParamRegisterNumber(0), range.IndexRangeCount));
    }

    private static bool IsLoopedOver(List<Instruction> body)
    {
        return body.OfType<D3D10Instruction>().Any(instruction =>
            Enumerable.Range(0, instruction.OperandTokens.OperandCount).Any(operand =>
                instruction.GetOperandType(operand) == OperandType.InputControlPoint
                && instruction.OperandTokens.GetOperandIndices(operand) is [{ IsRelative: true }, ..]));
    }

    /// <summary>
    /// Keeps only the largest of the phases' dcl_temps; a register declared twice is rejected.
    /// </summary>
    private static void CoalesceTempDeclarations(List<Instruction> body)
    {
        if (body == null)
        {
            return;
        }
        List<int> declarations = [.. Enumerable.Range(0, body.Count)
            .Where(i => body[i] is D3D10Instruction { Opcode: D3D10Opcode.DclTemps })];
        if (declarations.Count < 2)
        {
            return;
        }
        Instruction largest = declarations
            .Select(i => body[i])
            .OrderByDescending(d => ((D3D10Instruction)d).GetParamInt(0))
            .First();
        foreach (int i in Enumerable.Reverse(declarations))
        {
            body.RemoveAt(i);
        }
        body.Insert(declarations[0], largest);
    }

    private static bool InControlPointPhase(ShaderModel shader, Instruction instruction)
    {
        Instruction start = shader.Instructions
            .Take(shader.Instructions.IndexOf(instruction))
            .LastOrDefault(IsPhaseStart);
        return start is D3D10Instruction { Opcode: D3D10Opcode.HsControlPointPhase };
    }

    private static bool IsPhaseStart(Instruction instruction)
    {
        return instruction is D3D10Instruction
        {
            Opcode: D3D10Opcode.HsControlPointPhase or D3D10Opcode.HsForkPhase
                or D3D10Opcode.HsJoinPhase
        };
    }

    /// <summary>
    /// Both phases number outputs from o0, but against different signatures.
    /// </summary>
    private static ShaderModel Phase(
        ShaderModel shader,
        IList<Instruction> declarations,
        IList<Instruction> body,
        IList<RegisterSignature> outputSignatures,
        IList<RegisterSignature> controlPointSignatures = null)
    {
        return new ShaderModel(
            shader.MajorVersion,
            shader.MinorVersion,
            shader.Type,
            shader.InputSignatures,
            outputSignatures,
            shader.PatchConstantSignatures,
            shader.ConstantDeclarations,
            shader.ResourceDefinitions,
            [.. declarations, .. body])
        {
            ControlPointSignatures = controlPointSignatures,
        };
    }
}
