using System;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Localization;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// A special StasisSpawner component that allows the spawner to function as an FTL gate.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class StasisFtlGate : StasisLandmark
{
	/// <summary>
	/// Gets the ID of the destination map node.
	/// </summary>
	[Serialize]
	public ObjectID DestinationID { get; private set; }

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
	/// Gets the rotation of the icon.
	/// </summary>
	public override Direction IconRotation => Sim.MapNode.Location.DirectionTo(DestinationNode.Location) + Angle.Ninety - (Angle)Sim.Camera.WorldRotation;

	/// <summary>
	/// Gets whether the indicator should have the default icon.
	/// </summary>
	public override bool HasDefaultIcon => true;

	/// <summary>
	/// Gets whether the indicator's icon should be rendered using the DrawCustomIcon() method.
	/// </summary>
	public override bool HasCustomIcon => IsDestinationGate;

	/// <summary>
	/// Creates a new StasisLandmark component.
	/// </summary>
	public StasisFtlGate(StasisSpawner ss, bool isFtlPoint, MapNode destNode)
		: base(ss, Strings.KeyStringFmt("Hud/FtlGateFmt", destNode.Name), null, isFtlPoint)
	{
		if (destNode == null)
		{
			throw new ArgumentNullException("destNode");
		}
		DestinationID = destNode.UniqueID;
	}

	/// <summary>
	/// Outputs the normal, highlighted, and pressed icon sprites for the indicator.
	/// </summary>
	public override void GetIcons(out ISprite normal, out ISprite highlighted, out ISprite pressed)
	{
		ObjectIndicatorRules rules = GameApp.Rules.Game.GameGui.ObjectIndicators;
		normal = rules.FtlGateNormalSprite;
		highlighted = rules.FtlGateHighlightedSprite;
		pressed = rules.FtlGatePressedSprite;
	}

	/// <summary>
	/// Can be overridden to render a custom icon. The HasCustomIcon property should also be overridden.
	/// </summary>
	public override void DrawCustomIcon(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale, InputState inputState, bool isOffscreen)
	{
		ObjectIndicatorRules rules = GameApp.Rules.Game.GameGui.ObjectIndicators;
		float t = Mathx.Wave(App.Clock.Time, rules.DestinationGateNineSlicePulseInterval);
		float s = Mathx.Lerp(rules.DestinationGateNineSlicePulseScaleBegin, rules.DestinationGateNineSlicePulseScaleEnd, t);
		Rect r = Rect.CenteredOn(uiScreenRect.Center, uiScreenRect.Size * s);
		rules.DestinationGateNineSlice.Draw(r, Direction.Zero, colorScale, uiScreenRect.Width);
	}

	/// <summary>
	/// Returns the StasisFtlGate component attached to the specified spawner, or null if there is none.
	/// </summary>
	public static StasisFtlGate? GetGate(StasisSpawner spawner)
	{
		if (spawner == null)
		{
			throw new ArgumentNullException("spawner");
		}
		return StasisLandmark.GetLandmark(spawner) as StasisFtlGate;
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated3()
	{
		FtlGate.RegisterStasisGate(Sim, this);
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated3()
	{
		FtlGate.UnregisterStasisGate(Sim, this);
	}
}
