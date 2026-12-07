#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;
using System.Threading.Tasks;
using Halfling.Application.Bases;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Timing;
using Halfling.Windows;
using HarmonyLib;

namespace Halfling.Platforms;

internal static partial class MacCorePatches
{
    private delegate void DescribeCrash(GenericApp instance, Exception error, ref string details);

    private static readonly MethodInfo ReportCrashMethod = Method(typeof(GenericApp), "OnUnhandledExceptionLogged", typeof(Exception));
    private static readonly MethodInfo DescribeCrashMethod = Method(typeof(GenericApp), "AddExtraErrorDetails", typeof(Exception), typeof(string).MakeByRefType());
    private static readonly Action<GenericApp, Exception> ReportCrash = ReportCrashMethod.CreateDelegate<Action<GenericApp, Exception>>();
    private static readonly DescribeCrash FormatCrash = DescribeCrashMethod.CreateDelegate<DescribeCrash>();

    private static void InstallCrashHandling(Harmony harmony)
    {
        Patch(harmony, Method(typeof(GenericApp), "OnUnhandledException", typeof(Exception)), transpiler: nameof(FixMacCrashDiagnostics));
        Patch(harmony, Method(typeof(GenericApp), "OnUnobservedTaskException", typeof(object), typeof(UnobservedTaskExceptionEventArgs)),
            transpiler: nameof(SkipDebuggerBreak));
        Patch(harmony, Method(typeof(GenericApp), nameof(IDisposable.Dispose), typeof(bool)), transpiler: nameof(DisposePartialApplication));
        Patch(harmony, Method(typeof(GenericAppWithSettings), nameof(IDisposable.Dispose), typeof(bool)), transpiler: nameof(SaveSettingsWhenReady));
    }

    private static IEnumerable<CodeInstruction> FixMacCrashDiagnostics(IEnumerable<CodeInstruction> instructions)
    {
        CodeInstruction[] code = instructions.ToArray();
        ReplaceCall(code, AccessTools.PropertyGetter(typeof(Process), nameof(Process.PrivateMemorySize64)), HookMethod(nameof(CurrentCrashMemory)));
        ReplaceCall(code, Method(typeof(Platform), nameof(Platform.LogPlatformSpecificExceptionInfo), typeof(Exception)), HookMethod(nameof(LogNativeCrash)));
        ReplaceCall(code, ReportCrashMethod, HookMethod(nameof(ReportCrashSafely)));
        ReplaceCall(code, Method(typeof(GenericApp), nameof(GenericApp.Dispose)), HookMethod(nameof(DisposeDuringCrash)));
        return ReplaceCall(code, DescribeCrashMethod, HookMethod(nameof(FormatCrashSafely)));
    }

    private static long CurrentCrashMemory(Process process)
    {
        long privateMemory = process.PrivateMemorySize64;
        return privateMemory > 0 ? privateMemory : process.WorkingSet64;
    }

    private static void LogNativeCrash(Platform? platform, Exception error)
    {
        try { platform?.LogPlatformSpecificExceptionInfo(error); }
        catch (Exception logError) { Logger.LogError("Error collecting native crash diagnostics: " + logError); }
    }

    private static void ReportCrashSafely(GenericApp instance, Exception error)
    {
        try { ReportCrash(instance, error); }
        catch (Exception reportError) { Logger.LogError("Error collecting crash diagnostics: " + reportError); }
    }

    private static void FormatCrashSafely(GenericApp instance, Exception error, ref string details)
    {
        try { FormatCrash(instance, error, ref details); }
        catch (Exception formatError) { Logger.LogError("Error formatting crash diagnostics: " + formatError); }
    }

    private static void DisposeDuringCrash(GenericApp instance)
    {
        try
        {
            if (App.Director?.MainThread is not { } mainThread || Thread.CurrentThread == mainThread)
                instance.Dispose();
            else
                Logger.Flush();
        }
        catch (Exception cleanupError)
        {
            Logger.LogError("Error during crash cleanup: " + cleanupError);
            Logger.Flush();
        }
    }

    private static IEnumerable<CodeInstruction> SkipDebuggerBreak(IEnumerable<CodeInstruction> instructions)
    {
        CodeInstruction[] code = instructions.ToArray();
        MethodInfo debuggerBreak = Method(typeof(Debugger), nameof(Debugger.Break));
        CodeInstruction call = code.Single(instruction => instruction.Calls(debuggerBreak));
        call.opcode = OpCodes.Nop;
        call.operand = null;
        return code;
    }

    private static IEnumerable<CodeInstruction> DisposePartialApplication(IEnumerable<CodeInstruction> instructions)
    {
        CodeInstruction[] code = instructions.ToArray();
        foreach (Type type in new[] { typeof(AudioManager), typeof(Clock), typeof(InputManager), typeof(GraphicsManager), typeof(Platform) })
            ReplaceCall(code, Method(type, nameof(IDisposable.Dispose)), HookMethod(nameof(DisposeIfAvailable)));
        return ReplaceCall(code, Method(typeof(Window), nameof(Window.Close)), HookMethod(nameof(CloseIfAvailable)));
    }

    private static void DisposeIfAvailable(IDisposable? service) => service?.Dispose();

    private static void CloseIfAvailable(Window? window) => window?.Close();

    private static IEnumerable<CodeInstruction> SaveSettingsWhenReady(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        MethodInfo save = Method(typeof(GenericAppWithSettings), nameof(GenericAppWithSettings.SaveSettings));
        CodeInstruction call = code.Single(instruction => instruction.Calls(save));
        InsertBefore(code, call, [new CodeInstruction(OpCodes.Ldarg_1)]);
        call.opcode = OpCodes.Call;
        call.operand = HookMethod(nameof(TrySaveSettings));
        return code;
    }

    private static void TrySaveSettings(GenericAppWithSettings instance, bool disposing)
    {
        if (!disposing || instance.SettingsFile is null || App.Window is null || App.ObjectTextSerializer is null)
            return;

        try { instance.SaveSettings(); }
        catch (Exception error) { Logger.LogError("Error saving settings during shutdown: " + error); }
    }
}
