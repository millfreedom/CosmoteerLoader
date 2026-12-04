using System.Collections.Generic;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Compares parts using a deterministic ordering.
/// </summary>
internal class PartComparer<TPart> : IComparer<TPart> where TPart : CommonBasePart
{
	public static readonly PartComparer<TPart> Instance = new PartComparer<TPart>();

	private PartComparer()
	{
	}

	public int Compare(TPart? x, TPart? y)
	{
		return CommonBasePartsManager<TPart>.CompareParts(x, y);
	}
}
