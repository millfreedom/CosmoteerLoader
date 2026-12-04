using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Mods;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Gui;

/// <summary>
/// A dialog that displays a list of mods to synchronize.
/// </summary>
internal class ModsSyncDialog : DialogBase
{
	/// <summary>
	/// Represents a specific mod in need of synchronization.
	/// </summary>
	private class ModItem : ToggleButton
	{
		/// <summary>
		/// Gets the ModData represented by this widget.
		/// </summary>
		public ModData Mod { get; }

		/// <summary>
		/// Gets whether this is a mod that the local player has installed and enabled.
		/// </summary>
		public bool IsOwnMod { get; }

		/// <summary>
		/// Creates a new ModItem for the specified mod.
		/// </summary>
		public ModItem(ModData mod, Dictionary<string, string?> installedMods, bool notOnHost = false)
			: base(Style.Check)
		{
			if (mod == null)
			{
				throw new ArgumentNullException("mod");
			}
			Mod = mod;
			IsOwnMod = notOnHost;
			string installSource = mod.InstallSource switch
			{
				ModInstallSource.User => Strings.GetText("Mods/UserMod"), 
				ModInstallSource.BuiltIn => Strings.GetText("Mods/BuiltInMod"), 
				ModInstallSource.Workshop => Strings.FormatText("Mods/WorkshopModIDFmt", mod.SteamID), 
				_ => throw new ArgumentOutOfRangeException(), 
			};
			Height = 50f;
			Text = $"{StringTools.EscapeForXml(mod.Name)}  <fame_color>v{StringTools.EscapeForXml(mod.Version ?? "")}</fame_color>\n<gray><s14>{StringTools.EscapeForXml(mod.ID)} ({installSource})</s14></gray>";
			StateNormalTextRenderer.XmlFormatting = true;
			StateHighlightedTextRenderer.XmlFormatting = true;
			StatePressedTextRenderer.XmlFormatting = true;
			StateDisabledTextRenderer.CopySettingsFrom(StateNormalTextRenderer);
			StateDisabledNineSlice.CopySettingsFrom(StateNormalNineSlice);
			ToggleRectController.BorderPadding = new Borders(10f, 2f, 2f, 2f);
			WidgetTextRenderer status = new WidgetTextRenderer(StateNormalTextRenderer.RectProvider);
			status.CopySettingsFrom(StateNormalTextRenderer);
			status.HAlignment = HAlignment.Right;
			Components.Add(status);
			string installedVersion;
			if (notOnHost)
			{
				status.TextProvider = Strings.KeyString("ModsSync/NotOnHost");
			}
			else if (installedMods.TryGetValue(mod.ID, out installedVersion))
			{
				if (installedVersion == mod.Version)
				{
					status.TextProvider = Strings.KeyString("ModsSync/NotEnabled");
					IsSelected = true;
					return;
				}
				status.TextProvider = Strings.KeyStringFmt("ModsSync/WrongVersion", installedVersion ?? Strings.GetText("Misc/Unknown"), mod.Version ?? Strings.GetText("Misc/Unknown"));
				SelfInputActive = false;
			}
			else if (mod.SteamID != null)
			{
				status.TextProvider = Strings.KeyString("ModsSync/NotSubscribed");
				IsSelected = true;
			}
			else
			{
				status.TextProvider = Strings.KeyString("ModsSync/NotInstalled");
				SelfInputActive = false;
			}
		}
	}

	/// <summary>
	/// Identifies how mods should be synced.
	/// </summary>
	public enum ModsSyncMode
	{
		AddMissing,
		NotifyMissing,
		SyncWithHost
	}

	private const int DEFAULT_WIDTH = 600;

	private const int DEFAULT_HEIGHT = 500;

	private readonly WindowBox _window;

	private readonly ScrollBox<ModItem> _mods;

	private readonly Button? _syncBtn;

	/// <summary>
	/// After this dialog is popped, this will be true if game loading should be continued.
	/// </summary>
	public bool Continue { get; private set; }

