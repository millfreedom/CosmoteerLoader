using System.Collections;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Security;
using HarmonyLib;

namespace ManagedGameHost
{
    internal sealed class ModSettingsUi
    {
        private const float SettingRowHeight = 32f;
        private const float IntegerFieldWidth = 160f;
        private static readonly string[] InteractiveButtonStates =
            ["StateNormal", "StateHighlighted", "StatePressed", "StateDisabled"];
        private static readonly string[] ButtonStates = [.. InteractiveButtonStates, "Selected"];
        private static readonly string[] SliceSprites =
        [
            "TopLeftSprite", "TopSprite", "TopRightSprite", "LeftSprite", "CenterSprite", "RightSprite",
            "BottomLeftSprite", "BottomSprite", "BottomRightSprite"
        ];

        private static ModSettingsUi? installed;

        private readonly Assembly halfling;
        private readonly Func<IReadOnlyList<ModSettingsGroup>> groups;
        private readonly Func<IReadOnlyDictionary<ModSettingOption, string>, Action?> commit;
        private readonly Action<string> log;
        private readonly ConstructorInfo adapterConstructor;
        private readonly FieldInfo applyButtonField;
        private readonly FieldInfo tabBoxField;
        private readonly PropertyInfo widgetRulesInstance;
        private readonly MethodInfo addSettingsGroup;
        private readonly MethodInfo createCategoryBox;
        private readonly MethodInfo wrapInLabeledBox;
        private readonly MethodInfo showMessage;
        private readonly ConditionalWeakTable<object, TabEdits> editsByDialog = new();

        private ModSettingsUi(Assembly game, Assembly halfling, Func<IReadOnlyList<ModSettingsGroup>> groups,
            Func<IReadOnlyDictionary<ModSettingOption, string>, Action?> commit, Action<string> log)
        {
            this.halfling = halfling;
            this.groups = groups;
            this.commit = commit;
            this.log = log;

            Type settingsDialog = game.GetType("Cosmoteer.Gui.SettingsConfig.SettingsDialog", throwOnError: true)!;
            Type settingsTab = game.GetType("Cosmoteer.Gui.SettingsConfig.SettingsTab", throwOnError: true)!;
            Type textProvider = HalflingType("Gui.Components.Text.ITextProvider");
            applyButtonField = AccessTools.Field(settingsDialog, "_applyBtn");
            tabBoxField = AccessTools.Field(settingsDialog, "_tabBox");
            widgetRulesInstance = AccessTools.Property(game.GetType("Cosmoteer.Gui.WidgetRules", throwOnError: true)!, "Instance");
            addSettingsGroup = AccessTools.Method(settingsDialog, "AddSettingsGroup",
                [HalflingType("Gui.TabBox"), textProvider, settingsTab]);
            createCategoryBox = AccessTools.Method(settingsTab, "CreateCategoryBox");
            wrapInLabeledBox = AccessTools.Method(game.GetType("Cosmoteer.Gui.UITools", throwOnError: true)!,
                "WrapInLabeledBox", [HalflingType("Gui.Widget"), textProvider, typeof(float), typeof(float), typeof(bool)]);
            showMessage = AccessTools.Method(HalflingType("Gui.Dialogs.OneButtonDialog"), "Show",
                [typeof(string), typeof(string)]);
            adapterConstructor = BuildSettingsTabAdapter(settingsTab);
        }

