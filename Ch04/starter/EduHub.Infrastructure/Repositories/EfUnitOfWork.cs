using EduHub.Application.Common;
using EduHub.Domain.Abstractions;
using EduHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EduHub.Infrastructure.Repositories;

// DbContext đã là Unit of Work. Lớp này chỉ che nó sau IUnitOfWork để lớp Application không phụ thuộc EF Core.
public class EfUnitOfWork(EduHubDbContext db) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Hai request trùng nhau chạy đồng thời: unique index chặn lại, trả 409 thay vì 500
            throw new ConflictException("Dữ liệu đã tồn tại.");
        }
    }
}
