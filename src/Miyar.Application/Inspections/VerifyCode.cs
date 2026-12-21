using System.Security.Cryptography;
using System.Text;

namespace Miyar.Application.Inspections;

/// <summary>
/// The short code printed beside a certificate's verification link.
///
/// The public verify page cannot ask for an account, so the certificate number alone would let
/// anyone walk MIYAR-2026-000001 upward and count how much work the lab does. The code closes
/// that: without the code printed on the paper, the page answers exactly as it does for a number
/// that was never issued.
///
/// What the code is derived from is a promise, not a detail. A certificate is a sheet of paper on
/// a wall; it must still verify in five years. So the code is computed from facts that are fixed
/// when the certificate is signed and printed on it (the number, the device serial and the
/// inspection date), keyed with a secret the lab holds. Rotating the secret therefore does NOT
/// invalidate old paper: the old secret is kept in the previous-secrets list and any of them may
/// match. Change the secret only by moving the old one into that list, never by deleting it.
///
/// The alphabet leaves out 0/O and 1/I, because this code is read off paper and typed by hand.
/// </summary>
public static class VerifyCode
{
    private const string Alphabet = "23456789ACDEFGHJKLMNPQRSTUVWXYZ";
    private const int Length = 6;

    /// <summary>The code for one certificate, under the current secret.</summary>
    public static string For(string certificateNumber, string? serialNumber, DateTime inspectedAtUtc, string secret) =>
        ForSecret(certificateNumber, serialNumber, inspectedAtUtc, secret);

    /// <summary>
    /// True when the printed code matches under the current secret or any secret still kept for
    /// older certificates. A wrong or missing code is answered with the same page as an unknown
    /// number, so a stranger learns nothing by walking the sequence.
    /// </summary>
    public static bool Matches(
        string certificateNumber,
        string? serialNumber,
        DateTime inspectedAtUtc,
        IEnumerable<string> secrets,
        string? provided)
    {
        var cleaned = Clean(provided);

        if (cleaned.Length != Length)
        {
            return false;
        }

        foreach (var secret in secrets)
        {
            var expected = ForSecret(certificateNumber, serialNumber, inspectedAtUtc, secret);

            if (CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(expected),
                    Encoding.ASCII.GetBytes(cleaned)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Reads the secrets out of configuration: the current one first, then every secret kept for
    /// certificates already printed. A rotated secret belongs in the second list, not the bin.
    /// </summary>
    public static IReadOnlyList<string> SecretsFrom(string? current, string? previous, string? fallback)
    {
        var secrets = new List<string>();

        void Add(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!secrets.Contains(part))
                {
                    secrets.Add(part);
                }
            }
        }

        Add(current);
        Add(previous);
        Add(fallback);

        if (secrets.Count == 0)
        {
            secrets.Add("miyar");
        }

        return secrets;
    }

    private static string ForSecret(string certificateNumber, string? serialNumber, DateTime inspectedAtUtc, string secret)
    {
        var key = Encoding.UTF8.GetBytes(string.IsNullOrWhiteSpace(secret) ? "miyar" : secret);

        // The message is made of what is printed on the certificate itself, so the code can be
        // recomputed years later from the paper and the record, with no state that can drift.
        var message = string.Join(
            '|',
            Normalize(certificateNumber),
            Normalize(serialNumber ?? string.Empty),
            inspectedAtUtc.ToString("yyyyMMdd"));

        using var hmac = new HMACSHA256(key);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));

        var code = new StringBuilder(Length);
        for (var i = 0; i < Length; i++)
        {
            code.Append(Alphabet[hash[i] % Alphabet.Length]);
        }

        return code.ToString();
    }

    private static string Normalize(string value) => value.Trim().ToUpperInvariant();

    private static string Clean(string? value) =>
        (value ?? string.Empty).Trim().ToUpperInvariant().Replace(" ", string.Empty).Replace("-", string.Empty);
}
