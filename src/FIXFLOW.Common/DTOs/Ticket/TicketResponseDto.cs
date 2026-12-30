using FIXFLOW.Common.Enums;

namespace FIXFLOW.Common.DTOs.Ticket;

public class TicketResponseDto
{
    public int TicketId { get; set; }

    public string TicketNumber { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string RequesterUserId { get; set; } = string.Empty;

    public string RequesterName { get; set; } = string.Empty;

    public int TicketCategoryId { get; set; }

    public string TicketCategoryName { get; set; } = string.Empty;

    public int? AssetId { get; set; }

    public string? AssetName { get; set; }

    public string? AssetTag { get; set; }

    public int? LocationId { get; set; }

    public string? BuildingName { get; set; }

    public int SlaPolicyId { get; set; }

    public string SlaPolicyName { get; set; } = string.Empty;

    public TicketPriority Priority { get; set; }

    public TicketStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? FirstRespondedAt { get; set; }

    public DateTime FirstResponseDueAt { get; set; }

    public DateTime ResolutionDueAt { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public DateTime? ClosedAt { get; set; }
    public bool IsOverdue =>
        Status != TicketStatus.Resolved &&
        Status != TicketStatus.Closed &&
        DateTime.UtcNow > ResolutionDueAt;
}