        internal static void Install(Harmony harmony, Assembly gameAssembly, Assembly halflingAssembly,
            Func<IReadOnlyList<ModSettingsGroup>> groups, Func<IReadOnlyDictionary<ModSettingOption, string>, Action?> commit,
            Action<string> log)
        {
            var ui = new ModSettingsUi(gameAssembly, halflingAssembly, groups, commit, log);
            Type dialog = ui.tabBoxField.DeclaringType!;
            Type gameRoot = gameAssembly.GetType("Cosmoteer.Game.GameRoot", throwOnError: true)!;
            var beforeSave = new HarmonyMethod(typeof(ModSettingsUi), nameof(BeforeSave));
            var afterSave = new HarmonyMethod(typeof(ModSettingsUi), nameof(AfterSave));
            harmony.Patch(AccessTools.Method(dialog, "OnApplyClicked", [typeof(object), typeof(EventArgs)]),
                prefix: beforeSave, postfix: afterSave);
            harmony.Patch(AccessTools.Method(dialog, "OnOkayClicked", [typeof(object), typeof(EventArgs)]),
                prefix: beforeSave, postfix: afterSave);
            installed = ui;
            harmony.Patch(AccessTools.Constructor(dialog, [gameRoot]),
                postfix: new HarmonyMethod(typeof(ModSettingsUi), nameof(AddTab)));
        }

        private static void AddTab(object __instance)
        {
            ModSettingsUi ui = installed!;
            try
            {
                ui.CreateTab(__instance);
            }
            catch (Exception error)
            {
                ui.log($"CosmoteerLoader could not add the Mod Settings tab: {error.GetBaseException()}");
            }
        }

        private static bool BeforeSave(object __instance, out Action? __state)
        {
            ModSettingsUi ui = installed!;
            __state = null;
            return !ui.editsByDialog.TryGetValue(__instance, out TabEdits? edits) || edits.TryCommit(out __state);
        }

        // Mods may open their own dialogs in a callback. Complete the native button handler first.
        private static void AfterSave(Action? __state) => __state?.Invoke();

        private void CreateTab(object dialog)
        {
            object tabs = tabBoxField.GetValue(dialog)!;
            object tabList = Get(tabs, "TabsListBox");
            object? lastTab = ((IEnumerable)Get(tabList, "Children")).Cast<object>().LastOrDefault();
            if (lastTab is null || Get(lastTab, "SelfInputActive") is true || !string.IsNullOrWhiteSpace(Get(lastTab, "Text") as string))
            {
                object spacer = New("Gui.ListItem");
                Set(spacer, "SelfInputActive", false);
                SetEnum(Get(spacer, "AutoSize"), "AutoHeightMode", "Disable");
                Set(spacer, "Height", 12f);
                foreach (string state in ButtonStates)
                    SetEnum(Get(spacer, state + "NineSlice"), "Flags", "None");
                AddChild(tabList, spacer);
            }

            object applyButton = applyButtonField.GetValue(dialog)!;
            var edits = new TabEdits(this, () => Set(applyButton, "SelfInputActive", true));
            object tab = adapterConstructor.Invoke([
                (Action<object>)edits.CreatePage,
                (Func<bool>)(() => edits.HasChanges),
                (Func<bool>)(() => edits.RequiresRestart),
                (Action)edits.FinishApply,
                (Action)edits.Revert
            ]);
            addSettingsGroup.Invoke(dialog, [tabs, TextProvider("Mod Settings"), tab]);
            editsByDialog.Add(dialog, edits);
            SetEnum(Get(tabList, "ScrollBarController"), "ShowVertical", "WhenNeeded");

            StyleTabButton(((IEnumerable)Get(tabList, "Children")).Cast<object>().Last());
        }

        private void StyleTabButton(object button)
        {
            object redText = Activator.CreateInstance(HalflingType("Graphics.Color"), [1f, 0.75f, 0.74f, 1f])!;
            object redButton = Get(widgetRulesInstance.GetValue(null)!, "BadButton");
            foreach (string state in ButtonStates)
            {
                Set(Get(button, state + "TextRenderer"), "Color", redText);
                object sourceSlice = Get(redButton, (state == "Selected" ? "StateHighlighted" : state) + "NineSlice");
                object tabSlice = Get(button, state + "NineSlice");
                // Reuse the game's red artwork while retaining each tab state's shaders and layout.
                foreach (string spriteName in SliceSprites)
                {
                    object source = Get(sourceSlice, spriteName);
                    object target = Get(tabSlice, spriteName);
                    Set(target, "Texture", Get(source, "Texture"));
                    Set(target, "UVRect", Get(source, "UVRect"));
                }
            }
        }

