namespace Tripoley.Data;

public sealed class Account
{
    public const int StartingChips = 1000;

    public Guid Id { get; init; } = Guid.NewGuid();
    public required string ExternalSubject { get; init; }
    public required string Username { get; set; }
    public int ChipBalance { get; set; } = StartingChips;
    public string? Email { get; set; }
    public string? AvatarKey { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
}
