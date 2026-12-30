using FIXFLOW.BLL.Interfaces;
using FIXFLOW.BLL.Mapping;
using FIXFLOW.Common.DTOs.TicketAssignment;
using FIXFLOW.Common.Enums;
using FIXFLOW.DAL.Data;
using FIXFLOW.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace FIXFLOW.BLL.Services;

public class TicketAssignmentService : ITicketAssignmentService
{
    private readonly AppDbContext _context;

    public TicketAssignmentService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<TicketAssignmentResponseDto>> GetAllAsync()
    {
        var assignments = await GetAssignmentQuery()
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync();

        return assignments.Select(
            TicketAssignmentMapper.ToResponseDto);
    }

    public async Task<TicketAssignmentResponseDto?> GetByIdAsync(int id)
    {
        var assignment = await GetAssignmentQuery()
            .FirstOrDefaultAsync(a => a.AssignmentId == id);

        return assignment == null
            ? null
            : TicketAssignmentMapper.ToResponseDto(assignment);
    }

    public async Task<TicketAssignmentResponseDto> CreateAsync(
        CreateTicketAssignmentDto dto)
    {
        var ticket = await _context.Tickets
            .FirstOrDefaultAsync(t => t.TicketId == dto.TicketId);

        if (ticket == null)
            throw new InvalidOperationException("Ticket not found.");

        if (ticket.Status == TicketStatus.Resolved ||
            ticket.Status == TicketStatus.Closed)
        {
            throw new InvalidOperationException(
                "A resolved or closed ticket cannot be assigned.");
        }

        var alreadyAssigned = await _context.TicketAssignments
            .AnyAsync(a =>
                a.TicketId == dto.TicketId &&
                a.UnassignedAt == null);

        if (alreadyAssigned)
            throw new InvalidOperationException(
                "This ticket already has an active assignment. Unassign the current technician first.");

        var technician = await _context.Technicians
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TechnicianId == dto.TechnicianId);

        if (technician == null || !technician.User.IsActive)
            throw new InvalidOperationException(
                "Technician not found or inactive.");

        if (technician.AvailabilityStatus ==
            TechnicianAvailabilityStatus.Unavailable)
        {
            throw new InvalidOperationException(
                "Technician is currently unavailable.");
        }

        var assignedByExists = await _context.Users
            .AnyAsync(u =>
                u.Id == dto.AssignedByUserId &&
                u.IsActive);

        if (!assignedByExists)
            throw new InvalidOperationException(
                "Assigning user not found or inactive.");

        var assignment = TicketAssignmentMapper.ToEntity(dto);

        _context.TicketAssignments.Add(assignment);
        var now = DateTime.UtcNow;
        if (ticket.Status == TicketStatus.Open || ticket.Status == TicketStatus.Reopened)
        {
            var previousStatus = ticket.Status;
            ticket.Status = TicketStatus.Assigned;
            ticket.UpdatedAt = now;

            _context.TicketStatusHistories.Add(new TicketStatusHistory
            {
                TicketId = ticket.TicketId,
                ChangedByUserId = dto.AssignedByUserId,
                PreviousStatus = previousStatus,
                NewStatus = TicketStatus.Assigned,
                ChangeNote = dto.AssignmentNote ?? "Technician assigned.",
                ChangedAt = now
            });
        }
        await _context.SaveChangesAsync();

        var createdAssignment = await GetAssignmentQuery()
            .FirstAsync(a => a.AssignmentId == assignment.AssignmentId);

        return TicketAssignmentMapper.ToResponseDto(createdAssignment);

    }

    public async Task<bool> UpdateAsync(
        int id, UpdateTicketAssignmentDto dto)
    {
        var assignment = await _context.TicketAssignments
            .FirstOrDefaultAsync(a =>
                a.AssignmentId == id &&
                a.UnassignedAt == null);

        if (assignment == null)
            return false;

        TicketAssignmentMapper.UpdateEntity(assignment, dto);

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> UnassignAsync(int id)
    {
        var assignment = await _context.TicketAssignments
            .FirstOrDefaultAsync(a => a.AssignmentId == id);

        if (assignment == null)
            return false;

        if (assignment.UnassignedAt != null)
            throw new InvalidOperationException(
                "This assignment has already been unassigned.");

        assignment.UnassignedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return true;
    }

    private IQueryable<TicketAssignment> GetAssignmentQuery()
    {
        return _context.TicketAssignments
            .AsNoTracking()
            .Include(a => a.Ticket)
            .Include(a => a.Technician)
                .ThenInclude(t => t.User)
            .Include(a => a.AssignedByUser);
    }
}