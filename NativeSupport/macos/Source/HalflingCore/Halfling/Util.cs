using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Halfling;

/// <summary>
/// A simple utility class containing useful static methods.
/// </summary>
public static class Util
{
	/// <summary>
	/// Swaps two variables.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static void Swap<T>(ref T a, ref T b)
	{
		T val = b;
		T val2 = a;
		a = val;
		b = val2;
	}

	/// <summary>
	/// Ensures that the specified array can contain at least the specified number of elements.
	/// If that's not true, then the array will be recreated at a larger size.
	/// </summary>
	/// <param name="keepData">If true, any elements int he existing array will be copied to the new array.</param>
	/// <param name="capacityFactor">If the array is enlarged, then its new size will be the specified capacity multiplied by this factor.</param>
	public static void EnsureCapacity<T>(ref T[] array, int capacity, bool keepData, float capacityFactor = 1f)
	{
		if (array.Length < capacity)
		{
			capacity = (int)((float)capacity * capacityFactor);
			T[] newArray = new T[capacity];
			if (keepData)
			{
				Array.Copy(array, newArray, array.Length);
			}
			array = newArray;
		}
	}

	/// <summary>
	/// Returns all of the types in the currently-loaded assemblies that have the specified attribute.
	/// </summary>
	/// <param name="baseType">If not null, only those types that can be assigned to this type are returned.</param>
	public static IEnumerable<(Type Type, TAttribute Attribute)> GetTypesWithAttribute<TAttribute>(Type? baseType = null) where TAttribute : Attribute
	{
		string attributeAssemblyName = typeof(TAttribute).Assembly.FullName;
		string baseTypeAssemblyName = baseType?.Assembly.FullName;
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly a in assemblies)
		{
			string assemblyName = a.FullName;
			AssemblyName[] referenced = a.GetReferencedAssemblies();
			if ((assemblyName != attributeAssemblyName && referenced.All((AssemblyName r) => r.FullName != attributeAssemblyName)) || (baseTypeAssemblyName != null && assemblyName != baseTypeAssemblyName && referenced.All((AssemblyName r) => r.FullName != baseTypeAssemblyName)))
			{
				continue;
			}
			foreach (Type t in a.GetLoadableTypes())
			{
				if (!(baseType != null) || baseType.IsAssignableFrom(t))
				{
					TAttribute attr = t.GetCustomAttribute<TAttribute>();
					if (attr != null)
					{
						yield return (Type: t, Attribute: attr);
					}
				}
			}
		}
	}

	/// <summary>
	/// Executes the specified path using the OS shell.
	/// </summary>
	public static void ShellExecute(string path)
	{
		ProcessStartInfo psi = new ProcessStartInfo(path);
		psi.UseShellExecute = true;
		Process.Start(psi);
	}

	/// <summary>
	/// Downloads a file from the specified Uri into the specified stream.
	/// </summary>
	/// <param name="cancellationToken">An optional CancellationToken that can be used to cancel the in-progress download.</param>
	/// <param name="progress">If not null, will be called to report the download progress.</param>
	/// <returns>A task that is completed once the download is complete.</returns>
	public static async Task DownloadFileAsync(Uri uri, Stream toStream, CancellationToken cancellationToken = default(CancellationToken), IProgress<(long BytesDownloaded, long BytesTotal)>? progress = null)
	{
		if (uri == null)
		{
			throw new ArgumentNullException("uri");
		}
		if (toStream == null)
		{
			throw new ArgumentNullException("toStream");
		}
		if (uri.IsFile)
		{
			await using (Stream localFile = File.OpenRead(uri.LocalPath))
			{
				if (progress == null)
				{
					await localFile.CopyToAsync(toStream, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
					return;
				}
				long localLength = localFile.Length;
				byte[] localBuffer = new byte[4096];
				int localTotalRead = 0;
				DateTime localLastProgress = DateTime.Now;
				TimeSpan progressInterval = TimeSpan.FromMilliseconds(10L);
				while (true)
				{
					int num;
					int read = (num = await localFile.ReadAsync(localBuffer, 0, localBuffer.Length, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
					if (num <= 0)
					{
						break;
					}
					await toStream.WriteAsync(localBuffer, 0, read, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
					localTotalRead += read;
					if (localTotalRead >= localLength || DateTime.Now > localLastProgress + progressInterval)
					{
						progress.Report((localTotalRead, localLength));
						localLastProgress = DateTime.Now;
					}
				}
			}
			return;
		}
		using HttpClient client = new HttpClient();
		using HttpResponseMessage response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		if (progress == null)
		{
			await response.Content.CopyToAsync(toStream, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			return;
		}
		long length = response.Content.Headers.ContentLength ?? (-1);
		await using Stream file = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		byte[] buffer = new byte[4096];
		int totalRead = 0;
		DateTime lastProgressReported = DateTime.Now;
		TimeSpan tenMS = TimeSpan.FromMilliseconds(10L);
		while (true)
		{
			int num;
			int num2 = (num = await file.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
			if (num <= 0)
			{
				break;
			}
			await toStream.WriteAsync(buffer, 0, num2, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			totalRead += num2;
			if (totalRead >= length || DateTime.Now > lastProgressReported + tenMS)
			{
				progress.Report((totalRead, length));
				lastProgressReported = DateTime.Now;
			}
		}
	}

	/// <summary>
	/// Downloads a file from the specified URL into the specified stream.
	/// </summary>
	/// <param name="cancellationToken">An optional CancellationToken that can be used to cancel the in-progress download.</param>
	/// <param name="progress">If not null, will be called to report the download progress.</param>
	/// <returns>A task that is completed once the download is complete.</returns>
	public static Task DownloadFileAsync(string url, Stream toStream, CancellationToken cancellationToken = default(CancellationToken), IProgress<(long BytesDownloaded, long BytesTotal)>? progress = null)
	{
		return DownloadFileAsync(new Uri(url), toStream, cancellationToken, progress);
	}

	/// <summary>
	/// Downloads a file from the specified Uri into the specified file.
	/// </summary>
	/// <param name="cancellationToken">An optional CancellationToken that can be used to cancel the in-progress download.</param>
	/// <param name="progress">If not null, will be called to report the download progress.</param>
	/// <returns>A task that is completed once the download is complete.</returns>
	public static async Task DownloadFileAsync(Uri uri, string toFile, CancellationToken cancellationToken = default(CancellationToken), IProgress<(long BytesDownloaded, long BytesTotal)>? progress = null)
	{
		await using FileStream fs = File.OpenWrite(toFile);
		await DownloadFileAsync(uri, fs, cancellationToken, progress);
	}

	/// <summary>
	/// Downloads a file from the specified URL into the specified file.
	/// </summary>
	/// <param name="cancellationToken">An optional CancellationToken that can be used to cancel the in-progress download.</param>
	/// <param name="progress">If not null, will be called to report the download progress.</param>
	/// <returns>A task that is completed once the download is complete.</returns>
	public static async Task DownloadFileAsync(string url, string toFile, CancellationToken cancellationToken = default(CancellationToken), IProgress<(long BytesDownloaded, long BytesTotal)>? progress = null)
	{
		await using FileStream fs = File.OpenWrite(toFile);
		await DownloadFileAsync(url, fs, cancellationToken, progress);
	}

	/// <summary>
	/// Downloads a file from the specified Uri, returning the downloaded file as a stream.
	/// </summary>
	/// <param name="cancellationToken">An optional CancellationToken that can be used to cancel the in-progress download.</param>
	/// <returns>A Stream containing the in-progress data being downloaded.</returns>
	public static async Task<Stream> DownloadFileAsync(Uri uri, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (uri == null)
		{
			throw new ArgumentNullException("uri");
		}
		if (uri.IsFile)
		{
			return File.OpenRead(uri.LocalPath);
		}
		HttpClient client = new HttpClient();
		return await (await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)).Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	/// <summary>
	/// Downloads a file from the specified URL, returning the downloaded file as a stream.
	/// </summary>
	/// <param name="cancellationToken">An optional CancellationToken that can be used to cancel the in-progress download.</param>
	/// <returns>A Stream containing the in-progress data being downloaded.</returns>
	public static Task<Stream> DownloadFileAsync(string url, CancellationToken cancellationToken = default(CancellationToken))
	{
		return DownloadFileAsync(new Uri(url), cancellationToken);
	}

	/// <summary>
	/// Downloads a string from the specified Uri.
	/// </summary>
	/// <param name="cancellationToken">An optional CancellationToken that can be used to cancel the in-progress download.</param>
	/// <returns>The downloaded string.</returns>
	public static async Task<string> DownloadStringAsync(Uri uri, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (uri == null)
		{
			throw new ArgumentNullException("uri");
		}
		if (uri.IsFile)
		{
			return await File.ReadAllTextAsync(uri.LocalPath, cancellationToken);
		}
		using HttpClient client = new HttpClient();
		using HttpResponseMessage response = await client.GetAsync(uri, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
	}

	/// <summary>
	/// Downloads a string from the specified Uri.
	/// </summary>
	/// <param name="cancellationToken">An optional CancellationToken that can be used to cancel the in-progress download.</param>
	/// <returns>The downloaded string.</returns>
	public static Task<string> DownloadStringAsync(string url, CancellationToken cancellationToken = default(CancellationToken))
	{
		return DownloadStringAsync(new Uri(url), cancellationToken);
	}
}
