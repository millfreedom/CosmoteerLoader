using Cosmoteer.Gui;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Serialization;

namespace Cosmoteer.News;

/// <summary>
/// Displays a large, bold headline in a news article.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Headline")]
internal class NewsHeadlineItem : NewsItem
{
	[Serialize]
	public string Text;

	/// <summary>
	/// Creates the widget for this NewsItem.
	/// </summary>
	public override Widget CreateWidget()
	{
		Label lbl = new Label();
		lbl.Text = Text;
		lbl.TextRenderer.FontSize = 32;
		lbl.TextRenderer.FontStyle = FontStyle.Bold;
		lbl.TextRenderer.HAlignment = HAlignment.Left;
		lbl.TextRenderer.VAlignment = VAlignment.Top;
		lbl.TextRenderer.XmlFormatting = true;
		lbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
		lbl.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
		lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		return lbl;
	}
}
