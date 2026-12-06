using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Performance;

namespace Cosmoteer.Gui;

/// <summary>
/// Allows the player to select a saved game to save or load.
/// </summary>
internal class LoadSaveGameDialog : DialogBase, IDisposable
{
	/// <summary>
	/// Specifies the user's response to the dialog.
	/// </summary>
	public enum DialogResponse
	{
		None,
		Confirmed,
		Canceled
	}

	private const int DEFAULT_WIDTH = 600;

	private const int DEFAULT_HEIGHT = 547;

	private readonly LoadSaveGameDialogMode _mode;

	private readonly Predicate<string?>? _gameModeFilter;

	private readonly WindowBox _window;

	private readonly ListBox<ImageListItem> _savedGameList;

	private readonly TextEditField _savedGameName;

	private SavedGameLibrary? _library;

	private string? _overrideFilename;

	private bool _updatingSelectedName;

	private ThreadedTaskQueue? _taskQueue;

	private readonly bool _allowModSync;

	/// <summary>
	/// Gets the user's response to this dialog.
	/// </summary>
	public DialogResponse Response { get; private set; }

	/// <summary>
	/// Gets the filename of the selected saved game to save or load.
	/// </summary>
	public string Filename => _overrideFilename ?? (string?)(_savedGameList.SelectedWidget?.UserData as AbsolutePath)
		?? (_library.Folder / (_savedGameName.Text + ".savedgame"));

	/// <summary>
	/// Invoked when loading or saving a game is canceled by the player and the dialog has been popped off the stack.
	/// </summary>
	public event EventHandler<EventArgs>? Canceled;

	/// <summary>
	/// Invoked when the user has selected a game to save or load and clicked the okay button and the dialog has been popped off the stack.
	/// </summary>
	public event EventHandler<EventArgs>? Confirmed;

