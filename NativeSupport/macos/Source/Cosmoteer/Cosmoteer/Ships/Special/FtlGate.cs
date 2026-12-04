using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// A special ship component that gets attached to ships that function as FTL gates.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FtlGate")]
internal class FtlGate : Landmark, ISpecialCommandContext
{
	/// <summary>
	/// Contains member of MapNodeManager that should only be called by FtlGate.
	/// </summary>
	public interface IMapNodeManagerMembers
	{
		/// <summary>
		/// Called by an FtlGate when it is added to the current game simulation.
		/// </summary>
		void OnFtlGateAdded(FtlGate gate);

		/// <summary>
		/// Called by an FtlGate when it is removed from the current game simulation.
		/// </summary>
		void OnFtlGateRemoved(FtlGate gate);
	}

	private static readonly ConditionalWeakTable<SimRoot, List<MetaFtlGate>> s_simFtlGates = new ConditionalWeakTable<SimRoot, List<MetaFtlGate>>();

	/// <summary>
	/// Gets the ID of the destination map node.
	/// </summary>
	[Serialize]
	public ObjectID DestinationID { get; private set; }

	/// <summary>
	/// Gets the source location on the gate ship of any jump media effects.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2? JumpEffectsSource { get; private set; }

	/// <summary>
	/// Gets the destination map node, or null if it doesn't exist.
	/// </summary>
	public MapNode? DestinationNode => Game?.Map.Nodes[DestinationID];

