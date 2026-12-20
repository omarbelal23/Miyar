namespace Miyar.Application.Abstractions;

/// <summary>
/// Encrypts a value before it is written to the database, so a stored SMTP password is not
/// readable in the database file. Implemented with the host's data protection keys.
/// </summary>
public interface ISecretProtector
{
    string Protect(string plainText);

    string Unprotect(string protectedText);
}
