using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using Application.DTOs.Auth;
using Application.Interfaces;
using API.Filters;

namespace API.Controllers.v1;

[ApiVersion("1.0")]
public class AuthController : BaseApiController
{
    private readonly IIdentityService _identityService;

    public AuthController(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    [HttpPost("register")]
    [TypeFilter(typeof(ValidationFilterAttribute))]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        await _identityService.RegisterAsync(request);
        return Ok(new { Message = "Registration successful" });
    }

    [HttpPost("login")]
    [TypeFilter(typeof(ValidationFilterAttribute))]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var response = await _identityService.LoginAsync(request, GetIpAddress());
        SetRefreshTokenCookie(response.RefreshToken);
        
        return Ok(new
        {
            response.Username,
            response.Role,
            response.AccessToken
        });
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest? request)
    {
        var token = request?.RefreshToken ?? Request.Cookies["refreshToken"];
        
        if (string.IsNullOrEmpty(token))
            return BadRequest(new { Message = "Token is required" });

        var response = await _identityService.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = token }, GetIpAddress());
        SetRefreshTokenCookie(response.RefreshToken);

        return Ok(new
        {
            response.Username,
            response.Role,
            response.AccessToken
        });
    }

    [HttpPost("revoke-token")]
    public async Task<IActionResult> RevokeToken([FromBody] RefreshTokenRequest? request)
    {
        var token = request?.RefreshToken ?? Request.Cookies["refreshToken"];

        if (string.IsNullOrEmpty(token))
            return BadRequest(new { Message = "Token is required" });

        var result = await _identityService.RevokeTokenAsync(token, GetIpAddress());
        
        if (!result)
            return NotFound(new { Message = "Token not found" });

        Response.Cookies.Delete("refreshToken");
        return Ok(new { Message = "Token revoked successfully" });
    }

    private void SetRefreshTokenCookie(string token)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Expires = System.DateTime.UtcNow.AddDays(7),
            Secure = true,
            SameSite = SameSiteMode.Strict
        };
        Response.Cookies.Append("refreshToken", token, cookieOptions);
    }
}
