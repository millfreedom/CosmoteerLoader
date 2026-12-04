using System;
using Cosmoteer.Ships.Crew;
using Halfling.ObjectText;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Contains a different crew speed factor for each travel direction.
/// </summary>
internal struct DirectionalCrewSpeeds
{
	public float Left;

	public float Right;

	public float Up;

	public float Down;

	/// <summary>
	/// Gets whether all of the direction speeds are zero.
	/// All are either zero or non-zero.
	/// </summary>
	public readonly bool IsZero => Left.Equals(0f);

	/// <summary>
	/// Gets whether all of the direction speeds are non-zero.
	/// All are either zero or non-zero.
	/// </summary>
	public readonly bool IsNonZero => !Left.Equals(0f);

	[ObjectTextConstructor]
	private DirectionalCrewSpeeds(ObjectTextSerializer s, IOTNode node)
	{
		if (node is OTFieldNode f)
		{
			float val = s.Read<float>(f);
			if (val < 0f)
			{
				throw new InvalidOperationException("Crew speed factor cannot be less than 0.");
			}
			Left = val;
			Right = val;
			Up = val;
			Down = val;
			return;
		}
		Left = s.ReadFromPath<float>(node, "Left");
		if (Left < 0f)
		{
			throw new InvalidOperationException("Crew speed factor (left) cannot be less than 0.");
		}
		Right = s.ReadFromPath<float>(node, "Right");
		if (Right < 0f)
		{
			throw new InvalidOperationException("Crew speed factor (right) cannot be less than 0.");
		}
		Up = s.ReadFromPath<float>(node, "Up");
		if (Up < 0f)
		{
			throw new InvalidOperationException("Crew speed factor (up) cannot be less than 0.");
		}
		Down = s.ReadFromPath<float>(node, "Down");
		if (Down < 0f)
		{
			throw new InvalidOperationException("Crew speed factor (down) cannot be less than 0.");
		}
		if (Right.Equals(0f) != Left.Equals(0f) || Up.Equals(0f) != Left.Equals(0f) || Down.Equals(0f) != Left.Equals(0f))
		{
			throw new InvalidOperationException("If one travel direction is zero, then all must be zero.");
		}
	}

	/// <summary>
	/// Returns the speed factor for the specified travel direction.
	/// </summary>
	public readonly float GetSpeed(TravelDirection travelDir, int partRot, bool partFlipX)
	{
		travelDir = travelDir.RotateFlip(partRot, partFlipX);
		return travelDir switch
		{
			TravelDirection.Up => Up, 
			TravelDirection.Left => Left, 
			TravelDirection.Right => Right, 
			TravelDirection.Down => Down, 
			_ => throw new ArgumentOutOfRangeException("travelDir", travelDir, null), 
		};
	}
}
