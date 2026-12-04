using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation;

/// <summary>
/// A SceneNode that is uniquely identifiable by an ObjectID.
/// </summary>
internal class SimObject : SimNode
{
	/// <summary>
	/// Contains members of SimRoot that should only be called by SimObject.
	/// </summary>
	public interface ISimRootMembers
	{
		/// <summary>
		/// Will be called when the specified SimObject is added to the game simulation.
		/// Its UniqueID will already be set to an available ID.
		/// </summary>
		void OnSimObjectAdded(SimObject obj);

		/// <summary>
		/// Will be called when the specified SimObject is removed from the game simulation.
		/// </summary>
		void OnSimObjectRemoved(SimObject obj);
	}

	/// <summary>
	/// Gets the ObjectID that uniquely identifies this SimObject within the game simulation.
	/// </summary>
	public ObjectID UniqueID { get; private set; }

	/// <summary>
	/// Creates a new SimObject with the specified ObjectID.
	/// </summary>
	/// <param name="uniqueID">If this ID is default or already exists when this object is added to the simulation, then it will be regenerated.</param>
	public SimObject(ObjectID uniqueID = default(ObjectID), string name = "unnamed node")
		: base(name)
	{
		UniqueID = uniqueID;
		Rooted += OnRooted;
		Unrooting += OnUnrooting;
	}

	/// <summary>
	/// Generates the integrity hash for this Ship.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
		UniqueID.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called when this object becomes rooted to a SceneRoot.
	/// </summary>
	private void OnRooted(object? sender, RootEventArgs e)
	{
		SimRoot sim = Sim;
		if (sim != null)
		{
			while (UniqueID == default(ObjectID) || !sim.IsObjectIDAvailable(UniqueID))
			{
				UniqueID = ObjectID.NewRandom(sim.Rand);
			}
			((ISimRootMembers)sim).OnSimObjectAdded(this);
			OnAddedToSim();
		}
	}

	/// <summary>
	/// Called when this object becomes unrooted from a SceneRoot.
	/// </summary>
	private void OnUnrooting(object? sender, RootEventArgs e)
	{
		OnRemovingFromSim();
		((ISimRootMembers)Sim)?.OnSimObjectRemoved(this);
	}

	/// <summary>
	/// Called when this SimObject has been added to the SimRoot.
	/// </summary>
	protected virtual void OnAddedToSim()
	{
	}

	/// <summary>
	/// Called when this SimObject is about to be removed from the SimRoot.
	/// </summary>
	protected virtual void OnRemovingFromSim()
	{
	}
}
