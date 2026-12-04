using Halfling.Serialization;

namespace Cosmoteer.News;

/// <summary>
/// A title screen news alert that opens a link in the user's web browser.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Link")]
internal class NewsLinkAlert : NewsAlert
{
	[Serialize]
	public string Link;

	/// <summary>
	/// Opens this alert, displaying it to the user.
	/// </summary>
	public override void OpenAlert()
	{
		Paths.OpenUrl(Link);
	}
}
