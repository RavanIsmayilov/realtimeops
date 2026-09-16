using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Identity;
using RealtimeOps.Infrastructure.Identity;
using RealtimeOps.Infrastructure.Security;

namespace RealtimeOps.Api.Controllers;

public class AuthController : ApiControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenService _tokenService;
    private readonly IUserProfileService _profileService;
    private readonly JwtOptions _jwtOptions;

    public AuthController(UserManager<ApplicationUser> userManager, JwtTokenService tokenService,
        IUserProfileService profileService, Microsoft.Extensions.Options.IOptions<JwtOptions> jwtOptions)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _profileService = profileService;
        _jwtOptions = jwtOptions.Value;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResultDto>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = request.Email, Email = request.Email, DisplayName = request.DisplayName };
        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return Problem(detail: string.Join(" ", result.Errors.Select(e => e.Description)), statusCode: StatusCodes.Status400BadRequest);

        await _profileService.EnsureProfileExistsAsync(user.Id, request.Email, request.DisplayName, cancellationToken);

        var confirmationToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        return Ok(new { user.Id, ConfirmationToken = confirmationToken, Message = "Registration succeeded. Confirm your email to sign in." });
    }

    [HttpPost("confirm-email")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request)
    {
        var user = await _userManager.FindByIdAsync(request.UserId);
        if (user is null) return NotFound();

        var result = await _userManager.ConfirmEmailAsync(user, request.Token);
        return result.Succeeded ? NoContent() : Problem(detail: "Invalid or expired confirmation token.", statusCode: StatusCodes.Status400BadRequest);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResultDto>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
            return Problem(detail: "Invalid email or password.", statusCode: StatusCodes.Status401Unauthorized);

        if (!await _userManager.IsEmailConfirmedAsync(user))
            return Problem(detail: "Email not confirmed.", statusCode: StatusCodes.Status401Unauthorized);

        var profile = await _profileService.GetAsync(user.Id, cancellationToken);
        var token = _tokenService.CreateToken(user);

        return Ok(new AuthResultDto(token, DateTimeOffset.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes), profile.Value));
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null) return NoContent();

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        return Ok(new { ResetToken = token });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null) return Problem(detail: "Invalid request.", statusCode: StatusCodes.Status400BadRequest);

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        return result.Succeeded ? NoContent() : Problem(detail: string.Join(" ", result.Errors.Select(e => e.Description)), statusCode: StatusCodes.Status400BadRequest);
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await _userManager.FindByIdAsync(CurrentUserId.ToString());
        if (user is null) return NotFound();

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        return result.Succeeded ? NoContent() : Problem(detail: string.Join(" ", result.Errors.Select(e => e.Description)), statusCode: StatusCodes.Status400BadRequest);
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken cancellationToken) =>
        FromResult(await _profileService.GetAsync(CurrentUserId, cancellationToken));

    [HttpPut("me")]
    public async Task<ActionResult<UserProfileDto>> UpdateMe(UpdateUserProfileRequest request, CancellationToken cancellationToken) =>
        FromResult(await _profileService.UpdateAsync(CurrentUserId, request, cancellationToken));
}
