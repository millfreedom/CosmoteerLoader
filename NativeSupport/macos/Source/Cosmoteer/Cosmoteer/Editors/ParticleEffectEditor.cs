using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cosmoteer.Backgrounds;
using Cosmoteer.Data;
using Cosmoteer.Gui;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Input;
using Halfling.Logging;
using Halfling.ObjectText;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Scene2D.Particles;

namespace Cosmoteer.Editors;

/// <summary>
/// A user interface that allows a particle system to be edited.
/// </summary>
internal class ParticleEffectEditor : GuiRoot<LayoutBox>
{
	/// <summary>
	/// A single layer containing a single particle effect.
	/// </summary>
	private class Layer
	{
		public string? Name;

		public AbsolutePath? Filepath;

		public readonly ParticleEffectRules Rules;

		public readonly SimParticleSystem System;

		public readonly SceneParticleEmitter Emitter;

		public int LayerNum { private get; set; }

		public Layer(ParticleEffectRules rules, SceneNode node, int layerNum)
		{
			Rules = rules;
			System = new SimParticleSystem(App.Graphics, Rules.Def, Rules.CaptureBackBuffer);
			System.RenderInWorldSpace = true;
			System.UpdateBucket = 0;
			System.RenderBucket = Rules.Bucket.ToRenderBucket();
			System.UpdateInRealTime = Rules.UseRealTime;
			node.Components.Add(System);
			Emitter = new SceneParticleEmitter(Rules.EmitterDef, System);
			Emitter.UpdateBucket = 1;
			Emitter.EmitInRealTime = Rules.UseRealTime;
			node.Components.Add(Emitter);
			LayerNum = layerNum;
		}

		public Layer(SceneNode node, int layerNum)
			: this(new ParticleEffectRules(), node, layerNum)
		{
		}

		public void Destroy()
		{
			System.Node = null;
			System.Dispose();
			Emitter.Node = null;
		}

		public override string ToString()
		{
			return Name ?? $"Layer {LayerNum + 1}";
		}
	}

	private class EditableEffectParams : ICustomEffectShape
	{
		public float Intensity = 1f;

		public Vector2 HitNormal = new Vector2(1f, 0f);

		public Vector2 WorldVelocity = Vector2.Zero;

		public Vector2 FrameOfReference = Vector2.Zero;

		public float RoofOpacity;

		public bool IsPenetrating;

		public float BeamLength = 1f;

		public Rect CustomShapeRect = new Rect(0f, 0f, 1f, 1f);

		public Vector2 EndPoint = Vector2.Zero;

		public float PointValue;

		public void SetTo(MediaEffectParams fxParams)
		{
			fxParams.CustomShape = this;
			fxParams.Intensity = Intensity;
			fxParams.HitNormal = HitNormal.Normalize();
			fxParams.WorldVelocity = WorldVelocity;
			fxParams.FrameOfReference = FrameOfReference;
			fxParams.RoofOpacityOverride = RoofOpacity;
			fxParams.IsPenetrating = IsPenetrating;
			fxParams.BeamLength = BeamLength;
		}

		bool ICustomEffectShape.IntersectsWith(RotRect rr)
		{
			return CustomShapeRect.IntersectsWith(in rr);
		}

		bool ICustomEffectShape.IntersectsWith(Circle c)
		{
			return CustomShapeRect.IntersectsWith(in c);
		}

		Vector2 ICustomEffectShape.FindClosestPoint(Vector2 point)
		{
			return CustomShapeRect.ClampPoint(point);
		}

		Vector2 ICustomEffectShape.GetRandomPoint(Rand rand)
		{
			return rand.PointInside(CustomShapeRect);
		}

		Vector2 ICustomEffectShape.GetEndPoint()
		{
			return EndPoint;
		}

		(Vector2 Point, float Value) ICustomEffectShape.GetRandomPointAndValue(Rand rand)
		{
			return (Point: rand.PointInside(CustomShapeRect), Value: PointValue);
		}
	}

	private static readonly FilePath DEFAULT_PATH = Paths.DataFolder / "Effects" / "Particles";

	private readonly EditorFactory _ef;

	private readonly QuickWindowBox _editorWindow;

	private readonly SceneRoot _scene;

	private readonly SceneNode _camNode;

	private readonly SceneNode _effectNode;

	private readonly SceneViewport _viewport;

	private readonly SceneViewportWidget _viewportWidget;

