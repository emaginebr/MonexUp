using Microsoft.AspNetCore.Http;
using MonexUp.Domain.Exceptions;
using System.Globalization;
using System.Security.Claims;

namespace MonexUp.API.Extensions
{
    /// <summary>Usuário autenticado, extraído das claims do JWT do MonexUp.</summary>
    public sealed class UserSession
    {
        public long UserId { get; init; }
        public string Email { get; init; }
        public string Name { get; init; }
        public bool IsAdmin { get; init; }
    }

    public static class ClaimsPrincipalExtensions
    {
        /// <summary>Id do usuário (claim <c>sub</c>) ou <c>null</c> se não autenticado.</summary>
        public static long? TryGetUserId(this ClaimsPrincipal principal)
        {
            if (principal?.Identity?.IsAuthenticated != true)
                return null;
            var value = principal.FindFirstValue("sub");
            return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var userId) && userId > 0
                ? userId
                : null;
        }

        public static long GetUserId(this ClaimsPrincipal principal) =>
            principal.TryGetUserId() ?? throw new UnauthorizedException();

        public static bool IsAdmin(this ClaimsPrincipal principal) => principal?.IsInRole("admin") == true;

        /// <summary>Sessão do usuário logado (nunca vem do body/query) ou <c>null</c>.</summary>
        public static UserSession GetUserSession(this HttpContext context)
        {
            var user = context?.User;
            var userId = user.TryGetUserId();
            if (userId == null)
                return null;
            return new UserSession
            {
                UserId = userId.Value,
                Email = user.FindFirstValue("email"),
                Name = user.FindFirstValue("name"),
                IsAdmin = user.IsAdmin()
            };
        }
    }
}
