using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Halfling;
using Halfling.Logging;
using Halfling.ObjectText;

namespace Cosmoteer.News;

/// <summary>
/// Checks for news articles.
/// </summary>
internal static class NewsChecker
{
	private static readonly List<NewsArticle> s_articles = new List<NewsArticle>();

	private static readonly List<NewsAlert> s_alerts = new List<NewsAlert>();

	/// <summary>
	/// Gets all of the downloaded news articles.
	/// </summary>
	public static ReadOnlyCollection<NewsArticle> Articles { get; } = s_articles.AsReadOnly();

	/// <summary>
	/// Gets all of the downloaded news alerts.
	/// </summary>
	public static ReadOnlyCollection<NewsAlert> Alerts { get; } = s_alerts.AsReadOnly();

	/// <summary>
	/// Invoked when the news has been updated.
	/// </summary>
	public static event EventHandler<EventArgs>? NewsUpdated;

	/// <summary>
	/// Downloads the latest news. The Articles property will be updated with the latest news afterwards.
	/// </summary>
	/// <returns>True if there is any unread news to be displayed.</returns>
	public static async Task<bool> CheckForNews(string newsFileUrl)
	{
		try
		{
			using TextReader reader = new StreamReader(await Util.DownloadFileAsync(newsFileUrl));
			OTFile otf = new OTFile(reader);
			s_articles.Clear();
			if (App.ObjectTextSerializer.TryReadFromPath<NewsArticle[]>(otf, "Articles", out var articles))
			{
				s_articles.AddRange(articles.Where((NewsArticle a) => !a.ExpiresAfter.HasValue || DateTime.Now < a.ExpiresAfter.Value));
			}
			s_alerts.Clear();
			if (App.ObjectTextSerializer.TryReadFromPath<NewsAlert[]>(otf, "Alerts", out var alerts))
			{
				s_alerts.AddRange(alerts.Where((NewsAlert a) => !a.ExpiresAfter.HasValue || DateTime.Now < a.ExpiresAfter.Value));
			}
			NewsUpdated?.Invoke(null, EventArgs.Empty);
			return s_articles.Any((NewsArticle a) => a.IsUnread);
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			return false;
		}
	}

	/// <summary>
	/// Marks the specified NewsArticle as having been read by the player.
	/// </summary>
	public static void MarkArticleAsRead(NewsArticle article)
	{
		if (article == null)
		{
			throw new ArgumentNullException("article");
		}
		if (Settings.ReadNewsArticles.Add(article.ID))
		{
			NewsUpdated?.Invoke(null, EventArgs.Empty);
		}
	}
}
