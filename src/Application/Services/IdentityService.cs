using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Application.DTOs.Auth;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace Application.Services;

public class IdentityService : IIdentityService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly IDateTime _dateTime;

    public IdentityService(IUnitOfWork unitOfWork, ITokenService tokenService, IDateTime dateTime)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _dateTime = dateTime;
    }

    public async Task<bool> RegisterAsync(RegisterRequest request)
    {
        var existingUser = await _unitOfWork.Users.GetByUsernameAsync(request.Username);
        if (existingUser != null)
            throw new ValidationException($"Username '{request.Username}' is already taken.");

        if (!Enum.TryParse<UserRole>(request.Role, true, out var role))
        {
            role = UserRole.User;
        }

        var passwordHash = HashPassword(request.Password);
        var user = new User
        {
            Username = request.Username,
            PasswordHash = passwordHash,
            Role = role
        };

        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, string ipAddress)
    {
        var user = await _unitOfWork.Users.GetByUserWithRefreshTokensAsync(request.Username);
        if (user == null || !VerifyPassword(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid username or password.");

        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken(ipAddress);

        // Remove expired refresh tokens to keep database compact
        var expiredTokens = user.RefreshTokens.Where(t => t.IsExpired).ToList();
        foreach (var expired in expiredTokens)
        {
            user.RefreshTokens.Remove(expired);
        }

        user.RefreshTokens.Add(refreshToken);
        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync();

        return new LoginResponse
        {
            Username = user.Username,
            Role = user.Role.ToString(),
            AccessToken = accessToken,
            RefreshToken = refreshToken.Token
        };
    }

    public async Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest request, string ipAddress)
    {
        var user = await _unitOfWork.Users.GetUserByRefreshTokenAsync(request.RefreshToken);
        if (user == null)
            throw new UnauthorizedException("Invalid refresh token.");

        var refreshToken = user.RefreshTokens.Single(x => x.Token == request.RefreshToken);

        // Token Reuse Attack Protection: if a revoked token is sent, someone might have intercepted it!
        // Revoke all active tokens for this user.
        if (refreshToken.RevokedOn != null)
        {
            foreach (var activeToken in user.RefreshTokens.Where(t => t.IsActive))
            {
                activeToken.RevokedOn = _dateTime.UtcNow;
                activeToken.RevokedByIp = ipAddress;
                activeToken.ReplacedByToken = "Compromised - Chain Revoked";
            }
            _unitOfWork.Users.Update(user);
            await _unitOfWork.SaveChangesAsync();
            throw new UnauthorizedException("Invalid refresh token. Revoking all active sessions due to potential compromise.");
        }

        if (refreshToken.IsExpired)
            throw new UnauthorizedException("Expired refresh token.");

        // Rotate Refresh Token
        var newRefreshToken = _tokenService.GenerateRefreshToken(ipAddress);
        refreshToken.RevokedOn = _dateTime.UtcNow;
        refreshToken.RevokedByIp = ipAddress;
        refreshToken.ReplacedByToken = newRefreshToken.Token;

        user.RefreshTokens.Add(newRefreshToken);
        
        // Clean up old revoked and expired tokens
        var expiredTokens = user.RefreshTokens.Where(t => t.IsExpired && t.RevokedOn != null).ToList();
        foreach (var expired in expiredTokens)
        {
            user.RefreshTokens.Remove(expired);
        }

        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync();

        var newAccessToken = _tokenService.GenerateAccessToken(user);

        return new LoginResponse
        {
            Username = user.Username,
            Role = user.Role.ToString(),
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken.Token
        };
    }

    public async Task<bool> RevokeTokenAsync(string token, string ipAddress)
    {
        var user = await _unitOfWork.Users.GetUserByRefreshTokenAsync(token);
        if (user == null)
            return false;

        var refreshToken = user.RefreshTokens.Single(x => x.Token == token);

        if (!refreshToken.IsActive)
            return false;

        refreshToken.RevokedOn = _dateTime.UtcNow;
        refreshToken.RevokedByIp = ipAddress;

        _unitOfWork.Users.Update(user);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    // Cryptographically secure password hashing (Rfc2898 PBKDF2)
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100000;
    private static readonly HashAlgorithmName HashAlgorithm = HashAlgorithmName.SHA256;

    private static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            Iterations,
            HashAlgorithm,
            KeySize);

        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string hashedPassword)
    {
        var parts = hashedPassword.Split('.', 2);
        if (parts.Length != 2) return false;

        var salt = Convert.FromBase64String(parts[0]);
        var hash = Convert.FromBase64String(parts[1]);

        var inputHash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            Iterations,
            HashAlgorithm,
            KeySize);

        return CryptographicOperations.FixedTimeEquals(hash, inputHash);
    }
}
