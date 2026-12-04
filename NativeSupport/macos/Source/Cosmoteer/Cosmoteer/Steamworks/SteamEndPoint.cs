using System;
using System.Net;
using System.Net.Sockets;
using Halfling.Timing;
using Steamworks;

namespace Cosmoteer.Steamworks;

/// <summary>
/// Subclasses EndPoint using a Steam user ID that can be used with the ISteamNetworkingMessages API.
/// </summary>
internal class SteamEndPoint : EndPoint, IEquatable<SteamEndPoint>
{
	/// <summary>
	/// Gets the user's Steam networking identity (equivalent to their IP address).
	/// </summary>
	public SteamNetworkingIdentity SteamID { get; }

	/// <summary>Gets the address family to which the endpoint belongs.</summary>
	/// <exception cref="T:System.NotImplementedException">Any attempt is made to get or set the property when the property is not overridden in a descendant class.</exception>
	/// <returns>One of the <see cref="T:System.Net.Sockets.AddressFamily" /> values.</returns>
	public override AddressFamily AddressFamily => AddressFamily.Unspecified;

	/// <summary>
	/// Gets or sets when this SteamEndPoint was last used for sending or receiving messages.
	/// </summary>
	public Time LastUsed { get; set; }

	/// <summary>
	/// Creates a new SteamEndPoint with the specified Steam networking identity and channel.
	/// </summary>
	public SteamEndPoint(SteamNetworkingIdentity id)
	{
		SteamID = id;
	}

	/// <summary>
	/// Creates a new SteamEndPoint with the specified Steam ID.
	/// </summary>
	public SteamEndPoint(CSteamID id)
	{
		SteamNetworkingIdentity sed = default;
		sed.SetSteamID(id);
		SteamID = sed;
	}

	/// <summary>Indicates whether the current object is equal to another object of the same type.</summary>
	/// <param name="other">An object to compare with this object.</param>
	/// <returns>
	/// <see langword="true" /> if the current object is equal to the <paramref name="other" /> parameter; otherwise, <see langword="false" />.</returns>
	public bool Equals(SteamEndPoint? other)
	{
		if (other == null)
		{
			return false;
		}
		if (this == other)
		{
			return true;
		}
		return SteamID.Equals(other.SteamID);
	}

	/// <summary>Determines whether the specified object is equal to the current object.</summary>
	/// <param name="obj">The object to compare with the current object.</param>
	/// <returns>
	/// <see langword="true" /> if the specified object  is equal to the current object; otherwise, <see langword="false" />.</returns>
	public override bool Equals(object? obj)
	{
		if (obj == null)
		{
			return false;
		}
		if (this == obj)
		{
			return true;
		}
		if (obj.GetType() != GetType())
		{
			return false;
		}
		return Equals((SteamEndPoint)obj);
	}

	/// <summary>Serves as the default hash function.</summary>
	/// <returns>A hash code for the current object.</returns>
	public override int GetHashCode()
	{
		return SteamID.GetHashCode();
	}

	/// <summary>Returns a string that represents the current object.</summary>
	/// <returns>A string that represents the current object.</returns>
	public override string? ToString()
	{
		return SteamID.ToString();
	}
}
