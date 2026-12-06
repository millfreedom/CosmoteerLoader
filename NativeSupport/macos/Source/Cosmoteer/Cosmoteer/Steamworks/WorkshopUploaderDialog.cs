using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Mods;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;
using Steamworks;

namespace Cosmoteer.Steamworks;

/// <summary>
/// Allows the user to upload a folder to the Steam Workshop.
/// </summary>
internal class WorkshopUploaderDialog : DialogBase
{
	private const string WorkshopFilename = ".workshop";

	private const int DEFAULT_WIDTH = 600;

	private const int DEFAULT_HEIGHT = 600;

	private const string WORKSHOP_FILE = ".workshop";

	private static readonly Regex BRANCH_VERSION_RE = new Regex("^\\d+\\.\\d+\\.\\d+[a-z]?$", RegexOptions.Compiled);

	private readonly AbsolutePath _folder;

	private readonly AbsolutePath _workshopFilePath;

	private readonly PublishedFileId_t? _updateFileID;

	private readonly string _tag;

	private readonly string _stringsRoot;

	private readonly Action<AbsolutePath>? _onUploading;

	private AbsolutePath? _previewPath;

	private string? _deletePathOnChanged;

	private readonly WindowBox _window;

	private readonly ToggleButton? _updateNameToggle;

	private readonly TextEditField? _name;

	private readonly ToggleButton? _updateDescriptionToggle;

	private readonly TextEditField? _description;

	private readonly ToggleButton? _updatePreviewToggle;

	private readonly ImageButton? _preview;

	private readonly DropList? _visibility;

	private readonly DropList? _minVersion;

	private readonly DropList? _maxVersion;

	private readonly TextEditField? _changes;

	private readonly Halfling.Gui.Button _uploadBtn;

