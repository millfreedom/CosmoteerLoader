using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Cosmoteer.Gui;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Input;
using Halfling.ObjectText;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A user interface that allows texture generators to be edited.
/// </summary>
internal class TextureGeneratorEditor : GuiRoot<LayoutBox>
{
	private static readonly FilePath DEFAULT_PATH = Paths.DataFolder / "backgrounds";

	private readonly EditorFactory _ef;

	private readonly QuickWindowBox _editorWindow;

	private TextureGenerator _gen;

	private uint _seed;

	private IntVector2 _size = new IntVector2(512, 512);

	private Texture? _tex;

	private readonly Image _img;

	private Vector2 _scroll;

	private string? _defaultSavePath;

	private bool _stopLoop;

	private static readonly Lazy<TextureGeneratorEditor> s_instance = new Lazy<TextureGeneratorEditor>(() => new TextureGeneratorEditor());

	/// <summary>
	/// Gets the TextureGeneratorEditor instance.
	/// </summary>
	public static TextureGeneratorEditor Instance => s_instance.Value;

	/// <summary>
	/// Creates a new TextureGeneratorEditor.
	/// </summary>
	private TextureGeneratorEditor()
		: base((IRectProvider?)null)
	{
		RootWidget = new LayoutBox(null);
		RootWidget.AnchorRect = AnchorPresets.Fill;
		RootWidget.NineSlice.SelfActive = false;
		RootWidget.NineSlice.Flags = NineSliceFlags.None;
		RootWidget.NineSlice.Borders = new Borders(0f);
		RootWidget.InputBlockMode = InputBlockMode.Auto;
		_img = new Image();
		_img.AnchorRect = AnchorPresets.Fill;
		_img.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		RootWidget.AddChild(_img);
		_editorWindow = new QuickWindowBox(OnQuickGui);
		_editorWindow.NineSlice.Flags = NineSliceFlags.Right | NineSliceFlags.Center;
		_editorWindow.DockMode = DockMode.Left;
		_editorWindow.Width = 500f;
		_editorWindow.TitleText = "Texture Generator Editor";
		RootWidget.DockedChildren.Add(_editorWindow);
		_ef = new EditorFactory();
		App.Preferences.TryGet("TextureGeneratorEditorDefaultPath", out _defaultSavePath);
		if (_defaultSavePath != null && File.Exists(_defaultSavePath))
		{
			_gen = App.ObjectTextSerializer.Read<TextureGenerator>(new OTFile(_defaultSavePath));
		}
		else
		{
			_gen = new TextureGenerator();
		}
	}

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PushedDelayed()
	{
		base.PushedDelayed();
		_stopLoop = false;
		GenerateLoop();
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		base.Popped();
		App.Preferences.Set("TextureGeneratorEditorDefaultPath", _defaultSavePath);
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PoppedDelayed()
	{
		base.PoppedDelayed();
		_stopLoop = true;
	}

	/// <summary>
	/// Continuously generates the texture in a loop.
	/// </summary>
	private async void GenerateLoop()
	{
		while (!_stopLoop)
		{
			OTFile otf = new OTFile();
			App.ObjectTextSerializer.Write(otf, _gen);
			Texture tex = await Task.Run(() =>
			{
				TextureGenerator textureGenerator = App.ObjectTextSerializer.Read<TextureGenerator>(otf);
				return textureGenerator.Generate(_size, _seed, multiThreaded: true, 1, CompressionFormat.None, PerformanceMode.Static);
			});
			_tex?.Dispose();
			_tex = tex;
			_img.Sprite.CopySpriteFrom(_tex);
		}
	}

	/// <summary>
	/// Called every frame to generator the editor GUI.
	/// </summary>
	private void OnQuickGui(QuickGui gui)
	{
		using (gui.MenuBar())
		{
			bool fileOpen;
			using (gui.MenuCategory("File", out fileOpen))
			{
				if (fileOpen)
				{
					if (gui.MenuItem("New"))
					{
						_gen = new TextureGenerator();
						_defaultSavePath = null;
					}
					if (gui.MenuItem("Load"))
					{
						OnLoadFromFile();
					}
					if (gui.MenuItem("Load From Clipboard"))
					{
						OnLoadFromClipboard();
					}
					if (gui.MenuItem("Save", (_defaultSavePath == null) ? QuickWidgetModifiers.InputDisabled : null))
					{
						OTFile otf = new OTFile();
						App.ObjectTextSerializer.Write(otf, _gen);
						otf.Format(OTFormatters.HumanReadable);
						otf.SaveAs(_defaultSavePath);
					}
					if (gui.MenuItem("Save As"))
					{
						OnSaveAs();
					}
					if (gui.MenuItem("Save To Clipboard"))
					{
						OnSaveToClipboard();
					}
					if (_tex != null && gui.MenuItem("Save PNG"))
					{
						string? selectedPath = DesktopFileDialog.Save("PNG image files (*.png)|*.png", restoreDirectory: true)?.Filename;
						if (selectedPath != null)
						{
							using TextureData data = _tex.ToData();
							data.SaveTo(selectedPath, ImageFileFormat.Png);
						}
					}
					gui.MenuSeparator();
					if (gui.MenuItem("Exit Editor"))
					{
						App.Director.PopState(this);
					}
				}
			}
		}
		using (gui.LayoutRegion(null, QuickWidgetModifiers.Dock(DockMode.Top), QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.DisableAutoHeight))
		{
			gui.Label("Seed", QuickWidgetModifiers.PercentileRect(0f, 0f, 20f, 100f));
			gui.UInt32EditField(ref _seed, QuickWidgetModifiers.PercentileRect(20f, 0f, 40f, 100f));
			if (gui.Button("Seed++", QuickWidgetModifiers.PercentileRect(60f, 0f, 20f, 100f)))
			{
				_seed++;
			}
			if (gui.Button("Random", QuickWidgetModifiers.PercentileRect(80f, 0f, 20f, 100f)))
			{
				_seed = App.Rand.UInt32();
			}
		}
		gui.EmptySpace(24f);
		using (gui.ScrollRegion(LayoutAlgorithms.StretchTopToBottom, ref _scroll, QuickWidgetModifiers.PercentileRect(0f, 0f, 100f, 100f), QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.DisableAutoHeight))
		{
			using (gui.InlineLabelLayout("Texture Size"))
			{
				_size = (IntVector2)((IEditable)_size).OnEditorGui(gui, _ef, (MemberInfo?)null, "", EditorFlags.None);
			}
			_ef.OnEditorGui(gui, null, _gen);
		}
	}

	/// <summary>
	/// Loads a texture generator from a file.
	/// </summary>
	private void OnLoadFromFile()
	{
		string? selectedPath = DesktopFileDialog.Open("Rules files (*.rules)|*.rules", new AbsolutePath(DEFAULT_PATH), restoreDirectory: true);
		if (selectedPath == null)
		{
			return;
		}
		try
		{
			OTFile otf = new OTFile(selectedPath);
			_gen = App.ObjectTextSerializer.Read<TextureGenerator>(otf);
			_defaultSavePath = selectedPath;
		}
		catch (Exception ex)
		{
			OneButtonDialog obd = new OneButtonDialog(ex.Message);
			obd.MessageLabel.TextRenderer.XmlFormatting = false;
			App.Director.PushState(obd);
		}
	}

	/// <summary>
	/// Loads a texture generator from the clipboard text.
	/// </summary>
	private void OnLoadFromClipboard()
	{
		string text = App.Platform.GetClipboardText();
		if (text == null)
		{
			return;
		}
		try
		{
			OTFile otf = new OTFile(new StringReader(text));
			_gen = App.ObjectTextSerializer.Read<TextureGenerator>(otf);
			_defaultSavePath = null;
		}
		catch (Exception ex)
		{
			OneButtonDialog obd = new OneButtonDialog(ex.Message);
			obd.MessageLabel.TextRenderer.XmlFormatting = false;
			App.Director.PushState(obd);
		}
	}

	/// <summary>
	/// Saves the texture generator to a custom file.
	/// </summary>
	private void OnSaveAs()
	{
		string? selectedPath = DesktopFileDialog.Save("Rules files (*.rules)|*.rules", new AbsolutePath(DEFAULT_PATH), restoreDirectory: true)?.Filename;
		if (selectedPath != null)
		{
			OTFile otf = new OTFile();
			App.ObjectTextSerializer.Write(otf, _gen);
			otf.Format(OTFormatters.HumanReadable);
			otf.SaveAs(selectedPath);
			_defaultSavePath = selectedPath;
		}
	}

	/// <summary>
	/// Saves the texture generator to the clipboard.
	/// </summary>
	private void OnSaveToClipboard()
	{
		OTFile otf = new OTFile();
		App.ObjectTextSerializer.Write(otf, _gen);
		otf.Format(OTFormatters.HumanReadable);
		App.Platform.SetClipboardText(otf.GetDefiningText());
	}

	/// <summary>
	/// Handles user input.
	/// </summary>
	public override void Input()
	{
		base.Input();
		if (App.Keyboard.HotkeyPressed(ViKey.PlatformCmdCtrl, ViKey.E))
		{
			_editorWindow.SelfActive = !_editorWindow.SelfActive;
		}
		if (App.Keyboard.ViEscape.WasPressed)
		{
			App.Director.PopState(this);
		}
	}
}
