using FIXFLOW.BLL.Interfaces;
using FIXFLOW.Common.DTOs.Ticket;
using Microsoft.AspNetCore.Mvc;

namespace FIXFLOW.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TicketsController : ControllerBase
{
    private readonly ITicketService _service;

    public TicketsController(ITicketService service)
    {
        _service = service;
    }

    // GET: api/Tickets
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TicketResponseDto>>> GetAll()
    {
        var tickets = await _service.GetAllAsync();
        return Ok(tickets);
    }

    // GET: api/Tickets/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TicketResponseDto>> GetById(int id)
    {
        var ticket = await _service.GetByIdAsync(id);

        if (ticket == null)
            return NotFound(new { message = "Ticket not found." });

        return Ok(ticket);
    }

    // POST: api/Tickets
    [HttpPost]
    public async Task<ActionResult<TicketResponseDto>> Create(
        CreateTicketDto dto)
    {
        try
        {
            var ticket = await _service.CreateAsync(dto);

            return CreatedAtAction(
                nameof(GetById),
                new { id = ticket.TicketId },
                ticket);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PUT: api/Tickets/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id, UpdateTicketDto dto)
    {
        try
        {
            var updated = await _service.UpdateAsync(id, dto);

            if (!updated)
                return NotFound(new { message = "Ticket not found." });

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // DELETE: api/Tickets/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var deleted = await _service.DeleteAsync(id);

            if (!deleted)
                return NotFound(new { message = "Ticket not found." });

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}