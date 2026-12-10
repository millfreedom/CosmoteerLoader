using System.Collections;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using HarmonyLib;

namespace ManagedGameHost;

internal static class GameHooks
{
    private const string PatchId = "CosmoteerLoader.ManagedGameHost";
    private static GameApi? game;

    public static void LoadBeforeMain(string[] args, string? gameResources)
    {
        if (!args.Contains("--freezelog") && !args.Contains("--datahash"))
            game?.LoadBeforeMain(gameResources);
    }

    public static void Install(Assembly gameAssembly, Func<string, bool>? isGameDependency = null)
    {
        var api = new GameApi(gameAssembly, isGameDependency);
        var harmony = new Harmony(PatchId);
        game = api;
        try
        {
            Patch(harmony, api.ReadSettings, postfix: nameof(AfterSettingsLoaded));
            Patch(harmony, api.ApplicationMain, prefix: nameof(BeforeApplicationMain));
            if (api.WaitForWorkshopDownloads is { } wait)
                Patch(harmony, wait, postfix: nameof(AfterWorkshopWait));
            else
                Patch(harmony, api.ApplyPreLoadMods, prefix: nameof(BeforeModActions));
            Patch(harmony, api.ModInfoConstructor, prefix: nameof(BeforeModInfoCreated), postfix: nameof(AfterModInfoCreated));
            Patch(harmony, api.LoadModsMethod, postfix: nameof(AfterModListLoaded));
            Patch(harmony, api.OnModSelected, postfix: nameof(AfterModSelected));
            harmony.Patch(api.TitleScreenConstructor, transpiler: Hook(nameof(BrandTitleScreenVersion)));
        }
        catch
        {
            harmony.UnpatchAll(PatchId);
            game = null;
            throw;
        }

        var settingsHarmony = new Harmony(PatchId + ".ModSettings");
        try
        {
            api.InstallModSettings(settingsHarmony);
        }
        catch (Exception error)
        {
            settingsHarmony.UnpatchAll(settingsHarmony.Id);
            Console.Error.WriteLine($"CosmoteerLoader could not install the Mod Settings tab: {error.GetBaseException()}");
        }

        var liveRulesHarmony = new Harmony(PatchId + ".LiveRuleSettings");
        try
        {
            api.InstallLiveRuleSettings(liveRulesHarmony);
        }
        catch (Exception error)
        {
            liveRulesHarmony.UnpatchAll(liveRulesHarmony.Id);
            Console.Error.WriteLine($"CosmoteerLoader could not install the live rules settings lookup: {error.GetBaseException()}");
        }
    }

    private static void Patch(Harmony harmony, MethodBase method, string? prefix = null, string? postfix = null)
        => harmony.Patch(method, Hook(prefix), Hook(postfix));

    private static HarmonyMethod? Hook(string? method)
        => method is null ? null : new HarmonyMethod(typeof(GameHooks), method);

    private static bool IsGameStartupCall(CodeInstruction instruction)
        => instruction.opcode == OpCodes.Call && instruction.operand is MethodInfo method
            && (method.DeclaringType?.FullName switch
            {
                "Cosmoteer.Steamworks.Steam" => method.Name is "RestartAppIfNecessary" or "Init",
                "Halfling.Platforms.PlatformBootstrap" => method.Name == "Register",
                _ => false
            });

