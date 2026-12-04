using Halfling.Gui;
using Halfling.Serialization;

namespace Cosmoteer.News;

/// <summary>
/// The base class for a single item within a NewsArticle.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
internal abstract class NewsItem
{
	/// <summary>
	/// Creates the widget for this NewsItem.
	/// </summary>
	public abstract Widget CreateWidget();
}
