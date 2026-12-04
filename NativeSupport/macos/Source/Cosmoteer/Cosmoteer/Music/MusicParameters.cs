using System;
using System.Reflection;
using Cosmoteer.Game;
using Cosmoteer.Modes.Career;
using Cosmoteer.Scripting;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.Application;
using Halfling.Gui.Quick;

namespace Cosmoteer.Music;

/// <summary>
/// Contains parameters that dynamically control the state of the music.
/// </summary>
public class MusicParameters
{
	/// <summary>
	/// Gets the zoom value used to control the music.
	/// </summary>
	[ScriptVariable("zoom")]
	public float Zoom { get; set; } = 1f;

	/// <summary>
	/// Gets whether ship interiors are being shown.
	/// </summary>
	[ScriptVariable("interior")]
	public bool Interior { get; set; }

	/// <summary>
	/// Gets whether the game is paused.
	/// </summary>
	[ScriptVariable("paused")]
	public bool Paused { get; set; }

	/// <summary>
	/// Gets whether the player is currently engaged in battle.
	/// </summary>
	[ScriptVariable("battle")]
	public bool Battle { get; set; }

	/// <summary>
	/// Gets whether the player is currently wanted.
	/// </summary>
	[ScriptVariable("wanted")]
	public bool Wanted { get; set; }

	/// <summary>
	/// Gets whether the player is currently in a menu.
	/// </summary>
	[ScriptVariable("menu")]
	public bool Menu { get; set; }

	/// <summary>
	/// Gets the currently active SimRoot, or null if there are none active.
	/// </summary>
	/// <remarks>This is type object instead of SimRoot so that SimRoot doesn't have to be made public.</remarks>
	public object? CurSimRoot { get; set; }

	/// <summary>
	/// Gets whether this is the first time the game has been run.
	/// </summary>
	[ScriptVariable("first_boot")]
	public bool FirstBoot => Settings.IsFirstBoot;

	/// <summary>
	/// Updates these MusicParameters according to the current state of the app.
	/// </summary>
	public void Update(IAppState state)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		if (state is GameRoot game)
		{
			if (game.Sim.Ships.LocalPlayerSightCirclesIntersectWith(game.Sim.Viewport.GetWorldViewRect(), deterministic: false))
			{
				Zoom = Mathx.Lerp(game.Sim.Camera.WorldUniformScale, game.Sim.Rules.Camera.MaxScale, game.MapDisplayFactor);
			}
			else
			{
				Zoom = game.Sim.Rules.Camera.MaxScale;
			}
			Interior = IsShowingInteriors(game);
			Paused = game.Sim.IsPaused.Displayed;
			Battle = IsInBattle(game);
			Wanted = IsWanted(game);
			Menu = false;
			CurSimRoot = game.Sim.MusicParamsKey;
		}
		else
		{
			Zoom = GameApp.Rules.Music.MenuZoom;
			Interior = false;
			Paused = false;
			Battle = false;
			Wanted = false;
			Menu = true;
			CurSimRoot = null;
		}
	}

	/// <summary>
	/// Displays information about the current parameters in the music debugger.
	/// </summary>
	public void DoDebuggerGui(QuickGui gui)
	{
		PropertyInfo[] properties = typeof(MusicParameters).GetProperties();
		foreach (PropertyInfo pi in properties)
		{
			ScriptVariableAttribute attr = pi.GetCustomAttribute<ScriptVariableAttribute>();
			if (attr != null)
			{
				gui.Label($"{attr.Name}: <good>{pi.GetValue(this)}</good>", QuickWidgetModifiers.TextAlignLeft, QuickWidgetModifiers.XmlFormatting);
			}
		}
	}

	/// <summary>
	/// Returns whether the player is currently viewing the interiors of any on-screen ships.
	/// </summary>
	private static bool IsShowingInteriors(GameRoot game)
	{
		return game.Sim.Ships.HasOnScreen((Ship s) => s.Renderer.RoofOpacity < 1f);
	}

	/// <summary>
	/// Returns whether the player is currently in a battle and thus battle music should be played.
	/// </summary>
	private static bool IsInBattle(GameRoot game)
	{
		foreach (Ship ship in game.Sim.Ships)
		{
			if (!ship.IsSignificant)
			{
				continue;
			}
			if (ship.IsLocalPlayerShip)
			{
				if (ship.Commands.CurDisplayedCommand is AttackCommand)
				{
					return true;
				}
				if (ship.Weapons.HasExplicitTargetsDisplayed)
				{
					return true;
				}
			}
			else if (ship.IsEnemiesWithLocalPlayer && ship.IsWithinSightOfLocalPlayer)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the player is currently wanted.
	/// </summary>
	private static bool IsWanted(GameRoot game)
	{
		if (!(game.Sim.Mode is CareerSimModeManager mode))
		{
			return false;
		}
		return mode.Wanted.IsLocalPlayerWanted;
	}

	/// <summary>
	/// Calculates and returns the volume factor based on the current zoom and the specified volume points.
	/// </summary>
	[ScriptVariable("CalculateZoomVolume")]
	private float CalculateZoomVolume(float zoom1, float volume1, float zoom2, float volume2)
	{
		float zoom3 = Mathx.Log2(Zoom);
		float minZoom = Mathx.Log2(zoom1);
		float maxZoom = Mathx.Log2(zoom2);
		float t = Mathx.InverseLerp(minZoom, maxZoom, zoom3);
		return Mathx.Lerp(volume1, volume2, t);
	}
}
