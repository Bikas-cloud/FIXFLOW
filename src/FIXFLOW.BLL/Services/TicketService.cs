using FIXFLOW.BLL.Interfaces;
using FIXFLOW.BLL.Mapping;
using FIXFLOW.Common.DTOs.Ticket;
using FIXFLOW.DAL.Data;
using FIXFLOW.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using FIXFLOW.Common.Enums;

namespace FIXFLOW.BLL.Services;

public class TicketService : ITicketService
{
    private readonly AppDbContext _context;

    public TicketService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<TicketResponseDto>> GetAllAsync()
    {
        var tickets = await _context.Tickets
            .AsNoTracking()
            .Include(t => t.Requester)
            .Include(t => t.TicketCategory)
            .Include(t => t.Asset)
            .Include(t => t.Location)
            .Include(t => t.SlaPolicy)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        return tickets.Select(TicketMapper.ToResponseDto);
    }
    public async Task<IEnumerable<TicketResponseDto>> GetOverdueAsync()
    {
        var now = DateTime.UtcNow;

        var tickets = await GetTicketQuery()
            .Where(t =>
                t.Status != TicketStatus.Resolved &&
                t.Status != TicketStatus.Closed &&
                t.ResolutionDueAt < now)
            .OrderBy(t => t.ResolutionDueAt)
            .ToListAsync();

        return tickets.Select(TicketMapper.ToResponseDto);
    }

    public async Task<TicketResponseDto?> GetByIdAsync(int id)
    {
        var ticket = await GetTicketQuery()
            .FirstOrDefaultAsync(t => t.TicketId == id);

        return ticket == null
            ? null
            : TicketMapper.ToResponseDto(ticket);
    }

    public async Task<TicketResponseDto> CreateAsync(
        CreateTicketDto dto)
    {
        await ValidateReferencesAsync(
            dto.RequesterUserId,
            dto.TicketCategoryId,
            dto.AssetId,
            dto.LocationId);

        var now = DateTime.UtcNow;

        var slaPolicy = await _context.SlaPolicies
            .FirstOrDefaultAsync(s =>
                s.SlaPolicyId == dto.SlaPolicyId &&
                s.IsActive &&
                s.EffectiveFrom <= now &&
                (s.EffectiveTo == null || s.EffectiveTo >= now));

        if (slaPolicy == null)
            throw new InvalidOperationException(
                "SLA policy not found, inactive, or outside its effective dates.");

        if (slaPolicy.ResolutionTargetMinutes <
            slaPolicy.FirstResponseTargetMinutes)
        {
            throw new InvalidOperationException(
                "SLA resolution target cannot be shorter than first response target.");
        }

        var firstResponseDueAt =
            now.AddMinutes(slaPolicy.FirstResponseTargetMinutes);

        var resolutionDueAt =
            now.AddMinutes(slaPolicy.ResolutionTargetMinutes);

        var ticketNumber =
            $"TKT-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        var ticket = TicketMapper.ToEntity(
            dto,
            ticketNumber,
            now,
            firstResponseDueAt,
            resolutionDueAt);

        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync();

        _context.TicketStatusHistories.Add(new TicketStatusHistory
        {
            TicketId = ticket.TicketId,
            ChangedByUserId = dto.RequesterUserId,
            PreviousStatus = null,
            NewStatus = TicketStatus.Open,
            ChangeNote = "Ticket created.",
            ChangedAt = now
        });

        await _context.SaveChangesAsync();

        var createdTicket = await GetTicketQuery()
            .FirstAsync(t => t.TicketId == ticket.TicketId);

