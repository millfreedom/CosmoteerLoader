using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Serialization;

namespace Cosmoteer.News;

/// <summary>
/// Displays a paragraph of text in a news article.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Text")]
internal class NewsTextItem : NewsItem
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
		lbl.TextRenderer.HAlignment = HAlignment.Left;
		lbl.TextRenderer.VAlignment = VAlignment.Top;
		lbl.TextRenderer.XmlFormatting = true;
		lbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
		lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		return lbl;
	}
}