	/// <summary>
	/// Creates a new WorkshopUploaderDialog that will upload the specified folder to the Steam Workshop.
	/// </summary>
	private WorkshopUploaderDialog(AbsolutePath folder, string tag, string stringsRoot, string? defaultName = null, string? defaultDescription = null, AbsolutePath? defaultPreview = null, Action<AbsolutePath>? onUploading = null)
	{
		if (folder == null)
		{
			throw new ArgumentNullException("folder");
		}
		if (tag == null)
		{
			throw new ArgumentNullException("tag");
		}
		if (stringsRoot == null)
		{
			throw new ArgumentNullException("stringsRoot");
		}
		_folder = folder;
		_tag = tag;
		_stringsRoot = stringsRoot;
		_onUploading = onUploading;
		_workshopFilePath = folder / WorkshopFilename;
		string existingWorkshopPath = App.Platform?.ResolveAssetPath(_workshopFilePath) ?? _workshopFilePath;
		if (File.Exists(existingWorkshopPath))
		{
			_updateFileID = new PublishedFileId_t(ulong.Parse(File.ReadAllText(existingWorkshopPath)));
		}
		ToolTipBox toolTip = new ToolTipBox();
		AddDropTarget(toolTip);
		ToolTipDisplay = toolTip;
		_window = new WindowBox();
		_window.Size = new IntVector2(600, 600);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.TitleTextProvider = Strings.KeyString(stringsRoot + "/DialogName");
		_window.AutoClose = false;
		_window.CloseButton.Clicked += OnCanceled;
		_window.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_window.Children.BorderPadding = new Borders(10f);
		_window.Children.WidgetPadding = new Vector2(10f);
		AddChild(_window);
		Halfling.Gui.Label warning = new Halfling.Gui.Label();
		warning.TextProvider = Strings.KeyString(stringsRoot + "/Warning");
		warning.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
		warning.TextRenderer.XmlFormatting = true;
		_window.AddChild(warning);
		Halfling.Gui.Button folderBtn = new Halfling.Gui.Button();
		folderBtn.Text = folder;
		folderBtn.ToolTips.Text = folder;
		folderBtn.StateNormalTextRenderer.OversizeMode = OversizeMode.Ellipses;
		folderBtn.StateNormalTextRenderer.Padding = new Borders(5f);
		folderBtn.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Ellipses;
		folderBtn.StateHighlightedTextRenderer.Padding = new Borders(5f);
		folderBtn.StatePressedTextRenderer.OversizeMode = OversizeMode.Ellipses;
		folderBtn.StatePressedTextRenderer.Padding = new Borders(5f);
		folderBtn.StateDisabledTextRenderer.OversizeMode = OversizeMode.Ellipses;
		folderBtn.StateDisabledTextRenderer.Padding = new Borders(5f);
		folderBtn.Clicked += OnBrowseFolderClicked;
		_window.AddChild(UITools.WrapInLabeledBox(folderBtn, Strings.KeyString(stringsRoot + "/Folder"), 40f));
		if (_updateFileID.HasValue)
		{
			Halfling.Gui.Button viewInWorkshopBtn = new Halfling.Gui.Button();
			viewInWorkshopBtn.TextProvider = Strings.KeyString(stringsRoot + "/ViewInWorkshop");
			viewInWorkshopBtn.Clicked += delegate
			{
				ViewItemInOverlay(_updateFileID.Value);
			};
			_window.AddChild(UITools.WrapInLabeledBox(viewInWorkshopBtn, Strings.KeyString(stringsRoot + "/UpdatingExisting"), 40f, 32f, xmlFormatting: true));
			_changes = new TextEditField(TextEditField.Style.MultiLineWrapped);
			_window.AddChild(UITools.WrapInLabeledBox(_changes, Strings.KeyString(stringsRoot + "/Changes"), 40f, 128f, xmlFormatting: true));
			_updateNameToggle = new ToggleButton(ToggleButton.Style.Check);
			_updateNameToggle.TextProvider = Strings.KeyString(stringsRoot + "/UpdateName");
			_updateNameToggle.IsSelected = false;
			_updateNameToggle.Height = 28f;
			_window.AddChild(_updateNameToggle);
		}
		_name = new TextEditField(TextEditField.Style.SingleLine);
		_name.Text = defaultName ?? "";
		_name.TextChanged += delegate
		{
			RefreshUploadButton();
		};
		SimpleBox nameBox = UITools.WrapInLabeledBox(_name, Strings.KeyString(stringsRoot + "/Name"), 40f, 28f);
		_window.AddChild(nameBox);
		if (_updateNameToggle != null)
		{
			nameBox.ComponentToggles[nameBox] = new SelectionStateToggle(_updateNameToggle.SelectionController, onWhenSelected: true);
		}
		if (_updateFileID.HasValue)
		{
			_updateDescriptionToggle = new ToggleButton(ToggleButton.Style.Check);
			_updateDescriptionToggle.TextProvider = Strings.KeyString(stringsRoot + "/UpdateDescription");
			_updateDescriptionToggle.IsSelected = false;
			_updateDescriptionToggle.Height = 28f;
			_window.AddChild(_updateDescriptionToggle);
		}
		_description = new TextEditField(TextEditField.Style.MultiLineWrapped);
		_description.Text = defaultDescription ?? "";
		SimpleBox descBox = UITools.WrapInLabeledBox(_description, Strings.KeyString(stringsRoot + "/Description"), 40f, 128f);
		_window.AddChild(descBox);
		if (_updateDescriptionToggle != null)
		{
			descBox.ComponentToggles[descBox] = new SelectionStateToggle(_updateDescriptionToggle.SelectionController, onWhenSelected: true);
		}
		if (_updateFileID.HasValue)
		{
			_updatePreviewToggle = new ToggleButton(ToggleButton.Style.Check);
			_updatePreviewToggle.TextProvider = Strings.KeyString(stringsRoot + "/UpdatePreview");
			_updatePreviewToggle.IsSelected = false;
			_updatePreviewToggle.Height = 28f;
			_window.AddChild(_updatePreviewToggle);
		}
		_preview = new ImageButton();
		_preview.CopySettingsFrom(WidgetRules.Instance.FlatButton);
		_preview.TextProvider = Strings.KeyString(stringsRoot + "/SelectPreviewFile");
		_preview.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		_preview.ImageRectController.InnerRectMode = InnerRectMode.Fill;
		SetPreviewFile(defaultPreview);
		_preview.Clicked += OnSelectPreviewFileClicked;
		_window.RenderingDeactivated += delegate
		{
			_preview.ImageSprite.Texture?.Dispose();
		};
		SimpleBox previewBox = UITools.WrapInLabeledBox(_preview, Strings.KeyString(stringsRoot + "/Preview"), 40f, 128f);
		_window.AddChild(previewBox);
		if (_updatePreviewToggle != null)
		{
			previewBox.ComponentToggles[previewBox] = new SelectionStateToggle(_updatePreviewToggle.SelectionController, onWhenSelected: true);
		}
		_visibility = new DropList();
		ERemoteStoragePublishedFileVisibility[] values = Enum.GetValues<ERemoteStoragePublishedFileVisibility>();
		foreach (ERemoteStoragePublishedFileVisibility viz in values)
		{
			ListItem li = new ListItem
			{
				TextProvider = Strings.KeyString($"{stringsRoot}/{viz}"),
				UserData = viz
			};
			_visibility.AddChild(li);
			if (viz == ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityPublic)
			{
				li.IsSelected = true;
			}
		}
		_window.AddChild(UITools.WrapInLabeledBox(_visibility, Strings.KeyString(stringsRoot + "/Visibility"), 40f));
		GetDefaultMinMaxVersions(out string minVersion, out string maxVersion);
		_minVersion = _CreateVersionSelector(minVersion);
		_window.AddChild(UITools.WrapInLabeledBox(_minVersion, Strings.KeyString(stringsRoot + "/MinVersion"), 40f));
		_maxVersion = _CreateVersionSelector(maxVersion);
		_window.AddChild(UITools.WrapInLabeledBox(_maxVersion, Strings.KeyString(stringsRoot + "/MaxVersion"), 40f));
		SimpleBox buttonsBox = new SimpleBox();
		buttonsBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		buttonsBox.DockMode = DockMode.Bottom;
		buttonsBox.Height = 70f;
		buttonsBox.NineSlice.Flags = NineSliceFlags.Top | NineSliceFlags.Center;
		buttonsBox.Children.BorderPadding = new Borders(10f);
		_window.DockedChildren.Insert(0, buttonsBox);
		_uploadBtn = new Halfling.Gui.Button(WidgetRules.Instance.GoodButton);
		_uploadBtn.PercentileRect = new Rect(0f, 0f, 40f, 100f);
		_uploadBtn.Right -= 5f;
		_uploadBtn.TextProvider = Strings.KeyString(stringsRoot + "/Upload");
		_uploadBtn.Clicked += OnUploadClicked;
		buttonsBox.AddChild(_uploadBtn);
		Halfling.Gui.Button cancelBtn = new Halfling.Gui.Button();
		cancelBtn.PercentileRect = new Rect(60f, 0f, 40f, 100f);
		cancelBtn.Left = 5f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCanceled;
		buttonsBox.AddChild(cancelBtn);
		WidgetRules.AddDialogTweens(this, _window);
		WidgetRules.AddBlur(_window);
		RefreshUploadButton();
		static DropList _CreateVersionSelector(string? defaultVersion)
		{
			DropList ret = new DropList();
			_CreateVersionItem(Strings.GetText("Misc/None"), null);
			foreach (string version in GetAvailableBranchVersions())
			{
				_CreateVersionItem(version, version);
			}
			return ret;
			void _CreateVersionItem(string name, string? text)
			{
				ListItem li2 = new ListItem
				{
					Text = name,
					UserData = text
				};
				ret.AddChild(li2);
				if (text == defaultVersion)
				{
					li2.IsSelected = true;
				}
			}
		}
	}

