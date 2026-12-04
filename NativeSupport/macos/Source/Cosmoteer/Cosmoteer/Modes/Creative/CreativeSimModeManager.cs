using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Modes.Creative.Gui;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Network;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Creative;

/// <summary>
/// Implements creative-mode-specific functionality on top of the base simulation.
/// </summary>
[SerialDerivedType(TypeName = "CreativeMode")]
internal class CreativeSimModeManager : SimModeManager
{
	/// <summary>
	/// Gets the CreativeModeRules object.
	/// </summary>
	public CreativeModeRules Rules => GameApp.Rules.CreativeMode;

	/// <summary>
	/// Gets the CreativeGameModeManager for the current game.
	/// </summary>
	public CreativeGameModeManager GameMode => (CreativeGameModeManager)Game.Mode;

	/// <summary>
	/// Returns whether the final part of a ship may be deleted.
	/// </summary>
	public override bool AllowLastPartDeletion => true;

	/// <summary>
	/// Gets or sets the savable configuration for the auto-builder.
	/// </summary>
	[Serialize(Optional = true)]
	public AutoBuilder.ConfigState? AutoBuilderConfig { get; set; }

	/// <summary>
	/// Gets whether the player is in a free build mode.
	/// </summary>
	public override bool AllowFreeBuild => true;

	/// <summary>
	/// Creates a new CreativeSimModeManager for the specified SimRoot.
	/// </summary>
	public CreativeSimModeManager(SimRoot sim)
		: base(sim)
	{
	}

