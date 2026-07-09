using System.Threading.Tasks;
using Application.DTOs.Auth;

namespace Application.Interfaces;

public interface IIdentityService
{
    Task<bool> RegisterAsync(RegisterRequest request);
    Task<LoginResponse> LoginAsync(LoginRequest request, string ipAddress);
    Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest request, string ipAddress);
    Task<bool> RevokeTokenAsync(string token, string ipAddress);
}
