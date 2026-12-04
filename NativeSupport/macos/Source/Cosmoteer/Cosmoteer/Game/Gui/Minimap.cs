using System;
using System.Collections.Generic;
using Cosmoteer.Backgrounds;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Displays the on-hud minimap.
/// </summary>
internal class Minimap : SimpleBox
{
	/// <summary>
	/// A UI widget that shows an object's position on the minimap.
	/// </summary>
	private class MinimapWidget : Image
	{
		private ISprite? _curSprite;

		/// <summary>
		/// Gets the ObjectIndicatorSource represented by this MinimapWidget.
		/// </summary>
		public ObjectIndicatorSource Source { get; }

		/// <summary>
		/// Creates a MinimapWidget for the specified ship.
		/// </summary>
		public MinimapWidget(ObjectIndicatorSource source)
		{
			if (source == null)
			{
				throw new ArgumentNullException("source");
			}
			Source = source;
			NineSlice.Flags = NineSliceFlags.None;
			InputBlockMode = InputBlockMode.Always;
			ConfigureAltClick(Inputs.General.UIClick, OnFocusClicked);
			ConfigureAltClick(Inputs.General.UIFocusClick, OnFocusClicked);
		}

		/// <summary>
		/// Updates the location of this MinimapWidget.
		/// </summary>
		public void Update(RotRect minimapWorldRect)
		{
			ISprite sprite = Source.MinimapSprite;
			if (sprite != _curSprite)
			{
				Rect = new Rect(-sprite.Size / 2f, sprite.Size);
				Sprite.CopySpriteFrom(sprite);
				_curSprite = sprite;
			}
			Vector2 unrotatedCenter = Source.WorldLocation.RotateAround(minimapWorldRect.Location, 0f - (float)minimapWorldRect.Rotation);
			AnchorRect = new Rect(new Vector2(Mathx.UnclampedInverseLerp(minimapWorldRect.Left, minimapWorldRect.Right, unrotatedCenter.X), Mathx.UnclampedInverseLerp(minimapWorldRect.Top, minimapWorldRect.Bottom, unrotatedCenter.Y)), in Vector2.Zero);
			Sprite.VertexColor = sprite.VertexColor * Source.MinimapSpriteColor;
			RenderSettings.Rotation = Source.MinimapSpriteRot - (float)minimapWorldRect.Rotation;
		}

		/// <summary>
		/// Called when this indicator is middle-clicked.
		/// </summary>
		private void OnFocusClicked(object? sender, EventArgs e)
		{
			if (Source.Sim != null)
			{
				Source.OnFocusClicked();
			}
		}
	}

	private readonly Dictionary<ObjectIndicatorSource, MinimapWidget> _widgets = new Dictionary<ObjectIndicatorSource, MinimapWidget>();

	private readonly ImageButton _northArrowButton;

	private RotRect _minimapWorldRect;

	/// <summary>
	/// Gets the GameRoot that owns this minimap.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for the minimap.
	/// </summary>
	public MinimapRules Rules => Game.Rules.GameGui.Minimap;

	/// <summary>
	/// Returns the world-relative location of the mouse cursor if it is hovering over the minimap, or null if the cursor is not over the minimap.
	/// </summary>
	public Vector2? WorldMouseLoc
	{
		get
		{
			if (!IsMouseOver)
			{
				return null;
			}
			return GetWorldPoint(Root.UIMouseLocation, _minimapWorldRect, Children.RectProvider.ScreenRect);
		}
	}