	/// <summary>
	/// Creates a new ModsSyncDialog.
	/// </summary>
	public ModsSyncDialog(IReadOnlyCollection<ModData> theirMods, ModsSyncMode mode, bool allowSkip)
	{
		if (theirMods == null)
		{
			throw new ArgumentNullException("theirMods");
		}
		_window = new WindowBox();
		_window.Size = new IntVector2(600, 500);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.TitleTextProvider = Strings.KeyString("ModsSync/DialogName");
		_window.AutoClose = false;
		_window.Children.BorderPadding = new Borders(10f);
		_window.CloseButton.Clicked += OnCanceled;
		AddChild(_window);
		Label msgLbl = new Label
		{
			DockMode = DockMode.Top
		};
		Label label = msgLbl;
		label.TextProvider = mode switch
		{
			ModsSyncMode.AddMissing => (ITextProvider?)Strings.KeyString("ModsSync/MissingMods"), 
			ModsSyncMode.NotifyMissing => Strings.KeyString("ModsSync/MissingModsNoSync"), 
			ModsSyncMode.SyncWithHost => Strings.KeyString("ModsSync/SyncWithHost"), 
			_ => throw new ArgumentOutOfRangeException("mode", mode, null), 
		};
		msgLbl.TextRenderer.Padding = new Borders(10f, 10f, 10f, 0f);
		msgLbl.TextRenderer.XmlFormatting = true;
		msgLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_window.DockedChildren.Add(msgLbl);
		_mods = new ScrollBox<ModItem>();
		_mods.AnchorRect = AnchorPresets.Fill;
		_mods.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_mods.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_mods.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		_window.AddChild(_mods);
		List<ModInfo> loadableMods = ModInfo.LoadMods(loadActions: false, enabledOnly: false, autoDisable: false, out var _);
		Dictionary<string, string> installedMods = new Dictionary<string, string>();
		foreach (ModInfo mod in loadableMods)
		{
			installedMods.TryAdd(mod.ID, mod.Version);
		}
		foreach (ModData mod2 in theirMods)
		{
			ModItem item = new ModItem(mod2, installedMods);
			_mods.AddChild(item);
			item.SelectionChanged += delegate
			{
				RefreshSyncButton();
			};
		}
		if (mode == ModsSyncMode.SyncWithHost)
		{
			foreach (ModData mod3 in GameApp.Assets.LoadedGameplayMods)
			{
				if (!theirMods.Contains(mod3))
				{
					ModItem item2 = new ModItem(mod3, installedMods, notOnHost: true);
					_mods.AddChild(item2);
					item2.SelectionChanged += delegate
					{
						RefreshSyncButton();
					};
				}
			}
		}
		LayoutBox buttonsBox = new LayoutBox();
		buttonsBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		buttonsBox.DockMode = DockMode.Bottom;
		buttonsBox.Height = 60f;
		buttonsBox.NineSlice.Flags = NineSliceFlags.Top;
		buttonsBox.DockedChildren.BorderPadding = new Borders(10f);
		buttonsBox.DockedChildren.WidgetPadding = new Vector2(10f);
		_window.DockedChildren.Add(buttonsBox);
		if ((mode == ModsSyncMode.AddMissing || mode == ModsSyncMode.SyncWithHost) ? true : false)
		{
			_syncBtn = new Button(WidgetRules.Instance.OkayButton);
			_syncBtn.DockMode = DockMode.Left;
			_syncBtn.PercentileWidth = 25f;
			_syncBtn.TextProvider = Strings.KeyString("ModsSync/Synchronize");
			_syncBtn.Hotkey = Inputs.General.Confirm;
			_syncBtn.Clicked += OnSyncClicked;
			buttonsBox.DockedChildren.Add(_syncBtn);
			RefreshSyncButton();
		}
		if (allowSkip)
		{
			Button skipBtn = new Button(WidgetRules.Instance.OkayButton);
			skipBtn.DockMode = DockMode.Left;
			skipBtn.PercentileWidth = 25f;
			skipBtn.TextProvider = Strings.KeyString("ModsSync/Skip");
			skipBtn.Clicked += OnSkipClicked;
			buttonsBox.DockedChildren.Add(skipBtn);
		}
		Button cancelBtn = new Button();
		cancelBtn.DockMode = DockMode.Right;
		cancelBtn.PercentileWidth = 25f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCanceled;
		buttonsBox.DockedChildren.Add(cancelBtn);
		WidgetRules.AddDialogTweens(this, _window);
		WidgetRules.AddBlur(_window);
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		base.Pushed();
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
	}

	/// <summary>
	/// Called when the player clicks to synchronize the selected mods.
	/// </summary>
	private void OnSyncClicked(object? sender, EventArgs e)
	{
		Continue = false;
		App.Director.PopState(this);
		ModsDialog dlg = new ModsDialog();
		App.Director.PushState(dlg);
		dlg.SynchronizeMods(from item in _mods.Children
			where !item.IsOwnMod && item.IsSelected
			select item.Mod, from item in _mods.Children
			where item.IsOwnMod && !item.IsSelected
			select item.Mod);
	}

	/// <summary>
	/// Called when the player clicks to skip mod synchronization and play anyway.
	/// </summary>
	private void OnSkipClicked(object? sender, EventArgs e)
	{
		Continue = true;
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the player clicks to cancel mod changes.
	/// </summary>
	private void OnCanceled(object? sender, EventArgs e)
	{
		Continue = false;
		App.Director.PopState(this);
	}

	/// <summary>
	/// Refreshes the active status of the synchronize button.
	/// </summary>
	private void RefreshSyncButton()
	{
		if (_syncBtn != null)
		{
			_syncBtn.SelfInputActive = _mods.Children.Any((ModItem item) => item.IsSelected != item.IsOwnMod);
		}
	}
}
