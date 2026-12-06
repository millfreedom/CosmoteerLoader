using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Mods;
using Cosmoteer.Multiplayer;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Platforms;
using Steamworks;

namespace Cosmoteer.Gui;

/// <summary>
/// A dialog that allows the user to turn mods on and off.
/// </summary>
internal class ModsDialog : DialogBase
{
	/// <summary>
	/// A list item that allows a single mod to be selected and enabled/disabled.
	/// </summary>
	private class ModItem : LayoutBox, ISelectableWidget
	{
		private readonly ModsDialog _dialog;

		private readonly ListItem _item;

		private readonly ToggleButton _toggle;

		/// <summary>
		/// Gets the ModInfo object for this ModItem.
		/// </summary>
		public ModInfo ModInfo { get; }

		/// <summary>
		/// Gets or sets whether this ModItem is currently selected.
		/// </summary>
		public bool IsSelected
		{
			set
			{
				_item.IsSelected = value;
			}
		}

		/// <summary>
		/// Gets whether this mod is currently selected to be enabled.
		/// </summary>
		public bool IsModEnabled
		{
			get
			{
				return _toggle.IsSelected;
			}
			set
			{
				_toggle.IsSelected = value;
			}
		}

		/// <summary>
		/// Sets the ISelectionManager object that is used to manage the selection state of the attached Widget.
		/// If null, then the selection state of the Widget will be managed by itself.
		/// </summary>
		ISelectionManager? ISelectableWidget.SelectionManager
		{
			set
			{
				_item.SelectionController.SelectionManager = value;
			}
		}

		/// <summary>
		/// Creates a new ModItem for the specified ModInfo.
		/// </summary>
		public ModItem(ModsDialog dialog, ModInfo modInfo, bool? overrideEnabled)
		{
			if (dialog == null)
			{
				throw new ArgumentNullException("dialog");
			}
			if (modInfo == null)
			{
				throw new ArgumentNullException("modInfo");
			}
			_dialog = dialog;
			ModInfo = modInfo;
			NineSlice.Flags = NineSliceFlags.None;
			Height = 32f;
			_item = new ListItem();
			_item.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_item.SelectedTextRenderer.XmlFormatting = true;
			_item.StateNormalTextRenderer.XmlFormatting = true;
			_item.StateHighlightedTextRenderer.XmlFormatting = true;
			_item.StatePressedTextRenderer.XmlFormatting = true;
			_item.StateDisabledTextRenderer.XmlFormatting = true;
			_item.Left = 32f;
			_item.DoubleClicked += delegate
			{
				IsModEnabled = !IsModEnabled;
			};
			AddChild(_item);
			_item.Components.Remove(_item.SelectionController);
			Components.Add(_item.SelectionController);
			_toggle = new ToggleButton(ToggleButton.Style.Check);
			_toggle.PercentileRect = new Rect(0f, 0f, 0f, 100f);
			_toggle.Width = 32f;
			_toggle.IsSelected = overrideEnabled ?? Settings.EnabledMods.Contains(modInfo.Folder);
			AddChild(_toggle);
			_item.TextProvider = GetText(_toggle.IsSelected);
			_toggle.Selected += OnEnabled;
			_toggle.SelectionChanged += OnEnabledOrDisabled;
		}

		/// <summary>
		/// Returns the text to display on this ModItem.
		/// </summary>
		private ITextProvider GetText(bool enabled)
		{
			if (enabled)
			{
				return Strings.KeyStringFmt("Mods/ModOnFmt", ModInfo.Name);
			}
			return Strings.KeyStringFmt("Mods/ModOffFmt", ModInfo.Name);
		}

		/// <summary>
		/// Called when this mod is enabled.
		/// </summary>
		private async void OnEnabled(object? sender, EventArgs e)
		{
			if (!_dialog._skipCompatibilityCheck && !ModInfo.IsCompatibleWithGameVersion() && await TwoButtonDialog.Show(Strings.GetText("Mods/IncompatibleWarning")) == TwoButtonDialog.DialogResponse.Option2)
			{
				_toggle.IsSelected = false;
			}
		}

		/// <summary>
		/// Called when this mod is enabled or disabled.
		/// </summary>
		private void OnEnabledOrDisabled(object? sender, EventArgs e)
		{
			_item.TextProvider = GetText(_toggle.IsSelected);
			_dialog.RefreshToggleButtons();
		}
	}

