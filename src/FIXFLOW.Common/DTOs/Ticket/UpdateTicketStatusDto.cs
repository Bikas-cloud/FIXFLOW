using System.ComponentModel.DataAnnotations;
using FIXFLOW.Common.Enums;

namespace FIXFLOW.Common.DTOs.Ticket;

public class UpdateTicketStatusDto
{
    [Required]
    public TicketStatus NewStatus { get; set; }

    [Required]
    public string ChangedByUserId { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? ChangeNote { get; set; }
}