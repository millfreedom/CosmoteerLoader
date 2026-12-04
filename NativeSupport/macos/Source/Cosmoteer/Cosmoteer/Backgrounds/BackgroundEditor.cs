using System;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Quick;
using Halfling.Input;
using Halfling.Scene2D;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// A user interface for editing game backgrounds.
/// </summary>
internal class BackgroundEditor : GuiRoot<LayoutBox>, IBackgroundScene
{
	private readonly EditorFactory _ef;

	private readonly QuickWindowBox _editorWindow;

	private BackgroundStyleRules _style;

	private uint _seed;

	private readonly SceneRoot _scene;

	private BackgroundRenderer? _bgRenderer;

	private Vector2 _scroll;

	private bool _stopLoop;

	private static readonly Lazy<BackgroundEditor> s_instance = new Lazy<BackgroundEditor>(() => new BackgroundEditor());

	/// <summary>
	/// Gets the BackgroundEditor instance.
	/// </summary>
	public static BackgroundEditor Instance => s_instance.Value;

	/// <summary>
	/// Gets or sets the opacity of the background dimming overlay.
	/// </summary>
	float IBackgroundScene.BackgroundDimOpacity => 0f;

	/// <summary>
	/// Gets the node to which the scene camera is attached.
	/// </summary>
	SceneNode IBackgroundScene.CameraNode => _scene;

	/// <summary>
	/// Gets the minimum scale of the camera.
	/// </summary>
	float IBackgroundScene.MinCameraScale => GameApp.Rules.Simulation.Camera.MinScale;

	/// <summary>
	/// Gets whether the game is currently rendering the miniview as opposed to the main view.
	/// </summary>
	bool IBackgroundScene.IsRenderingMiniview => false;

	/// <summary>
	/// Creates a new BackgroundEditor.
	/// </summary>
	private BackgroundEditor()
		: base((IRectProvider?)null)
	{
		RootWidget = new LayoutBox(null);
		RootWidget.AnchorRect = AnchorPresets.Fill;
		RootWidget.NineSlice.SelfActive = false;
		RootWidget.NineSlice.Flags = NineSliceFlags.None;
		RootWidget.NineSlice.Borders = new Borders(0f);
		RootWidget.InputBlockMode = InputBlockMode.Auto;
		_scene = new SceneRoot();
		SceneCamera cam = new SceneCamera();
		_scene.Components.Add(cam);
		SceneCamera camera = cam;
		SceneViewportWidget viewportWidget = new SceneViewportWidget(new SceneViewport(null, camera)
		{
			ClearColor = null,
			ForcePixelOrthographicLens = true,
			PixelOrthographicFactor = GameApp.Rules.Simulation.Camera.PixelOrthographicFactor / GuiRoot.GlobalUIScale
		});
		viewportWidget.NineSlice.Flags = NineSliceFlags.None;
		viewportWidget.AnchorRect = AnchorPresets.Fill;
		RootWidget.AddChild(viewportWidget);
		_editorWindow = new QuickWindowBox(OnQuickGui);
		_editorWindow.NineSlice.Flags = NineSliceFlags.Right | NineSliceFlags.Center;
		_editorWindow.DockMode = DockMode.Left;
		_editorWindow.Width = 500f;
		_editorWindow.TitleText = "Background Editor";
		RootWidget.DockedChildren.Add(_editorWindow);
		_ef = new EditorFactory();
		if (App.Preferences.TryGet("BackgroundEditorDefaultStyle", out ID<BackgroundStyleRules> styleID))
		{
			BackgroundStyleRules style = GameApp.Rules.Game.Backgrounds.GetStyleByID(styleID);
			if (style != null)
			{
				_style = style;
				return;
			}
		}
		if (_style == null)
		{
			_style = GameApp.Rules.Game.Backgrounds.Styles[0];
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
		App.Preferences.Set("BackgroundEditorDefaultStyle", _style.ID);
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
	/// Continuously generates the background on a loop.
	/// </summary>
	private async void GenerateLoop()
	{
		while (!_stopLoop)
		{
			BackgroundRenderer br = await Task.Run(() => new BackgroundRenderer(this, _style, _seed, 0));
			if (_bgRenderer != null)
			{
				_scene.Components.Remove(_bgRenderer);
				_bgRenderer.Dispose();
				_bgRenderer = null;
			}
			_bgRenderer = br;
			_scene.Components.Add(_bgRenderer);
		}
	}

	/// <summary>
	/// Called ever frame to generate the editor GUI.
	/// </summary>
	private void OnQuickGui(QuickGui gui)
	{
		using (gui.MenuBar())
		{
			bool open;
			using (gui.MenuCategory("Background", out open))
			{
				if (open)
				{
					BackgroundStyleRules[] styles = GameApp.Rules.Game.Backgrounds.Styles;
					foreach (BackgroundStyleRules style in styles)
					{
						bool selected = style == _style;
						if (gui.MenuToggleItem(ToggleButton.Style.Radio, style.ID.ToString(), selected) && !selected)
						{
							_style = style;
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
			_ef.OnEditorGui(gui, null, _style);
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

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		base.Update(updateParent);
		_scene.Update();
	}
}