        return TicketMapper.ToResponseDto(createdTicket);
    }

    public async Task<bool> UpdateAsync(
        int id, UpdateTicketDto dto)
    {
        var ticket = await _context.Tickets
            .FirstOrDefaultAsync(t => t.TicketId == id);

        if (ticket == null)
            return false;

        await ValidateReferencesAsync(
            ticket.RequesterUserId,
            dto.TicketCategoryId,
            dto.AssetId,
            dto.LocationId);

        if (ticket.Status is
            FIXFLOW.Common.Enums.TicketStatus.Resolved or
            FIXFLOW.Common.Enums.TicketStatus.Closed)
        {
            throw new InvalidOperationException(
                "Resolved or closed tickets cannot be edited.");
        }

        TicketMapper.UpdateEntity(ticket, dto);

        await _context.SaveChangesAsync();

        return true;
    }
    public async Task<bool> UpdateStatusAsync(int id, UpdateTicketStatusDto dto)
    {
        var ticket = await _context.Tickets
            .FirstOrDefaultAsync(t => t.TicketId == id);

        if (ticket == null)
            return false;

        var userExists = await _context.Users
            .AnyAsync(u => u.Id == dto.ChangedByUserId && u.IsActive);

        if (!userExists)
            throw new InvalidOperationException("User not found or inactive.");

        if (ticket.Status == dto.NewStatus)
            throw new InvalidOperationException("Ticket is already in the selected status.");

        var now = DateTime.UtcNow;
        var previousStatus = ticket.Status;

        ticket.Status = dto.NewStatus;
        ticket.UpdatedAt = now;

        if (ticket.FirstRespondedAt == null &&
            dto.NewStatus is TicketStatus.InProgress or TicketStatus.WaitingForRequester or TicketStatus.Resolved)
        {
            ticket.FirstRespondedAt = now;
        }

        if (dto.NewStatus == TicketStatus.Resolved)
        {
            ticket.ResolvedAt = now;
        }
        else if (dto.NewStatus == TicketStatus.Closed)
        {
            ticket.ResolvedAt ??= now;
            ticket.ClosedAt = now;
        }
        else if (dto.NewStatus == TicketStatus.Reopened)
        {
            ticket.ResolvedAt = null;
            ticket.ClosedAt = null;
        }

        _context.TicketStatusHistories.Add(new TicketStatusHistory
        {
            TicketId = ticket.TicketId,
            ChangedByUserId = dto.ChangedByUserId,
            PreviousStatus = previousStatus,
            NewStatus = dto.NewStatus,
            ChangeNote = dto.ChangeNote,
            ChangedAt = now
        });

        await _context.SaveChangesAsync();
        return true;
    }
    public async Task<bool> DeleteAsync(int id)
    {
        var ticket = await _context.Tickets
            .FirstOrDefaultAsync(t => t.TicketId == id);

        if (ticket == null)
            return false;

        // Preserve tickets that have related history.
        bool hasHistory =
            await _context.TicketAssignments
                .AnyAsync(a => a.TicketId == id) ||
            await _context.TicketComments
                .AnyAsync(c => c.TicketId == id) ||
            await _context.TicketAttachments
                .AnyAsync(a => a.TicketId == id) ||
            await _context.TicketStatusHistories
                .AnyAsync(h => h.TicketId == id) ||
            await _context.AssetMaintenanceRecords
                .AnyAsync(m => m.RelatedTicketId == id);

        if (hasHistory)
            throw new InvalidOperationException(
                "Ticket has related history and cannot be deleted.");

        _context.Tickets.Remove(ticket);

        await _context.SaveChangesAsync();

        return true;
    }

    private IQueryable<Ticket> GetTicketQuery()
    {
        return _context.Tickets
            .AsNoTracking()
            .Include(t => t.Requester)
            .Include(t => t.TicketCategory)
            .Include(t => t.Asset)
            .Include(t => t.Location)
            .Include(t => t.SlaPolicy);
    }

    private async Task ValidateReferencesAsync(
        string requesterUserId,
        int ticketCategoryId,
        int? assetId,
        int? locationId)
    {
        var requesterExists = await _context.Users
            .AnyAsync(u =>
                u.Id == requesterUserId &&
                u.IsActive);

        if (!requesterExists)
            throw new InvalidOperationException(
                "Requester not found or inactive.");

        var categoryExists = await _context.TicketCategories
            .AnyAsync(c => c.TicketCategoryId == ticketCategoryId);

        if (!categoryExists)
            throw new InvalidOperationException(
                "Ticket category not found.");

        if (assetId.HasValue)
        {
            var assetExists = await _context.Assets
                .AnyAsync(a =>
                    a.AssetId == assetId.Value &&
                    a.IsActive);

            if (!assetExists)
                throw new InvalidOperationException(
                    "Asset not found or inactive.");
        }

        if (locationId.HasValue)
        {
            var locationExists = await _context.Locations
                .AnyAsync(l => l.LocationId == locationId.Value);

            if (!locationExists)
                throw new InvalidOperationException(
                    "Location not found.");
        }
    }
}