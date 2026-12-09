using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Support.Dtos;

public class CreateTicketDto
{
    [Required]
    public string Subject { get; set; } = string.Empty;
    [Required]
    public string Category { get; set; } = string.Empty;
    [Required]
    public string Body { get; set; } = string.Empty;
}

public class TicketDto
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public TicketStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class TicketDetailDto
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public TicketStatus Status { get; set; }
    public List<TicketMessageDto> Messages { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class AddTicketMessageDto
{
    [Required]
    public string Body { get; set; } = string.Empty;
}

public class TicketMessageDto
{
    public Guid Id { get; set; }
    public string SenderType { get; set; } = string.Empty;
    public Guid SenderId { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class UpdateTicketStatusDto
{
    public TicketStatus Status { get; set; }
}


/// <summary>Public website contact form (no account needed).</summary>
public class ContactRequestDto
{
    [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
    /// <summary>Email or phone number so we can reply.</summary>
    [Required, MaxLength(200)] public string Contact { get; set; } = string.Empty;
    [Required, MaxLength(50)] public string Topic { get; set; } = string.Empty;
    [Required, MaxLength(4000)] public string Message { get; set; } = string.Empty;
}

public class ContactReceiptDto
{
    public string Reference { get; set; } = string.Empty;
}

public class ContactTrackDto
{
    [Required] public string Reference { get; set; } = string.Empty;
    [Required] public string Contact { get; set; } = string.Empty;
}

public class ContactStatusDto
{
    public string Reference { get; set; } = string.Empty;
    public TicketStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
