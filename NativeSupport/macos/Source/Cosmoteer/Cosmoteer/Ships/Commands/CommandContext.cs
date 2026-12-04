using System;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation.Doodads;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// The base class for a "command context" that can be used with a ship's command manager to create a specific command.
/// A command context is typically something that the player clicked on, such as another ship or a point in space.
/// </summary>
internal abstract class CommandContext
{
	/// <summary>
	/// A command context that is a single point in space.
	/// </summary>
	public class PointContext : CommandContext
	{
		public readonly Vector2 Location;

		public PointContext(Vector2 location)
		{
			if (float.IsNaN(location.X))
			{
				throw new ArgumentException("location.X is NaN");
			}
			if (float.IsNaN(location.Y))
			{
				throw new ArgumentException("location.Y is NaN");
			}
			Location = location;
		}
	}

	/// <summary>
	/// A command context that is a ship.
	/// </summary>
	public class ShipContext : CommandContext
	{
		public readonly Ship Ship;

		public ShipContext(Ship ship)
		{
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			Ship = ship;
		}
	}

	/// <summary>
	/// A command context that is a part.
	/// </summary>
	public class PartContext : CommandContext
	{
		public readonly Part Part;

		public PartContext(Part part)
		{
			if (part == null)
			{
				throw new ArgumentNullException("part");
			}
			Part = part;
		}
	}

	/// <summary>
	/// A command context that is a resource nugget.
	/// </summary>
	public class NuggetContext : CommandContext
	{
		public readonly Nugget Nugget;

		public NuggetContext(Nugget nugget)
		{
			if (nugget == null)
			{
				throw new ArgumentNullException("nugget");
			}
			Nugget = nugget;
		}
	}

	/// <summary>
	/// A command context that is a doodad.
	/// </summary>
	public class DoodadContext : CommandContext
	{
		public readonly Doodad Doodad;

		public DoodadContext(Doodad doodad)
		{
			if (doodad == null)
			{
				throw new ArgumentNullException("doodad");
			}
			Doodad = doodad;
		}
	}

	/// <summary>
	/// A command context that is a StasisLandmark.
	/// </summary>
	public class StasisLandmarkContext : CommandContext
	{
		public readonly StasisLandmark Landmark;

		public StasisLandmarkContext(StasisLandmark landmark)
		{
			Landmark = landmark;
		}
	}

	/// <summary>
	/// Private constructor so that only nested classes can extend CommandContext.
	/// </summary>
	private CommandContext()
	{
	}
}
