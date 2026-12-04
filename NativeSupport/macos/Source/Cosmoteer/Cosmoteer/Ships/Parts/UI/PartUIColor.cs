using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts.Graphics;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// A part sub-component that allows the player to pick a color.
/// </summary>
internal class PartUIColor : OperationalPartComponent, IPartComponentColor
{
	private static readonly ConditionalWeakTable<Part, Dictionary<ID<PartColorGuiRules>, PartUIColor>> s_partUIColors = new ConditionalWeakTable<Part, Dictionary<ID<PartColorGuiRules>, PartUIColor>>();

	private static readonly ConditionalWeakTable<Ship, Dictionary<ID<PartColorGuiRules>, List<PartUIColor>>> s_shipUIColors = new ConditionalWeakTable<Ship, Dictionary<ID<PartColorGuiRules>, List<PartUIColor>>>();

	/// <summary>
	/// Gets the rules for this part UI color component.
	/// </summary>
	public new PartUIColorRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartUIColorRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets the color of this UI color picker.
	/// </summary>
	[Serialize(Optional = true)]
	public Color Color
	{
		get;
		set
		{
			value = value.ClampToNormal();
			if (value.Equals(in field))
			{
				return;
			}
			field = value;
			if (Ship != null && Rules.RememberValue)
			{
				(PartSaveData, ID<PartColorGuiRules>) key = (new PartSaveData(Part), Rules.ColorID);
				if (value.Equals(in Rules.Default))
				{
					Ship.Metadata.PartUIColorValues.Set(key, null);
				}
				else
				{
					Ship.Metadata.PartUIColorValues.Set(key, value);
				}
			}
			ColorChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when the Color property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ColorChanged;

	/// <summary>
	/// Creates a new part UI color component.
	/// </summary>
	public PartUIColor(PartUIColorRules rules)
		: base(rules)
	{
		Color = rules.Default;
	}

	/// <summary>
	/// Returns the PartUIColor on the specified part matching the specified color ID, or null if there is no such component.
	/// </summary>
	public static PartUIColor? GetOnPart(Part part, ID<PartColorGuiRules> colorID)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partUIColors.TryGetValue(part, out Dictionary<ID<PartColorGuiRules>, PartUIColor> partColors) && partColors.TryGetValue(colorID, out var ret))
		{
			return ret;
		}
		return null;
	}

	/// <summary>
	/// Fills the specified collection with all of the PartUIColor components on the specified ship matching the specified color ID.
	/// </summary>
	public static void GetAllOnShip(Ship ship, ID<PartColorGuiRules> colorID, ICollection<PartUIColor> colors)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (colors == null)
		{
			throw new ArgumentNullException("colors");
		}
		if (s_shipUIColors.TryGetValue(ship, out Dictionary<ID<PartColorGuiRules>, List<PartUIColor>> shipColors) && shipColors.TryGetValue(colorID, out var colorsList))
		{
			for (int i = 0; i < colorsList.Count; i++)
			{
				colors.Add(colorsList[i]);
			}
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		Dictionary<ID<PartColorGuiRules>, PartUIColor> partUIColors = s_partUIColors.GetValue(part, (Part _) => new Dictionary<ID<PartColorGuiRules>, PartUIColor>());
		partUIColors.Add(Rules.ColorID, this);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (!s_partUIColors.TryGetValue(part, out Dictionary<ID<PartColorGuiRules>, PartUIColor> partUIColors) || !partUIColors.Remove(Rules.ColorID))
		{
			throw new InvalidOperationException("Wasn't associated with the part.");
		}
	}

	/// <summary>
	/// Called when this component's part is about to be added to a ship.
	/// </summary>
	protected sealed override void OnPartAttaching(Ship ship)
	{
		Dictionary<ID<PartColorGuiRules>, List<PartUIColor>> shipUIColors = s_shipUIColors.GetValue(ship, (Ship _) => new Dictionary<ID<PartColorGuiRules>, List<PartUIColor>>());
		if (!shipUIColors.TryGetValue(Rules.ColorID, out var colors))
		{
			shipUIColors.Add(Rules.ColorID, colors = new List<PartUIColor>());
		}
		colors.Add(this);
		if (Rules.RememberValue)
		{
			Color? color = ship.Metadata.PartUIColorValues.Get((new PartSaveData(Part), Rules.ColorID));
			if (color.HasValue)
			{
				Color color2 = color.GetValueOrDefault();
				Color = color2;
			}
		}
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetached(Ship ship)
	{
		if (!s_shipUIColors.TryGetValue(ship, out Dictionary<ID<PartColorGuiRules>, List<PartUIColor>> shipUIColors) || !shipUIColors.TryGetValue(Rules.ColorID, out var colors) || !colors.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with the ship.");
		}
		if (colors.Count == 0)
		{
			shipUIColors.Remove(Rules.ColorID);
		}
	}
}
