using System;
using Halfling.Serialization;

namespace Cosmoteer.News;

/// <summary>
/// The base class for a news alert shown on the title screen.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class NewsAlert
{
	[Serialize]
	public string ID;

	[Serialize(Optional = true)]
	public DateTime? ExpiresAfter;

	[Serialize]
	public string Text;

	/// <summary>
	/// Gets whether this NewsAlert has been hidden by the player.
	/// </summary>
	public bool IsHidden => Settings.HiddenNewsAlerts.Contains(ID);

	/// <summary>
	/// Opens this alert, displaying it to the user.
	/// </summary>
	public abstract void OpenAlert();
}
