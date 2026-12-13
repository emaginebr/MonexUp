using System.Text.Json.Serialization;

namespace MonexUp.DTO.User
{
    /// <summary>Conta do usuário exposta pela API. Nunca contém senha ou hash.</summary>
    public class UserInfo
    {
        [JsonPropertyName("userId")]
        public long UserId { get; set; }
        [JsonPropertyName("name")]
        public string Name { get; set; }
        [JsonPropertyName("slug")]
        public string Slug { get; set; }
        [JsonPropertyName("email")]
        public string Email { get; set; }
        [JsonPropertyName("phone")]
        public string Phone { get; set; }
        [JsonPropertyName("idDocument")]
        public string IdDocument { get; set; }
        [JsonPropertyName("isAdmin")]
        public bool IsAdmin { get; set; }
        /// <summary>Sem foto de perfil nesta versão: sempre null.</summary>
        [JsonPropertyName("imageUrl")]
        public string ImageUrl { get; set; }
    }

    /// <summary>Dados públicos de um vendedor (links públicos).</summary>
    public class UserPublicInfo
    {
        [JsonPropertyName("userId")]
        public long UserId { get; set; }
        [JsonPropertyName("name")]
        public string Name { get; set; }
        [JsonPropertyName("slug")]
        public string Slug { get; set; }
        [JsonPropertyName("imageUrl")]
        public string ImageUrl { get; set; }
    }

    public class UserUpdateInfo
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }
        [JsonPropertyName("slug")]
        public string Slug { get; set; }
        [JsonPropertyName("phone")]
        public string Phone { get; set; }
        [JsonPropertyName("idDocument")]
        public string IdDocument { get; set; }
    }

    public class ChangePasswordInfo
    {
        [JsonPropertyName("currentPassword")]
        public string CurrentPassword { get; set; }
        [JsonPropertyName("newPassword")]
        public string NewPassword { get; set; }
    }
}
