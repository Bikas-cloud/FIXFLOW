using FIXFLOW.Common.DTOs.Ticket;

namespace FIXFLOW.BLL.Interfaces;

public interface ITicketService
{
    Task<IEnumerable<TicketResponseDto>> GetAllAsync();

    Task<IEnumerable<TicketResponseDto>> GetOverdueAsync();

    Task<TicketResponseDto?> GetByIdAsync(int id);

    Task<TicketResponseDto> CreateAsync(CreateTicketDto dto);

    Task<bool> UpdateAsync(int id, UpdateTicketDto dto);

    Task<bool> UpdateStatusAsync(int id, UpdateTicketStatusDto dto);

    Task<bool> DeleteAsync(int id);
}