        private void CreatePage(object page, TabEdits edits)
        {
            IReadOnlyList<ModSettingsGroup> modGroups = groups();
            if (modGroups.Count == 0)
                AddLabel(page, "No enabled mods have registered settings.", 16);

            foreach (ModSettingsGroup group in modGroups)
            {
                object category = createCategoryBox.Invoke(null, [page, TextProvider(group.DisplayName), true])!;
                CreateEntries(category, group.Entries, edits);
            }
        }

        private void CreateEntries(object parent, IReadOnlyList<ModSettingsEntry> entries, TabEdits edits)
        {
            foreach (ModSettingsEntry entry in entries)
            {
                if (entry is ModSettingsSection section)
                {
                    object category = createCategoryBox.Invoke(null, [parent, TextProvider(section.Label), true])!;
                    if (section.Toggle is { } toggle)
                        AddSectionToggle(category, section.Label, toggle, edits);
                    CreateEntries(category, section.Entries, edits);
                }
                else if (entry is ModSettingOption option)
                {
                    AddOption(parent, option, edits);
                }
            }
        }

        private void AddSectionToggle(object category, string label, ModSettingOption option, TabEdits edits)
        {
            // Reparent the native expander while keeping its existing link to the category content.
            object siblings = Get(category, "Parent");
            object expander = ((IEnumerable)siblings).Cast<object>().First();
            bool expanded = (bool)Get(expander, "IsSelected");
            object toggle = CreateToggle(edits, option, label);
            foreach (string state in InteractiveButtonStates)
            {
                object source = Get(expander, state + "TextRenderer");
                object target = Get(toggle, state + "TextRenderer");
                Set(target, "Color", Get(source, "Color"));
                Set(target, "FontSize", Get(source, "FontSize"));
                Set(target, "FontStyle", Get(source, "FontStyle"));
            }
            SetOptionTooltip(toggle, option);
            void UpdateSectionInput() => Set(category, "SelfInputActive", Get(toggle, "IsSelected"));
            UpdateSectionInput();
            On(toggle, "SelectionChanged", UpdateSectionInput);

            object row = CreateDockedRow(toggle);
            AccessTools.Method(siblings.GetType(), "Remove").Invoke(siblings, [expander]);
            Set(expander, "TextProvider", TextProvider(string.Empty));
            AddDockedChild(row, expander, "Left", 32f);
            if (option.RestartNotice is { } notice)
                AddRestartIndicator(row, notice);
            AccessTools.Method(siblings.GetType(), "Insert").Invoke(siblings, [0, row]);
            Set(expander, "IsSelected", expanded);
        }

        private void AddOption(object parent, ModSettingOption option, TabEdits edits)
        {
            object control = option.Kind switch
            {
                ModSettingKind.Toggle => CreateToggle(edits, option, option.Label),
                ModSettingKind.Choice => CreateDropList(edits, option),
                _ => CreateTextField(edits, option)
            };
            SetOptionTooltip(control, option);

            object row = option.Kind switch
            {
                ModSettingKind.Toggle => control,
                ModSettingKind.Integer => CreateIntegerRow(control, option.Label),
                _ => wrapInLabeledBox.Invoke(null, [control, TextProvider(option.Label), 50f, SettingRowHeight, false])!
            };
            if (option.RestartNotice is { } notice)
            {
                row = CreateDockedRow(row);
                AddRestartIndicator(row, notice);
            }
            AddChild(parent, row);
        }

        private object CreateIntegerRow(object field, string text)
        {
            object label = New("Gui.Label");
            Set(label, "Text", text);
            Set(label, "Height", SettingRowHeight);
            Set(Get(label, "TextRenderer"), "XmlFormatting", false);

            object row = CreateDockedRow(label);
            AddDockedChild(row, field, "Right", IntegerFieldWidth);
            return row;
        }

