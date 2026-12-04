using Halfling.Serialization.Generic;

namespace Halfling.Graphics;

/// <summary>
/// Stores information needed to render a single CircleRenderer "dash".
/// </summary>
public struct CircleDashInfo
{
	/// <summary>
	/// The relative size of this dash (including its end cap) relative to the other dashes.
	/// </summary>
	public float SizeWeight;

	/// <summary>
	/// The U texture coordinates of the main (non-end-cap) portion of this dash.
	/// </summary>
	public Range<float> DashURange;

	/// <summary>
	/// The length of this dash's begin cap relative to the circle's circumference.
	/// This will be added to the result of BeginCapLengthPerThickness.
	/// </summary>
	public float BeginCapLength;

	/// <summary>
	/// The length of this dash's begin cap relative to the circle's circumference and scaled relative to the circle's thickness.
	/// The result of this will be added to BeginCapLength.
	/// </summary>
	public float BeginCapLengthPerThickness;

	/// <summary>
	/// The U textures coordinates of this dash's begin cap.
	/// </summary>
	public Range<float> BeginCapURange;

	/// <summary>
	/// The fraction of this dash's begin cap that extends outside of (before) the dash's portion of the circle.
	/// 0 places the cap entirely inside the dash, 1 places it entirely outside, and .5 centers it on the dash's beginning.
	/// </summary>
	public float BeginCapOverhangFraction;

	/// <summary>
	/// The length of this dash's end cap relative to the circle's circumference.
	/// This will be added to the result of EndCapLengthPerThickness.
	/// </summary>
	public float EndCapLength;

	/// <summary>
	/// The length of this dash's end cap relative to the circle's circumference and scaled relative to the circle's thickness.
	/// The result of this will be added to EndCapLength.
	/// </summary>
	public float EndCapLengthPerThickness;

	/// <summary>
	/// The U textures coordinates of this dash's end cap.
	/// </summary>
	public Range<float> EndCapURange;

	/// <summary>
	/// The fraction of this dash's end cap that extends outside of (after) the dash's portion of the circle.
	/// 0 places the cap entirely inside the dash, 1 places it entirely outside, and .5 centers it on the dash's end.
	/// </summary>
	public float EndCapOverhangFraction;

	/// <summary>
	/// Gets the default CircleDashInfo that is used by the CircleRenderer when no custom dashes have been configured.
	/// </summary>
	public static CircleDashInfo Default { get; } = new CircleDashInfo
	{
		SizeWeight = 1f,
		DashURange = new Range<float>(0f, 1f),
		BeginCapLength = 0f,
		BeginCapLengthPerThickness = 0f,
		BeginCapURange = new Range<float>(0f),
		BeginCapOverhangFraction = 0f,
		EndCapLength = 0f,
		EndCapLengthPerThickness = 0f,
		EndCapURange = new Range<float>(0f),
		EndCapOverhangFraction = 0f
	};

	/// <summary>
	/// Initializes a new CircleDashInfo with the specified values.
	/// </summary>
	public CircleDashInfo(float sizeWeight = 1f, Range<float>? dashURange = null, float beginCapLength = 0f, float beginCapLengthPerThickness = 0f, Range<float>? beginCapURange = null, float endCapLength = 0f, float endCapLengthPerThickness = 0f, Range<float>? endCapURange = null, float beginCapOverhangFraction = 0f, float endCapOverhangFraction = 0f)
	{
		SizeWeight = sizeWeight;
		DashURange = dashURange ?? new Range<float>(0f, 1f);
		BeginCapLength = beginCapLength;
		BeginCapLengthPerThickness = beginCapLengthPerThickness;
		BeginCapURange = beginCapURange ?? new Range<float>(0f);
		BeginCapOverhangFraction = beginCapOverhangFraction;
		EndCapLength = endCapLength;
		EndCapLengthPerThickness = endCapLengthPerThickness;
		EndCapURange = endCapURange ?? new Range<float>(0f);
		EndCapOverhangFraction = endCapOverhangFraction;
	}

	/// <summary>
	/// Reads a CircleDashInfo from the specified reader.
	/// </summary>
	[GenericConstructor]
	private CircleDashInfo(GenericSerialReader reader)
	{
		SizeWeight = reader.ReadOptionalFromPath("SizeWeight", 1f);
		DashURange = reader.ReadOptionalFromPath("DashURange", new Range<float>(0f, 1f));
		BeginCapLength = reader.ReadOptionalFromPath("BeginCapLength", 0f);
		BeginCapLengthPerThickness = reader.ReadOptionalFromPath("BeginCapLengthPerThickness", 0f);
		BeginCapURange = reader.ReadOptionalFromPath("BeginCapURange", new Range<float>(0f));
		BeginCapOverhangFraction = reader.ReadOptionalFromPath("BeginCapOverhangFraction", 0f);
		EndCapLength = reader.ReadOptionalFromPath("EndCapLength", 0f);
		EndCapLengthPerThickness = reader.ReadOptionalFromPath("EndCapLengthPerThickness", 0f);
		EndCapURange = reader.ReadOptionalFromPath("EndCapURange", new Range<float>(0f));
		EndCapOverhangFraction = reader.ReadOptionalFromPath("EndCapOverhangFraction", 0f);
	}
}
