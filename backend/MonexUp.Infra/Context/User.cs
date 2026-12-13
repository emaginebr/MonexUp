using System;

namespace DB.Infra.Context;

public partial class User
{
    public long UserId { get; set; }

    public string Name { get; set; }

    public string Slug { get; set; }

    public string Email { get; set; }

    public string Phone { get; set; }

    public string IdDocument { get; set; }

    public string PasswordHash { get; set; }

    public bool IsAdmin { get; set; }

    public int FailedLoginCount { get; set; }

    public DateTime? LockoutUntil { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