    private static IEnumerable<CodeInstruction> SkipMovedStartupCalls(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction instruction in instructions)
        {
            if (IsGameStartupCall(instruction))
            {
                instruction.opcode = OpCodes.Nop;
                instruction.operand = null;
            }
            yield return instruction;
        }
    }

    // Settings migration can make additional mods available during construction.
    private static void AfterSettingsLoaded()
        => game!.LoadEnabledMods(refreshPaths: false, runGamePhase: false);

    private static void BeforeApplicationMain()
        => game!.LoadEnabledMods(refreshPaths: false, runGamePhase: true);

    private static void AfterWorkshopWait(ref Task __result) => __result = LoadPendingAfterWorkshopWait(__result);

    private static async Task LoadPendingAfterWorkshopWait(Task wait)
    {
        await wait;
        game!.LoadEnabledMods(refreshPaths: true, runGamePhase: true);
    }

    private static void BeforeModActions()
        => game!.LoadEnabledMods(refreshPaths: true, runGamePhase: true);

    private static void BeforeModInfoCreated(object __0, ref bool __4)
    {
        if (__4 && game!.CodeLoadingEnabled)
            __4 = game.CodeMods.CanReadActions(__0.ToString()!);
    }

    private static void AfterModInfoCreated(object __instance, object __3, bool __4)
    {
        if (__4 && game!.CodeLoadingEnabled)
        {
            game.AddCustomActions(__instance, __3);
            game.RememberModSettingsReader(__instance, __3);
        }
    }

    private static void AfterModListLoaded(bool __0, bool __1, IEnumerable __result, IList<(string, string)>? __4)
    {
        if (!__0 || !__1 || !game!.CodeLoadingEnabled)
            return;
        game.LoadModSettings(__result);
        if (__4 is not null)
            game.AddModLoadWarnings(__result, __4);
    }

    private static void AfterModSelected(object __instance, object[] __args)
        => game!.AddApprovalButton(__instance, __args);

    private static IEnumerable<CodeInstruction> BrandTitleScreenVersion(IEnumerable<CodeInstruction> instructions)
    {
        string gameVersion = game!.BuildVersion;
        string loaderVersion = Version.Parse(
            typeof(GameHooks).Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()!.Version).ToString(3);
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Ldstr && instruction.operand is string text && text == gameVersion)
                instruction.operand = $"{gameVersion} · CosmoteerLoader {loaderVersion}";
            yield return instruction;
        }
    }

    private sealed class GameApi
    {
        private readonly Assembly gameAssembly;
        private readonly Assembly halflingAssembly;
        private readonly Type gameApp;
        private readonly Type settings;
        private readonly Type versions;
        private readonly Type app;
        private readonly Type paths;
        private readonly MethodInfo log;
        private readonly MethodInfo loadMods;
        private readonly MethodInfo? refreshModPaths;
        private readonly MethodInfo isCompatible;
        private readonly MethodInfo tryReadFromPath;
        private readonly Type actionList;
        private readonly object noReadFlags;
        private readonly FieldInfo actions;
        private readonly ModSettingsRegistry modSettings;
        private readonly RulesModSettings rulesModSettings;
        private StreamWriter? startupLog;
        private bool preloading;

        public GameApi(Assembly gameAssembly, Func<string, bool>? isGameDependency)
        {
            this.gameAssembly = gameAssembly;
            AssemblyName halfling = gameAssembly.GetReferencedAssemblies().Single(reference => reference.Name == "HalflingCore");
            halflingAssembly = AssemblyLoadContext.Default.LoadFromAssemblyName(halfling);
            gameApp = GameType("Cosmoteer.GameApp");
            settings = GameType("Cosmoteer.Settings");
            versions = GameType("Cosmoteer.Versions");
            paths = GameType("Cosmoteer.Paths");
            app = HalflingType("Halfling.App");
            log = Method(HalflingType("Halfling.Logging.Logger"), "Log", [typeof(string)]);
            string ProfilePath() => StaticValue(paths, "RootSavePath")!.ToString()!;
            modSettings = new ModSettingsRegistry(ProfilePath, Log);
            CodeMods = new CodeMods(ProfilePath, Log, isGameDependency, modSettings);

            var modInfo = GameType("Cosmoteer.Mods.ModInfo");
            var genericReader = HalflingType("Halfling.Serialization.Generic.GenericSerialReader");
            var assets = GameType("Cosmoteer.Data.Assets");
            ReadSettings = Method(settings, "ReadFrom", [genericReader]);
            ApplicationMain = Method(HalflingType("Halfling.Application.Bases.GenericApp"), "ApplicationMain", [typeof(string[])]);
            ApplyPreLoadMods = Method(assets, "ApplyPreLoadMods", [HalflingType("Halfling.ObjectText.OTFile")]);
            WaitForWorkshopDownloads = AccessTools.Method(assets, "WaitForWorkshopDownloads", []);
            ModInfoConstructor = Constructor(modInfo, [HalflingType("Halfling.IO.AbsolutePath"),
                GameType("Cosmoteer.Mods.ModInstallSource"), typeof(string), genericReader, typeof(bool)]);
            OnModSelected = Method(GameType("Cosmoteer.Gui.ModsDialog"), "OnModSelected",
                [typeof(object), HalflingType("Halfling.Gui.WidgetEventArgs")]);
            TitleScreenConstructor = Constructor(GameType("Cosmoteer.Gui.TitleScreen"), []);
            BuildVersion = (string)Field(versions, "GameVersionBuild").GetRawConstantValue()!;

            loadMods = Method(modInfo, "LoadMods",
                [typeof(bool), typeof(bool), typeof(bool), typeof(bool).MakeByRefType(), typeof(IList<(string, string)>)]);
            refreshModPaths = AccessTools.Method(modInfo, "RefreshEnabledModPaths", []);
            isCompatible = Method(modInfo, "IsCompatibleWithGameVersion", []);
            Type flags = HalflingType("Halfling.Serialization.ReadFlags");
            noReadFlags = Enum.ToObject(flags, 0);
            tryReadFromPath = Method(genericReader, "TryReadFromPath", [typeof(string), typeof(Type),
                typeof(object).MakeByRefType(), flags, HalflingType("Halfling.Serialization.ProgressTracker"), typeof(MemberInfo)]);
            actionList = typeof(List<>).MakeGenericType(GameType("Cosmoteer.Mods.ModAction"));
            actions = Field(modInfo, "Actions");
            rulesModSettings = new RulesModSettings(genericReader, HalflingType("Halfling.ObjectText.OTListNode"),
                HalflingType("Halfling.ObjectText.OTGroupNode"), actionList, ReadFromPath, Log);
        }

        public MethodInfo ReadSettings { get; }
        public MethodInfo ApplicationMain { get; }
        public MethodInfo ApplyPreLoadMods { get; }
        public MethodInfo? WaitForWorkshopDownloads { get; }
        public ConstructorInfo ModInfoConstructor { get; }
        public MethodInfo LoadModsMethod => loadMods;
        public MethodInfo OnModSelected { get; }
        public ConstructorInfo TitleScreenConstructor { get; }
        public string BuildVersion { get; }
        public CodeMods CodeMods { get; }

        public bool CodeLoadingEnabled =>
            StaticValue(gameApp, "IsNoModsMode") is false && StaticValue(gameApp, "IsDemo") is false;

        public void InstallModSettings(Harmony harmony) =>
            ModSettingsUi.Install(harmony, gameAssembly, halflingAssembly, modSettings.GetGroups, modSettings.Commit, Log);

        public void InstallLiveRuleSettings(Harmony harmony) =>
            LiveRuleSettings.Install(harmony, gameAssembly, modSettings.GetLiveValue);

        public void LoadBeforeMain(string? gameResources)
        {
            if (!CodeLoadingEnabled)
                return;

            // The game picks the Steam profile when Paths is first touched. Execute the
            // startup calls from its entry point once, before reading those paths.
            MethodInfo[] startup;
            try
            {
                MethodInfo main = gameAssembly.EntryPoint!;
                startup = PatchProcessor.GetOriginalInstructions(main).Where(IsGameStartupCall)
                    .Select(instruction => (MethodInfo)instruction.operand)
                    .Distinct()
                    .ToArray();
                if (!startup.Any(method => method is { Name: "Init", DeclaringType.FullName: "Cosmoteer.Steamworks.Steam" })
                    || startup.Any(method => !method.IsStatic || method.ReturnType != typeof(void) || method.GetParameters().Length != 0))
                    throw new InvalidOperationException("The game entry point has an unsupported startup sequence.");

                new Harmony(PatchId).Patch(main, transpiler: Hook(nameof(SkipMovedStartupCalls)));
            }
            catch (Exception error)
            {
                Console.Error.WriteLine($"CosmoteerLoader could not move game startup ahead of Main: {error.GetBaseException()}");
                return;
            }

            foreach (MethodInfo method in startup)
                method.CreateDelegate<Action>()();

            preloading = true;
            try
            {
                if (gameResources is not null)
                    Directory.SetCurrentDirectory(gameResources);

                var platformProperty = StaticProperty(app, "Platform");
                object? previousPlatform = platformProperty.GetValue(null);
                object? platform = Method(HalflingType("Halfling.Platforms.Platform"), "Create", []).Invoke(null, null);
                try
                {
                    platformProperty.SetValue(null, platform);
                    OpenStartupLog();
                    ReadApprovedLibraries();
                    CodeMods.RunAssemblyInitializers();
                }
                finally
                {
                    platformProperty.SetValue(null, previousPlatform);
                    (platform as IDisposable)?.Dispose();
                }
            }
            catch (Exception error)
            {
                Log($"CosmoteerLoader could not preload code mods before GameApp.Main: {error.GetBaseException()}");
            }
            finally
            {
                preloading = false;
                startupLog?.Dispose();
                startupLog = null;
            }
        }

        private void ReadApprovedLibraries()
        {
            string path = StaticValue(paths, "SettingsFile")!.ToString()!;
            if (!File.Exists(path))
                path = StaticValue(paths, "OldSettingsFile")!.ToString()!;
            if (!File.Exists(path))
                return;

            var serializerProperty = StaticProperty(app, "ObjectTextSerializer");
            var enabledProperty = StaticProperty(settings, "EnabledMods");
            object? previousSerializer = serializerProperty.GetValue(null);
            object? previousEnabled = enabledProperty.GetValue(null);
            Type serializerType = serializerProperty.PropertyType;
            Type fileType = HalflingType("Halfling.ObjectText.OTFile");
            object serializer = Constructor(serializerType, [typeof(bool)]).Invoke([true]);
            object file = Constructor(fileType, [typeof(string)]).Invoke([path]);
            var getReader = Method(serializerType, "TryGetGenericReaderForPath",
                [fileType, typeof(string), tryReadFromPath.DeclaringType!.MakeByRefType()]);
            object?[] arguments = [file, "GameSettings", null];
            if (getReader.Invoke(serializer, arguments) is not true)
                return;

            object reader = arguments[2]!;
            if (ReadFromPath(reader, "EnabledMods", enabledProperty.PropertyType) is not { } enabled)
                return;

            string lastVersion = (string?)ReadFromPath(reader, "LastGameVersion", typeof(string)) ?? "";
            bool autoDisable = ReadFromPath(reader, "AutoDisableMods", typeof(bool)) is not false;
            try
            {
                serializerProperty.SetValue(null, serializer);
                enabledProperty.SetValue(null, enabled);
                refreshModPaths?.Invoke(null, null);
                LoadApprovedLibraries(lastVersion, autoDisable);
            }
            finally
            {
                enabledProperty.SetValue(null, previousEnabled);
                serializerProperty.SetValue(null, previousSerializer);
            }
        }

        private void OpenStartupLog()
        {
            try
            {
                string folder = StaticValue(paths, "LogsFolder")!.ToString()!;
                Directory.CreateDirectory(folder);
                startupLog = File.CreateText(Path.Combine(folder, $"log {DateTime.Now:yyyy-MM-dd HH_mm_ss}_{Environment.ProcessId}_modloader.txt"));
                startupLog.AutoFlush = true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"CosmoteerLoader could not open its startup log: {error.Message}");
            }
        }

        public void LoadEnabledMods(bool refreshPaths, bool runGamePhase)
        {
            try
            {
                if (!CodeLoadingEnabled)
                    return;
                if (refreshPaths)
                    refreshModPaths?.Invoke(null, null);

                string lastVersion = StaticValue(settings, "LastGameVersion")?.ToString() ?? "";
                LoadApprovedLibraries(lastVersion, StaticValue(settings, "AutoDisableMods") is true);
                CodeMods.RunAssemblyInitializers();
                if (runGamePhase)
                    CodeMods.RunGameInitializers();
            }
            catch (Exception error)
            {
                Log($"CosmoteerLoader could not review enabled code mods: {error.GetBaseException()}");
            }
        }

        private void LoadApprovedLibraries(string lastVersion, bool autoDisable)
        {
            string currentVersion = StaticValue(versions, "GameVersion")!.ToString()!;
            bool shouldDisable = autoDisable && lastVersion != currentVersion
                && !((IEnumerable<string>)StaticValue(versions, "ModCompatibleGameVersions")!).Contains(lastVersion);

            var errors = new List<(string ModID, string Error)>();
            var enabled = (IEnumerable)loadMods.Invoke(null, [false, true, false, false, errors])!;
            CodeMods.LoadLibraries(enabled.Cast<object>()
                .Where(mod => !shouldDisable || isCompatible.Invoke(mod, null) is true).Select(GetMod));
        }

        private object? ReadFromPath(object reader, string path, Type type)
        {
            object?[] arguments = [path, type, null, noReadFlags, null, null];
            return tryReadFromPath.Invoke(reader, arguments) is true ? arguments[2] : null;
        }

        public void AddCustomActions(object mod, object reader)
        {
            if (ReadFromPath(reader, "CustomActions", actionList) is IList custom)
                AppendActions(mod, custom);
        }

        public void RememberModSettingsReader(object mod, object reader) =>
            rulesModSettings.RememberReader(mod, reader);

        public void LoadModSettings(IEnumerable enabledMods)
        {
            var activeIds = new List<string>();
            foreach (object item in enabledMods)
            {
                if (rulesModSettings.TakeReader(item) is not { } reader)
                    continue;
                var mod = GetMod(item);
                activeIds.Add(mod.Id);
                if (rulesModSettings.ReadSelectedActions(reader, mod.Id, mod.Name, modSettings) is { } selected)
                    AppendActions(item, selected);
            }
            modSettings.SetActiveMods(activeIds);
        }

        private void AppendActions(object mod, IList additional)
        {
            if (actions.GetValue(mod) is IList original)
            {
                foreach (object? action in additional)
                    original.Add(action);
            }
            else
            {
                actions.SetValue(mod, additional);
            }
        }

        public void AddModLoadWarnings(IEnumerable mods, IList<(string, string)> errors)
        {
            foreach (object item in mods)
            {
                var mod = GetMod(item);
                var messages = CodeMods.GetMessages(mod.Folder);
                if (messages.Count == 0)
                    continue;

                var warning = (mod.Id, string.Join("\n", messages));
                if (!errors.Contains(warning))
                    errors.Add(warning);
            }
        }

        public void AddApprovalButton(object dialog, object[] selectionArgs)
        {
            try
            {
                if (!CodeLoadingEnabled || SelectedMod(dialog) is not { } selected)
                    return;

                CodeMods.Mod mod = GetMod(selected);
                object details = Value(dialog, "_descBox")!;
                IReadOnlyList<string> loaded = CodeMods.GetLoadedLibraries(mod.Folder);
                if (loaded.Count != 0)
                    AddStatus(details, $"Loaded code:\n{string.Join("\n", loaded)}");
                IReadOnlyList<string> messages = CodeMods.GetMessages(mod.Folder);
                if (messages.Count != 0)
                    AddStatus(details, string.Join("\n", messages));

                CodeMods.Review review = CodeMods.Inspect(mod.Folder);
                if (!review.Files.Any())
                    return;

                bool approved = CodeMods.IsApproved(mod, review);
                Type buttonType = HalflingType("Halfling.Gui.Button");
                object widgetRules = StaticValue(GameType("Cosmoteer.Gui.WidgetRules"), "Instance")!;
                object button = Constructor(buttonType, [buttonType]).Invoke([Value(widgetRules, "GoodButton")]);
                Set(button, "Text", approved ? "Revoke code approval" : "Approve mod code…");
                Set(button, "Height", 36f);
                Set(button, "PercentileWidth", 90f);
                EventHandler<EventArgs> clicked = (_, _) => ChangeApproval(dialog, selectionArgs, selected, mod, review, approved);
                buttonType.GetEvent("Clicked")!.AddEventHandler(button, clicked);
                Method(details.GetType(), "AddChild", [HalflingType("Halfling.Gui.Widget")]).Invoke(details, [button]);
            }
            catch (Exception error)
            {
                Log($"CosmoteerLoader could not display mod code approval: {error.GetBaseException()}");
            }
        }

        private void AddStatus(object details, string text)
        {
            object label = Activator.CreateInstance(HalflingType("Halfling.Gui.Label"))!;
            Set(label, "Text", text);
            object renderer = Value(label, "TextRenderer")!;
            Set(renderer, "XmlFormatting", false);
            Set(renderer, "OversizeMode", Enum.Parse(Value(renderer, "OversizeMode")!.GetType(), "Wrap"));
            object autoSize = Value(label, "AutoSize")!;
            Set(autoSize, "AutoHeightMode", Enum.Parse(Value(autoSize, "AutoHeightMode")!.GetType(), "Enable"));
            Method(details.GetType(), "AddChild", [HalflingType("Halfling.Gui.Widget")]).Invoke(details, [label]);
        }

        private async void ChangeApproval(object modsDialog, object[] selectionArgs, object selected,
            CodeMods.Mod mod, CodeMods.Review review, bool approved)
        {
            try
            {
                if (approved)
                {
                    CodeMods.Revoke(mod);
                }
                else
                {
                    string files = string.Join("\n", review.Files);
                    if (!await ConfirmCodeApproval($"Allow the current DLLs from {mod.Name} to run with the game's permissions?\n\n{files}"))
                        return;
                    CodeMods.Approve(mod, review);
                }

                if (ReferenceEquals(SelectedMod(modsDialog), selected))
                    OnModSelected.Invoke(modsDialog, selectionArgs);
                await PromptForModRestart();
            }
            catch (Exception error)
            {
                Log($"Could not change approval for {mod.Id}: {error.GetBaseException()}");
                try { await ShowMessage("Could not change the mod's code approval."); }
                catch (Exception dialogError) { Log(dialogError.GetBaseException().Message); }
            }
        }

        private async Task PromptForModRestart()
        {
            var getText = Method(GameType("Cosmoteer.Localization.Strings"), "GetText", [typeof(string)])
                .CreateDelegate<Func<string, string>>();
            var show = Method(HalflingType("Halfling.Gui.Dialogs.TwoButtonDialog"), "Show",
                [typeof(string), typeof(string), typeof(string)]);
            var response = (Task)show.Invoke(null,
                [getText("Mods/RestartInfo"), getText("Mods/RestartNow"), getText("Mods/RestartLater")])!;
            await response;
            if (Convert.ToInt32(Value(response, "Result")) == 1)
                Method(gameApp, "RestartApp", [typeof(string[])]).Invoke(null, [new[] { "--no-mods" }]);
        }

        private async Task<bool> ConfirmCodeApproval(string message)
        {
            Type dialogType = HalflingType("Halfling.Gui.Dialogs.TwoButtonDialog");
            object dialog = Constructor(dialogType, [typeof(string), typeof(string), typeof(string)])
                .Invoke([message, "Approve code", "Cancel"]);
            Set(Value(Value(dialog, "MessageLabel")!, "TextRenderer")!, "XmlFormatting", false);
            Set(Value(dialog, "Option1Button")!, "Hotkey", null);

            object director = StaticValue(app, "Director")!;
            Type popMode = HalflingType("Halfling.Application.PopTaskMode");
            var push = Method(director.GetType(), "PushState", [HalflingType("Halfling.Application.IAppState"), popMode]);
            await (Task)push.Invoke(director, [dialog, Enum.ToObject(popMode, 0)])!;
            return Convert.ToInt32(Value(dialog, "Response")) == 1;
        }

        private Task ShowMessage(string message)
            => (Task)Method(HalflingType("Halfling.Gui.Dialogs.OneButtonDialog"), "Show", [typeof(string), typeof(string)])
                .Invoke(null, [message, null])!;

        private void Log(string message)
        {
            if (preloading)
            {
                Console.WriteLine(message);
                startupLog?.WriteLine(message);
            }
            else
            {
                log.Invoke(null, [message]);
            }
        }

        private Type GameType(string name) => gameAssembly.GetType(name, throwOnError: true)!;

        private Type HalflingType(string name) => halflingAssembly.GetType(name, throwOnError: true)!;

        private static CodeMods.Mod GetMod(object mod)
            => new(Value(mod, "Folder")!.ToString()!, Value(mod, "ID")!.ToString()!, Value(mod, "Name")!.ToString()!);

        private static object? SelectedMod(object dialog)
            => Value(Value(dialog, "_mods")!, "SelectedWidget") is { } widget ? Value(widget, "ModInfo") : null;

        private static object? StaticValue(Type type, string name)
            => AccessTools.Property(type, name) is { } property ? property.GetValue(null) : Field(type, name).GetValue(null);

        private static PropertyInfo StaticProperty(Type type, string name)
            => AccessTools.Property(type, name) ?? throw new MissingMemberException(type.FullName, name);

        private static object? Value(object instance, string name)
            => AccessTools.Property(instance.GetType(), name) is { } property ? property.GetValue(instance)
                : Field(instance.GetType(), name).GetValue(instance);

        private static void Set(object instance, string name, object? value)
        {
            var property = AccessTools.Property(instance.GetType(), name)
                ?? throw new MissingMemberException(instance.GetType().FullName, name);
            property.SetValue(instance, value);
        }

        private static FieldInfo Field(Type type, string name)
            => AccessTools.Field(type, name) ?? throw new MissingFieldException(type.FullName, name);

        private static MethodInfo Method(Type type, string name, Type[] parameters)
            => AccessTools.Method(type, name, parameters) ?? throw new MissingMethodException(type.FullName, name);

        private static ConstructorInfo Constructor(Type type, Type[] parameters)
            => AccessTools.Constructor(type, parameters) ?? throw new MissingMethodException(type.FullName, ".ctor");
    }
}
