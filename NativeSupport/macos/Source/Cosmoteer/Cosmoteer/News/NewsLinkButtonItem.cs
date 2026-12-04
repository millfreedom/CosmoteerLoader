using Cosmoteer.Gui;
using Cosmoteer.Steamworks;
using Halfling.Gui;
using Halfling.Serialization;

namespace Cosmoteer.News;

/// <summary>
/// Displays a button in a news article that, when clicked, opens a link.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "LinkButton")]
internal class NewsLinkButtonItem : NewsItem
{
	[Serialize]
	public string Text;

	[Serialize]
	public string Link;

	[Serialize(Optional = true)]
	public bool OpenStorePage;

	[Serialize(Optional = true)]
	public bool OpenInOverlay;

	/// <summary>
	/// Creates the widget for this NewsItem.
	/// </summary>
	public override Widget CreateWidget()
	{
		Button btn = new Button(WidgetRules.Instance.OkayButton);
		btn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		btn.AutoSize.HeightPadding = 20f;
		btn.Text = Text;
		btn.Clicked += delegate
		{
			if (Steam.IsInitialized)
			{
				bool overlayOpened;
				if (OpenStorePage)
				{
					Steam.OpenStorePage(out overlayOpened);
					return;
				}
				if (OpenInOverlay)
				{
					Steam.OpenURL(Link, out overlayOpened);
					return;
				}
			}
			Paths.OpenUrl(Link, dontConfirm: true);
		};
		return btn;
	}
}
