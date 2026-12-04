using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// The base class for decal manipulation states.
/// </summary>
internal abstract class BaseDecalState : BaseSelectionState
{
	private Time _lastSoundPlayTime = Time.MinValue;

	protected readonly IPaintModeProvider _paintModeProvider;

	private readonly RemoveDecalState? _removeDecalState;

	protected readonly Func<int> _getLayer;

	/// <summary>
	/// Gets the rules for this BaseDecalState.
	/// </summary>
	public PaintGuiRules Rules => GameApp.Rules.Game.GameGui.Paint;

	/// <summary>
	/// Gets whether this tool is compatible with custom brushes.
	/// </summary>
	public virtual bool IsBrushCompatible => false;

	/// <summary>
	/// Invoked when this selection state has executed its action.
	/// </summary>
	public event EventHandler<EventArgs>? Executed;

	/// <summary>
	/// Creates a new BaseDecalState.
	/// </summary>
	/// <param name="getLayer">A function that will be called to get the layer that this BaseDecalState should modify.</param>
	protected BaseDecalState(GameRoot game, IPaintModeProvider paintModeProvider, Func<int> getLayer)
		: base(game)
	{
		if (paintModeProvider == null)
		{
			throw new ArgumentNullException("paintModeProvider");
		}
		if (getLayer == null)
		{
			throw new ArgumentNullException("getLayer");
		}
		_paintModeProvider = paintModeProvider;
		_getLayer = getLayer;
		if (!(this is RemoveDecalState))
		{
			_removeDecalState = new RemoveDecalState(game, paintModeProvider, getLayer);
		}
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public virtual void GetContextButtons(List<Widget> btns)
	{
		if (btns == null)
		{
			throw new ArgumentNullException("btns");
		}
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public sealed override void DrawUnderlay()
	{
		if (_removeDecalState != null && (bool)Inputs.Design.EraseCursorMode)
		{
			_removeDecalState.DrawUnderlay();
		}
		else
		{
			DrawUnderlayImpl();
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public sealed override void DrawOverlay()
	{
		if (_removeDecalState != null && (bool)Inputs.Design.EraseCursorMode)
		{
			_removeDecalState.DrawOverlay();
		}
		else
		{
			DrawOverlayImpl();
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public sealed override void Input()
	{
		if (_removeDecalState != null && (bool)Inputs.Design.EraseCursorMode)
		{
			_removeDecalState.Input();
		}
		else
		{
			InputImpl();
		}
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	protected virtual void DrawUnderlayImpl()
	{
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	protected virtual void DrawOverlayImpl()
	{
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	protected virtual void InputImpl()
	{
	}

	/// <summary>
	/// Should be called by the subclass when its action is executed.
	/// </summary>
	protected void OnExecuted()
	{
		Executed?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Applies the specified update to the specified ship.
	/// </summary>
	protected void ApplyUpdate(PaintUpdateInfo pui, bool playSound = true)
	{
		if (pui == null)
		{
			throw new ArgumentNullException("pui");
		}
		if (pui.HasModifications)
		{
			pui.Ship.PaintHistory.RegisterUpdate(pui);
			Game.NetManager.EnqueueInput(new MPUpdatePaintInput(pui));
			pui.Ship.Metadata.HasUnsavedChanges = true;
			if (playSound && App.Clock.Time > _lastSoundPlayTime + 0.05f)
			{
				if (pui.DecalsToRemove.Count > 0 && pui.DecalsToAdd.Count <= 0)
				{
					App.Audio.Play(Rules.DeleteDecalSound, AudioGroups.Interface);
				}
				else
				{
					App.Audio.Play(Rules.PaintSound, AudioGroups.Effects);
				}
				_lastSoundPlayTime = App.Clock.Time;
			}
		}
		Executed?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Returns the decals that mirror the specified decal depending on the current mirror settings.
	/// </summary>
	/// <param name="exactMirror">If true, only perfect decal mirrors will be returned. If false, any decal of the same rectangular size will be returned.</param>
	protected IEnumerable<Decal> GetMirroredDecals(Ship ship, Decal decal, bool exactMirror = false)
	{
		return ship.DecalLayers[_getLayer()].GetMirroredDecals(decal, exactMirror);
	}

	/// <summary>
	/// Draws an X over a decal to be removed.
	/// </summary>
	protected void DrawRemoveDecalXRect(Rect rect)
	{
		rect = rect.Inflate(0f - Rules.RemoveDecalXLineRectDeflate);
		Rules.RemoveDecalXLine.Draw(rect.TopLeftCorner, rect.BottomRightCorner, Color.White, Mathx.Sqrt(Sim.Camera.UniformScale));
		Rules.RemoveDecalXLine.Draw(rect.TopRightCorner, rect.BottomLeftCorner, Color.White, Mathx.Sqrt(Sim.Camera.UniformScale));
	}
}