	private const int DEFAULT_WIDTH = 700;

	private const int DEFAULT_HEIGHT = 500;

	private readonly WindowBox _window;

	private readonly ListBox<ModItem> _mods;

	private readonly ScrollBox _descBox;

	private readonly Halfling.Gui.Button _activateBtn;

	private readonly Halfling.Gui.Button _deactivateBtn;

	private readonly Halfling.Gui.Label? _downloadLbl;

	private readonly HashSet<string> _autoEnableWorkshopMods = new HashSet<string>();

	private bool _skipCompatibilityCheck;

	/// <summary>
	/// Creates a new ModsDialog.
	/// </summary>
	public ModsDialog()
	{
		ToolTipBox toolTip = new ToolTipBox();
		AddDropTarget(toolTip);
		ToolTipDisplay = toolTip;
		_window = new WindowBox();
		_window.Size = new IntVector2(700, 500);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.TitleTextProvider = Strings.KeyString("Mods/DialogName");
		_window.AutoClose = false;
		_window.CloseButton.Clicked += OnCanceled;
		AddChild(_window);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuDown);
		menu.DockMode = DockMode.Right;
		menu.AddItem(Strings.KeyString("Mods/InstallMod"), null, OnInstallModClicked);
		menu.AddItem(Strings.KeyString("Mods/ActivateAll"), null, OnActivateAllClicked);
		menu.AddItem(Strings.KeyString("Mods/DeactivateAll"), null, OnDeactivateAllClicked);
		menu.AddItem(Strings.KeyString("Mods/UninstallAll"), null, OnUninstallAllClicked);
		MenuSubCategory showFolder = menu.AddSubCategory(Strings.KeyString("Mods/ShowFolder"));
		showFolder.AddItem(Strings.KeyString("Mods/BuiltInFolder"), null, OnShowBuiltInFolderClicked);
		showFolder.AddItem(Strings.KeyString("Mods/UserFolder"), null, OnShowUserFolderClicked);
		_window.TitleBox.DockedChildren.Add(menu);
		SimpleBox buttonsBox = new SimpleBox();
		buttonsBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		buttonsBox.DockMode = DockMode.Bottom;
		buttonsBox.Height = 60f;
		buttonsBox.NineSlice.Flags = NineSliceFlags.Top;
		buttonsBox.Children.BorderPadding = new Borders(10f);
		_window.DockedChildren.Add(buttonsBox);
		Halfling.Gui.Button okayBtn = new Halfling.Gui.Button(WidgetRules.Instance.OkayButton)
		{
			PercentileRect = new Rect(0f, 0f, 30f, 100f)
		};
		okayBtn.Right -= 5f;
		okayBtn.TextProvider = Strings.KeyString("Misc/Okay");
		okayBtn.Hotkey = Inputs.General.Confirm;
		okayBtn.Clicked += OnOkayClicked;
		buttonsBox.AddChild(okayBtn);
		Halfling.Gui.Button cancelBtn = new Halfling.Gui.Button();
		cancelBtn.PercentileRect = new Rect(30f, 0f, 30f, 100f);
		cancelBtn.Left = 5f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCanceled;
		buttonsBox.AddChild(cancelBtn);
		if (Steam.IsInitialized)
		{
			Halfling.Gui.Button workshopBtn = new Halfling.Gui.Button();
			workshopBtn.PercentileRect = new Rect(60f, 0f, 40f, 100f);
			workshopBtn.Left = 10f;
			workshopBtn.TextProvider = Strings.KeyString("Mods/SteamWorkshop");
			workshopBtn.Clicked += delegate
			{
				if (SteamUtils.IsOverlayEnabled())
				{
					SteamFriends.ActivateGameOverlayToWebPage($"http://steamcommunity.com/workshop/browse?appid={Steam.AppID}&requiredtags%5B%5D=Mods");
				}
				else
				{
					Util.ShellExecute($"steam://url/SteamWorkshopPage/{Steam.AppID}");
				}
			};
			buttonsBox.AddChild(workshopBtn);
		}
		_mods = new ListBox<ModItem>();
		_mods.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		_mods.NineSlice.Flags = NineSliceFlags.Right;
		_mods.DockMode = DockMode.Left;
		_mods.PercentileWidth = 50f;
		_mods.ChildMask.SelfActive = false;
		_mods.SelectionManager.WidgetSelected += OnModSelected;
		_mods.SelectionManager.WidgetDeselected += OnModDeselected;
		_window.DockedChildren.Add(_mods);
		if (GameApp.IsNoModsMode)
		{
			Halfling.Gui.Label noModsLbl = new Halfling.Gui.Label();
			noModsLbl.TextProvider = Strings.KeyString("Mods/NoModsMode");
			noModsLbl.TextRenderer.XmlFormatting = true;
			noModsLbl.TextRenderer.Padding = new Borders(10f);
			noModsLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			noModsLbl.DockMode = DockMode.Top;
			_mods.DockedChildren.Insert(0, noModsLbl);
		}
		if (Steam.IsInitialized)
		{
			_downloadLbl = new Halfling.Gui.Label();
			_downloadLbl.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
			_downloadLbl.TextRenderer.Padding = new Borders(10f);
			_downloadLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			_downloadLbl.DockMode = DockMode.Bottom;
			_downloadLbl.SelfActive = false;
			_mods.DockedChildren.Insert(0, _downloadLbl);
		}
		_descBox = new ScrollBox();
		_descBox.AnchorRect = AnchorPresets.Fill;
		_descBox.NineSlice.Flags = NineSliceFlags.None;
		_descBox.Children.BorderPadding = new Borders(10f);
		_descBox.Children.WidgetPadding = new Vector2(5f);
		_descBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_descBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		_descBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_window.AddChild(_descBox);
		SimpleBox toggleBox = new SimpleBox();
		toggleBox.NineSlice.Flags = NineSliceFlags.None;
		toggleBox.Height = 60f;
		toggleBox.DockMode = DockMode.Bottom;
		toggleBox.Children.BorderPadding = new Borders(10f);
		_descBox.DockedChildren.Insert(0, toggleBox);
		_activateBtn = new Halfling.Gui.Button(WidgetRules.Instance.GoodButton);
		_activateBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_activateBtn.Right = -5f;
		_activateBtn.TextProvider = Strings.KeyString("Mods/Activate");
		_activateBtn.Clicked += OnActivateClicked;
		toggleBox.AddChild(_activateBtn);
		_deactivateBtn = new Halfling.Gui.Button(WidgetRules.Instance.BadButton);
		_deactivateBtn.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		_deactivateBtn.Left = 5f;
		_deactivateBtn.TextProvider = Strings.KeyString("Mods/Deactivate");
		_deactivateBtn.Clicked += OnDeactivateClicked;
		toggleBox.AddChild(_deactivateBtn);
		RefreshToggleButtons();
		WidgetRules.AddDialogTweens(this, _window);
		WidgetRules.AddBlur(_window);
	}

	/// <summary>
	/// Enables any mods from the specified collection that are not enabled.
	/// </summary>
	public async void SynchronizeMods(IEnumerable<ModData> enableTheirMods, IEnumerable<ModData>? disableOurMods = null)
	{
		Dictionary<string, ModData> toEnable = new Dictionary<string, ModData>();
		foreach (ModData mod in enableTheirMods)
		{
			toEnable.TryAdd(mod.ID, mod);
		}
		_skipCompatibilityCheck = true;
		int enabledCount = 0;
		foreach (ModItem item in _mods.Children)
		{
			if (toEnable.TryGetValue(item.ModInfo.ID, out ModData data) && data.Version == item.ModInfo.Version)
			{
				toEnable.Remove(item.ModInfo.ID);
				item.IsModEnabled = true;
				enabledCount++;
			}
		}
		_skipCompatibilityCheck = false;
		int disabledCount = 0;
		if (disableOurMods != null)
		{
			HashSet<string> toDisable = new HashSet<string>(disableOurMods.Select((ModData md) => md.ID));
			foreach (ModItem item2 in _mods.Children)
			{
				if (toDisable.Remove(item2.ModInfo.ID))
				{
					item2.IsModEnabled = false;
					disabledCount++;
				}
			}
		}
		int downloadingCount = 0;
		if (Steam.IsInitialized)
		{
			foreach (ModData mod2 in new List<ModData>(toEnable.Values))
			{
				string workshopID = mod2.SteamID;
				if (workshopID != null && ulong.TryParse(workshopID, out var id))
				{
					RemoteStorageSubscribePublishedFileResult_t? remoteStorageSubscribePublishedFileResult_t = await SteamUGC.SubscribeItem(new PublishedFileId_t(id)).GetAsyncResult<RemoteStorageSubscribePublishedFileResult_t>();
					if (remoteStorageSubscribePublishedFileResult_t.HasValue && remoteStorageSubscribePublishedFileResult_t.GetValueOrDefault().m_eResult == EResult.k_EResultOK)
					{
						toEnable.Remove(mod2.ID);
						_autoEnableWorkshopMods.Add(workshopID);
						downloadingCount++;
					}
				}
			}
		}
		StringBuilder results = new StringBuilder();
		if (enabledCount > 0)
		{
			_AddResults(Strings.FormatText("Mods/ModsEnabledFmt", enabledCount));
		}
		if (disabledCount > 0)
		{
			_AddResults(Strings.FormatText("Mods/ModsDisabledFmt", disabledCount));
		}
		if (downloadingCount > 0)
		{
			_AddResults(Strings.FormatText("Mods/ModsDownloadingFmt", downloadingCount));
		}
		if (toEnable.Count > 0)
		{
			_AddResults(Strings.FormatText("Mods/ModsFailedFmt", toEnable.Count));
		}
		if (results.Length == 0)
		{
			results.Append(Strings.GetText("Mods/NoChanges"));
		}
		OneButtonDialog.Show(results.ToString());
		void _AddResults(string str)
		{
			if (results.Length > 0)
			{
				results.Append("\n\n");
			}
			results.Append(str);
		}
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		base.Pushed();
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
		PopulateModsList();
		if (Steam.IsInitialized)
		{
			Steam.RegisterCallback<RemoteStoragePublishedFileSubscribed_t>(OnWorkshopItemSubscribed);
			Steam.RegisterCallback<RemoteStoragePublishedFileUnsubscribed_t>(OnWorkshopItemUnsubscribed);
			Steam.RegisterCallback<ItemInstalled_t>(OnWorkshopItemInstalled);
		}
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		base.Popped();
		if (Steam.IsInitialized)
		{
			Steam.UnregisterCallback<RemoteStoragePublishedFileSubscribed_t>(OnWorkshopItemSubscribed);
			Steam.UnregisterCallback<RemoteStoragePublishedFileUnsubscribed_t>(OnWorkshopItemUnsubscribed);
			Steam.UnregisterCallback<ItemInstalled_t>(OnWorkshopItemInstalled);
		}
	}

	/// <summary>
	/// Handles user input.
	/// </summary>
	public override void Input()
	{
		try
		{
			base.Input();
		}
		catch (Exception ex) when (ex.InnerException is XmlException)
		{
			_mods.SelectedWidget = null;
			_descBox.Children.Clear();
			if (App.Director.PeekState() == this)
			{
				ExceptionDialog.Show(ex);
			}
		}
	}

	/// <summary>
	/// Draws the GUI to the screen.
	/// </summary>
	public override void Draw()
	{
		try
		{
			base.Draw();
		}
		catch (Exception ex) when (ex.InnerException is XmlException)
		{
			_mods.SelectedWidget = null;
			_descBox.Children.Clear();
			if (App.Director.PeekState() == this)
			{
				ExceptionDialog.Show(ex);
			}
		}
	}

	/// <summary>
	/// Populates the specified list box with the list of mods.
	/// </summary>
	private void PopulateModsList()
	{
		Dictionary<AbsolutePath, bool> enabledStates = new Dictionary<AbsolutePath, bool>();
		foreach (ModItem item in _mods.Children)
		{
			enabledStates.Add(item.ModInfo.Folder, item.IsModEnabled);
		}
		_mods.Children.Clear();
		_descBox.Children.Clear();
		List<(string, string)> errorList = new List<(string, string)>();
		bool autoDisabled;
		foreach (ModInfo modInfo in ModInfo.LoadMods(loadActions: false, enabledOnly: false, autoDisable: false, out autoDisabled, errorList))
		{
			bool? overrideEnabled = null;
			if (enabledStates.TryGetValue(modInfo.Folder, out var enabled))
			{
				overrideEnabled = enabled;
			}
			ModItem mi = new ModItem(this, modInfo, overrideEnabled);
			_mods.AddChild(mi);
			string workshopID = mi.ModInfo.SteamID;
			if (workshopID != null && _autoEnableWorkshopMods.Remove(workshopID))
			{
				_skipCompatibilityCheck = true;
				mi.IsModEnabled = true;
				_skipCompatibilityCheck = false;
			}
			mi.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				mi.IsSelected = true;
				Halfling.Gui.ContextMenu contextMenu = new Halfling.Gui.ContextMenu();
				contextMenu.AddItem(Strings.KeyString("Mods/ShowFolder"), null, delegate
				{
					try
					{
						Util.ShellExecute(modInfo.Folder);
					}
					catch (Exception ex)
					{
						OneButtonDialog.Show(ex.Message);
					}
				});
				if (mi.ModInfo.InstallSource == ModInstallSource.User)
				{
					contextMenu.AddItem(Strings.KeyString("Mods/UninstallMod"), null, async delegate
					{
						if (await TwoButtonDialog.Show(Strings.GetText("Mods/UninstallConfirm")) == TwoButtonDialog.DialogResponse.Option1)
						{
							try
							{
								ZeroButtonDialog zbd = new ZeroButtonDialog(Strings.GetText("Mods/UninstallingMod"));
								App.Director.PushState(zbd);
								await Task.Run(() =>
								{
									Directory.Delete(modInfo.Folder, recursive: true);
								});
								App.Director.PopState(zbd);
							}
							catch (Exception exception)
							{
								ExceptionDialog.Show(exception);
								return;
							}
							Settings.EnabledMods.Remove(modInfo.Folder);
							PopulateModsList();
							OneButtonDialog.Show(Strings.GetText("Mods/UninstallComplete"));
						}
					});
					contextMenu.AddItem(Strings.KeyString("Mods/CreatePackage"), null, delegate
					{
						string? exportPath = DesktopFileDialog.Save("Mod Zip Files (*.zip)|*.zip",
							App.Platform.GetSpecialFolder(SpecialFolder.Desktop),
							string.Concat(modInfo.Folder.Filename, ".zip"), restoreDirectory: true)?.Filename;
						if (exportPath != null)
						{
							try
							{
								if (File.Exists(exportPath))
								{
									File.Delete(exportPath);
								}
								ZipFile.CreateFromDirectory(modInfo.Folder, exportPath, CompressionLevel.Optimal, includeBaseDirectory: false);
							}
							catch (Exception exception)
							{
								ExceptionDialog.Show(exception);
								return;
							}
							OneButtonDialog.Show(Strings.GetText("Mods/CreatePackageSuccessful"));
						}
					});
					if (Steam.IsInitialized)
					{
						contextMenu.AddItem(Strings.KeyString("Mods/WorkshopUpload"), null, delegate
						{
							App.Director.PushState(new WorkshopUploaderDialog(mi.ModInfo));
						});
					}
				}
				if (Steam.IsInitialized && mi.ModInfo.InstallSource == ModInstallSource.Workshop)
				{
					contextMenu.AddItem(Strings.KeyString("Mods/ViewInWorkshop"), null, delegate
					{
						string text = mi.ModInfo.Folder.Filename;
						Steam.OpenURL("steam://url/CommunityFilePage/" + text, out var _);
					});
					contextMenu.AddItem(Strings.KeyString("Mods/Unsubscribe"), null, delegate
					{
						string steamID = mi.ModInfo.SteamID;
						if (steamID != null && ulong.TryParse(steamID, out var result))
						{
							SteamUGC.UnsubscribeItem(new PublishedFileId_t(result));
						}
					});
				}
				contextMenu.ShowNearCursor(this);
			}, WidgetRules.Instance.RightClickCursor);
		}
		ShowErrors(errorList);
		if (Steam.IsInitialized)
		{
			int downloadingCount = Steam.CountInProgressDownloads();
			if (downloadingCount > 0)
			{
				_downloadLbl.TextProvider = Strings.KeyStringFmt("Mods/WorkshopItemsDownloadingFmt", downloadingCount);
				_downloadLbl.SelfActive = true;
			}
			else
			{
				_downloadLbl.SelfActive = false;
			}
		}
	}

	/// <summary>
	/// Shows an error box for each of the specified errors.
	/// </summary>
	private static async void ShowErrors(IEnumerable<(string ModID, string Error)> errors)
	{
		foreach (var error2 in errors)
		{
			string modID = error2.ModID;
			string error = error2.Error;
			string text = Strings.FormatText("Mods/ModLoadError", modID, error);
			Logger.Log(text);
			await ExceptionDialog.Show(text);
		}
	}

	/// <summary>
	/// Called when a mod is selected.
	/// </summary>
	private void OnModSelected(object? sender, WidgetEventArgs e)
	{
		ModInfo modInfo = _mods.SelectedWidget.ModInfo;
		_descBox.Children.Clear();
		try
		{
			Halfling.Gui.Label nameLbl = new Halfling.Gui.Label();
			nameLbl.Text = modInfo.Name;
			nameLbl.TextRenderer.FontSize = 24;
			nameLbl.TextRenderer.HAlignment = HAlignment.Left;
			nameLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
			nameLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			_descBox.AddChild(nameLbl);
			Halfling.Gui.Label sourceLbl = new Halfling.Gui.Label();
			Halfling.Gui.Label label = sourceLbl;
			label.Text = modInfo.InstallSource switch
			{
				ModInstallSource.User => Strings.GetText("Mods/UserMod"), 
				ModInstallSource.BuiltIn => Strings.GetText("Mods/BuiltInMod"), 
				ModInstallSource.Workshop => Strings.FormatText("Mods/WorkshopModIDFmt", modInfo.SteamID), 
				_ => throw new ArgumentOutOfRangeException(), 
			};
			sourceLbl.RenderSettings.ColorScale = new Color(1f, 1f, 1f, 0.5f);
			sourceLbl.TextRenderer.HAlignment = HAlignment.Left;
			sourceLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
			sourceLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			_descBox.AddChild(sourceLbl);
			Halfling.Gui.Label idLbl = new Halfling.Gui.Label();
			idLbl.Text = "ID: " + modInfo.ID;
			idLbl.RenderSettings.ColorScale = new Color(1f, 1f, 1f, 0.5f);
			idLbl.TextRenderer.HAlignment = HAlignment.Left;
			idLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
			idLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			_descBox.AddChild(idLbl);
			if (modInfo.Version != null)
			{
				Halfling.Gui.Label versionLbl = new Halfling.Gui.Label();
				versionLbl.TextProvider = Strings.KeyStringFmt("Mods/VersionFmt", modInfo.Version);
				versionLbl.RenderSettings.ColorScale = new Color(1f, 1f, 1f, 0.5f);
				versionLbl.TextRenderer.HAlignment = HAlignment.Left;
				versionLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
				versionLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
				_descBox.AddChild(versionLbl);
			}
			if (modInfo.Author != null)
			{
				Halfling.Gui.Label authorLbl = new Halfling.Gui.Label();
				authorLbl.TextProvider = Strings.KeyStringFmt("Mods/AuthorFmt", modInfo.Author);
				authorLbl.RenderSettings.ColorScale = new Color(1f, 1f, 1f, 0.5f);
				authorLbl.TextRenderer.HAlignment = HAlignment.Left;
				authorLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
				authorLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
				_descBox.AddChild(authorLbl);
			}
			if (modInfo.Logo != null)
			{
				TextureFactory textures = App.Graphics.Textures;
				string? filepath = modInfo.Logo;
				int? mipLevels = 2;
				CompressionFormat? compression = CompressionFormat.None;
				TextureSampleMode? sampleMode = TextureSampleMode.Point;
				bool? useExisting = false;
				Texture logo = textures.Load(filepath, mipLevels, null, null, null, compression, sampleMode, null, null, null, null, useExisting);
				Image logoImg = new Image(logo);
				logoImg.Sprite.ScaleMode = SpriteScaleMode.None;
				logoImg.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
				_descBox.AddChild(logoImg);
			}
			if (modInfo.Description != null)
			{
				Halfling.Gui.Label descLbl = new Halfling.Gui.Label();
				descLbl.Text = modInfo.Description;
				descLbl.TextRenderer.HAlignment = HAlignment.Left;
				descLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
				descLbl.TextRenderer.XmlFormatting = true;
				descLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
				_descBox.AddChild(descLbl);
			}
		}
		catch (Exception ex)
		{
			_descBox.Children.Clear();
			Logger.Log(ex.ToString());
			OneButtonDialog.Show(ex.Message);
		}
		RefreshToggleButtons();
	}

	/// <summary>
	/// Called when a mod is deselected.
	/// </summary>
	private void OnModDeselected(object? sender, WidgetEventArgs e)
	{
		RefreshToggleButtons();
	}

	/// <summary>
	/// Called when the player clicks the okay button to confirm mod changes.
	/// </summary>
	private async void OnOkayClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
		HashSet<AbsolutePath> mods = new HashSet<AbsolutePath>();
		foreach (ModItem mi in _mods.Children)
		{
			if (mi.IsModEnabled)
			{
				mods.Add(mi.ModInfo.Folder);
			}
		}
		if (!Settings.EnabledMods.SetEquals(mods))
		{
			Settings.EnabledMods = mods;
			if (await TwoButtonDialog.Show(Strings.GetText("Mods/RestartInfo"), Strings.GetText("Mods/RestartNow"), Strings.GetText("Mods/RestartLater")) == TwoButtonDialog.DialogResponse.Option1)
			{
				GameApp.RestartApp("--no-mods");
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to cancel mod changes.
	/// </summary>
	private void OnCanceled(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the player clicks to install a mod.
	/// </summary>
	private async void OnInstallModClicked(object? sender, EventArgs e)
	{
		string initialDirectory = Directory.GetCurrentDirectory();
		if (App.Platform.TryGetSpecialFolder(SpecialFolder.Downloads, out AbsolutePath folder)
			|| App.Platform.TryGetSpecialFolder(SpecialFolder.Desktop, out folder))
		{
			initialDirectory = folder;
		}
		string? selectedPath = DesktopFileDialog.Open("Mod Zip Files (*.zip)|*.zip", initialDirectory, restoreDirectory: true);
		if (selectedPath == null)
		{
			return;
		}
		AbsolutePath sourceFile = new AbsolutePath(selectedPath);
		try
		{
			string folderName = sourceFile.FilenameWithoutExtension;
			if (string.IsNullOrEmpty(folderName) || folderName is "." or "..")
			{
				throw new IOException($"The mod archive '{sourceFile.Filename}' has no valid install directory name.");
			}
			AbsolutePath modsFolder = ModInfo.ResolveModInstallDirectory(Paths.UserModsFolder);
			AbsolutePath destFolder = ModInfo.ResolveModInstallDirectory(modsFolder / folderName);
			if (Directory.Exists(destFolder))
			{
				if (await TwoButtonDialog.Show(Strings.GetText("Mods/OverwriteConfirm")) != TwoButtonDialog.DialogResponse.Option1)
				{
					return;
				}
				Directory.Delete(destFolder, recursive: true);
			}
			ZeroButtonDialog zbd = new ZeroButtonDialog(Strings.GetText("Mods/InstallingMod"));
			App.Director.PushState(zbd);
			await Task.Run(() =>
			{
				ZipFile.ExtractToDirectory(sourceFile, destFolder);
			});
			App.Director.PopState(zbd);
			List<(string, string)> errors = new List<(string, string)>();
			if (ModInfo.TryLoadMod(destFolder, ModInstallSource.User, null, loadActions: false, out ModInfo _, errors))
			{
				OneButtonDialog.Show(Strings.GetText("Mods/ModInstalled"));
				PopulateModsList();
				return;
			}
			if (errors.Count == 0)
			{
				errors.Add((Strings.GetText("Misc/Unknown"), Strings.GetText("Mods/NoModRulesFile")));
			}
			Directory.Delete(destFolder, recursive: true);
			ShowErrors(errors);
		}
		catch (Exception exception)
		{
			ExceptionDialog.Show(exception);
		}
	}

	/// <summary>
	/// Called when the player clicks to activate all installed mods.
	/// </summary>
	private void OnActivateAllClicked(object? sender, EventArgs e)
	{
		_skipCompatibilityCheck = true;
		foreach (ModItem mi in _mods.Children)
		{
			mi.IsModEnabled = true;
		}
		_skipCompatibilityCheck = false;
	}

	/// <summary>
	/// Called when the player clicks to deactivate all installed mods.
	/// </summary>
	private void OnDeactivateAllClicked(object? sender, EventArgs e)
	{
		foreach (ModItem mi in _mods.Children)
		{
			mi.IsModEnabled = false;
		}
	}

	/// <summary>
	/// Called when the player clicks to uninstall/unsubscribe from all installed/subscribed mods.
	/// </summary>
	private async void OnUninstallAllClicked(object? sender, EventArgs e)
	{
		if (await TwoButtonDialog.Show(Strings.GetText("Mods/UninstallAllConfirm")) != TwoButtonDialog.DialogResponse.Option1)
		{
			return;
		}
		try
		{
			ZeroButtonDialog zbd = new ZeroButtonDialog(Strings.GetText("Mods/UninstallingMod"));
			App.Director.PushState(zbd);
			foreach (ModItem mi in _mods.Children)
			{
				if (mi.ModInfo.InstallSource == ModInstallSource.User)
				{
					await Task.Run(() =>
					{
						Directory.Delete(mi.ModInfo.Folder, recursive: true);
					});
					Settings.EnabledMods.Remove(mi.ModInfo.Folder);
				}
				if (Steam.IsInitialized && mi.ModInfo.InstallSource == ModInstallSource.Workshop)
				{
					string workshopID2 = mi.ModInfo.SteamID;
					if (workshopID2 != null && ulong.TryParse(workshopID2, out var id))
					{
						SteamUGC.UnsubscribeItem(new PublishedFileId_t(id));
					}
				}
			}
			App.Director.PopState(zbd);
		}
		catch (Exception exception)
		{
			ExceptionDialog.Show(exception);
			return;
		}
		PopulateModsList();
		OneButtonDialog.Show(Strings.GetText("Mods/UninstallComplete"));
	}

	/// <summary>
	/// Called when the player clicks to show the mods folder.
	/// </summary>
	private static void OnShowBuiltInFolderClicked(object? sender, EventArgs e)
	{
		try
		{
			Util.ShellExecute(App.Platform.ResolveAssetPath(Paths.BuiltInModsFolder));
		}
		catch (Exception ex)
		{
			OneButtonDialog.Show(ex.Message);
		}
	}

	/// <summary>
	/// Called when the player clicks to show the mods folder.
	/// </summary>
	private static void OnShowUserFolderClicked(object? sender, EventArgs e)
	{
		try
		{
			Util.ShellExecute(App.Platform.ResolveAssetPath(Paths.UserModsFolder));
		}
		catch (Exception ex)
		{
			OneButtonDialog.Show(ex.Message);
		}
	}

	/// <summary>
	/// Called when the player clicks the button to activate a mod.
	/// </summary>
	private void OnActivateClicked(object? sender, EventArgs e)
	{
		_mods.SelectedWidget.IsModEnabled = true;
		RefreshToggleButtons();
	}

	/// <summary>
	/// Called when the player clicks the button to deactivate a mod.
	/// </summary>
	private void OnDeactivateClicked(object? sender, EventArgs e)
	{
		_mods.SelectedWidget.IsModEnabled = false;
		RefreshToggleButtons();
	}

	/// <summary>
	/// Called when the player has subscribed to a Steam Workshop item.
	/// </summary>
	private void OnWorkshopItemSubscribed(RemoteStoragePublishedFileSubscribed_t e)
	{
		PopulateModsList();
	}

	/// <summary>
	/// Called when the player has unsubscribed from a Steam Workshop item.
	/// </summary>
	private void OnWorkshopItemUnsubscribed(RemoteStoragePublishedFileUnsubscribed_t e)
	{
		PopulateModsList();
	}

	/// <summary>
	/// Called when a Steam Workshop item has been installed.
	/// </summary>
	private void OnWorkshopItemInstalled(ItemInstalled_t e)
	{
		PopulateModsList();
	}

	/// <summary>
	/// Refreshes the visibility and state of the toggle buttons.
	/// </summary>
	private void RefreshToggleButtons()
	{
		if (_mods.SelectedWidget != null)
		{
			_activateBtn.SelfActive = true;
			_activateBtn.SelfInputActive = !_mods.SelectedWidget.IsModEnabled;
			_deactivateBtn.SelfActive = true;
			_deactivateBtn.SelfInputActive = _mods.SelectedWidget.IsModEnabled;
		}
		else
		{
			_activateBtn.SelfActive = false;
			_deactivateBtn.SelfActive = false;
		}
	}
}
