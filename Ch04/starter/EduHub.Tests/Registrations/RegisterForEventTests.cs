using EduHub.Application.Common;
using EduHub.Application.Registrations;
using EduHub.Domain.Abstractions;
using EduHub.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EduHub.Tests.Registrations;

public class RegisterForEventTests
{
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IRegistrationRepository> _registrations = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Event _event = Event.Create("Workshop", Guid.NewGuid(), DateTime.UtcNow.AddDays(1), 2);
    private readonly Guid _memberId = Guid.NewGuid();

    // Mặc định: sự kiện và thành viên tồn tại, chưa đăng ký, còn chỗ. Mỗi test chỉ đổi điều kiện mình cần.
    public RegisterForEventTests()
    {
        _events.Setup(r => r.GetByIdAsync(_event.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_event);
        _registrations.Setup(r => r.MemberExistsAsync(_memberId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    private RegisterForEventCommandHandler CreateHandler() => new(_events.Object, _registrations.Object,
        _uow.Object, NullLogger<RegisterForEventCommandHandler>.Instance);

    private void VerifyNothingSaved()
    {
        _registrations.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Register_Valid_AddsAndSavesOnce()
    {
        var dto = await CreateHandler().HandleAsync(new RegisterForEventCommand(_memberId, _event.Id));

        Assert.Equal(_memberId, dto.MemberId);
        Assert.Equal(_event.Id, dto.EventId);
        Assert.Equal("Pending", dto.Status);
        _registrations.Verify(r => r.Add(It.Is<Registration>(x => x.MemberId == _memberId && x.EventId == _event.Id)), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Register_UnknownEvent_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().HandleAsync(new RegisterForEventCommand(_memberId, Guid.NewGuid())));
        VerifyNothingSaved();
    }

    [Fact]
    public async Task Register_UnknownMember_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateHandler().HandleAsync(new RegisterForEventCommand(Guid.NewGuid(), _event.Id)));
        VerifyNothingSaved();
    }

    [Fact]
    public async Task Register_Duplicate_ThrowsConflict()
    {
        _registrations.Setup(r => r.ExistsAsync(_memberId, _event.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(
            () => CreateHandler().HandleAsync(new RegisterForEventCommand(_memberId, _event.Id)));
        VerifyNothingSaved();
    }

    [Fact]
    public async Task Register_WhenFull_ThrowsBusinessRule()
    {
        _registrations.Setup(r => r.CountActiveByEventIdAsync(_event.Id, It.IsAny<CancellationToken>())).ReturnsAsync(2);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => CreateHandler().HandleAsync(new RegisterForEventCommand(_memberId, _event.Id)));
        VerifyNothingSaved();
    }
}
