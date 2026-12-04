using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts;

internal struct PartReplacementInfo
{
	public PartInfo Info { get; }

	public bool ReplacePerTile { get; }

	public PartReplacementInfo(PartRules rules, IntVector2 location, int rotation, bool flipX, bool replacePerTile)
	{
		Info = new PartInfo(rules, location, rotation, flipX);
		ReplacePerTile = replacePerTile;
	}

	public PartReplacementInfo(PartInfo info, bool replacePerTile)
	{
		Info = info;
		ReplacePerTile = replacePerTile;
	}

	public static PartReplacementInfo PerTile(PartRules rules)
	{
		return new PartReplacementInfo(rules, IntVector2.Zero, 0, flipX: false, replacePerTile: true);
	}
}
