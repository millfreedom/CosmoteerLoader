using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Simulation;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;

namespace Cosmoteer.Modes.Pvp.Domination;

/// <summary>
/// A U.I. icon that displays the status of a capture point.
/// </summary>
internal class CapturePointIcon : Image
{
	private int _curTeam;

	/// <summary>
	/// Gets the rules for domination mode.
	/// </summary>
	public DominationModeRules Rules => GameApp.Rules.DominationMode;

	/// <summary>
	/// Gets the GameRoot that contains this CapturePointIcon.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the SimRoot that contains this CapturePointIcon.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the game mode manager.
	/// </summary>
	public DominationGameModeManager GameMode => (DominationGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the sim mode manager.
	/// </summary>
	public DominationSimModeManager SimMode => (DominationSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the actual CapturePoint that is represented by this icon.
	/// </summary>
	public CapturePoint CapturePoint { get; }

	/// <summary>
	/// Creates a CapturePointIcon for the specified CapturePoint.
	/// </summary>
	public CapturePointIcon(GameRoot game, CapturePoint cp)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (cp == null)
		{
			throw new ArgumentNullException("cp");
		}
		Game = game;
		CapturePoint = cp;
		PercentileHeight = 100f;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		Sprite.ScaleMode = SpriteScaleMode.None;
		_curTeam = cp.Team;
		RefreshIcon();
		this.BeforeDrawWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Called to update the UI state of this icon.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		if (CapturePoint.Team != _curTeam)
		{
			_curTeam = CapturePoint.Team;
			RefreshIcon();
		}
	}

	/// <summary>
	/// Refreshes the displayed icon.
	/// </summary>
	private void RefreshIcon()
	{
		if (_curTeam >= 0)
		{
			Sprite.CopySpriteFrom(CapturePoint.Rules.OwnedIcon);
		}
		else
		{
			Sprite.CopySpriteFrom(CapturePoint.Rules.NeutralIcon);
		}
		WidgetSingleSprite sprite = Sprite;
		sprite.VertexColor *= GameMode.GetTeamUIColor(_curTeam);
	}
}