        private object CreateDockedRow(object content)
        {
            object row = New("Gui.LayoutBox");
            SetEnum(Get(row, "NineSlice"), "Flags", "None");
            Set(row, "Height", SettingRowHeight);
            Set(Get(row, "Children"), "LayoutAlgorithm",
                AccessTools.Field(HalflingType("Gui.LayoutAlgorithms"), "StretchTopToBottom").GetValue(null)!);
            AddChild(row, content);
            return row;
        }

        private static void AddDockedChild(object row, object child, string side, float width)
        {
            SetEnum(child, "DockMode", side);
            SetEnum(Get(child, "AutoSize"), "AutoWidthMode", "Disable");
            Set(child, "Width", width);
            object children = Get(row, "DockedChildren");
            AccessTools.Method(children.GetType(), "Add").Invoke(children, [child]);
        }

        private void AddRestartIndicator(object row, ModSettingsRestartNotice notice)
        {
            object indicator = New("Gui.Label");
            Set(indicator, "Text", "!");
            SetEnum(indicator, "InputBlockMode", "Never");
            SetEnum(Get(indicator, "NineSlice"), "Flags", "None");
            object renderer = Get(indicator, "TextRenderer");
            SetEnum(renderer, "HAlignment", "Center");
            SetEnum(renderer, "VAlignment", "Center");
            SetEnum(renderer, "FontStyle", "Bold");
            Set(renderer, "FontSize", 20);
            object widgetRules = widgetRulesInstance.GetValue(null)!;
            Set(renderer, "Color", AccessTools.Field(widgetRules.GetType(), "BadTextColor").GetValue(widgetRules)!);
            SetTooltip(indicator, notice.Tooltip);
            AddDockedChild(row, indicator, "Right", 24f);
        }

        private static void SetOptionTooltip(object control, ModSettingOption option)
        {
            var notes = new List<string>();
            if (!string.IsNullOrWhiteSpace(option.Description))
                notes.Add(option.Description);
            if (RangeText(option) is { } range)
                notes.Add(range);
            if (notes.Count != 0)
                SetTooltip(control, string.Join("\n", notes));
        }

        private static void SetTooltip(object widget, string tooltip)
        {
            object toolTips = Get(widget, "ToolTips");
            string escaped = SecurityElement.Escape(tooltip)!;
            Set(toolTips, "Text", escaped);
            Set(toolTips, "InputDisabledText", escaped);
        }

        private static string? RangeText(ModSettingOption option) => (option.Minimum, option.Maximum) switch
        {
            (double minimum, double maximum) => FormattableString.Invariant($"Range {minimum} to {maximum}."),
            (double minimum, null) => FormattableString.Invariant($"Minimum {minimum}."),
            (null, double maximum) => FormattableString.Invariant($"Maximum {maximum}."),
            _ => null
        };

        private object CreateToggle(TabEdits edits, ModSettingOption option, string label)
        {
            Type style = HalflingType("Gui.ToggleButton+Style");
            object button = New("Gui.ToggleButton", Enum.Parse(style, "Check"));
            foreach (string state in InteractiveButtonStates)
                Set(Get(button, state + "TextRenderer"), "XmlFormatting", false);
            Set(button, "Text", label);
            Set(button, "Height", SettingRowHeight);
            Set(button, "IsSelected", edits.GetValue(option) == "true");
            On(button, "SelectionChanged", () =>
                edits.SetValue(option, (bool)Get(button, "IsSelected") ? "true" : "false"));
            return button;
        }

        private object CreateDropList(TabEdits edits, ModSettingOption option)
        {
            object dropList = New("Gui.DropList");
            foreach (string state in InteractiveButtonStates)
                Set(Get(dropList, state + "TextRenderer"), "XmlFormatting", false);
            object list = Get(dropList, "ListBox");
            var values = new Dictionary<object, string>();
            string current = edits.GetValue(option);
            foreach (var choice in option.Choices)
            {
                object item = New("Gui.ListItem");
                foreach (string state in ButtonStates)
                    Set(Get(item, state + "TextRenderer"), "XmlFormatting", false);
                Set(item, "Text", choice.Label);
                AddChild(list, item);
                values.Add(item, choice.Value);
                if (choice.Value == current)
                    Set(dropList, "SelectedWidget", item);
            }