	/// <summary>
	/// Creates a new CreativeSimModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected CreativeSimModeManager(GenericSerialReader reader)
		: base(SerialState.CurrentOperation.GetCustomObject<SimRoot>())
	{
		using SerialState state = SerialState.BeginOperation();
		state.SetCustomObject((SimModeManager?)this);
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Initializes the current SimRoot.
	/// </summary>
	public override void InitSimRoot()
	{
		if ((GameMode.SimGenerationFlags & SimGenerationFlags.Planets) != 0)
		{
			Rules.PlanetsGenerator.Generate(Sim, Sim.Rand, loadInstantly: true);
			Sim.Camera.ViewController.FRZoomScale = Sim.Camera.ViewController.FRMaxZoomScale;
			Sim.Camera.ViewController.FRTargetZoomScale = Sim.Camera.ViewController.FRZoomScale;
		}
		if ((GameMode.SimGenerationFlags & SimGenerationFlags.Nebulas) != 0)
		{
			Rules.NebulasGenerator.Generate(Sim, Sim.Rand, loadInstantly: true);
		}
		if ((GameMode.SimGenerationFlags & SimGenerationFlags.FtlGates) != 0)
		{
			Rules.FtlGatesGenerator.Generate(Sim, Sim.Rand, loadInstantly: true);
		}
	}

	/// <summary>
	/// Returns whether the specified ship should be included in the game simulation's integrity hash.
	/// </summary>
	public override bool IncludeInIntegrityHash(Ship ship)
	{
		return true;
	}

	/// <summary>
	/// Returns the chance (between 0 and 1) that a resource nugget should be dropped.
	/// </summary>
	public override float GetNuggetDropChance(ResourceRules rr, NuggetDropSource dropSource, float salvageFraction, bool isPlayer, Ship? sourceShip)
	{
		if (GameMode.DestructionDropsResources)
		{
			return base.GetNuggetDropChance(rr, dropSource, salvageFraction, isPlayer: true, sourceShip);
		}
		float fullSalvageChance = base.GetNuggetDropChance(rr, dropSource, 1f, isPlayer: true, sourceShip);
		return fullSalvageChance * salvageFraction;
	}

	/// <summary>
	/// Returns whether 'sourcePlayer' can damage the ships of 'targetPlayer'.
	/// </summary>
	/// <param name="healthType">The type of health being damaged, or null if unknown to use the most permissive type of health.</param>
	/// <param name="isExplicitlyTargeted">True if the player has explicitly targeted the target.</param>
	/// <param name="isSameShip">True if the ship is potentially damaging itself.</param>
	public override bool CanDamage(int sourcePlayer, int targetPlayer, HealthType? healthType, bool isExplicitlyTargeted, bool isSameShip)
	{
		if (!GameMode.FriendlyFire || healthType == HealthType.Structural)
		{
			return base.CanDamage(sourcePlayer, targetPlayer, healthType, isExplicitlyTargeted, isSameShip);
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified team has unlimited sight.
	/// </summary>
	public override bool TeamHasUnlimitedSightRange(int team)
	{
		return !GameMode.FogOfWar;
	}

	/// <summary>
	/// Returns whether the player should be able to self-destruct ships and parts even if they don't have command.
	/// </summary>
	public override bool AllowUnlimitedSelfDestruct()
	{
		return true;
	}

	/// <summary>
	/// Returns how construction and repairs for the specified ship should be performed and paid for.
	/// </summary>
	public override ConstructionMode GetConstructionMode(Ship ship)
	{
		return ship.Rules.OverrideConstructionMode ?? GameMode.ConstructionMode;
	}

	/// <summary>
	/// Returns whether it should be possible to add crew to the specified ship from within the crew UI.
	/// </summary>
	public override bool AllowAddCrew(Ship ship, bool automatic)
	{
		ConstructionMode constructionMode = GameMode.ConstructionMode;
		if ((uint)constructionMode > 1u)
		{
			return !automatic;
		}
		return true;
	}

	/// <summary>
	/// Returns whether it should be possible to remove crew from the specified ship from within the crew UI.
	/// </summary>
	public override bool AllowRemoveCrew(Ship ship, bool automatic, out bool givesRefund)
	{
		givesRefund = true;
		ConstructionMode constructionMode = GameMode.ConstructionMode;
		if ((uint)constructionMode > 1u)
		{
			return !automatic;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified crew is allowed to delete the resource it is carrying.
	/// </summary>
	public override bool AllowDeleteCarriedResource(CrewSoul crew)
	{
		return true;
	}

	/// <summary>
	/// Called deterministically when the specified player has left the game.
	/// </summary>
	public override void OnPlayerLeft(int playerIndex, MessengerID playerID)
	{
		base.OnPlayerLeft(playerIndex, playerID);
		CullLocks.Remove(playerID);
	}

	/// <summary>
	/// Called by the SimRoot to handle any mode-specific rendering after the simulation renders.
	/// </summary>
	public override void Draw()
	{
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
		{
			App.Graphics.SetToMaterial(Rules.Gui.OtherPlayerCursorSprite);
			foreach (var (playerID, cl) in GameMode.OtherPlayerWorldMouseLocs)
			{
				if (!cl.IsMap)
				{
					cl.Current = Vector2.Lerp(in cl.Current, in cl.Target, App.Clock.DeltaTime / Game.NetManager.InputTickInterval);
					Color color = GameMode.GetPlayerColor(playerID);
					color.A = 1f;
					Rect r = new Rect(Sim.Viewport.TransformScreenPointFromWorld(cl.Current) + Rules.Gui.OtherPlayerCursorOffset * GuiRoot.GlobalUIScale, Rules.Gui.OtherPlayerCursorSprite.Size * GuiRoot.GlobalUIScale);
					App.Graphics.Draw<Quad>(new Quad(r, color));
				}
			}
		}
	}

	/// <summary>
	/// Returns whether the specified ship should be saved to "lost ships".
	/// </summary>
	public override bool ShouldSaveLostShip(Ship ship)
	{
		return true;
	}

	/// <summary>
	/// Returns whether the specific ship should rotate when performing an FTL jump.
	/// </summary>
	public override bool ShouldFtlJumpRotate(Ship ship)
	{
		return !ship.Weapons.HasNearbyEnemy;
	}
}
