using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MonexUp.API.Extensions;
using MonexUp.Application;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Auth;
using System.Threading.Tasks;

namespace MonexUp.API.Controllers
{
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IValidator<RegisterInfo> _registerValidator;
        private readonly IValidator<LoginInfo> _loginValidator;

        public AuthController(
            IAuthService authService,
            IValidator<RegisterInfo> registerValidator,
            IValidator<LoginInfo> loginValidator)
        {
            _authService = authService;
            _registerValidator = registerValidator;
            _loginValidator = loginValidator;
        }

        [AllowAnonymous]
        [EnableRateLimiting(Initializer.AUTH_RATE_LIMIT_POLICY)]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterInfo info)
        {
            await _registerValidator.ValidateAndThrowMonexUpAsync(info);
            return StatusCode(StatusCodes.Status201Created, await _authService.RegisterAsync(info));
        }

        [AllowAnonymous]
        [EnableRateLimiting(Initializer.AUTH_RATE_LIMIT_POLICY)]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginInfo info)
        {
            await _loginValidator.ValidateAndThrowMonexUpAsync(info);
            return Ok(await _authService.LoginAsync(info));
        }

        [HttpGet("me")]
        public async Task<IActionResult> Me() =>
            Ok(await _authService.GetMeAsync(User.GetUserId()));
    }
}
