using MonexUp.DTO.User;
using System;
using System.Text.Json.Serialization;

namespace MonexUp.DTO.Auth
{
    public class RegisterInfo
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }
        [JsonPropertyName("email")]
        public string Email { get; set; }
        [JsonPropertyName("phone")]
        public string Phone { get; set; }
        [JsonPropertyName("idDocument")]
        public string IdDocument { get; set; }
        [JsonPropertyName("password")]
        public string Password { get; set; }
    }

    public class LoginInfo
    {
        [JsonPropertyName("email")]
        public string Email { get; set; }
        [JsonPropertyName("password")]
        public string Password { get; set; }
    }

    public class AuthResult
    {
        [JsonPropertyName("token")]
        public string Token { get; set; }
        [JsonPropertyName("expiresAt")]
        public DateTime ExpiresAt { get; set; }
        [JsonPropertyName("user")]
        public UserInfo User { get; set; }
    }
}