	/// <summary>
	/// Creates the Minimap.
	/// </summary>
	public Minimap(GameRoot game, GameGui gui)
		: base(WidgetRules.Instance.MaskedSimpleBox)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		AnchorRect = AnchorPresets.BottomRight;
		Rect = new Rect(-184f, -184f, 174f, 174f);
		Children.ClipChildren = true;
		Components.Insert(Components.IndexOf(Children), new WidgetDelegatedRenderer(OnRenderBackground, Children.RectProvider));
		Components.Add(WidgetFader.ShowWhenMapHidden(game, controlActiveState: false, controlOpacity: true, new Vector2(0f, 200f)));
		gui.IndicatorBlockers.Add(this);
		DynamicWidget clickCatcher = new DynamicWidget();
		clickCatcher.AnchorRect = AnchorPresets.Fill;
		clickCatcher.StateNormalNineSlice.Flags = NineSliceFlags.None;
		clickCatcher.StateHighlightedNineSlice.Flags = NineSliceFlags.None;
		clickCatcher.StatePressedNineSlice.Flags = NineSliceFlags.None;
		clickCatcher.StateDisabledNineSlice.Flags = NineSliceFlags.None;
		clickCatcher.InputStateController.MouseButton = new MultiInputButton(App.Input, ButtonCombineMode.Any, Inputs.General.UIClick, Inputs.Game.Command, Inputs.View.DragFocus);
		clickCatcher.InputStateController.InputStateChanged += OnClickCatcherStateChanged;
		AddChild(clickCatcher);
		_northArrowButton = new ImageButton(Rules.NorthArrowSprite);
		_northArrowButton.StateNormalNineSlice.Flags = NineSliceFlags.None;
		_northArrowButton.StateHighlightedNineSlice.Flags = NineSliceFlags.None;
		_northArrowButton.StatePressedNineSlice.Flags = NineSliceFlags.None;
		_northArrowButton.StateDisabledNineSlice.Flags = NineSliceFlags.None;
		_northArrowButton.Clicked += OnNorthArrowClicked;
		AddChild(_northArrowButton);
		Components.Add(new WidgetSingleChild<StaticWidget>(NineSlice, new StaticWidget(WidgetRules.Instance.BoxInnerShadow)));
		this.BeforeInputWhileActive(OnBeforeInput);
		this.BeforeDrawWhileActive(OnUpdateMinimap);
		WidgetRules.AddBlur(this);
	}

	/// <summary>
	/// Returns the CommandContext currently being provided by the minimap, or null if the mouse cursor isn't over the minimap.
	/// </summary>
	public CommandContext? GetCommandContext()
	{
		if (!IsMouseOver)
		{
			return null;
		}
		for (int i = Children.Count - 1; i >= 0; i--)
		{
			Widget widget = Children[i];
			if (widget is MinimapWidget mw && widget.IsMouseOver)
			{
				CommandContext cc = mw.Source.CommandContext;
				if (cc != null)
				{
					return cc;
				}
			}
		}
		return new CommandContext.PointContext(GetWorldPoint(Root.UIMouseLocation, _minimapWorldRect, Children.RectProvider.ScreenRect));
	}

	/// <summary>
	/// Called every frame to render the grid in the background of the minimap.
	/// </summary>
	private void OnRenderBackground(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		Rect minimapRect = Rect.CenteredOn(_minimapWorldRect.Center, _minimapWorldRect.Size);
		Direction minimapRot = _minimapWorldRect.Rotation;
		Rect transformedUIRect = (Matrix.Scaling(1f, -1f) * gfx.Transform).TransformRect(in uiScreenRect);
		IntRect viewportRect = new IntRect((IntVector2)ILSpyHelper_AsRefReadOnly((transformedUIRect.Location + Vector2.One) / 2f * (Vector2)gfx.CurrentViewportSize), (IntVector2)ILSpyHelper_AsRefReadOnly(transformedUIRect.Size / 2f * (Vector2)gfx.CurrentViewportSize));
		RenderTarget sightTarget = RenderTargetCache.Alloc(pixelRect.Size);
		using (gfx.PushTransform(Matrix.RotationZ(minimapRot) * Matrix.Scaling(new Vector2(2f, -2f) / minimapRect.Size) * Matrix.Translation(-minimapRect.Center)))
		{
			float pixelScale = minimapRect.Width / uiScreenRect.Width;
			using (gfx.PushRenderTarget(sightTarget))
			{
				using (gfx.PushViewport(null))
				{
					ChannelMask oldMask = App.Graphics.ChannelWriteMask;
					App.Graphics.ChannelWriteMask = ChannelMask.All;
					Sim.Rendering.DrawSightCircles(_minimapWorldRect, pixelScale * Rules.SightMaskEdgeSize);
					App.Graphics.ChannelWriteMask = oldMask;
				}
			}
			using (gfx.PushViewport(viewportRect))
			{
				GridRenderer.DrawGrid(GridRenderer.GridStyle.Lines, _minimapWorldRect, Rules.Grid, colorScale, pixelScale);
				Sim.Nebulas.DrawOnMinimap(colorScale, _minimapWorldRect);
				for (int i = 0; i < Sim.Doodads.MinimapDoodads.Count; i++)
				{
					Sim.Doodads.MinimapDoodads[i].DrawOnMinimap(pixelScale, colorScale, _minimapWorldRect);
				}
				gfx.SetToMaterial(Rules.ShroudMaterial);
				gfx.Texture = sightTarget;
				gfx.Draw<Quad>(new Quad(_minimapWorldRect, colorScale));
				gfx.Texture = null;
				Rules.ViewRectNineSlice.Draw(Sim.WorldViewRect, colorScale, pixelScale);
				Sim.Mode.DrawMinimapObjects(colorScale, _minimapWorldRect, pixelScale, _minimapWorldRect);
			}
		}
		RenderTargetCache.Release(sightTarget);
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Converts a point from UI minimap space to world space.
	/// </summary>
	private static Vector2 GetWorldPoint(Vector2 uiPoint, RotRect minimapWorldRect, Rect uiScreenRect)
	{
		Vector2 original = uiPoint;
		uiPoint.X = Mathx.InverseLerp(uiScreenRect.Left, uiScreenRect.Right, uiPoint.X);
		uiPoint.Y = Mathx.InverseLerp(uiScreenRect.Top, uiScreenRect.Bottom, uiPoint.Y);
		uiPoint.X = Mathx.Lerp(minimapWorldRect.Left, minimapWorldRect.Right, uiPoint.X);
		uiPoint.Y = Mathx.Lerp(minimapWorldRect.Top, minimapWorldRect.Bottom, uiPoint.Y);
		uiPoint = uiPoint.RotateAround(minimapWorldRect.Location, minimapWorldRect.Rotation);
		if (float.IsNaN(uiPoint.X) || float.IsNaN(uiPoint.Y))
		{
			Logger.Log($"uiPoint: {uiPoint}");
			Logger.Log($"original: {original}");
			Logger.Log($"minimapWorldRect: {minimapWorldRect}");
			Logger.Log($"uiScreenRect: {uiScreenRect}");
			throw new Exception("GetWorldPoint returned NaN");
		}
		return uiPoint;
	}

	/// <summary>
	/// Called before the UI handles user input.
	/// </summary>
	private void OnBeforeInput(object? sender, EventArgs e)
	{
		SelfInputActive = (bool)Inputs.General.UIFocusClick || Inputs.General.UIFocusClick.WasReleased || (((bool)Inputs.General.UIClick || Inputs.General.UIClick.WasReleased) && !(Game.Gui.GetSelectionState()?.DisableMinimapClicking ?? false));
		InputBlockMode = (SelfInputActive ? InputBlockMode.Always : InputBlockMode.Never);
	}

	/// <summary>
	/// Updates the ship icons on the minimap.
	/// </summary>
	private void OnUpdateMinimap(object? sender, EventArgs e)
	{
		using TempList<ObjectIndicatorSource> sources = TempList<ObjectIndicatorSource>.Alloc();
		GetMinimapObjects(sources);
		_minimapWorldRect = GetMinimapWorldRect(sources);
		using TempList<ObjectIndicatorSource> toRemove = TempList<ObjectIndicatorSource>.Alloc(_widgets.Keys);
		foreach (ObjectIndicatorSource source in sources)
		{
			if (!_widgets.TryGetValue(source, out MinimapWidget mw))
			{
				mw = new MinimapWidget(source);
				Children.Add(mw);
				_widgets.Add(source, mw);
			}
			mw.Update(_minimapWorldRect);
			toRemove.Remove(source);
		}
		foreach (ObjectIndicatorSource source2 in toRemove)
		{
			MinimapWidget sw = _widgets[source2];
			Children.Remove(sw);
			_widgets.Remove(source2);
		}
		Direction rot = (Settings.RotateMinimap ? ((Direction)(0f - (float)Sim.Camera.Rotation)) : Direction.Zero);
		if (Mathx.Abs(rot) >= 0.01f)
		{
			_northArrowButton.SelfActive = true;
			rot -= (float)Angle.Ninety;
			Rect rect = new Rect(in Vector2.Zero, Children.ClientScreenRect.Size).Inflate(-(Rules.NorthArrowSprite.Size / 2f));
			Vector2 centerOnPoint = new Ray(rect.Center, rot).FindIntersection(in rect).Value.Point2;
			_northArrowButton.Rect = Rect.CenteredOn(in centerOnPoint, Rules.NorthArrowSprite.Size);
			_northArrowButton.RenderSettings.Rotation = rot;
			Children.RaiseToFront(_northArrowButton);
		}
		else
		{
			_northArrowButton.SelfActive = false;
		}
	}

	/// <summary>
	/// Returns the world-relative rectangle displayed by the minimap.
	/// </summary>
	private RotRect GetMinimapWorldRect(List<ObjectIndicatorSource> sources)
	{
		Direction rot = (Settings.RotateMinimap ? Sim.Camera.Rotation : Direction.Zero);
		Rect? unrotatedMinimapRect = null;
		foreach (RotRect item in GetRectsToShow(rot, sources))
		{
			Rect unrotatedBounds = item.RotateAroundOrigin(0f - (float)rot).BoundingRect;
			unrotatedMinimapRect = (unrotatedMinimapRect.HasValue ? new Rect?(Rect.BoundRects(unrotatedMinimapRect.Value, in unrotatedBounds)) : new Rect?(unrotatedBounds));
		}
		Rect unrotatedResizedMinimapRect = unrotatedMinimapRect ?? Rect.Zero;
		float size = Mathx.Max(unrotatedResizedMinimapRect.Width, unrotatedResizedMinimapRect.Height) * 1.2f;
		return Rect.CenteredOn(unrotatedResizedMinimapRect.Center, new Vector2(size, size)).RotateAroundOrigin(rot);
	}

	/// <summary>
	/// Returns all of the rects that should be shown in the minimap.
	/// </summary>
	private IEnumerable<RotRect> GetRectsToShow(Direction minimapRot, List<ObjectIndicatorSource> sources)
	{
		yield return Sim.WorldViewRect;
		foreach (ObjectIndicatorSource source in sources)
		{
			float? minimapRadius = source.MinimapRadius;
			if (minimapRadius.HasValue)
			{
				float radius = minimapRadius.GetValueOrDefault();
				yield return new Circle(source.WorldLocation, radius).BoundingRect.RotateAroundCenter(minimapRot);
			}
		}
		foreach (RotRect minimapViewRect in Sim.Mode.GetMinimapViewRects(minimapRot))
		{
			yield return minimapViewRect;
		}
	}

	/// <summary>
	/// Fills the list with the objects that should be displayed on the minimap.
	/// </summary>
	private void GetMinimapObjects(List<ObjectIndicatorSource> objects)
	{
		IReadOnlyList<ObjectIndicatorSource> sources = ObjectIndicatorSource.GetAllInScene(Sim);
		int count = sources.Count;
		for (int i = 0; i < count; i++)
		{
			ObjectIndicatorSource source = sources[i];
			if (source.ShowOnMinimap)
			{
				objects.Add(source);
			}
		}
	}

	/// <summary>
	/// Called when the state of the click catcher has changed.
	/// </summary>
	private void OnClickCatcherStateChanged(object? sender, ValueChangedEventArgs<InputState> e)
	{
		if (e.NewValue == InputState.Pressed)
		{
			AfterFrameInput += OnClickingCatcher;
		}
	}

	/// <summary>
	/// Called every frame while the click catcher is being clicked.
	/// </summary>
	private void OnClickingCatcher(object? sender, EventArgs e)
	{
		Vector2 worldPoint = GetWorldPoint(Root.UIMouseLocation, _minimapWorldRect, Children.RectProvider.ScreenRect);
		if ((bool)Inputs.General.UIClick || (bool)Inputs.View.DragFocus)
		{
			Sim.Camera.ViewController.FocusOn(new FixedPointFocusTarget(worldPoint), append: false, playSound: false, cancelOnArrival: true);
		}
		else
		{
			AfterFrameInput -= OnClickingCatcher;
		}
	}

	/// <summary>
	/// Called when the increase speed button is clicked.
	/// </summary>
	private void OnNorthArrowClicked(object? sender, EventArgs e)
	{
		Sim.Camera.ViewController.SetFrameOfRotation(null);
		Sim.Camera.ViewController.FRTargetRotation = Direction.Zero;
	}
}
