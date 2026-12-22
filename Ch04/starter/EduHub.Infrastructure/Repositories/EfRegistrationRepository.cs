using EduHub.Domain.Abstractions;
using EduHub.Domain.Entities;
using EduHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Infrastructure.Repositories;

public class EfRegistrationRepository(EduHubDbContext db) : IRegistrationRepository
{
    public Task<bool> MemberExistsAsync(Guid memberId, CancellationToken ct = default)
        => db.Members.AnyAsync(m => m.Id == memberId, ct);

    // Đếm đăng ký còn hiệu lực của sự kiện (Status khác "Cancelled")
    public Task<int> CountActiveByEventIdAsync(Guid eventId, CancellationToken ct = default)
        => db.Registrations.CountAsync(r => r.EventId == eventId && r.Status != "Cancelled", ct);

    // Tính cả đăng ký đã hủy, vì unique index (MemberId, EventId) chỉ cho phép một dòng
    public Task<bool> ExistsAsync(Guid memberId, Guid eventId, CancellationToken ct = default)
        => db.Registrations.AnyAsync(r => r.MemberId == memberId && r.EventId == eventId, ct);

    public Task<Registration?> GetAsync(Guid eventId, Guid registrationId, CancellationToken ct = default)
        => db.Registrations.FirstOrDefaultAsync(r => r.Id == registrationId && r.EventId == eventId, ct);

    public async Task<IReadOnlyList<RegistrationWithMember>> GetByEventAsync(Guid eventId, CancellationToken ct = default)
        => await db.Registrations.AsNoTracking()
            .Where(r => r.EventId == eventId)
            .OrderBy(r => r.RegisteredAt)
            .Join(db.Members, r => r.MemberId, m => m.Id, (r, m) => new RegistrationWithMember(r, m))
            .ToListAsync(ct);

    public void Add(Registration registration) => db.Registrations.Add(registration);
}
