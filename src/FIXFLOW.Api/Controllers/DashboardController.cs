using FIXFLOW.Common.DTOs.Dashboard;
using FIXFLOW.Common.Enums;
using FIXFLOW.DAL.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FIXFLOW.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary()
    {
        var now = DateTime.UtcNow;

        var totalTickets = await _context.Tickets.CountAsync();
        var openTickets = await _context.Tickets
            .CountAsync(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.Reopened);
        var inProgressTickets = await _context.Tickets
            .CountAsync(t => t.Status == TicketStatus.InProgress || t.Status == TicketStatus.Assigned || t.Status == TicketStatus.WaitingForRequester);
        var resolvedTickets = await _context.Tickets
            .CountAsync(t => t.Status == TicketStatus.Resolved);
        var closedTickets = await _context.Tickets
            .CountAsync(t => t.Status == TicketStatus.Closed);
        var overdueTickets = await _context.Tickets
            .CountAsync(t =>
                t.Status != TicketStatus.Resolved &&
                t.Status != TicketStatus.Closed &&
                t.ResolutionDueAt < now);

        var totalAssets = await _context.Assets.CountAsync();
        var activeTechnicians = await _context.Technicians
            .CountAsync(t => t.User.IsActive);

        var ticketsByCategory = await _context.Tickets
            .AsNoTracking()
            .GroupBy(t => t.TicketCategory.CategoryName)
            .Select(g => new ChartCountItemDto
            {
                Label = g.Key,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        var assetsByConditionRaw = await _context.Assets
            .AsNoTracking()
            .GroupBy(a => a.Condition)
            .Select(g => new
            {
                Condition = g.Key,
                Count = g.Count()
            })
            .ToListAsync();

        var assetsByCondition = assetsByConditionRaw
            .Select(x => new ChartCountItemDto
            {
                Label = x.Condition.ToString(),
                Count = x.Count
            })
            .ToList();

        var technicianWorkload = await _context.Technicians
            .AsNoTracking()
            .Select(t => new ChartCountItemDto
            {
                Label = $"{t.EmployeeCode} - {t.User.FullName}",
                Count = _context.TicketAssignments.Count(a =>
                    a.TechnicianId == t.TechnicianId &&
                    a.UnassignedAt == null &&
                    a.Ticket.Status != TicketStatus.Resolved &&
                    a.Ticket.Status != TicketStatus.Closed)
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        var summary = new DashboardSummaryDto
        {
            TotalTickets = totalTickets,
            OpenTickets = openTickets,
            InProgressTickets = inProgressTickets,
            ResolvedTickets = resolvedTickets,
            ClosedTickets = closedTickets,
            OverdueTickets = overdueTickets,
            TotalAssets = totalAssets,
            ActiveTechnicians = activeTechnicians,
            TicketsByCategory = ticketsByCategory,
            AssetsByCondition = assetsByCondition,
            TechnicianActiveWorkload = technicianWorkload
        };

        return Ok(summary);
    }
}