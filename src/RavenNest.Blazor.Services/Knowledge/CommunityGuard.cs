using System;
using System.Collections.Generic;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace RavenNest.Blazor.Services.Knowledge
{
    /// <summary>
    ///     The "Community" section of the configuration: what the Discord community bot needs to be
    ///     let in to the fact API (api/community/facts).
    /// </summary>
    public class CommunitySettings
    {
        /// <summary>
        ///     The shared key the bot sends in the X-Community-Key header. Empty, missing or shorter
        ///     than <see cref="CommunityGuard.MinimumKeyLength"/>: the API answers 404 to everybody.
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        ///     Addresses allowed besides this machine's own, for a bot that runs elsewhere on the
        ///     LAN. Exact addresses, no ranges.
        /// </summary>
        public string[] AllowedAddresses { get; set; }
    }

    public enum CommunityGuardResult
    {
        Allowed,

        /// <summary>No usable key is configured, so the API does not exist.</summary>
        NotConfigured,

        AddressRefused,

        KeyRefused
    }

    /// <summary>
    ///     Decides whether a request to the community fact API is let in.
    /// </summary>
    /// <remarks>
    ///     Two checks together, because each alone has a hole. The address check alone is fooled by
    ///     anything on the same machine that forwards requests (a proxy makes every visitor look
    ///     local), and the key alone would let anybody who learned it call from anywhere. A request
    ///     that says it was forwarded is refused outright: the bot calls directly, so a forwarding
    ///     header means the caller is not who the socket says it is.
    ///
    ///     <para>
    ///     Kept free of HttpContext so it can be tested without a server.
    ///     </para>
    /// </remarks>
    public static class CommunityGuard
    {
        public const string HeaderName = "X-Community-Key";

        /// <summary>A key shorter than this is treated as no key: it is a typo or a placeholder.</summary>
        public const int MinimumKeyLength = 16;

        public static bool IsConfigured(CommunitySettings settings)
        {
            return settings != null &&
                   !string.IsNullOrWhiteSpace(settings.Key) &&
                   settings.Key.Trim().Length >= MinimumKeyLength;
        }

        /// <param name="remote">The address the connection came from.</param>
        /// <param name="presentedKey">What the caller sent in the header, or null.</param>
        /// <param name="forwarded">Whether the request carries a forwarding header.</param>
        public static CommunityGuardResult Check(
            CommunitySettings settings, IPAddress remote, string presentedKey, bool forwarded)
        {
            if (!IsConfigured(settings)) return CommunityGuardResult.NotConfigured;
            if (forwarded || !IsAllowedAddress(settings, remote)) return CommunityGuardResult.AddressRefused;
            if (!KeysMatch(settings.Key.Trim(), presentedKey)) return CommunityGuardResult.KeyRefused;
            return CommunityGuardResult.Allowed;
        }

        public static bool IsAllowedAddress(CommunitySettings settings, IPAddress remote)
        {
            if (remote == null) return false;
            if (remote.IsIPv4MappedToIPv6) remote = remote.MapToIPv4();
            if (IPAddress.IsLoopback(remote)) return true;

            foreach (var allowed in ParseAddresses(settings?.AllowedAddresses))
            {
                if (allowed.Equals(remote)) return true;
            }

            return false;
        }

        /// <summary>
        ///     Compares in constant time.
        /// </summary>
        /// <remarks>
        ///     Both sides are hashed first so the comparison always runs over the same number of
        ///     bytes: comparing the raw strings would return early on a length mismatch and tell a
        ///     caller how long the key is.
        /// </remarks>
        public static bool KeysMatch(string expected, string presented)
        {
            if (string.IsNullOrEmpty(expected) || presented == null) return false;

            var a = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
            var b = SHA256.HashData(Encoding.UTF8.GetBytes(presented.Trim()));
            return CryptographicOperations.FixedTimeEquals(a, b);
        }

        private static IEnumerable<IPAddress> ParseAddresses(string[] values)
        {
            if (values == null) yield break;

            foreach (var value in values)
            {
                if (string.IsNullOrWhiteSpace(value)) continue;
                if (!IPAddress.TryParse(value.Trim(), out var address)) continue;
                if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
                yield return address;
            }
        }
    }
}
