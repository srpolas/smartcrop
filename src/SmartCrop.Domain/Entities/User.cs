using System.ComponentModel.DataAnnotations;

namespace SmartCrop.Domain.Entities;

public class User
{
    public int Id { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<StudentPhoto> Photos { get; set; } = new List<StudentPhoto>();
}