	/// <summary>
	/// Gets whether this gate is the one that the player should go to in order to jump to the desired destination.
	/// </summary>
	public bool IsDestinationGate
	{
		get
		{
			if (Game?.DestinationMapNode.Confirmed != null)
			{
				return Game.Map.Nodes.GetFirstNodeInPathTo(Game.DestinationMapNode.Confirmed, requireJumpable: true) == DestinationNode;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the rotation of the indicator's icon.
	/// </summary>
	public override Direction IconRotation => Ship.WorldRotation - (Angle)Sim.Camera.WorldRotation;

	/// <summary>
	/// Gets whether this Landmark is a point to which the player can FTL jump.
	/// </summary>
	public override bool IsFtlPoint => true;

	/// <summary>
	/// Gets whether the indicator should be shown when off-screen, or null to use the default behavior.
	/// </summary>
	public override bool? AllowOffScreen
	{
		get
		{
			if (!IsDestinationGate)
			{
				return base.AllowOffScreen;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets the color to use for the indicator, or null to use the default color.
	/// </summary>
	public override Color? IndicatorColor => GameApp.Rules.Game.GameGui.ObjectIndicators.FtlGateColor;

	/// <summary>
	/// Gets the name to use for the indicator, or null to use the default name.
	/// </summary>
	public override string? PlainIndicatorName
	{
		get
		{
			if (DestinationNode == null)
			{
				return null;
			}
			return Strings.FormatText("Hud/FtlGateFmt", DestinationNode.Name);
		}
	}

	/// <summary>
	/// Gets whether the DrawSpecialIndicator() method should be called.
	/// </summary>
	public override bool HasSpecialIndicator => true;

	/// <summary>
	/// Creates a new FtlGate that allows jumps to the specified map node.
	/// </summary>
	public FtlGate(MapNode destinationNode, Vector2? jumpEffectsSource, ID<DoodadRules> doodadID)
		: base(doodadID)
	{
		if (destinationNode == null)
		{
			throw new ArgumentNullException("destinationNode");
		}
		DestinationID = destinationNode.UniqueID;
		JumpEffectsSource = jumpEffectsSource;
	}

	/// <summary>
	/// Reads a new FtlGate from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected FtlGate(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Creates the special context command for the specified ship.
	/// </summary>
	public virtual Command? CreateCommand(Ship commandedShip, bool isTentative)
	{
		if (!commandedShip.Ftl.HasFtlDrives)
		{
			return null;
		}
		CollisionAvoidanceFlags collisionAvoidance = Command.GetDesiredCollisionAvoidanceFlags();
		return new FtlGateJumpCommand(commandedShip, commandedShip.Commands.AllocLocalCommandID(), Ship, collisionAvoidance, isTentative);
	}

	/// <summary>
	/// Draws the special context circle around the targeted ship.
	/// </summary>
	/// <returns>If true, the default command context will not be rendered.</returns>
	public virtual bool DrawContextCircle(Ship targetShip)
	{
		if (!Sim.PlayerInput.SelectedCommandExecutableShips.Any((Ship s) => s.Ftl.HasFtlDrives))
		{
			return false;
		}
		GameRoot? game = Game;
		if (game != null && game.Gui.HasIndicatorFor(Ship.IndicatorSource, false))
		{
			return false;
		}
		float radius = targetShip.GetWorldBoundingRadius(1.5f);
		Sim.Rules.SimGui.TentativeFtlCommandCircle.Draw(targetShip.WorldCenter, radius, Sim.Camera.UniformScale);
		return true;
	}

	/// <summary>
	/// Returns whether the tentative selection circle for the specified ship should NOT be rendered.
	/// </summary>
	public virtual bool SuppressTentativeSelectionCircle(Ship targetShip)
	{
		return Sim.PlayerInput.SelectedCommandExecutableShips.Any((Ship s) => s.Ftl.HasFtlDrives);
	}

	/// <summary>
	/// Outputs the normal, highlighted, and pressed icon sprites for the indicator,
	/// or returns false to use the default icons.
	/// </summary>
	public override bool TryGetIcons([MaybeNullWhen(false)] out ISprite normal, [MaybeNullWhen(false)] out ISprite highlighted, [MaybeNullWhen(false)] out ISprite pressed)
	{
		if (IsDiscovered)
		{
			ObjectIndicatorRules rules = GameApp.Rules.Game.GameGui.ObjectIndicators;
			normal = rules.FtlGateNormalSprite;
			highlighted = rules.FtlGateHighlightedSprite;
			pressed = rules.FtlGatePressedSprite;
			return true;
		}
		normal = null;
		highlighted = null;
		pressed = null;
		return false;
	}

	/// <summary>
	/// Renders any special graphics needed for the indicator.
	/// </summary>
	public override void DrawSpecialIndicator(IntRect pixelRect, Rect uiScreenRect, Color colorScale, float fadeAlpha)
	{
		if (IsDestinationGate)
		{
			ObjectIndicatorRules rules = GameApp.Rules.Game.GameGui.ObjectIndicators;
			float t = Mathx.Wave(App.Clock.Time, rules.DestinationGateNineSlicePulseInterval);
			float s = Mathx.Lerp(rules.DestinationGateNineSlicePulseScaleBegin, rules.DestinationGateNineSlicePulseScaleEnd, t);
			Rect r = Rect.CenteredOn(uiScreenRect.Center, uiScreenRect.Size * s);
			rules.DestinationGateNineSlice.Draw(r, Direction.Zero, colorScale, uiScreenRect.Width);
		}
	}

	/// <summary>
	/// Returns all of the FtlGate objects in the specified SimRoot.
	/// </summary>
	public static IEnumerable<MetaFtlGate> GetGates(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (s_simFtlGates.TryGetValue(sim, out List<MetaFtlGate> list))
		{
			return list;
		}
		return Enumerable.Empty<MetaFtlGate>();
	}

	/// <summary>
	/// Returns the number of FtlGate objects in the specified SimRoot.
	/// </summary>
	public static int GetGateCount(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (s_simFtlGates.TryGetValue(sim, out List<MetaFtlGate> list))
		{
			return list.Count;
		}
		return 0;
	}

	/// <summary>
	/// Returns the FtlGate object within the specified SimRoot that allows travel to the specified destination node, or null if there is no such gate.
	/// </summary>
	public static MetaFtlGate? GetGateForDestination(SimRoot sim, MapNode dest)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		if (s_simFtlGates.TryGetValue(sim, out List<MetaFtlGate> list))
		{
			foreach (MetaFtlGate gate in list)
			{
				if (gate.DestinationID == dest.UniqueID)
				{
					return gate;
				}
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the FtlGate component attached to the specified ship, or null if there is none.
	/// </summary>
	public static FtlGate? GetGate(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		return Landmark.GetLandmark(ship) as FtlGate;
	}

	/// <summary>
	/// Registers the specified StasisFtlGate so that it can be retrieved with the Get*() static methods.
	/// </summary>
	public static void RegisterStasisGate(SimRoot sim, StasisFtlGate stasisGate)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (stasisGate == null)
		{
			throw new ArgumentNullException("stasisGate");
		}
		if (!s_simFtlGates.TryGetValue(sim, out List<MetaFtlGate> list))
		{
			s_simFtlGates.Add(sim, list = new List<MetaFtlGate>());
		}
		list.Add(stasisGate);
	}

	/// <summary>
	/// Unregisters the specified StasisFtlGate so that it will no longer be retrievable with the Get*() static methods.
	/// </summary>
	public static void UnregisterStasisGate(SimRoot sim, StasisFtlGate stasisGate)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (stasisGate == null)
		{
			throw new ArgumentNullException("stasisGate");
		}
		if (!s_simFtlGates.TryGetValue(sim, out List<MetaFtlGate> list) || !list.Remove(stasisGate))
		{
			throw new InvalidOperationException("StasisFtlGate wasn't registered to a SimRoot.");
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated2()
	{
		Ship.SpecialCommandContext = this;
		Sim.Rendering.OverlayHook.AfterDraw += OnDrawDestinationIndicator;
		if (!s_simFtlGates.TryGetValue(Sim, out List<MetaFtlGate> list))
		{
			s_simFtlGates.Add(Sim, list = new List<MetaFtlGate>());
		}
		list.Add(this);
		if (Sim == Game?.Sim)
		{
			((IMapNodeManagerMembers)(Game?.Map.Nodes))?.OnFtlGateAdded(this);
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentDeactivated2()
	{
		Ship.SpecialCommandContext = null;
		Sim.Rendering.OverlayHook.AfterDraw -= OnDrawDestinationIndicator;
		if (!s_simFtlGates.TryGetValue(Sim, out List<MetaFtlGate> list))
		{
			throw new InvalidOperationException("FtlGate wasn't registered to a SimRoot.");
		}
		if (!list.Remove(this))
		{
			throw new InvalidOperationException("FtlGate wasn't registered to a SimRoot.");
		}
		if (Sim == Game?.Sim)
		{
			((IMapNodeManagerMembers)(Game?.Map.Nodes))?.OnFtlGateRemoved(this);
		}
	}

	/// <summary>
	/// Called when the destination indicator should be rendered.
	/// </summary>
	private void OnDrawDestinationIndicator(object? sender, DrawEventArgs e)
	{
		if ((Game == null || !Game.Gui.HasIndicatorFor(Ship.IndicatorSource)) && IsDestinationGate && Ship.IsEntirelyOnScreen)
		{
			ObjectIndicatorRules rules = GameApp.Rules.Game.GameGui.ObjectIndicators;
			float t = Mathx.Wave(App.Clock.Time, rules.DestinationGateNineSlicePulseInterval);
			float s1 = Mathx.Lerp(rules.DestinationGateNineSlicePulseScaleBegin, rules.DestinationGateNineSlicePulseScaleEnd, t);
			float s2 = Sim.Camera.WorldUniformScale;
			Rect r = Rect.CenteredOn(Ship.WorldCenter, Ship.WorldBoundingCircle.BoundingRect.Size * s1);
			rules.DestinationGateNineSlice.Draw(r, Sim.Camera.Rotation, Color.White, s2);
		}
	}
}