            On(Get(list, "SelectionManager"), "WidgetSelected", () =>
            {
                object? item = AccessTools.Property(dropList.GetType(), "SelectedWidget").GetValue(dropList);
                if (item is not null && values.TryGetValue(item, out string? value))
                    edits.SetValue(option, value);
            });
            return dropList;
        }

        private object CreateTextField(TabEdits edits, ModSettingOption option)
        {
            Type style = HalflingType("Gui.TextEditField+Style");
            object field = New("Gui.TextEditField", Enum.Parse(style, "SingleLine"));
            Set(field, "Text", edits.GetValue(option));
            On(field, "TextChanged", () => edits.SetValue(option, (string)Get(field, "Text")));
            return field;
        }

        private void AddLabel(object parent, string text, int fontSize)
        {
            object label = New("Gui.Label");
            object renderer = Get(label, "TextRenderer");
            Set(renderer, "XmlFormatting", false);
            Set(renderer, "FontSize", fontSize);
            SetEnum(renderer, "HAlignment", "Left");
            SetEnum(renderer, "OversizeMode", "Wrap");
            SetEnum(Get(label, "AutoSize"), "AutoHeightMode", "Enable");
            Set(label, "Text", text);
            AddChild(parent, label);
        }

        private void ReportError(string message, Exception error)
        {
            log($"CosmoteerLoader could not apply mod settings: {error.GetBaseException()}");
            showMessage.Invoke(null, [message, null]);
        }

        private object TextProvider(string text) => New("Gui.Components.Text.SimpleTextProvider", text, null);

        private Type HalflingType(string name) => halfling.GetType("Halfling." + name, throwOnError: true)!;

        private object New(string type, params object?[] args) => Activator.CreateInstance(HalflingType(type), args)!;

        private static object Get(object instance, string property) =>
            AccessTools.Property(instance.GetType(), property).GetValue(instance)!;

        private static void Set(object instance, string property, object value) =>
            AccessTools.Property(instance.GetType(), property).SetValue(instance, value);

        private static void SetEnum(object instance, string property, string value)
        {
            PropertyInfo info = AccessTools.Property(instance.GetType(), property);
            info.SetValue(instance, Enum.Parse(info.PropertyType, value));
        }

        private static void AddChild(object parent, object widget) =>
            AccessTools.Method(parent.GetType(), "AddChild").Invoke(parent, [widget]);

        private static void On(object instance, string name, Action callback)
        {
            EventInfo evt = instance.GetType().GetEvent(name)!;
            var listener = new EventHandler((_, _) => callback());
            evt.AddEventHandler(instance, Delegate.CreateDelegate(evt.EventHandlerType!, listener.Target, listener.Method));
        }

        // The game consumes internal SettingsTab instances. This adapter implements those virtual
        // calls without tying the loader build to a particular game assembly.
        private static ConstructorInfo BuildSettingsTabAdapter(Type settingsTab)
        {
            var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("CosmoteerLoader.SettingsTab"),
                AssemblyBuilderAccess.Run);
            assembly.SetCustomAttribute(new CustomAttributeBuilder(
                typeof(IgnoresAccessChecksToAttribute).GetConstructor([typeof(string)])!,
                [settingsTab.Assembly.GetName().Name!]));
            TypeBuilder adapter = assembly.DefineDynamicModule("SettingsTab").DefineType("ModSettingsTab",
                TypeAttributes.Public | TypeAttributes.Sealed, settingsTab);

            (string Method, Type Delegate)[] overrides =
            [
                ("CreateSettingsGui", typeof(Action<object>)),
                ("HasChanges", typeof(Func<bool>)),
                ("get_RequiresRestart", typeof(Func<bool>)),
                ("ApplySettings", typeof(Action)),
                ("RevertSettings", typeof(Action))
            ];

            Type[] delegateTypes = overrides.Select(entry => entry.Delegate).ToArray();
            ILGenerator constructor = adapter.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard,
                delegateTypes).GetILGenerator();
            constructor.Emit(OpCodes.Ldarg_0);
            constructor.Emit(OpCodes.Call, AccessTools.Constructor(settingsTab, []));

