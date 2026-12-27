
using Admosa.Api.Services;
using Admosa.Domain.Enums;
using Admosa.Infrastructure.Files;
using Admosa.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations;

namespace Admosa.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AuditLogService _auditLogService;

    public AuthController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        AuditLogService auditLogService)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _auditLogService = auditLogService;
    }

    // ==========================================
    // INICIAR SESIÓN
    // ==========================================

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request)
    {
        var ipAddress = ClientIpAddressResolver.GetAuditClientIp(HttpContext);

        var user = await _userManager.FindByEmailAsync(
            request.Email);

        if (user is null)
        {
            await _auditLogService.RegisterAsync(
                null,
                request.Email,
                AuditAction.LoginFailed,
                ipAddress);

            return Unauthorized(new
            {
                message = "Correo o contraseña incorrectos."
            });
        }

        if (!user.IsActive)
        {
            await _auditLogService.RegisterAsync(
                user.Id,
                user.FullName,
                AuditAction.AccessDenied,
                ipAddress);

            return Unauthorized(new
            {
                message = "La cuenta está desactivada."
            });
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            request.Password,
            request.RememberMe,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            await _auditLogService.RegisterAsync(
                user.Id,
                user.FullName,
                AuditAction.LoginFailed,
                ipAddress);

            if (result.IsLockedOut)
            {
                return Unauthorized(new
                {
                    message = "La cuenta está bloqueada temporalmente."
                });
            }

            return Unauthorized(new
            {
                message = "Correo o contraseña incorrectos."
            });
        }

        await _auditLogService.RegisterAsync(
            user.Id,
            user.FullName,
            AuditAction.LoginSuccess,
            ipAddress);

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new
        {
            message = "Inicio de sesión exitoso.",
            user = new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.AreaId,
                Role = roles.FirstOrDefault()
            }
        });
    }

    // ==========================================
    // CONSULTAR USUARIO AUTENTICADO
    // ==========================================

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetCurrentUser()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null || !user.IsActive)
            return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new
        {
            user.Id,
            user.FullName,
            user.Email,
            user.AreaId,
            Role = roles.FirstOrDefault()
        });
    }

    // ==========================================
    // CERRAR SESIÓN
    // ==========================================

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is not null)
        {
            await _auditLogService.RegisterAsync(
                user.Id,
                user.FullName,
                AuditAction.Logout,
                ClientIpAddressResolver.GetAuditClientIp(HttpContext));
        }

        await _signInManager.SignOutAsync();

        return Ok(new
        {
            message = "Sesión cerrada correctamente."
        });
    }

    // ==========================================
    // MODELO DE SOLICITUD
    // ==========================================

    public class LoginRequest
    {
        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo electrónico no tiene un formato válido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}
