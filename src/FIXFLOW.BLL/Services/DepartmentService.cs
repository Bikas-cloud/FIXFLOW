using FIXFLOW.BLL.Interfaces;
using FIXFLOW.BLL.Mapping;
using FIXFLOW.Common.DTOs.Department;
using FIXFLOW.DAL.Data;
using FIXFLOW.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace FIXFLOW.BLL.Services;

public class DepartmentService : IDepartmentService
{
    private readonly AppDbContext _context;

    public DepartmentService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<DepartmentResponseDto>> GetAllAsync()
    {
        var departments = await _context.Departments
            .AsNoTracking()
            .OrderBy(d => d.DepartmentName)
            .ToListAsync();

        return departments.Select(DepartmentMapper.ToResponseDto);
    }

    public async Task<DepartmentResponseDto?> GetByIdAsync(int id)
    {
        var department = await _context.Departments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.DepartmentId == id);

        return department == null
            ? null
            : DepartmentMapper.ToResponseDto(department);
    }

    public async Task<DepartmentResponseDto> CreateAsync(
        CreateDepartmentDto dto)
    {
        var department = DepartmentMapper.ToEntity(dto);

        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        return DepartmentMapper.ToResponseDto(department);
    }

    public async Task<bool> UpdateAsync(
        int id, UpdateDepartmentDto dto)
    {
        var department = await _context.Departments.FindAsync(id);

        if (department == null)
            return false;

        DepartmentMapper.UpdateEntity(department, dto);

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var department = await _context.Departments.FindAsync(id);

        if (department == null)
            return false;

        var hasUsers = await _context.Users
            .AnyAsync(u => u.DepartmentId == id);

        if (hasUsers)
            throw new InvalidOperationException(
                "Cannot delete this department because users are assigned to it.");

        _context.Departments.Remove(department);
        await _context.SaveChangesAsync();
        return true;
    }
}