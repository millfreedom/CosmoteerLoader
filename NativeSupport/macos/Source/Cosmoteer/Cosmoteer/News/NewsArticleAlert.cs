using System.Linq;
using Halfling;
using Halfling.Serialization;

namespace Cosmoteer.News;

/// <summary>
/// A title screen news alert that displays a news article.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Article")]
internal class NewsArticleAlert : NewsAlert
{
	[Serialize]
	public NewsArticle Article;

	/// <summary>
	/// Opens this alert, displaying it to the user.
	/// </summary>
	public override void OpenAlert()
	{
		App.Director.PushState(new NewsDialog(Enumerable.Repeat(Article, 1)));
	}
}
