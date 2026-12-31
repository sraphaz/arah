using Arah.Application.Common;
using Arah.Application.Interfaces;
using Arah.Application.Services;
using Arah.Domain.Stays;
using Arah.Domain.Deliveries;
using Arah.Domain.Users;
using Arah.Infrastructure.InMemory;
using Arah.Infrastructure.Shared.InMemory;
using Moq;
using Xunit;

namespace Arah.Tests.Application;

public sealed class AccountDeletionServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<ITerritoryMembershipRepository> _membershipRepositoryMock;
    private readonly Mock<IFeedRepository> _feedRepositoryMock;
    private readonly Mock<ITerritoryEventRepository> _eventRepositoryMock;
    private readonly Mock<INotificationInboxRepository> _notificationRepositoryMock;
    private readonly Mock<IUserPreferencesRepository> _preferencesRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly AccountDeletionService _service;

    public AccountDeletionServiceTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _membershipRepositoryMock = new Mock<ITerritoryMembershipRepository>();
        _feedRepositoryMock = new Mock<IFeedRepository>();
        _eventRepositoryMock = new Mock<ITerritoryEventRepository>();
        _notificationRepositoryMock = new Mock<INotificationInboxRepository>();
        _preferencesRepositoryMock = new Mock<IUserPreferencesRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _service = new AccountDeletionService(
            _userRepositoryMock.Object,
            _membershipRepositoryMock.Object,
            _feedRepositoryMock.Object,
            _eventRepositoryMock.Object,
            _notificationRepositoryMock.Object,
            _preferencesRepositoryMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task AnonymizeUserDataAsync_WhenUserNotFound_ReturnsFailure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _userRepositoryMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _service.AnonymizeUserDataAsync(userId, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains("not found", result.Error ?? "", StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AnonymizeUserDataAsync_WhenUserExists_AnonymizesPersonalData()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User(
            userId,
            "Test User",
            "test@example.com",
            "123.456.789-00",
            null,
            "1234567890",
            "Test Address",
            "google",
            "external-id",
            false,
            null,
            null,
            null,
            UserIdentityVerificationStatus.Verified,
            DateTime.UtcNow,
            null,
            null,
            null,
            DateTime.UtcNow);

        _userRepositoryMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _preferencesRepositoryMock.Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserPreferences?)null);

        // Act
        var result = await _service.AnonymizeUserDataAsync(userId, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        _userRepositoryMock.Verify(r => r.UpdateAsync(It.Is<User>(u =>
            u.Id == userId &&
            u.Email == null &&
            u.PhoneNumber == null &&
            u.Address == null &&
            u.DisplayName.StartsWith("User_") &&
            u.Cpf == "000.000.000-00"), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AnonymizeUserDataAsync_EndsEveryOpenSession()
    {
        var userId = Guid.NewGuid();
        var user = new User(userId, "Test User", "s@example.com", "123.456.789-00", null, null, null, "password", "s@example.com", DateTime.UtcNow);
        _userRepositoryMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _preferencesRepositoryMock.Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserPreferences?)null);
        var sessions = new InMemoryRefreshTokenStore();
        var (phone, _) = sessions.Issue(userId);
        var service = new AccountDeletionService(_userRepositoryMock.Object, _membershipRepositoryMock.Object, _feedRepositoryMock.Object,
            _eventRepositoryMock.Object, _notificationRepositoryMock.Object, _preferencesRepositoryMock.Object, _unitOfWorkMock.Object,
            refreshTokens: sessions);

        var result = await service.AnonymizeUserDataAsync(userId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(await sessions.ConsumeAsync(phone));
    }

    [Fact]
    public async Task AnonymizeUserDataAsync_RemovesAStayReviewSentWhileItRan()
    {
        var userId = Guid.NewGuid();
        var user = new User(userId, "Test User", "s@example.com", "123.456.789-00", null, null, null, "password", "s@example.com", DateTime.UtcNow);
        _userRepositoryMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _preferencesRepositoryMock.Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserPreferences?)null);
        var reviews = new InMemoryStayReviewRepository(new InMemorySharedStore());
        // A avaliação chega logo antes de a conta ficar como excluída.
        _unitOfWorkMock.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(() => reviews.TryAddAsync(
                new StayReview(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), userId, 5, "Voltaria", DateTime.UtcNow), CancellationToken.None));
        var service = new AccountDeletionService(_userRepositoryMock.Object, _membershipRepositoryMock.Object, _feedRepositoryMock.Object,
            _eventRepositoryMock.Object, _notificationRepositoryMock.Object, _preferencesRepositoryMock.Object, _unitOfWorkMock.Object,
            stayReviews: reviews);

        Assert.True((await service.AnonymizeUserDataAsync(userId, CancellationToken.None)).IsSuccess);
        Assert.Empty(await reviews.ListByAuthorAsync(userId, 0, 10, CancellationToken.None));
    }

    [Fact] // AC-F21-11
    public async Task AnonymizeUserDataAsync_RemovesACourierLocationSentWhileItRan()
    {
        var userId = Guid.NewGuid();
        var user = new User(userId, "Test User", "s@example.com", "123.456.789-00", null, null, null, "password", "s@example.com", DateTime.UtcNow);
        _userRepositoryMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _preferencesRepositoryMock.Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserPreferences?)null);
        var (now, deliveries) = (DateTime.UtcNow, new InMemoryDeliveryRepository(new InMemorySharedStore()));
        var run = new DeliveryRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Padaria", "Casa 4", "Pão", DeliverySize.Small, null,
            DeliveryStatus.PickedUp, userId, now, now, now, now);
        await deliveries.AddRequestAsync(run, CancellationToken.None);
        // A posição chega logo antes de a conta ficar como excluída.
        _unitOfWorkMock.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(() => deliveries.TrySetCourierLocationAsync(run.Id, userId, new CourierLocation(-23.7, -45.6, now), CancellationToken.None));
        var service = new AccountDeletionService(_userRepositoryMock.Object, _membershipRepositoryMock.Object, _feedRepositoryMock.Object,
            _eventRepositoryMock.Object, _notificationRepositoryMock.Object, _preferencesRepositoryMock.Object, _unitOfWorkMock.Object,
            deliveries: deliveries);

        Assert.True((await service.AnonymizeUserDataAsync(userId, CancellationToken.None)).IsSuccess);
        Assert.Null(await deliveries.GetCourierLocationAsync(run.Id, CancellationToken.None));
    }

    [Fact]
    public async Task CanDeleteUserAsync_WhenUserNotFound_ReturnsFailure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _userRepositoryMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _service.CanDeleteUserAsync(userId, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Contains("not found", result.Error ?? "", StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CanDeleteUserAsync_WhenUserExists_ReturnsSuccess()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User(
            userId,
            "Test User",
            "test@example.com",
            "123.456.789-00",
            null,
            null,
            null,
            "google",
            "external-id",
            false,
            null,
            null,
            null,
            UserIdentityVerificationStatus.Unverified,
            null,
            null,
            null,
            null,
            DateTime.UtcNow);

        _userRepositoryMock.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // Act
        var result = await _service.CanDeleteUserAsync(userId, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Value);
    }
}
