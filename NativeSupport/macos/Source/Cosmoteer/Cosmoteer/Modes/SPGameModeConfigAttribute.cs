using System;
using System.Reflection;
using Cosmoteer.Localization;
using Halfling.Graphics;

namespace Cosmoteer.Modes;

/// <summary>
/// An attribute that should be attached to SPModeConfigGui sub-classes so that they are listed
/// in the NewGameDialog.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
internal class SPGameModeConfigAttribute : Attribute
{
	/// <summary>
	/// Gets or sets the ID of this game mode.
	/// </summary>
	public string ID { get; }

	/// <summary>
	/// Gets the name of the game mode.
	/// </summary>
	public KeyString NameKey { get; }

	/// <summary>
	/// Gets the description of the game mode.
	/// </summary>
	public KeyString DescriptionKey { get; }

	/// <summary>
	/// Gets the name of the property used to retrieve the large icon.
	/// </summary>
	public string LargeIconProperty { get; }

	/// <summary>
	/// Gets or sets the order in which this mode should be sorted with the other modes
	/// </summary>
	public int SortOrder { get; set; }

	/// <summary>
	/// Creates a SPGameModeConfigAttribute.
	/// </summary>
	public SPGameModeConfigAttribute(string id, string nameKey, string descriptionKey, string largeIconProperty)
	{
		ID = id;
		NameKey = new KeyString(nameKey);
		DescriptionKey = new KeyString(descriptionKey);
		LargeIconProperty = largeIconProperty;
	}

	/// <summary>
	/// Returns the sprite to use for the game mode's large icon.
	/// </summary>
	public ISprite GetLargeIcon(Type attributedType)
	{
		PropertyInfo pi = attributedType.GetProperty(LargeIconProperty);
		return (ISprite)pi.GetValue(null);
	}
}
