using System;
using System.Collections.Generic;

namespace MonexUp.Infra.Interfaces.AppServices
{
    public interface IJwtTokenAppService
    {
        (string Token, DateTime ExpiresAt) Generate(long userId, string email, string name, IEnumerable<string> roles = null);
    }

    public interface IPasswordHashAppService
    {
        string Hash(string password);
        /// <summary>Retorna (válida, precisa de rehash).</summary>
        (bool Valid, bool NeedsRehash) Verify(string passwordHash, string password);
    }
}
