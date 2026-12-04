using System;
using Cosmoteer.Gui.ToolTips;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.ToolTips;
using Halfling.Scene2D;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Implements the IToolTipSource interface to display tool-tips for in-game objects.
/// </summary>
internal class GameObjectToolTipSource : IMultiToolTipSource, IToolTipSource
{
	private readonly GameGui _gui;

	private readonly SimpleTextProvider _textProvider = new SimpleTextProvider("", null);

	private readonly SimpleTextProvider _secondaryTextProvider = new SimpleTextProvider("", null);

	private readonly SimpleRectProvider _rectProvider = new SimpleRectProvider(Rect.Zero, null);

	private IGameObjectToolTip? _gameObject;

	/// <summary>
	/// Gets the ITextProvider object that provides the text to display on the tool tip.
	/// </summary>
	ITextProvider IToolTipSource.TextProvider => _textProvider;

	/// <summary>
	/// Gets the ITextProvider object that provides the text to display on the secondary tool tip.
	/// </summary>
	ITextProvider IMultiToolTipSource.SecondaryTextProvider => _secondaryTextProvider;

	/// <summary>
	/// Gets the IRectProvider object that provides the screen rect of the source object.
	/// </summary>
	IRectProvider IToolTipSource.RectProvider => _rectProvider;

	Edges IToolTipSource.BoundingEdges => Edges.None;

	/// <summary>
	/// Creates a new GameObjectToolTipSource.
	/// </summary>
	public GameObjectToolTipSource(GameGui gui)
	{
		if (gui == null)
		{
			throw new ArgumentNullException("gui");
		}
		_gui = gui;
	}

	/// <summary>
	/// Displays a tool-tip for the specified game object at its current location.
	/// Pass null to remove the tool-tip.
	/// </summary>
	public void UpdateGameObject(IGameObjectToolTip? gameObject, SceneViewport? shownInViewport, Vector2 viewportOffset)
	{
		if (gameObject != null && !gameObject.IsValid)
		{
			gameObject = null;
		}
		ITextProvider textProvider = null;
		ITextProvider tp = gameObject?.ToolTipText;
		if (tp != null)
		{
			textProvider = tp;
		}
		else
		{
			gameObject = null;
		}
		if (gameObject != _gameObject)
		{
			_gameObject = gameObject;
			_gui.ToolTipLeft.ClearToolTipSource(this);
			_gui.ToolTipAbove.ClearToolTipSource(this);
			if (_gameObject != null)
			{
				if (shownInViewport == _gui.Game.Map.Viewport)
				{
					_gui.ToolTipAbove.SetToolTipSource(this);
				}
				else
				{
					_gui.ToolTipLeft.SetToolTipSource(this);
				}
			}
		}
		UpdateTooltip(textProvider, gameObject?.SecondaryToolTipText, shownInViewport, viewportOffset);
	}

	/// <summary>
	/// Should be called when this tool tip source is about to have its tooltip displayed.
	/// </summary>
	void IToolTipSource.OnAboutToBeDisplayed()
	{
	}

	private void UpdateTooltip(ITextProvider? textProvider, ITextProvider? secondaryTextProvider, SceneViewport? shownInViewport, Vector2 viewportOffset)
	{
		if (_gameObject == null || textProvider == null)
		{
			_textProvider.Text = "";
			_secondaryTextProvider.Text = "";
			_rectProvider.ScreenRect = Rect.Zero;
			return;
		}
		_textProvider.Text = textProvider.Text;
		_secondaryTextProvider.Text = secondaryTextProvider?.Text ?? string.Empty;
		RotRect worldRect = _gameObject.WorldRect;
		IntRect pixelRect = (IntRect)ILSpyHelper_AsRefReadOnly((shownInViewport ?? _gui.Sim.Viewport).TransformScreenShapeFromWorld(worldRect).BoundingRect);
		Rect screenRect = _gui.TransformToUI(pixelRect);
		screenRect.Location += viewportOffset;
		_rectProvider.ScreenRect = screenRect;
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}
}