	private readonly List<Layer> _layers = new List<Layer>();

	private readonly MediaEffectParams _ep = new MediaEffectParams();

	private readonly EditableEffectParams _eep = new EditableEffectParams();

	private MenuBackground? _bg;

	private ID<BackgroundStyleRules> _curBgStyle;

	private int _curLayer;

	private static readonly Lazy<ParticleEffectEditor> s_instance = new Lazy<ParticleEffectEditor>(() => new ParticleEffectEditor());

	/// <summary>
	/// Gets the ParticleEffectEditor instance.
	/// </summary>
	public static ParticleEffectEditor Instance => s_instance.Value;

	/// <summary>
	/// Creates a new ParticleEffectEditor.
	/// </summary>
	private ParticleEffectEditor()
		: base((IRectProvider?)null)
	{
		RootWidget = new LayoutBox(null);
		RootWidget.AnchorRect = AnchorPresets.Fill;
		RootWidget.NineSlice.SelfActive = false;
		RootWidget.NineSlice.Flags = NineSliceFlags.None;
		RootWidget.NineSlice.Borders = new Borders(0f);
		RootWidget.InputBlockMode = InputBlockMode.Auto;
		_curBgStyle = App.Preferences.Get("ParticleEffectEditorBackgroundStyle", GameApp.Rules.Game.Backgrounds.Styles[0].ID);
		CreateBackground();
		_editorWindow = new QuickWindowBox(OnQuickGui);
		_editorWindow.NineSlice.Flags = NineSliceFlags.Right | NineSliceFlags.Center;
		_editorWindow.DockMode = DockMode.Left;
		_editorWindow.Width = 500f;
		_editorWindow.TitleText = "Particle Effect Editor";
		RootWidget.DockedChildren.Add(_editorWindow);
		_ef = new EditorFactory();
		_scene = new SceneRoot();
		_scene.Clock.ScaleFactor = App.Preferences.Get("ParticleEffectEditorSpeed", 1f);
		_camNode = new SceneNode();
		SceneCamera cam = new SceneCamera();
		_camNode.Components.Add(cam);
		_camNode.UniformScale = App.Preferences.Get("ParticleEffectEditorScale", 1f);
		_scene.Children.Add(_camNode);
		_effectNode = new SceneNode();
		_effectNode.Parent = _scene;
		if (App.Preferences.ContainsKey("ParticleEffectEditorLayers"))
		{
			AbsolutePath[] paths = App.Preferences.Get<AbsolutePath[]>("ParticleEffectEditorLayers");
			AbsolutePath[] array = paths;
			foreach (AbsolutePath path in array)
			{
				if (File.Exists(path))
				{
					OTFile otf = new OTFile(path);
					ParticleEffectRules rules = App.ObjectTextSerializer.Read<ParticleEffectRules>(otf);
					_layers.Add(new Layer(rules, _effectNode, _layers.Count)
					{
						Name = otf.FilePath.FilenameWithoutExtension,
						Filepath = otf.FilePath
					});
				}
			}
		}
		if (_layers.Count == 0)
		{
			_layers.Add(new Layer(_effectNode, 0));
		}
		SceneCamera camera = cam;
		_viewport = new SceneViewport(null, camera);
		_viewport.ClearColor = null;
		_viewport.ForcePixelOrthographicLens = true;
		_viewport.PixelOrthographicFactor = GameApp.Rules.Simulation.Camera.PixelOrthographicFactor / GuiRoot.GlobalUIScale;
		_viewportWidget = new SceneViewportWidget(_viewport);
		_viewportWidget.NineSlice.Flags = NineSliceFlags.None;
		_viewportWidget.AnchorRect = AnchorPresets.Fill;
		_viewportWidget.ViewportController.UseRenderTarget = true;
		_viewportWidget.ViewportController.RenderTargetDepthStencil = true;
		RootWidget.AddChild(_viewportWidget);
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		List<AbsolutePath> loadedPaths = new List<AbsolutePath>();
		foreach (Layer layer in _layers)
		{
			if (layer.Filepath != null)
			{
				loadedPaths.Add(layer.Filepath);
			}
		}
		App.Preferences.Set("ParticleEffectEditorLayers", loadedPaths.ToArray());
	}

