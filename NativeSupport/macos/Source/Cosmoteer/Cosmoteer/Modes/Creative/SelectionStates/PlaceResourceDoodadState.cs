using System;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// Allows the player to place a resource doodad.
/// </summary>
internal class PlaceResourceDoodadState : BaseSelectionState
{
	/// <summary>
	/// Places a resource nugget into a creative mode game.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "PlaceResourceNugget")]
	public class MPPlaceResourceNuggetInput : MPInput
	{
		/// <summary>
		/// The type of resource nugget being spawned.
		/// </summary>
		[Serialize]
		public ID<ResourceRules> ResourceType { get; private set; }

		/// <summary>
		/// The number of resources to spawn in the nugget.
		/// </summary>
		[Serialize]
		public int Quantity { get; private set; }

		/// <summary>
		/// The location of the crew either on the ship or in space.
		/// </summary>
		[Serialize]
		public Vector2 Location { get; private set; }

		/// <summary>
		/// Creates a new MPPlaceResourceDoodadInput that places a resource doodad at the specified location.
		/// </summary>
		public MPPlaceResourceNuggetInput(ID<ResourceRules> resourceType, Vector2 loc, int quantity)
		{
			ResourceType = resourceType;
			Location = loc;
			Quantity = quantity;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			Direction rot = game.Sim.Rand.Direction();
			Nugget nugget = new Nugget(ResourceType, Quantity, Location, rot);
			game.Sim.Nuggets.AddNugget(nugget);
		}
	}

	/// <summary>
	/// Adds a quantity of resources to a resource source.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "AddResourcesToSink")]
	public class MPAddResourcesToSinkInput : MPInput
	{
		/// <summary>
		/// Gets the type of resources being added.
		/// </summary>
		[Serialize]
		public ID<ResourceRules> ResourceType { get; private set; }

		/// <summary>
		/// Gets the amount of resources being added.
		/// </summary>
		[Serialize]
		public int Quantity { get; private set; }

		/// <summary>
		/// Gets the sink to which the resources will be added.
		/// </summary>
		[Serialize]
		public IResourceSink? Sink { get; private set; }

		/// <summary>
		/// Creates a new MPAddResourcesToSinkInput.
		/// </summary>
		public MPAddResourcesToSinkInput(ID<ResourceRules> resourceType, int quantity, IResourceSink sink)
		{
			if (sink == null)
			{
				throw new ArgumentNullException("sink");
			}
			ResourceType = resourceType;
			Quantity = quantity;
			Sink = sink;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			Sink?.ReceiveResources(ResourceType, Quantity, isCrewDelivery: false, sticky: true);
		}
	}

	/// <summary>
	/// Adds a quantity of resources to an existing resource Nugget.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "AddRToNugget")]
	public class MPAddToNuggetInput : MPInput
	{
		/// <summary>
		/// Gets the nugget to which resources are being added.
		/// </summary>
		[Serialize]
		public Nugget? Nugget { get; private set; }

		/// <summary>
		/// Gets the amount of resources being added to the nugget.
		/// </summary>
		[Serialize]
		public int Quantity { get; private set; }

