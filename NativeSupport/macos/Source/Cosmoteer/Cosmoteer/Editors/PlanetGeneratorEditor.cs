using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Backgrounds;
using Cosmoteer.Data;
using Cosmoteer.Generators.Planets;
using Cosmoteer.Gui;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Input;
using Halfling.ObjectText;

namespace Cosmoteer.Editors;

/// <summary>
/// A user interface that allows planet styles to be edited.
/// </summary>
internal class PlanetGeneratorEditor : GuiRoot<LayoutBox>
{
	private static readonly FilePath DEFAULT_PATH = Paths.DataFolder / "planets";

	private static readonly IntVector2 PLANET_PIXEL_SIZE = new IntVector2(1024, 1024);

	private readonly EditorFactory _ef;

	private readonly QuickWindowBox _editorWindow;

	private PlanetStyleRules _style;

	private uint _seed;

	private Planet? _planet;

	private Vector2 _scroll;

	private string? _defaultSavePath;

	private bool _stopLoop;

	private readonly Stopwatch _stopwatch = new Stopwatch();

	private TimeSpan _generateTime;

	private MenuBackground? _bg;

	private ID<BackgroundStyleRules> _curBgStyle;

	private static readonly Lazy<PlanetGeneratorEditor> s_instance = new Lazy<PlanetGeneratorEditor>(() => new PlanetGeneratorEditor());

	/// <summary>
	/// Gets the PlanetGeneratorEditor instance.
	/// </summary>
	public static PlanetGeneratorEditor Instance => s_instance.Value;