	/// <summary>
	/// Creates a new WorkshopUploaderDialog that will upload the specified mod to the Steam workshop.
	/// </summary>
	public WorkshopUploaderDialog(ModInfo mod)
		: this(mod.Folder, "Mods", "ModsWorkshop", mod.Name, mod.Description, mod.Logo)
	{
	}

	/// <summary>
	/// Creates a new WorkshopUploaderDialog that will upload the specified ships folder as a fleet to the Steam workshop.
	/// </summary>
	public WorkshopUploaderDialog(ShipLibrary.Params shipsFolder)
		: this(shipsFolder.Folder, "Ships", "FleetsWorkshop", shipsFolder.Name.Text, null, GetShipsFolderPreviewPath(shipsFolder), OnUploadingShipsFolder)
	{
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override async void Pushed()
	{
		base.Pushed();
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
		PublishedFileId_t? updateFileID = _updateFileID;
		if (updateFileID.HasValue)
		{
			PublishedFileId_t fileID = updateFileID.GetValueOrDefault();
			await QueryAndApplyExistingMetadata(fileID);
		}
	}

	/// <summary>
	/// Queries Steam for the existing workshop item's metadata and applies it to the dialog fields as defaults.
	/// Inputs are disabled for the duration to prevent user changes from being overridden.
	/// </summary>
	private async Task QueryAndApplyExistingMetadata(PublishedFileId_t fileID)
	{
		_SetInputsActive(active: false);
		_uploadBtn.SelfInputActive = false;
		try
		{
			UGCQueryHandle_t handle = SteamUGC.CreateQueryUGCDetailsRequest(new PublishedFileId_t[1] { fileID }, 1u);
			SteamUGCQueryCompleted_t? steamUGCQueryCompleted_t = await SteamUGC.SendQueryUGCRequest(handle).GetAsyncResult<SteamUGCQueryCompleted_t>();
			if (!steamUGCQueryCompleted_t.HasValue)
			{
				return;
			}
			EResult eResult = steamUGCQueryCompleted_t.GetValueOrDefault().m_eResult;
			if (eResult == EResult.k_EResultOK && SteamUGC.GetQueryUGCResult(handle, 0u, out var details))
			{
				TextEditField? name = _name;
				if (name != null)
				{
					name.Text = details.m_rgchTitle;
				}
				TextEditField? description = _description;
				if (description != null)
				{
					description.Text = details.m_rgchDescription;
				}
				if (_visibility != null)
				{
					_SelectItem(_visibility, details.m_eVisibility);
				}
				if (_minVersion != null && _maxVersion != null && SteamUGC.GetNumSupportedGameVersions(handle, 0u) != 0 && SteamUGC.GetSupportedGameVersionData(handle, 0u, 0u, out var branchMin, out var branchMax, 256u))
				{
					_SelectItem(_minVersion, string.IsNullOrEmpty(branchMin) ? null : branchMin);
					_SelectItem(_maxVersion, string.IsNullOrEmpty(branchMax) ? null : branchMax);
				}
			}
		}
		finally
		{
			_SetInputsActive(active: true);
			RefreshUploadButton();
		}
		static void _SelectItem(DropList list, object? value)
		{
			foreach (ListItem li in list.ListBox.Children.OfType<ListItem>())
			{
				if (object.Equals(li.UserData, value))
				{
					li.IsSelected = true;
					break;
				}
			}
		}
		void _SetInputsActive(bool active)
		{
			TextEditField? name2 = _name;
			if (name2 != null)
			{
				name2.SelfInputActive = active;
			}
			TextEditField? description2 = _description;
			if (description2 != null)
			{
				description2.SelfInputActive = active;
			}
			DropList? visibility = _visibility;
			if (visibility != null)
			{
				visibility.SelfInputActive = active;
			}
			DropList? minVersion = _minVersion;
			if (minVersion != null)
			{
				minVersion.SelfInputActive = active;
			}
			DropList? maxVersion = _maxVersion;
			if (maxVersion != null)
			{
				maxVersion.SelfInputActive = active;
			}
		}
	}

	/// <summary>
	/// Refreshes the state of the upload button.
	/// </summary>
	private void RefreshUploadButton()
	{
		Halfling.Gui.Button uploadBtn = _uploadBtn;
		int selfInputActive;
		if (_name != null)
		{
			ToggleButton? updateNameToggle = _updateNameToggle;
			if (updateNameToggle == null || updateNameToggle.IsSelected)
			{
				selfInputActive = ((_name.Text.Length > 0) ? 1 : 0);
				goto IL_003b;
			}
		}
		selfInputActive = 1;
		goto IL_003b;
		IL_003b:
		uploadBtn.SelfInputActive = (byte)selfInputActive != 0;
	}

	/// <summary>
	/// Sets the preview file to the specified path.
	/// </summary>
	private void SetPreviewFile(AbsolutePath? path)
	{
		_previewPath = path;
		_preview.ImageSprite.Texture?.Dispose();
		_preview.ImageSprite.Texture = null;
		if (_previewPath != null)
		{
			if (_previewPath.Extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
			{
				using TextureData png = TextureData.LoadFrom(_previewPath);
				string newFilePath = Path.Combine(Path.GetTempPath(), $"cosmoteer-preview-{Guid.NewGuid():N}.jpg");
				try
				{
					png.SaveTo(newFilePath, ImageFileFormat.Jpeg);
				}
				catch
				{
					File.Delete(newFilePath);
					throw;
				}
				_previewPath = (AbsolutePath?)newFilePath;
				ReplaceDeletePreviewPath(newFilePath);
			}
			else if ((string?)_previewPath != _deletePathOnChanged)
			{
				ReplaceDeletePreviewPath(null);
			}
			WidgetSingleSprite imageSprite = _preview.ImageSprite;
			TextureFactory textures = App.Graphics.Textures;
			string? filepath = _previewPath;
			int? mipLevels = 1;
			bool? multiplyByAlpha = false;
			bool? fixTransparentColors = false;
			CompressionFormat? compression = CompressionFormat.None;
			TextureSampleMode? sampleMode = TextureSampleMode.Point;
			TextureUVMode? uMode = TextureUVMode.Clamp;
			TextureUVMode? vMode = TextureUVMode.Clamp;
			PerformanceMode? perfMode = PerformanceMode.Immutable;
			bool? useExisting = false;
			bool? hotReload = false;
			imageSprite.CopySpriteFrom(textures.Load(filepath, mipLevels, null, multiplyByAlpha, fixTransparentColors, compression, sampleMode, uMode, vMode, perfMode, null, useExisting, hotReload));
			_preview.StateNormalTextRenderer.Color = Halfling.Graphics.Color.TransparentWhite;
		}
		else
		{
			ReplaceDeletePreviewPath(null);
			_preview.StateNormalTextRenderer.Color = Halfling.Gui.Button.Default.StateNormalTextRenderer.Color;
		}
	}

	/// <summary>
	/// Called when the player clicks to browse the folder to be uploaded.
	/// </summary>
	private void OnBrowseFolderClicked(object? sender, EventArgs e)
	{
		try
		{
			Util.ShellExecute(_folder);
		}
		catch (Exception ex)
		{
			OneButtonDialog.Show(ex.Message);
		}
	}

	/// <summary>
	/// Called when the player clicks to browse for a preview image file.
	/// </summary>
	private void OnSelectPreviewFileClicked(object? sender, EventArgs e)
	{
		string? selectedPath = DesktopFileDialog.Open("PNG Files (*.png)|*.png|JPEG Files (*.jpeg;*.jpg)|*.jpeg;*.jpg", _folder, restoreDirectory: true);
		if (selectedPath != null)
		{
			SetPreviewFile(new AbsolutePath(selectedPath));
		}
	}

	/// <summary>
	/// Called when the player clicks to start the upload process.
	/// </summary>
	private async void OnUploadClicked(object? sender, EventArgs e)
	{
		if (!_updateFileID.HasValue && !CanCreateWorkshopItem())
		{
			return;
		}
		ZeroButtonDialog zbd = new ZeroButtonDialog(_GetUploadingText(0));
		App.Director.PushState(zbd);
		PublishedFileId_t? updateFileID = _updateFileID;
		PublishedFileId_t fileID;
		if (updateFileID.HasValue)
		{
			fileID = updateFileID.GetValueOrDefault();
		}
		else
		{
			CreateItemResult_t? createItemResult_t = await SteamUGC.CreateItem(Steam.AppID, EWorkshopFileType.k_EWorkshopFileTypeFirst).GetAsyncResult<CreateItemResult_t>();
			if (!createItemResult_t.HasValue)
			{
				_Fail("CreateItem failed with no result.");
				return;
			}
			CreateItemResult_t itemResult = createItemResult_t.GetValueOrDefault();
			if (itemResult.m_eResult != EResult.k_EResultOK)
			{
				_Fail("CreateItem failed with result: " + itemResult.m_eResult);
				return;
			}
			fileID = itemResult.m_nPublishedFileId;
		}
		_onUploading?.Invoke(_folder);
		UGCUpdateHandle_t handle = SteamUGC.StartItemUpdate(Steam.AppID, fileID);
		if (_name != null && (_updateNameToggle == null || _updateNameToggle.IsSelected))
		{
			SteamUGC.SetItemTitle(handle, _name.Text);
		}
		if (_description != null && _description.Text.Length > 0 && (_updateDescriptionToggle == null || _updateDescriptionToggle.IsSelected))
		{
			SteamUGC.SetItemDescription(handle, _description.Text);
		}
		SteamUGC.SetItemTags(handle, new List<string> { _tag });
		if (_visibility != null)
		{
			SteamUGC.SetItemVisibility(handle, (ERemoteStoragePublishedFileVisibility)_visibility.SelectedWidget.UserData);
		}
		SteamUGC.SetItemContent(handle, _folder);
		if (_previewPath != null && (_updatePreviewToggle == null || _updatePreviewToggle.IsSelected))
		{
			SteamUGC.SetItemPreview(handle, App.Platform?.ResolveAssetPath(_previewPath) ?? _previewPath);
		}
		if (_minVersion != null && _maxVersion != null)
		{
			SteamUGC.SetRequiredGameVersions(handle, ((string)_minVersion.SelectedWidget.UserData) ?? "", ((string)_maxVersion.SelectedWidget.UserData) ?? "");
		}
		if (!_updateFileID.HasValue)
		{
			try
			{
				using (StreamWriter writer = new StreamWriter(new FileStream(_workshopFilePath, FileMode.CreateNew, FileAccess.Write)))
				{
					writer.Write(fileID.ToString());
				}
				File.SetAttributes(_workshopFilePath, FileAttributes.Hidden);
			}
			catch (Exception ex)
			{
				Logger.Log(ex.ToString());
				_Fail("Unable to create .workshop file.");
				return;
			}
		}
		string changeNotes = _changes?.Text ?? Strings.GetText(_stringsRoot + "/FirstVersion");
		Task<SubmitItemUpdateResult_t?> task = SteamUGC.SubmitItemUpdate(handle, changeNotes).GetAsyncResult<SubmitItemUpdateResult_t>();
		while (!task.IsCompleted)
		{
			SteamUGC.GetItemUpdateProgress(handle, out var bytesProcessed, out var bytesTotal);
			if (bytesTotal != 0)
			{
				int percent = (int)((double)bytesProcessed / (double)bytesTotal * 100.0);
				zbd.MessageLabel.Text = _GetUploadingText(percent);
			}
			await zbd.UntilInput();
		}
		zbd.MessageLabel.Text = _GetUploadingText(100);
		SubmitItemUpdateResult_t? result = task.Result;
		if (result.HasValue)
		{
			SubmitItemUpdateResult_t submitResult = result.GetValueOrDefault();
			if (submitResult.m_eResult != EResult.k_EResultOK)
			{
				_Fail("SubmitItem failed with result: " + submitResult.m_eResult);
				return;
			}
			App.Director.PopState(zbd);
			await OneButtonDialog.Show(Strings.GetText(_stringsRoot + "/UploadSuccessful"));
			App.Director.PopState(this);
			ViewItemInOverlay(fileID);
		}
		else
		{
			_Fail("SubmitItem failed with no result.");
		}
		void _Fail(string message)
		{
			App.Director.PopState(zbd);
			OneButtonDialog.Show(message);
		}
		string _GetUploadingText(int num)
		{
			return Strings.FormatText(_stringsRoot + "/UploadingFmt", num);
		}
	}

	private bool CanCreateWorkshopItem()
	{
		try
		{
			// A case-ambiguous sidecar cannot identify an existing item safely.
			var options = new EnumerationOptions
			{
				MatchCasing = MatchCasing.CaseInsensitive,
				AttributesToSkip = 0,
				IgnoreInaccessible = false
			};
			if (Directory.EnumerateFileSystemEntries(_folder, WorkshopFilename, options).Any())
			{
				OneButtonDialog.Show("An existing Workshop ID was not loaded. Check the .workshop file and reopen the upload dialog.");
				return false;
			}
			return true;
		}
		catch (Exception error) when (error is IOException or UnauthorizedAccessException)
		{
			Logger.Log(error.ToString());
			OneButtonDialog.Show("Unable to check for an existing .workshop file.");
			return false;
		}
	}

	/// <summary>
	/// Opens the specified workshop item in the Steam overlay.
	/// </summary>
	private static void ViewItemInOverlay(PublishedFileId_t fileID)
	{
		Steam.OpenURL($"steam://url/CommunityFilePage/{fileID}", out var _);
	}

	/// <summary>
	/// Called when the player clicks to cancel uploading.
	/// </summary>
	private void OnCanceled(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}

	/// <summary>
	/// Returns the path of the default preview image file to use for the specified ship library folder, if any.
	/// </summary>
	private static AbsolutePath? GetShipsFolderPreviewPath(ShipLibrary.Params p)
	{
		using ShipMetricsCache cache = new ShipMetricsCache(p.Folder);
		string bestShipFile = null;
		int bestShipFileCost = int.MinValue;
		string[] files = Directory.GetFiles(p.Folder, "*.ship.png");
		foreach (string shipFile in files)
		{
			cache.GetShipMetrics(shipFile, out int _, out int cost, out int _, out int _, out string _, out string _);
			if (cost > bestShipFileCost)
			{
				bestShipFile = shipFile;
				bestShipFileCost = cost;
			}
		}
		return (AbsolutePath?)bestShipFile;
	}

	/// <summary>
	/// Called to create the fleet.rules file for the specified ships folder.
	/// </summary>
	private static void OnUploadingShipsFolder(AbsolutePath path)
	{
		string markerPath = path / Paths.FleetInfoFilename;
		File.WriteAllText(App.Platform?.ResolveAssetPath(markerPath) ?? markerPath, "");
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		ReplaceDeletePreviewPath(null);
		base.Popped();
	}

	/// <summary>
	/// Deletes and possibly replaces the current cached preview image.
	/// </summary>
	private void ReplaceDeletePreviewPath(string? newPath)
	{
		if (_deletePathOnChanged != null && _deletePathOnChanged != newPath)
		{
			File.Delete(_deletePathOnChanged);
		}
		_deletePathOnChanged = newPath;
	}

	/// <summary>
	/// Returns all of the Steam beta branch versions that can be selected.
	/// </summary>
	private static IEnumerable<string> GetAvailableBranchVersions()
	{
		SteamApps.GetNumBetas(out var count, out var _);
		for (int i = count - 1; i >= 0; i--)
		{
			if (SteamApps.GetBetaInfo(i, out _, out _, out var name, 100, out _, 100, out _) && BRANCH_VERSION_RE.IsMatch(name))
			{
				yield return name;
			}
		}
	}

	/// <summary>
	/// Returns the current Steam beta branch version being used.
	/// This matches build ID to beta branch, meaning it may not be the actual branch currently selected if multiple branches are pointed to the current build.
	/// </summary>
	private static string? GetCurrentBranchVersion(out bool isLatest)
	{
		isLatest = true;
		int curBuildID = SteamApps.GetAppBuildId();
		SteamApps.GetNumBetas(out var count, out var _);
		for (int i = count - 1; i >= 0; i--)
		{
			if (SteamApps.GetBetaInfo(i, out _, out var buildID, out var name, 100, out _, 100, out _) && BRANCH_VERSION_RE.IsMatch(name))
			{
				if (buildID == curBuildID)
				{
					return name;
				}
				isLatest = false;
			}
		}
		return null;
	}

	/// <summary>
	/// Outputs the default min and max branch versions.
	/// </summary>
	private static void GetDefaultMinMaxVersions(out string? min, out string? max)
	{
		min = GetCurrentBranchVersion(out var isLatest);
		max = (isLatest ? null : min);
	}
}