	/// <summary>
	/// Called every frame to generate the editor GUI.
	/// </summary>
	private void OnQuickGui(QuickGui gui)
	{
		gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		using (gui.MenuBar())
		{
			bool layersOpen;
			using (gui.MenuCategory("Layers", out layersOpen))
			{
				if (layersOpen)
				{
					int newLayer = _curLayer;
					for (int i = 0; i < _layers.Count; i++)
					{
						if (gui.MenuToggleItem(ToggleButton.Style.Radio, _layers[i].ToString(), _curLayer == i) && _curLayer != i)
						{
							newLayer = i;
						}
					}
					_curLayer = newLayer;
					gui.MenuSeparator();
					if (gui.MenuItem("New"))
					{
						_layers.Add(new Layer(_effectNode, _layers.Count));
					}
					if (gui.MenuItem("Load"))
					{
						Layer layer = LoadLayerFromFile(_layers.Count);
						if (layer != null)
						{
							_layers.Add(layer);
						}
					}
				}
			}
			bool fileOpen;
			using (gui.MenuCategory("File", out fileOpen))
			{
				if (fileOpen)
				{
					if (gui.MenuItem("New (Replace Current Layer)"))
					{
						_layers[_curLayer].Destroy();
						_layers[_curLayer] = new Layer(_effectNode, _curLayer);
					}
					if (gui.MenuItem("Load (Replace Current Layer)"))
					{
						Layer layer2 = LoadLayerFromFile(_curLayer);
						if (layer2 != null)
						{
							_layers[_curLayer].Destroy();
							_layers[_curLayer] = layer2;
						}
					}
					if (gui.MenuItem("Save Current Layer As"))
					{
						OnSaveAs();
					}
					if (_layers.Count > 1 && gui.MenuItem("Close Current Layer"))
					{
						_layers[_curLayer].Destroy();
						_layers.RemoveAt(_curLayer);
						_curLayer = Mathx.Min(_curLayer, _layers.Count - 1);
						for (int j = 0; j < _layers.Count; j++)
						{
							_layers[j].LayerNum = j;
						}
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
					bool zoomOpen;
					using (gui.MenuSubCategory("Zoom", out zoomOpen))
					{
						if (zoomOpen)
						{
							_camNode.UniformScale = 1f / gui.SingleEditField(1f / _camNode.UniformScale, QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(100f));
							App.Preferences.Set("ParticleEffectEditorScale", _camNode.UniformScale);
						}
					}
					bool speedOpen;
					using (gui.MenuSubCategory("Speed", out speedOpen))
					{
						if (speedOpen)
						{
							_scene.Clock.ScaleFactor = gui.SingleEditField(_scene.Clock.ScaleFactor, QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(100f));
							App.Preferences.Set("ParticleEffectEditorSpeed", _scene.Clock.ScaleFactor);
						}
					}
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
									App.Preferences.Set("ParticleEffectEditorBackgroundStyle", style.ID);
									CreateBackground();
								}
							}
						}
					}
				}
			}
		}
		gui.Label(_layers[_curLayer].ToString(), QuickWidgetModifiers.FontStyle(FontStyle.Bold));
		gui.Label($"Particles (Current Layer): {_layers[_curLayer].System.ParticleCount}", QuickWidgetModifiers.TextAlignLeft);
		gui.Label($"Particles (Total): {_layers.Sum((Layer layer3) => layer3.System.ParticleCount)}", QuickWidgetModifiers.TextAlignLeft);
		if (gui.Button("Emit One-Shot"))
		{
			EmitOneShot();
		}
		gui.MenuSeparator(QuickWidgetModifiers.Height(12f));
		gui.Label("PARTICLE EFFECT", QuickWidgetModifiers.FontStyle(FontStyle.Bold));
		_ef.OnEditorGui(gui, null, _layers[_curLayer].Rules);
		gui.MenuSeparator(QuickWidgetModifiers.Height(12f));
		gui.Label("EFFECT PARAMETERS", QuickWidgetModifiers.FontStyle(FontStyle.Bold));
		_ef.OnEditorGui(gui, null, _eep);
	}

	/// <summary>
	/// Emits one-shot particles at the current location.
	/// </summary>
	private void EmitOneShot()
	{
		_eep.SetTo(_ep);
		foreach (Layer layer2 in _layers)
		{
			Layer layer = layer2;
			_Emit();
			async void _Emit()
			{
				await App.Clock.UntilElapsed(layer.Rules.Delay.GetValue<IConditionalValueSource<float>>(ValueModificationData.Default));
				using (DataStack.PushStackFrame(_ep))
				{
					layer.Emitter.EmissionScale = GetEmissionScale(layer);
					layer.Emitter.EmitOneShot(layer.Rules.UseRealTime ? App.Clock.DeltaTime : _scene.Clock.DeltaTime);
				}
			}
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
	/// Allows the user to select a file to load.
	/// </summary>
	private Layer? LoadLayerFromFile(int layer)
	{
		string? selectedPath = DesktopFileDialog.Open("Rules files (*.rules)|*.rules", new AbsolutePath(DEFAULT_PATH), restoreDirectory: true);
		if (selectedPath == null)
		{
			return null;
		}
		try
		{
			OTFile otf = new OTFile(selectedPath);
			ParticleEffectRules rules = App.ObjectTextSerializer.Read<ParticleEffectRules>(otf);
			return new Layer(rules, _effectNode, layer)
			{
				Name = otf.FilePath.FilenameWithoutExtension,
				Filepath = otf.FilePath
			};
		}
		catch (Exception ex)
		{
			OneButtonDialog obd = new OneButtonDialog(StringTools.EscapeForXml(ex.Message));
			obd.MessageLabel.TextRenderer.XmlFormatting = false;
			App.Director.PushState(obd);
			return null;
		}
	}

	/// <summary>
	/// Prompts the user to enter a filename and saves the particle system def.
	/// </summary>
	private void OnSaveAs()
	{
		string? selectedPath = DesktopFileDialog.Save("Rules files (*.rules)|*.rules", new AbsolutePath(DEFAULT_PATH), restoreDirectory: true)?.Filename;
		if (selectedPath != null)
		{
			SaveToFile((AbsolutePath?)selectedPath);
		}
	}

	/// <summary>
	/// Saves the current layer to the specified file.
	/// </summary>
	private void SaveToFile(AbsolutePath path)
	{
		try
		{
			OTFile otf = new OTFile();
			otf.FilePath = path;
			App.ObjectTextSerializer.Write(otf, _layers[_curLayer].Rules, typeof(MediaEffectRules));
			_layers[_curLayer].Name = otf.FilePath.FilenameWithoutExtension;
			_layers[_curLayer].Filepath = otf.FilePath;
			otf.Format(OTFormatters.HumanReadable);
			otf.Save();
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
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
		if ((bool)App.Mouse.LeftButton && _viewportWidget.IsMouseOver)
		{
			Vector2 worldMouseLoc = _viewport.TransformScreenPointToWorld((Vector2)App.Mouse.Location - TransformToPixels(_viewportWidget.ScreenRect.TopLeftCorner));
			_effectNode.WorldLocation = worldMouseLoc;
			if (App.Mouse.LeftButton.WasPressed)
			{
				EmitOneShot();
			}
		}
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		if ((bool)App.Keyboard.ViSpace)
		{
			return;
		}
		_eep.SetTo(_ep);
		foreach (Layer layer in _layers)
		{
			layer.Emitter.EmissionScale = GetEmissionScale(layer);
			layer.System.CaptureFrontBuffer = layer.Rules.CaptureBackBuffer;
			layer.System.RenderBucket = layer.Rules.Bucket.ToRenderBucket();
			layer.System.UpdateInRealTime = layer.Rules.UseRealTime;
			layer.Emitter.EmitInRealTime = layer.Rules.UseRealTime;
		}
		using (DataStack.PushStackFrame(_ep))
		{
			_scene.Update();
		}
	}

	/// <summary>
	/// Returns the amount by which emission should be scaled.
	/// </summary>
	private float GetEmissionScale(Layer layer)
	{
		float emissionScale = 1f;
		if (layer.Rules.ScaleEmissionWithIntensity)
		{
			emissionScale *= _ep.Intensity;
		}
		if (layer.Rules.ScaleEmissionWithBeamLength)
		{
			emissionScale *= _ep.BeamLength;
		}
		if (layer.Rules.ScaleEmissionWithWorldVelocity)
		{
			emissionScale *= _ep.WorldVelocity.Length;
		}
		if (layer.Rules.ScaleEmissionWithPartSize)
		{
			emissionScale *= 4f;
		}
		if (layer.Rules.ScaleEmissionWithPartPhysicalSize)
		{
			emissionScale *= 4f;
		}
		return emissionScale;
	}
}