	/// <summary>
	/// Creates a new PlanetGeneratorEditor.
	/// </summary>
	private PlanetGeneratorEditor()
		: base((IRectProvider?)null)
	{
		RootWidget = new LayoutBox(null);
		RootWidget.AnchorRect = AnchorPresets.Fill;
		RootWidget.NineSlice.SelfActive = false;
		RootWidget.NineSlice.Flags = NineSliceFlags.None;
		RootWidget.NineSlice.Borders = new Borders(0f);
		RootWidget.InputBlockMode = InputBlockMode.Auto;
		_curBgStyle = App.Preferences.Get("PlanetEditorBackgroundStyle", GameApp.Rules.Game.Backgrounds.Styles[0].ID);
		CreateBackground();
		Widget planetRenderer = new Widget();
		planetRenderer.AnchorRect = AnchorPresets.Fill;
		planetRenderer.Components.Add(new WidgetDelegatedRenderer(OnRenderPlanet, planetRenderer));
		RootWidget.AddChild(planetRenderer);
		_editorWindow = new QuickWindowBox(OnQuickGui);
		_editorWindow.NineSlice.Flags = NineSliceFlags.Right | NineSliceFlags.Center;
		_editorWindow.DockMode = DockMode.Left;
		_editorWindow.Width = 500f;
		_editorWindow.TitleText = "Planet Generator Editor";
		RootWidget.DockedChildren.Add(_editorWindow);
		_ef = new EditorFactory();
		App.Preferences.TryGet("PlanetGeneratorEditorDefaultPath", out _defaultSavePath);
		if (_defaultSavePath != null && File.Exists(_defaultSavePath))
		{
			_style = App.ObjectTextSerializer.Read<PlanetStyleRules>(new OTFile(_defaultSavePath));
		}
		else
		{
			_style = new PlanetStyleRules();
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
		App.Preferences.Set("PlanetGeneratorEditorDefaultPath", _defaultSavePath);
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
	/// Continuously generates the planet on a loop.
	/// </summary>
	private async void GenerateLoop()
	{
		ThreadPriority oldPriority = Thread.CurrentThread.Priority;
		Thread.CurrentThread.Priority = ThreadPriority.Highest;
		while (!_stopLoop)
		{
			OTFile otf = new OTFile();
			App.ObjectTextSerializer.Write(otf, _style);
			Planet p = await Task.Run(() =>
			{
				PlanetStyleRules style = App.ObjectTextSerializer.Read<PlanetStyleRules>(otf);
				_stopwatch.Restart();
				Planet result = new Planet(style, PLANET_PIXEL_SIZE, _seed, default, multiThreaded: true, null, 10f);
				_stopwatch.Stop();
				_generateTime = _stopwatch.Elapsed;
				return result;
			});
			_planet?.Dispose();
			_planet = p;
			while (!_editorWindow.SelfActive)
			{
				await UntilAfterDraw();
			}
		}
		Thread.CurrentThread.Priority = oldPriority;
	}

	/// <summary>
	/// Called every frame to generate the editor GUI.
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
						_style = new PlanetStyleRules();
						_defaultSavePath = null;
					}
					if (gui.MenuItem("Load"))
					{
						OnLoadFromFile();
					}
					if (gui.MenuItem("Save", (_defaultSavePath == null) ? QuickWidgetModifiers.InputDisabled : null))
					{
						SaveToPath(_defaultSavePath);
					}
					if (gui.MenuItem("Save As"))
					{
						OnSaveAs();
					}
					gui.MenuSeparator();
					if (gui.MenuItem("Exit Editor"))
					{
						App.Director.PopState(this);
					}
				}
			}
			bool viewOpen;
			using (gui.MenuCategory("View", out viewOpen))
			{
				if (viewOpen)
				{
					bool bgOpen;
					using (gui.MenuSubCategory("Background", out bgOpen))
					{
						if (bgOpen)
						{
							BackgroundStyleRules[] styles = GameApp.Rules.Game.Backgrounds.Styles;
							foreach (BackgroundStyleRules style in styles)
							{
								bool wasSelected = style.ID == _curBgStyle;
								if (gui.MenuToggleItem(ToggleButton.Style.Radio, style.ID.ToString(), wasSelected) && !wasSelected)
								{
									_curBgStyle = style.ID;
									App.Preferences.Set("PlanetEditorBackgroundStyle", style.ID);
									CreateBackground();
								}
							}
						}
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
			_ef.OnEditorGui(gui, null, _style);
			gui.Label($"Generate Time (ms): {_generateTime.TotalMilliseconds:.0}");
		}
	}

	/// <summary>
	/// Creates or recreates the background according to the current settings.
	/// </summary>
	private void CreateBackground()
	{
		if (_bg != null)
		{
			RootWidget.Children.Remove(_bg);
			_bg.Dispose();
		}
		_bg = new MenuBackground(new BackgroundKey(_curBgStyle, App.Rand.UInt64()));
		_bg.MovingBackground = false;
		_bg.ViewportController.UseRenderTarget = true;
		_bg.ViewportController.RenderTargetDepthStencil = true;
		RootWidget.Children.Insert(0, _bg);
	}

	/// <summary>
	/// Loads a planet style from a file.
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
			_style = App.ObjectTextSerializer.Read<PlanetStyleRules>(otf);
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
	/// Prompts the user to enter a filename and saves the style.
	/// </summary>
	private void OnSaveAs()
	{
		string? selectedPath = DesktopFileDialog.Save("Rules files (*.rules)|*.rules", new AbsolutePath(DEFAULT_PATH), restoreDirectory: true)?.Filename;
		if (selectedPath != null)
		{
			SaveToPath(selectedPath);
		}
	}

	/// <summary>
	/// Saves the planet to the specified path.
	/// </summary>
	private void SaveToPath(string path)
	{
		OTFile otf = new OTFile();
		otf.FilePath = new AbsolutePath(path);
		App.ObjectTextSerializer.Write(otf, _style);
		otf.Format(OTFormatters.HumanReadable);
		otf.SaveAs(path);
		_defaultSavePath = path;
	}

	/// <summary>
	/// Renders the planet.
	/// </summary>
	private void OnRenderPlanet(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		using (gfx.PushClipperIntersect(pixelRect))
		{
			float size = Mathx.Min(uiScreenRect.Width, uiScreenRect.Height) * 0.8f;
			Rect r = Rect.CenteredOn(uiScreenRect.Center, new Vector2(size, size));
			Vector3 lightNormal = (r.Center - UIMouseLocation) / (r.Width / 2f);
			lightNormal.Z = 0.5f;
			lightNormal = lightNormal.Normalize();
			_planet?.Draw(r, lightNormal, App.Clock.Time);
		}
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
