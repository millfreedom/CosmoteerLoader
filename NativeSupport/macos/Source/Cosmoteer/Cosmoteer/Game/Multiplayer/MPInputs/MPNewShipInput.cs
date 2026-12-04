using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Cosmoteer.Ships.Roles;
using Halfling.Geometry;
using Halfling.Network;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Creates a new, empty ship in a creative mode game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "NewShip")]
internal class MPNewShipInput : MPInput
{
	/// <summary>
	/// Gets the ID of the rules to use for the ship.
	/// </summary>
	[Serialize]
	public ID<ShipRules> RulesID { get; private set; }

	/// <summary>
	/// Gets the name of the new ship.
	/// </summary>
	[Serialize]
	public string ShipName { get; private set; }

	/// <summary>
	/// Gets the player index of the ship to create.
	/// </summary>
	[Serialize]
	public int PlayerIndex { get; private set; }

	/// <summary>
	/// Gets the location at which the ship should be created.
	/// </summary>
	[Serialize]
	public Vector2 Location { get; private set; }

	/// <summary>
	/// Gets the initial crew roles to add to the ship.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<Role> InitialRoles { get; } = new List<Role>();

	/// <summary>
	/// Gets the initial paint scheme to use for the ship's paint, if any.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public PaintScheme? InitialPaintScheme { get; private set; }

	/// <summary>
	/// Needed to initialize properties during deserialization.
	/// </summary>
	private MPNewShipInput()
	{
	}

	/// <summary>
	/// Creates a new MPNewShipInput.
	/// </summary>
	public MPNewShipInput(ID<ShipRules> rulesID, string shipName, int playerIndex, Vector2 location, IEnumerable<Role>? initialRoles, PaintScheme? initPaintScheme)
	{
		RulesID = rulesID;
		ShipName = shipName;
		PlayerIndex = playerIndex;
		Location = location;
		InitialPaintScheme = initPaintScheme;
		if (initialRoles != null)
		{
			InitialRoles.AddRange(initialRoles);
		}
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (!game.Sim.Mode.AllowStartNewShip(playerIndex, Location, out string _))
		{
			return;
		}
		ShipRules shipRules = GameApp.Rules.GetShipRules(RulesID);
		Ship ship = new Ship(shipRules, ShipName, PlayerIndex);
		ship.Location = Location;
		if (InitialRoles.Count > 0)
		{
			ship.Roles.ClearRoles();
			foreach (Role role in InitialRoles)
			{
				ship.Roles.AddRole(role.Clone(int.MinValue + ship.Roles.Count));
			}
		}
		if (InitialPaintScheme != null)
		{
			ship.Metadata.SetPaintScheme(InitialPaintScheme);
		}
		game.Sim.Ships.Add(ship, giveDefaultCommand: true);
		game.Sim.Mode.CullLocks[playerID] = ship;
		if (playerID == game.NetManager.LocalPlayerID)
		{
			game.Mode.LocalCullLock = ship;
			OpenBuildToolbox(game, ship);
		}
	}

	/// <summary>
	/// Opens the build toolbox for the specified ship.
	/// </summary>
	private static async void OpenBuildToolbox(GameRoot game, Ship ship)
	{
		await game.UntilInput();
		game.Sim.PlayerInput.SelectSingleShip(ship);
		game.Gui.ShipGui.BuildToolbox.SelfActive = true;
	}
}
