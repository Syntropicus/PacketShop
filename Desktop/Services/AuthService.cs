using System;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Desktop.Data;
using Desktop.Models;

namespace Desktop.Services;

public sealed class AuthService
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int CurrentIterations = 100_000;
    private const int MaxParsedIterations = 10_000_000;
    
    private UserRepository _userRepository;

    public AuthService(UserRepository userRepository)
    {
        _userRepository = userRepository ??
                          throw new ArgumentNullException(nameof(userRepository));
    }

    public async Task<bool> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return false;
        
        UserAuth? user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user == null)
            return false;
        
        return VerifyPassword(password, user.PasswordHash);
    }

    public static string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            CurrentIterations,
            HashAlgorithmName.SHA256,
            KeySize
            );

        return $"{CurrentIterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password))
            return false;
        
        if(!TryParseStoredHash(storedHash, out int iterations, out byte[] salt, out byte[] expectedHash))
            return false;
        
        byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256, 
            expectedHash.Length
            );
        
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    private static bool TryParseStoredHash(
        string storedHash,
        out int iterations,
        out byte[] salt,
        out byte[] expectedHash
        )
    {
        iterations = 0;
        salt = [];
        expectedHash = [];
        
        if (string.IsNullOrWhiteSpace(storedHash)) 
            return false;
        
        string[] parts = storedHash.Split('.');
        
        if (parts.Length != 3) 
            return false;

        if (string.IsNullOrEmpty(parts[0]) ||
            string.IsNullOrEmpty(parts[1]) ||
            string.IsNullOrEmpty(parts[2]))
        {
            return false;
        }

        if (!int.TryParse(parts[0], out int parsedIterations)) 
            return false;

        if (parsedIterations is <= 0 or > MaxParsedIterations) 
            return false;
        
        try
        {
            salt = Convert.FromBase64String(parts[1]);
            expectedHash = Convert.FromBase64String(parts[2]);
        }
        catch (FormatException)
        {
            return false;
        }
        
        if (salt.Length != SaltSize || expectedHash.Length != KeySize) 
            return false;

        iterations = parsedIterations;
        return true;
    }
}