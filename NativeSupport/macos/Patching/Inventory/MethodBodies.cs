using Mono.Cecil;
using Mono.Cecil.Cil;

namespace NativeSupport.Inventory;

internal static class MethodBodies
{
    public static bool Equivalent(MethodDefinition donor, MethodDefinition original)
    {
        if (!SameShape(donor, original))
            return false;
        if (!donor.HasBody)
            return true;

        var first = donor.Body;
        var second = original.Body;
        return first.InitLocals == second.InitLocals &&
               first.Variables.Select(variable => variable.VariableType.FullName)
                   .SequenceEqual(second.Variables.Select(variable => variable.VariableType.FullName)) &&
               first.Instructions.Count == second.Instructions.Count &&
               first.Instructions.Zip(second.Instructions, EqualInstruction).All(equal => equal) &&
               first.ExceptionHandlers.Count == second.ExceptionHandlers.Count &&
               first.ExceptionHandlers.Zip(second.ExceptionHandlers, EqualHandler).All(equal => equal);
    }

    public static bool SameShape(MethodDefinition donor, MethodDefinition original)
        => donor.HasBody == original.HasBody &&
           donor.Attributes == original.Attributes &&
           donor.ImplAttributes == original.ImplAttributes &&
           donor.CallingConvention == original.CallingConvention &&
           donor.PInvokeInfo?.EntryPoint == original.PInvokeInfo?.EntryPoint &&
           donor.PInvokeInfo?.Module.Name == original.PInvokeInfo?.Module.Name &&
           donor.Overrides.Select(method => method.FullName)
               .SequenceEqual(original.Overrides.Select(method => method.FullName)) &&
           donor.GenericParameters.Select(Constraints)
               .SequenceEqual(original.GenericParameters.Select(Constraints)) &&
           donor.Parameters.Select(parameter => parameter.Attributes)
               .SequenceEqual(original.Parameters.Select(parameter => parameter.Attributes));

    private static string Constraints(GenericParameter parameter)
        => $"{parameter.Attributes}:{string.Join(",", parameter.Constraints.Select(constraint => constraint.ConstraintType.FullName))}";

    private static bool EqualInstruction(Instruction first, Instruction second)
        => first.OpCode.Code == second.OpCode.Code && EqualOperand(first.Operand, second.Operand);

    private static bool EqualOperand(object? first, object? second) => (first, second) switch
    {
        (Instruction a, Instruction b) => a.Offset == b.Offset,
        (Instruction[] a, Instruction[] b) => a.Select(instruction => instruction.Offset)
            .SequenceEqual(b.Select(instruction => instruction.Offset)),
        (VariableDefinition a, VariableDefinition b) => a.Index == b.Index,
        (ParameterDefinition a, ParameterDefinition b) => a.Index == b.Index,
        (MemberReference a, MemberReference b) => a.FullName == b.FullName,
        (CallSite a, CallSite b) => a.FullName == b.FullName && a.CallingConvention == b.CallingConvention,
        _ => Equals(first, second)
    };

    private static bool EqualHandler(ExceptionHandler first, ExceptionHandler second)
        => first.HandlerType == second.HandlerType &&
           first.CatchType?.FullName == second.CatchType?.FullName &&
           first.TryStart?.Offset == second.TryStart?.Offset &&
           first.TryEnd?.Offset == second.TryEnd?.Offset &&
           first.HandlerStart?.Offset == second.HandlerStart?.Offset &&
           first.HandlerEnd?.Offset == second.HandlerEnd?.Offset &&
           first.FilterStart?.Offset == second.FilterStart?.Offset;
}