	/// <summary>
	/// Creates a new LoadSaveGameDialog.
	/// </summary>
	public LoadSaveGameDialog(LoadSaveGameDialogMode mode, bool allowModSync, Predicate<string?>? gameModeFilter = null)
	{
		_mode = mode;
		_allowModSync = allowModSync;
		_gameModeFilter = gameModeFilter;
		if (!Directory.Exists(Paths.SavedGamesFolder))
		{
			Directory.CreateDirectory(Paths.SavedGamesFolder);
		}
		ToolTipBox toolTip = new ToolTipBox();
		toolTip.TooltipLabel.TextRenderer.XmlFormatting = true;
		AddDropTarget(toolTip);
		ToolTipDisplay = toolTip;
		_window = new WindowBox();
		_window.Size = new IntVector2(600, 547);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.TitleTextProvider = GetTitleText(mode);
		_window.CloseButton.Clicked += OnCanceled;
		_window.AutoClose = false;
		_window.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_window.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		AddChild(_window);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuDown)
		{
			DockMode = DockMode.Right
		};
		_window.TitleBox.DockedChildren.Add(menu);
		menu.AddItem(Strings.KeyString("LoadSaveGame/OpenFolder"), null, delegate
		{
			try
			{
				Util.ShellExecute(_library.Folder);
			}
			catch (Exception ex)
			{
				OneButtonDialog.Show(ex.Message);
			}
		});
		if (GameApp.IsDeveloperMode && mode == LoadSaveGameDialogMode.Load)
		{
			menu.AddItem("Load From File", null, OnLoadFromFileClicked);
		}
		LayoutBox layout = new LayoutBox();
		layout.AnchorRect = AnchorPresets.Fill;
		layout.NineSlice.Flags = NineSliceFlags.None;
		layout.Children.BorderPadding = new Borders(0f, 0f, 0f, 10f);
		layout.DockedChildren.BorderPadding = new Borders(10f);
		layout.DockedChildren.WidgetPadding = new Vector2(10f, 10f);
		_window.AddChild(layout);
		SimpleBox lowerBox = new SimpleBox();
		lowerBox.Height = 48f;
		lowerBox.DockMode = DockMode.Bottom;
		lowerBox.NineSlice.Flags = NineSliceFlags.None;
		layout.DockedChildren.Add(lowerBox);
		Halfling.Gui.Button okayBtn = new Halfling.Gui.Button(WidgetRules.Instance.OkayButton);
		okayBtn.PercentileRect = new Rect(0f, 0f, 33f, 100f);
		okayBtn.Right = -5f;
		okayBtn.TextProvider = GetOkayBtnText(mode);
		okayBtn.Hotkey = Inputs.General.Confirm;
		okayBtn.SelfInputActive = false;
		okayBtn.Clicked += OnConfirmed;
		lowerBox.AddChild(okayBtn);
		Halfling.Gui.Button cancelBtn = new Halfling.Gui.Button();
		cancelBtn.PercentileRect = new Rect(33f, 0f, 33f, 100f);
		cancelBtn.Left = 5f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCanceled;
		lowerBox.AddChild(cancelBtn);
		CloudStorageDisplay cloud = null;
		if (Steam.IsInitialized)
		{
			cloud = new CloudStorageDisplay();
			cloud.PercentileRect = new Rect(66f, 0f, 34f, 100f);
			cloud.Left = 10f;
			lowerBox.AddChild(cloud);
		}
		_savedGameName = new TextEditField(TextEditField.Style.SingleLine);
		_savedGameName.DockMode = DockMode.Bottom;
		_savedGameName.Height = 32f;
		TextEditField savedGameName = _savedGameName;
		savedGameName.SelfActive = (uint)(mode - 1) <= 1u;
		_savedGameName.StateEnabledTextRenderer.FontSize = 20;
		_savedGameName.TextEditController.CharFilter = CharFilters.FileName;
		_savedGameName.MaxTextLength = 100;
		layout.DockedChildren.Add(_savedGameName);
		_savedGameName.TextChanged += delegate
		{
			if (!_updatingSelectedName)
			{
				SelectGameWithName(_savedGameName.Text);
				okayBtn.SelfInputActive = _savedGameList.SelectedWidget != null || _savedGameName.Text.Length > 0;
			}
		};
		Halfling.Gui.ListBox tabs = new Halfling.Gui.ListBox(TabBox.Default.TabsListBox)
		{
			SelfActive = (mode == LoadSaveGameDialogMode.Load)
		};
		layout.DockedChildren.Add(tabs);
		ListItem manualTab = new ListItem(TabBox.DefaultTabButton)
		{
			TextProvider = Strings.KeyString("LoadSaveGame/Manual")
		};
		tabs.AddChild(manualTab);
		manualTab.Selected += delegate
		{
			OnFolderSelected(Paths.SavedGamesFolder);
			CloudStorageDisplay cloudStorageDisplay = cloud;
			if (cloudStorageDisplay != null)
			{
				cloudStorageDisplay.SelfActive = true;
			}
		};
		if (mode == LoadSaveGameDialogMode.Load)
		{
			ListItem autoTab = new ListItem(TabBox.DefaultTabButton)
			{
				TextProvider = Strings.KeyString("LoadSaveGame/Auto")
			};
			tabs.AddChild(autoTab);
			autoTab.Selected += delegate
			{
				OnFolderSelected(Paths.AutoSavesFolder, Strings.GetText("LoadSaveGame/AutoSave"));
				CloudStorageDisplay cloudStorageDisplay = cloud;
				if (cloudStorageDisplay != null)
				{
					cloudStorageDisplay.SelfActive = false;
				}
			};
			ListItem quickTab = new ListItem(TabBox.DefaultTabButton)
			{
				TextProvider = Strings.KeyString("LoadSaveGame/Quick")
			};
			tabs.AddChild(quickTab);
			quickTab.Selected += delegate
			{
				OnFolderSelected(Paths.QuickSavesFolder, Strings.GetText("LoadSaveGame/QuickSave"));
				CloudStorageDisplay cloudStorageDisplay = cloud;
				if (cloudStorageDisplay != null)
				{
					cloudStorageDisplay.SelfActive = false;
				}
			};
			Halfling.Gui.Label quickSaveTip = new Halfling.Gui.Label();
			quickSaveTip.TextProvider = Strings.KeyString("LoadSaveGame/QuickSaveTip");
			quickSaveTip.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			quickSaveTip.DockMode = DockMode.Bottom;
			quickSaveTip.TextRenderer.XmlFormatting = true;
			quickSaveTip.ComponentToggles[quickSaveTip] = new SelectionStateToggle(quickTab.SelectionController, onWhenSelected: true);
			layout.DockedChildren.Add(quickSaveTip);
		}
		_savedGameList = new ListBox<ImageListItem>(WidgetRules.Instance.MaskedListBox);
		_savedGameList.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		_savedGameList.AnchorRect = AnchorPresets.Fill;
		layout.AddChild(_savedGameList);
		_savedGameList.SelectionManager.WidgetSelected += delegate
		{
			if (_savedGameList.SelectedWidget?.UserData is AbsolutePath path)
			{
				_updatingSelectedName = true;
				try
				{
					_savedGameName.Text = GameRoot.GetNameFromFilename(path);
				}
				finally
				{
					_updatingSelectedName = false;
				}
				okayBtn.SelfInputActive = true;
			}
		};
		manualTab.IsSelected = true;
		if ((uint)(mode - 1) <= 1u && !Steam.IsSteamDeck)
		{
			_savedGameName.FocusController.RequestFocus();
			_savedGameName.TextSelection.SelectAll();
		}
		WidgetRules.AddDialogTweens(this, _window);
		WidgetRules.AddBlur(_window);
	}

	/// <summary>
	/// Stops the ship library threads.
	/// </summary>
	public void Dispose()
	{
		foreach (ImageListItem ili in _savedGameList.Children)
		{
			ili.ImageSprite.Texture?.Dispose();
		}
		_taskQueue?.Dispose(wait: false);
	}

	/// <summary>
	/// Shows the LoadSaveGameDialog in the specified mode to the user.
	/// </summary>
	/// <returns>The filename of the game selected by the user, or null if no game was selected.</returns>
	public static async Task<string?> Show(LoadSaveGameDialogMode mode, bool allowModSync = false, Predicate<string?>? gameModeFilter = null)
	{
		LoadSaveGameDialog lsgd = new LoadSaveGameDialog(mode, allowModSync, gameModeFilter);
		await App.Director.PushState(lsgd);
		if (!lsgd.RootWidget.IsRenderingActive)
		{
			lsgd.Dispose();
		}
		else
		{
			lsgd.RootWidget.RenderingDeactivated += delegate
			{
				lsgd.Dispose();
			};
		}
		return (lsgd.Response == DialogResponse.Confirmed) ? lsgd.Filename : null;
	}

	/// <summary>
	/// Checks for mod compatibility and prompts the player if they are missing mods that were used in the save file.
	/// </summary>
	/// <returns>True if loading the save file should continue.</returns>
	public static async Task<bool> PromptForModsSync(string filepath, bool allowModSync)
	{
		if (filepath == null)
		{
			throw new ArgumentNullException("filepath");
		}
		GameSaveHandler.SaveHeaderInfo header = GameRoot.GetHeaderInfo(filepath);
		if (header.Mods != null)
		{
			List<ModData> missingMods = new List<ModData>(header.Mods.Where((ModData m) => !m.IsLoaded));
			if (missingMods.Count > 0)
			{
				ModsSyncDialog dlg = new ModsSyncDialog(missingMods, (!allowModSync) ? ModsSyncDialog.ModsSyncMode.NotifyMissing : ModsSyncDialog.ModsSyncMode.AddMissing, allowSkip: true);
				await App.Director.PushState(dlg);
				return dlg.Continue;
			}
		}
		return true;
	}

	/// <summary>
	/// Called when one of the folder tabs is selected.
	/// </summary>
	private void OnFolderSelected(AbsolutePath folder, string? overrideName = null)
	{
		_taskQueue?.Dispose(wait: false);
		_taskQueue = new ThreadedTaskQueue(1);
		_library?.Dispose();
		_library = new SavedGameLibrary(folder);
		foreach (ImageListItem ili in _savedGameList.Children)
		{
			ili.ImageSprite.Texture?.Dispose();
		}
		if (_mode == LoadSaveGameDialogMode.Load)
		{
			_savedGameName.Text = "";
		}
		Halfling.Gui.ContextMenu contextMenu = new Halfling.Gui.ContextMenu();
		contextMenu.AddItem(Strings.KeyString("LoadSaveGame/Delete"), null, async delegate
		{
			if (_savedGameList.SelectedWidget?.UserData is not AbsolutePath path)
			{
				return;
			}
			string gameName = GameRoot.GetNameFromFilename(path);
			bool flag = Inputs.General.SuppressConfirmation;
			bool flag2 = flag;
			if (!flag2)
			{
				flag2 = await TwoButtonDialog.Show(Strings.FormatText("LoadSaveGame/ConfirmDeleteFmt", StringTools.EscapeForXml(gameName))) == TwoButtonDialog.DialogResponse.Option1;
			}
			if (flag2)
			{
				try
				{
					App.Platform.MoveFileToTrash(path);
				}
				catch (Exception ex)
				{
					OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
					return;
				}
				_savedGameName.Text = "";
			}
		});
		_savedGameList.Children.BindToData(_library, (AbsolutePath filename) =>
		{
			ImageListItem li = new ImageListItem();
			li.UserData = filename;
			li.SelfInputActive = _gameModeFilter == null;
			li.Height = 96f;
			li.StateNormalTextRenderer.XmlFormatting = true;
			li.StateNormalTextRenderer.Padding = new Borders(10f);
			li.StateHighlightedTextRenderer.XmlFormatting = true;
			li.StateHighlightedTextRenderer.Padding = new Borders(10f);
			li.StatePressedTextRenderer.XmlFormatting = true;
			li.StatePressedTextRenderer.Padding = new Borders(10f);
			li.StateDisabledTextRenderer.XmlFormatting = true;
			li.StateDisabledTextRenderer.Padding = new Borders(10f);
			li.SelectedTextRenderer.XmlFormatting = true;
			li.SelectedTextRenderer.Padding = new Borders(10f);
			li.ImageRectController.InnerRectMode = InnerRectMode.Left;
			li.ImageRectController.InnerRectSize = new Vector2(160f, 90f);
			li.ImageRectController.BorderPadding = new Borders(3f, 3f, 0f, 3f);
			li.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			WidgetSingleSprite widgetSingleSprite = new WidgetSingleSprite(li.ImageSprite.RectProvider);
			widgetSingleSprite.CopySettingsFrom(li.ImageSprite);
			widgetSingleSprite.CopySpriteFrom(new Sprite((Texture?)null, Color.Black, li.ImageRectController.InnerRectSize, Rect.Zero));
			li.Components.Insert(li.Components.IndexOf(li.ImageSprite), widgetSingleSprite);
			string name = StringTools.EscapeForXml(overrideName ?? GameRoot.GetNameFromFilename(filename));
			_UpdateText();
			li.DoubleClicked += OnConfirmed;
			li.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				li.IsSelected = true;
				contextMenu.ShowNearCursor(this);
			}, WidgetRules.Instance.RightClickCursor);
			_LoadMeta();
			return li;
			async void _LoadMeta()
			{
				try
				{
					await _taskQueue.Run((ThreadedTaskQueue ttq) =>
					{
						GameSaveHandler.SaveHeaderInfo saveHeaderInfo = GameRoot.GetHeaderInfo(filename);
						string date = File.GetLastWriteTime(filename).ToString("g");
						if (ttq.IsAborting)
						{
							throw new TaskCanceledException();
						}
						Texture tex = null;
						if (saveHeaderInfo.ThumbnailData != null)
						{
							try
							{
								using MemoryStream stream = new MemoryStream(saveHeaderInfo.ThumbnailData);
								using TextureData data = TextureData.LoadFrom(stream);
								if (ttq.IsAborting)
								{
									throw new TaskCanceledException();
								}
								tex = App.Graphics.Textures.Create(data);
							}
							catch (Exception ex3)
							{
								Logger.Log("Error loading saved game thumbnail: " + ex3);
							}
						}
						if (ttq.IsAborting)
						{
							throw new TaskCanceledException();
						}
						App.Director.ExecuteOnMainThread(() =>
						{
							li.SelfInputActive = _gameModeFilter == null || _gameModeFilter(saveHeaderInfo.Mode);
							GameRoot current = GameRoot.Current;
							if (current != null && current.Mode.IsIronmanModeEnabled && filename == current.Mode.IronmanSavePath && _mode == LoadSaveGameDialogMode.Load)
							{
								li.SelfInputActive = false;
								li.ToolTips.InputDisabledTextProvider = Strings.KeyString("LoadSaveGame/IronmanQuickLoadDisable");
							}
							_UpdateText(date, saveHeaderInfo);
							if (tex != null)
							{
								li.ImageSprite.CopySpriteFrom(tex);
							}
						});
					});
				}
				catch (TaskCanceledException)
				{
				}
				catch (Exception ex2) when (ex2.InnerException is TaskCanceledException)
				{
				}
			}
			void _UpdateText(string date = " ", GameSaveHandler.SaveHeaderInfo? gameSaveData = null)
			{
				string mode = " ";
				if (gameSaveData != null && gameSaveData.Mode != null)
				{
					if (!Strings.TryGetText(gameSaveData.Mode + "Config/Name", out string correctModeName))
					{
						correctModeName = Strings.GetText("Misc/Unknown");
					}
					if (gameSaveData.IronmanMode)
					{
						correctModeName += Strings.GetText("LoadSaveGame/IronmanTag");
					}
					mode = correctModeName;
				}
				string textString = $"<s20>{name}</s20><s6>\n\n</s6><s14><good>{mode}</good>";
				if (gameSaveData != null)
				{
					if (gameSaveData.Tier.HasValue)
					{
						textString = textString + "  " + gameSaveData.Tier.Value.ToXmlTierString();
					}
					if (gameSaveData.Credits.HasValue)
					{
						string credits = "  " + gameSaveData.Credits.Value.ToXmlMoneyString();
						textString = ((!(gameSaveData.Credits >= 0)) ? (textString + WidgetRules.Instance.InsufficientMoneyTextColor.FormatWithXml(credits)) : (textString + WidgetRules.Instance.MoneyTextColor.FormatWithXml(credits)));
					}
					if (gameSaveData.Fame.HasValue)
					{
						textString = textString + "  " + gameSaveData.Fame.Value.ToXmlFameStringWithColor();
					}
					List<ModData>? mods = gameSaveData.Mods;
					if (mods != null && mods.Count > 0)
					{
						textString = textString + "  <bad>" + Strings.GetText("LoadSaveGame/UsesMods") + "</bad>";
					}
				}
				textString = textString + "\n<color r='255' g='255' b='255' a='127'>" + date + "</color></s14>";
				li.Text = textString;
			}
		});
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		base.Pushed();
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
		if (GameApp.IsDeveloperMode && (bool)App.Keyboard.ViTildeBacktick)
		{
			OnLoadFromFileClicked(null, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PoppedDelayed()
	{
		base.PoppedDelayed();
		_library?.Dispose();
	}

	/// <summary>
	/// Called when the user cancels loading or saving a game.
	/// </summary>
	private void OnCanceled(object? sender, EventArgs e)
	{
		Response = DialogResponse.Canceled;
		App.Director.PopState(this);
		Canceled?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the user confirms the selected game to load or save.
	/// </summary>
	private async void OnConfirmed(object? sender, EventArgs? e)
	{
		string filename = Filename;
		if (_mode == LoadSaveGameDialogMode.Load && !GameApp.IsDemo && !(await PromptForModsSync(filename, _allowModSync)))
		{
			_overrideFilename = null;
			return;
		}
		bool flag = _mode == LoadSaveGameDialogMode.Load || !File.Exists(filename);
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("LoadSaveGame/ConfirmOverwrite")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2)
		{
			_overrideFilename = filename;
			Response = DialogResponse.Confirmed;
			App.Director.PopState(this);
			Confirmed?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Returns the title bar text to display for the specified mode.
	/// </summary>
	private static ITextProvider GetTitleText(LoadSaveGameDialogMode mode)
	{
		return mode switch
		{
			LoadSaveGameDialogMode.Load => (ITextProvider)Strings.KeyString("LoadSaveGame/TitleLoad"), 
			LoadSaveGameDialogMode.IronmanInit => Strings.KeyString("LoadSaveGame/TitleIronmanSave"), 
			LoadSaveGameDialogMode.Save => Strings.KeyString("LoadSaveGame/TitleSave"), 
			_ => throw new NotSupportedException($"LoadSaveGameDialogMode '{mode}' is not supported."), 
		};
	}

	/// <summary>
	/// Returns the text to display on the okay button for the specified mode.
	/// </summary>
	private static ITextProvider GetOkayBtnText(LoadSaveGameDialogMode mode)
	{
		return mode switch
		{
			LoadSaveGameDialogMode.Load => (ITextProvider)Strings.KeyString("LoadSaveGame/OkayLoad"), 
			LoadSaveGameDialogMode.IronmanInit => Strings.KeyString("LoadSaveGame/OkayIronmanSave"), 
			LoadSaveGameDialogMode.Save => Strings.KeyString("LoadSaveGame/OkaySave"), 
			_ => throw new NotSupportedException($"LoadSaveGameDialogMode '{mode}' is not supported."), 
		};
	}

	/// <summary>
	/// Selects the saved game with the specified name, or clears the selection if no such game was found.
	/// </summary>
	private void SelectGameWithName(string name)
	{
		if (_savedGameList.SelectedWidget?.UserData is AbsolutePath selected && GameRoot.GetNameFromFilename(selected) == name)
		{
			return;
		}
		ImageListItem? alternate = null;
		foreach (ImageListItem ili in _savedGameList.Children)
		{
			string itemName = GameRoot.GetNameFromFilename((AbsolutePath)ili.UserData);
			if (itemName == name)
			{
				_savedGameList.SelectedWidget = ili;
				return;
			}
			if (alternate == null && itemName.Equals(name, StringComparison.CurrentCultureIgnoreCase))
			{
				alternate = ili;
			}
		}
		_savedGameList.SelectedWidget = alternate;
	}

	/// <summary>
	/// Called when the user clicks to load a saved game from a file.
	/// </summary>
	private void OnLoadFromFileClicked(object? sender, EventArgs e)
	{
		string? selectedPath = DesktopFileDialog.Open("Cosmoteer Saved Game (*.savedgame)|*.savedgame", restoreDirectory: true);
		if (selectedPath != null)
		{
			_overrideFilename = selectedPath;
			OnConfirmed(null, null);
		}
	}
}
