using Microsoft.AspNetCore.Identity;
using STI_VoterSystem.Models;

namespace STI_VoterSystem.Services;

public interface IPasswordService
{
    string Hash(string password);
    bool Verify(string hashedPassword, string password);
}

/// <summary>
/// Passwords are never stored in plain text. This service uses ASP.NET Core's
/// PBKDF2 based <see cref="PasswordHasher{TUser}"/> which produces a secure,
/// salted hash (v3 format).
/// </summary>
public class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(null!, password);

    public bool Verify(string hashedPassword, string password)
        => _hasher.VerifyHashedPassword(null!, hashedPassword, password)
           != PasswordVerificationResult.Failed;
}