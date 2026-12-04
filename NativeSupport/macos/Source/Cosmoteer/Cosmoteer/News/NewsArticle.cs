using System;
using Halfling.Serialization;

namespace Cosmoteer.News;

/// <summary>
/// Stores the contents of a single news article.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class NewsArticle
{
	[Serialize]
	public string ID;

	[Serialize(Optional = true)]
	public DateTime? ExpiresAfter;

	[Serialize]
	public NewsItem[] Items;

	/// <summary>
	/// Gets whether this NewsArticle has not yet been read by the player.
	/// </summary>
	public bool IsUnread => !Settings.ReadNewsArticles.Contains(ID);
}
