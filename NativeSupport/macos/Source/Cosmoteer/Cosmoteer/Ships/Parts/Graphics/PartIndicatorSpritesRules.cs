using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Rendering;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Stores rules for a part indicator sprites component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "IndicatorSprites")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartIndicatorSpritesRules : ChainablePartComponentRules
{
	/// <summary>
	/// Stores rules for a single indicator sprite.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class IndicatorRules
	{
		[Serialize]
		public ID<PartComponentRules> Toggle;

		[Serialize(Optional = true)]
		public bool ShowWhenToggleOn;

		[Serialize(Optional = true)]
		public bool ShowInBuildMode;

		[Serialize(Optional = true)]
		public Time Delay;

		[Serialize]
		public AtlasSprite AtlasSprite;

		/// <summary>
		/// The indices of other indicators in the same <see cref="T:Cosmoteer.Ships.Parts.Graphics.PartIndicatorSpritesRules" /> that this indicator hides.
		/// </summary>
		[Serialize(Optional = true)]
		public int[] HidesIndicators = Array.Empty<int>();

		/// <summary>
		/// The indices of other indicators in the same <see cref="T:Cosmoteer.Ships.Parts.Graphics.PartIndicatorSpritesRules" /> that hide this indicator.
		/// </summary>
		public int[] HiddenByIndicators;
	}

	[Serialize]
	public IndicatorRules[] Indicators;

	[GenericConstructor]
	public PartIndicatorSpritesRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		_PopulateHiddenByArrays();
		void _PopulateHiddenByArrays()
		{
			List<int>[] hiddenByLists = new List<int>[Indicators.Length];
			for (int i = 0; i < Indicators.Length; i++)
			{
				IndicatorRules indicator = Indicators[i];
				int[] hidesIndicators = indicator.HidesIndicators;
				foreach (int hidesIndicator in hidesIndicators)
				{
					_AddHiddenBy(hiddenByLists, hidesIndicator, i);
					static void _AddHiddenBy(List<int>?[] array, int target, int hiddenBy)
					{
						if (target == hiddenBy)
						{
							throw new DeserializeException("Indicator cannot hide itself.");
						}
						if (hiddenBy < array.Length)
						{
							ref List<int> list = ref array[target];
							if (list == null)
							{
								list = new List<int>();
							}
							list.Add(hiddenBy);
						}
					}
				}
			}
			for (int k = 0; k < Indicators.Length; k++)
			{
				Indicators[k].HiddenByIndicators = hiddenByLists[k]?.ToArray() ?? Array.Empty<int>();
			}
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartIndicatorSprites(this);
	}

	public override IEnumerable<AtlasSprite> GetIndicatorAtlasSprites()
	{
		IndicatorRules[] indicators = Indicators;
		foreach (IndicatorRules ir in indicators)
		{
			yield return ir.AtlasSprite;
		}
	}
}
