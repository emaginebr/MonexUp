using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonexUp.API.Extensions;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.User;
using System.Threading.Tasks;

namespace MonexUp.API.Controllers
{
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IValidator<UserUpdateInfo> _updateValidator;
        private readonly IValidator<ChangePasswordInfo> _changePasswordValidator;

        public UserController(
            IUserService userService,
            IValidator<UserUpdateInfo> updateValidator,
            IValidator<ChangePasswordInfo> changePasswordValidator)
        {
            _userService = userService;
            _updateValidator = updateValidator;
            _changePasswordValidator = changePasswordValidator;
        }

        [HttpPut("update")]
        public async Task<IActionResult> Update([FromBody] UserUpdateInfo info)
        {
            await _updateValidator.ValidateAndThrowMonexUpAsync(info);
            return Ok(await _userService.UpdateAsync(User.GetUserId(), info));
        }

        [HttpPost("changePassword")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordInfo info)
        {
            await _changePasswordValidator.ValidateAndThrowMonexUpAsync(info);
            await _userService.ChangePasswordAsync(User.GetUserId(), info);
            return NoContent();
        }

        /// <summary>Dados públicos do vendedor para os links públicos (sem email, telefone ou documento).</summary>
        [AllowAnonymous]
        [HttpGet("getBySlug/{slug}")]
        public async Task<IActionResult> GetBySlug(string slug)
        {
            var user = await _userService.GetPublicBySlugAsync(slug);
            return user == null ? NotFound() : Ok(user);
        }
    }
}
