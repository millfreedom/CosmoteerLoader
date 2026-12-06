using System.Reflection;
using HarmonyLib;

namespace ManagedGameHost;

internal static class LiveRuleSettings
{
    private const string FunctionName = "ModSetting";
    private static readonly MethodInfo ReadChoiceMethod = typeof(LiveRuleSettings).GetMethod(nameof(ReadChoice))!;

    private static Assembly? game;
    private static Func<string, string, string?>? getChoice;

    internal static void Install(Harmony harmony, Assembly gameAssembly, Func<string, string, string?> getChoice)
    {
        Type compiler = gameAssembly.GetType("Cosmoteer.Scripting.ScriptCompiler", throwOnError: true)!;
        MethodInfo contextMembers = AccessTools.DeclaredMethod(compiler, "GetContextMembers", [typeof(Type)])
            ?? throw new MissingMethodException(compiler.FullName, "GetContextMembers");
        game = gameAssembly;
        LiveRuleSettings.getChoice = getChoice;
        harmony.Patch(contextMembers, postfix: new HarmonyMethod(typeof(LiveRuleSettings), nameof(AddScriptFunction)));
    }

    private static void AddScriptFunction(Type __0, ref Dictionary<string, List<MemberInfo>> __result)
    {
        // Choices and section toggles are local preferences. Expose them to client-side scripts.
        if (__0.Assembly != game || __0.FullName is not
            ("Cosmoteer.Music.MusicParameters" or "Cosmoteer.Codex.CodexConditionContext")
            || __result.ContainsKey(FunctionName))
            return;

        __result = new Dictionary<string, List<MemberInfo>>(__result, __result.Comparer)
        {
            [FunctionName] = [ReadChoiceMethod]
        };
    }

    public static string ReadChoice(string modId, string key, string fallback) =>
        getChoice?.Invoke(modId, key) ?? fallback;
}
