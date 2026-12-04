using System.Collections.Generic;
using Cosmoteer.Ships.Blueprints;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Works with the blueprint parts manager to handle the status of a blueprint's contiguity.
/// Groups of contiguous blueprint parts are divided into "sets" for quicker searching.
/// </summary>
internal class BlueprintContiguityManager : CommonBaseContiguityManager<BlueprintPart>
{
	/// <summary>
	/// Extends ContiguousPartsSet with blueprint-specific functionality.
	/// </summary>
	public class BlueprintPartsSet : ContiguousPartsSet<BlueprintPart>
	{
		/// <summary>
		/// Creates a new BlueprintPartsSet.
		/// </summary>
		public BlueprintPartsSet(int contiguityNum, BlueprintPart firstPart)
			: base(contiguityNum, firstPart)
		{
		}

		/// <summary>
		/// Called when the contiguous status of this set has changed.
		/// </summary>
		protected override void OnContiguousChanged(CommonBasePartsManager<BlueprintPart> partsManager)
		{
			BlueprintPartsManager bpm = (BlueprintPartsManager)partsManager;
			using IEnumerator<BlueprintPart> enumerator = GetEnumerator();
			while (enumerator.MoveNext())
			{
				BlueprintPart part = enumerator.Current;
				if (part.Ship == bpm.Ship)
				{
					bpm.FlagForValidityUpdate(part);
				}
			}
		}
	}

	/// <summary>
	/// Creates the blueprint contiguity manager.
	/// </summary>
	public BlueprintContiguityManager(Ship ship)
		: base(ship, (CommonBasePartsManager<BlueprintPart>)ship.BlueprintParts)
	{
		ship.Components.Add(this);
	}

	/// <summary>
	/// Creates a new ContiguousPartsSet object.
	/// </summary>
	protected override ContiguousPartsSet<BlueprintPart> CreateSet(int contiguityNum, BlueprintPart firstPart)
	{
		return new BlueprintPartsSet(contiguityNum, firstPart);
	}
}
