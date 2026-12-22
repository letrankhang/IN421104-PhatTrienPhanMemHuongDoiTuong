using EduHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Infrastructure.Persistence;

public class EduHubDbContext(DbContextOptions<EduHubDbContext> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Club> Clubs => Set<Club>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Registration> Registrations => Set<Registration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Member>(b =>
        {
            b.ToTable("members");
            b.Property(m => m.StudentId).HasMaxLength(20).IsRequired();
            b.Property(m => m.FullName).HasMaxLength(150).IsRequired();
            b.Property(m => m.Email).HasMaxLength(200).IsRequired();
            b.HasIndex(m => m.StudentId).IsUnique();
            b.HasIndex(m => m.Email).IsUnique();
        });

        modelBuilder.Entity<Club>(b =>
        {
            b.ToTable("clubs");
            b.Property(c => c.Name).HasMaxLength(150).IsRequired();
            b.Property(c => c.Description).HasMaxLength(1000);
        });

        modelBuilder.Entity<Event>(b =>
        {
            b.ToTable("events");
            b.Property(e => e.Name).HasMaxLength(200).IsRequired();
            b.Property(e => e.Description).HasMaxLength(2000);
            b.Property(e => e.Location).HasMaxLength(200);
            b.Property(e => e.Capacity).HasDefaultValue(100);
            b.HasOne<Club>().WithMany().HasForeignKey(e => e.ClubId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Registration>(b =>
        {
            b.ToTable("registrations");
            b.Property(r => r.Status).HasMaxLength(20).IsRequired();
            b.HasOne<Member>().WithMany().HasForeignKey(r => r.MemberId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Event>().WithMany().HasForeignKey(r => r.EventId).OnDelete(DeleteBehavior.Cascade);
            // Một thành viên chỉ có một dòng đăng ký cho mỗi sự kiện
            b.HasIndex(r => new { r.MemberId, r.EventId }).IsUnique();
        });
    }

    // Chỉ seed khi bảng Clubs còn trống nên chạy lại nhiều lần không bị nhân đôi.
    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await Clubs.AnyAsync(ct)) return;

        var tech = Club.Create("CLB Lập trình", "Học và thực hành phát triển phần mềm");
        var english = Club.Create("CLB Tiếng Anh", "Luyện giao tiếp tiếng Anh hằng tuần");
        var music = Club.Create("CLB Âm nhạc", "Giao lưu và biểu diễn âm nhạc");
        Clubs.AddRange(tech, english, music);

        Events.AddRange(
            Event.Create("Workshop EF Core", tech.Id, DateTime.UtcNow.AddDays(14), 50,
                "Làm quen EF Core và PostgreSQL", "Phòng A101"),
            // Sức chứa 2 để demo trường hợp sự kiện đầy
            Event.Create("English Speaking Day", english.Id, DateTime.UtcNow.AddDays(21), 2,
                "Luyện nói theo nhóm nhỏ", "Phòng B202"));

        Members.AddRange(
            Member.Create("SV001", "Nguyễn Văn An", "an.nguyen@example.com"),
            Member.Create("SV002", "Trần Thị Bình", "binh.tran@example.com"),
            Member.Create("SV003", "Lê Minh Châu", "chau.le@example.com"));

        await SaveChangesAsync(ct);
    }
}
