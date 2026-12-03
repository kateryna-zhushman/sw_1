namespace ReceivingSystem.Bll.Dto;

public class AccessDeniedEntryDto
{
    public int Id { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Roles { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
}