		/// <summary>
		/// Creates a new MPAddToNuggetInput.
		/// </summary>
		public MPAddToNuggetInput(Nugget nugget, int quantity)
		{
			if (nugget == null)
			{
				throw new ArgumentNullException("nugget");
			}
			Nugget = nugget;
			Quantity = quantity;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Nugget != null)
			{
				Nugget.Quantity = Mathx.Min(Nugget.Quantity + Quantity, Nugget.ResourceTypeRules.MaxPerNugget);
			}
		}
	}

	/// <summary>
	/// Gets the rules for the resource doodad being placed.
	/// </summary>
	public ResourceDoodadRules Rules { get; }

	/// <summary>
	/// Creates a new PlaceResourceDoodadState.
	/// </summary>
	public PlaceResourceDoodadState(GameRoot game, ResourceDoodadRules rules)
		: base(game)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		AtlasSprite sprite = Rules.ResourceTypeRules.GetAtlasSprite(1);
		CrewQuadCombined quad = new CrewQuadCombined(Sim.WorldMouseLoc, Angle.Ninety, Vector2.Zero, 0f, 0f, Sim.Rendering.GetLightNormal(Sim.WorldMouseLoc, useStandardLightHeight: true), sprite, -sprite.Offset);
		App.Graphics.SetToMaterial(GameApp.Rules.Crew.SpaceCrewAtlasMaterial);
		GraphicsManager graphics = App.Graphics;
		graphics.Color *= new Color(1f, 1f, 1f, 0.5f);
		App.Graphics.Draw(in quad);
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if (Inputs.Game.UseTool.WasPressed && !_TryAddToStorage() && !_TryAddToNugget())
		{
			int quantity = _GetQuantity(Rules.ResourceTypeRules.MaxPerNugget);
			Game.NetManager.EnqueueInput(new MPPlaceResourceNuggetInput(Rules.ResourceType, Sim.WorldMouseLoc, quantity));
			App.Audio.Play(Game.Rules.GameGui.Resources.PutDownResourcesSound, AudioGroups.Interface);
		}
		static int _GetQuantity(int max)
		{
			if ((bool)Inputs.Resources.Move1)
			{
				return Mathx.Min(1, max);
			}
			if ((bool)Inputs.Resources.Move5)
			{
				return Mathx.Min(5, max);
			}
			return max;
		}
		bool _TryAddToNugget()
		{
			Nugget n = Sim.PlayerInput.GetNuggetUnderCursor();
			if (n == null)
			{
				return false;
			}
			if (n.ResourceType != Rules.ResourceType || n.Quantity >= n.ResourceTypeRules.MaxPerNugget)
			{
				return true;
			}
			int quantity2 = _GetQuantity(n.ResourceTypeRules.MaxPerNugget - n.Quantity);
			Game.NetManager.EnqueueInput(new MPAddToNuggetInput(n, quantity2));
			return true;
		}
		bool _TryAddToStorage()
		{
			Ship ship = Sim.Ships.FindUnderPoint(Sim.WorldMouseLoc);
			if (ship == null)
			{
				return false;
			}
			Part part = ship.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
			if (part == null)
			{
				return false;
			}
			Vector2 shipPoint = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
			foreach (BaseResourceStorage storage in BaseResourceStorage.GetAllOfTypeOnPart(Rules.ResourceType, part))
			{
				if (!(storage is ResourceStorage))
				{
					if (storage is TypedResourceGrid trg)
					{
						for (int y = 0; y < trg.GridHeight; y++)
						{
							for (int x = 0; x < trg.GridWidth; x++)
							{
								TypedResourceGrid.ResourceTile tile = trg[x, y];
								if (tile.Rect.Contains(in shipPoint) && tile.Resources < tile.MaxResources)
								{
									int quantity2 = _GetQuantity(tile.MaxResources - tile.Resources);
									Game.NetManager.EnqueueInput(new MPAddResourcesToSinkInput(Rules.ResourceType, quantity2, tile));
									return true;
								}
							}
						}
					}
				}
				else if (storage.RemainingCapacity > 0)
				{
					int quantity3 = _GetQuantity(storage.RemainingCapacity);
					Game.NetManager.EnqueueInput(new MPAddResourcesToSinkInput(Rules.ResourceType, quantity3, storage));
					return true;
				}
			}
			foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnPart(part))
			{
				for (int i = 0; i < frg.GridHeight; i++)
				{
					for (int j = 0; j < frg.GridWidth; j++)
					{
						FlexResourceGrid.ResourceTile tile2 = frg[j, i];
						if (tile2.Rect.Contains(in shipPoint))
						{
							if (tile2.ResourceType.HasValue)
							{
								ID<ResourceRules>? resourceType = tile2.ResourceType;
								ID<ResourceRules> resourceType2 = Rules.ResourceType;
								if (!resourceType.HasValue || !(resourceType.GetValueOrDefault() == resourceType2) || tile2.Resources >= tile2.ResourceTypeRules.MaxStackSize)
								{
									continue;
								}
							}
							int quantity4 = _GetQuantity(Rules.ResourceTypeRules.MaxStackSize - tile2.Resources);
							Game.NetManager.EnqueueInput(new MPAddResourcesToSinkInput(Rules.ResourceType, quantity4, tile2));
							return true;
						}
					}
				}
			}
			return true;
		}
	}
}