            for (int i = 0; i < overrides.Length; i++)
            {
                (string name, Type delegateType) = overrides[i];
                FieldBuilder handler = adapter.DefineField("_" + name, delegateType,
                    FieldAttributes.Private | FieldAttributes.InitOnly);
                constructor.Emit(OpCodes.Ldarg_0);
                constructor.Emit(OpCodes.Ldarg, (short)(i + 1));
                constructor.Emit(OpCodes.Stfld, handler);

                MethodInfo baseMethod = AccessTools.Method(settingsTab, name);
                Type[] parameters = baseMethod.GetParameters().Select(parameter => parameter.ParameterType).ToArray();
                MethodBuilder method = adapter.DefineMethod(name, MethodAttributes.Public | MethodAttributes.Virtual
                    | MethodAttributes.HideBySig, baseMethod.ReturnType, parameters);
                ILGenerator body = method.GetILGenerator();
                body.Emit(OpCodes.Ldarg_0);
                body.Emit(OpCodes.Ldfld, handler);
                for (int argument = 0; argument < parameters.Length; argument++)
                    body.Emit(OpCodes.Ldarg, (short)(argument + 1));
                body.Emit(OpCodes.Callvirt, delegateType.GetMethod("Invoke")!);
                body.Emit(OpCodes.Ret);
                adapter.DefineMethodOverride(method, baseMethod);
            }

            constructor.Emit(OpCodes.Ret);
            return adapter.CreateType()!.GetConstructor(delegateTypes)!;
        }

        private sealed class TabEdits(ModSettingsUi ui, Action enableApply)
        {
            private readonly Dictionary<ModSettingOption, string> draft = new();

            public bool HasChanges => draft.Count != 0;
            public bool RequiresRestart { get; private set; }

            public string GetValue(ModSettingOption option) => draft.GetValueOrDefault(option, option.Value);

            public void SetValue(ModSettingOption option, string value)
            {
                if (value == option.Value)
                    draft.Remove(option);
                else
                {
                    draft[option] = value;
                    enableApply();
                }
            }

            public void CreatePage(object page)
            {
                try
                {
                    ui.CreatePage(page, this);
                }
                catch (Exception error)
                {
                    ui.log($"CosmoteerLoader could not display mod settings: {error.GetBaseException()}");
                    ui.AddLabel(page, "Mod settings could not be displayed.", 16);
                }
            }

            public bool TryCommit(out Action? notify)
            {
                notify = null;
                if (!HasChanges)
                    return true;

                var changes = new Dictionary<ModSettingOption, string>();
                foreach ((ModSettingOption option, string value) in draft)
                {
                    try
                    {
                        string normalized = option.Normalize(value);
                        if (normalized != option.Value)
                            changes.Add(option, normalized);
                    }
                    catch (ArgumentException error)
                    {
                        string instruction = option.Kind switch
                        {
                            ModSettingKind.Integer => "Enter a whole number.",
                            ModSettingKind.Number => "Enter a number using a period as the decimal separator.",
                            _ => "Choose a valid value."
                        };
                        ui.ReportError($"Invalid value for {option.Label}. {instruction} {RangeText(option)}".TrimEnd(), error);
                        return false;
                    }
                }

                try
                {
                    notify = ui.commit(changes);
                }
                catch (Exception error)
                {
                    ui.ReportError("Could not save mod settings. Your edits are still open. Check the game log for details.", error);
                    return false;
                }

                RequiresRestart = changes.Keys.Any(option => option.RestartNotice?.PromptToRestartGame == true);
                draft.Clear();
                return true;
            }

            public void FinishApply() => RequiresRestart = false;

            public void Revert() => draft.Clear();
        }
    }
}

namespace System.Runtime.CompilerServices
{
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    internal sealed class IgnoresAccessChecksToAttribute(string assemblyName) : Attribute
    {
        public string AssemblyName { get; } = assemblyName;
    }
}
