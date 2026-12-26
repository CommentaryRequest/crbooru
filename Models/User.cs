using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CRbooru.Models;

public enum UserRole : byte
{
    Member = 1,
    Privileged = 2,
    Builder = 3,
    Moderator = 4,
    Admin = 5,
    System = 99
}

[Index(nameof(Name), IsUnique = true)]
public class User
{
    public const int MAX_USERNAME_LENGTH = 25;
    public const int MIN_USERNAME_LENGTH = 2;
    public const string SYSTEM_USER_NAME = "CRbooruBot";

    public int Id { get; init; }
    [MaxLength(MAX_USERNAME_LENGTH)]
    public required string Name { get; init; }
    public string? PasswordHash { get; set; }
    public UserRole Role { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    public bool IsPrivileged() => Role >= UserRole.Privileged;
    public bool IsBuilder() => Role >= UserRole.Builder;
    public bool IsModerator() => Role >= UserRole.Moderator;
    public bool IsAdmin() => Role == UserRole.Admin;

    public override string ToString() => $"User #{Id} {Name} (role: {Role})";
}
