namespace GameApi.Models;

public sealed class Account
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public required string AccountCode { get; set; }
    public int Balance { get; set; }
    public int RoleId { get; set; } = 2;
    public Role? Role { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<Character> Characters { get; set; } = new List<Character>();
}
