using Moq;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.mapper;
using qatu.application.service;
using qatu.application.service.impl;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using qatu.domain.repository;

namespace qatu.tests.unit.application.service;

public class UserServiceImplTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IRoleService> _roleService = new();
    private readonly UserServiceImpl _service;

    public UserServiceImplTests()
    {
        _service = new UserServiceImpl(_userRepository.Object, _roleService.Object, new UserMapper());
    }

    [Fact]
    public async Task RegisterAsync_WithValidData_ReturnsRegisteredUser()
    {
        const string uid = "firebase-uid-1";
        const string email = "test@mail.com";
        var registerDto = CreateValidRequest();
        var savedUser = CreateUser(registerDto, uid, email);

        _userRepository
            .Setup(repository => repository.GetByFirebaseUid(uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuUser?)null);
        _userRepository
            .Setup(repository => repository.SaveAsync(
                It.Is<QatuUser>(user =>
                    user.FirebaseUid == uid &&
                    user.Email == email &&
                    user.Username == registerDto.Username &&
                    user.Name == registerDto.Name),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedUser);

        var result = await _service.RegisterAsync(registerDto, uid, email);

        Assert.Equal(uid, result.FirebaseUid);
        Assert.Equal(email, result.Email);
        Assert.Equal(registerDto.Username, result.Username);
        Assert.Equal(registerDto.Name, result.Name);
        Assert.Equal(UserRole.Customer, result.Role);
        _roleService.Verify(
            service => service.AddNewRoleAsync(uid, UserRole.Customer, It.IsAny<CancellationToken>()),
            Times.Once);
        _userRepository.Verify(
            repository => repository.SaveAsync(It.IsAny<QatuUser>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(UserRole.Customer)]
    [InlineData(UserRole.Salesperson)]
    [InlineData(UserRole.Admin)]
    public async Task RegisterAsync_WithRepeatedUid_PreservesProfileAndSynchronizesPersistedRole(UserRole role)
    {
        const string uid = "already-registered-uid";
        const string email = "registered@mail.com";
        var existingUser = CreateUser(CreateValidRequest(), uid, email);
        existingUser.Role = role;
        var request = new UserRegisterDto { Username = "another-username", Name = "Another Name" };
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;

        _userRepository
            .Setup(repository => repository.GetByFirebaseUid(uid, token))
            .ReturnsAsync(existingUser);

        var result = await _service.RegisterAsync(request, uid, "changed@mail.com", token);

        Assert.Equal(existingUser.FirebaseUid, result.FirebaseUid);
        Assert.Equal(existingUser.Username, result.Username);
        Assert.Equal(existingUser.Name, result.Name);
        Assert.Equal(existingUser.Email, result.Email);
        Assert.Equal(role, result.Role);
        _userRepository.Verify(
            repository => repository.SaveAsync(It.IsAny<QatuUser>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _roleService.Verify(service => service.AddNewRoleAsync(uid, role, token), Times.Once);
        _roleService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RegisterAsync_WhenPersistenceFails_DoesNotAssignRole()
    {
        var request = CreateValidRequest();
        var failure = new InvalidOperationException("Persistence failed");
        _userRepository
            .Setup(repository => repository.SaveAsync(It.IsAny<QatuUser>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(failure);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegisterAsync(request, "firebase-uid-1", "test@mail.com"));

        Assert.Same(failure, exception);
        _roleService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RegisterAsync_AfterRoleSynchronizationFails_RetryReusesSavedUser()
    {
        const string uid = "firebase-uid-1";
        const string email = "test@mail.com";
        var request = CreateValidRequest();
        QatuUser? savedUser = null;
        var failure = new InvalidOperationException("Firebase unavailable");
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        _userRepository
            .Setup(repository => repository.GetByFirebaseUid(uid, token))
            .ReturnsAsync(() => savedUser);
        _userRepository
            .Setup(repository => repository.SaveAsync(It.IsAny<QatuUser>(), token))
            .ReturnsAsync((QatuUser user, CancellationToken _) => savedUser = user);
        _roleService
            .SetupSequence(service => service.AddNewRoleAsync(uid, UserRole.Customer, token))
            .ThrowsAsync(failure)
            .Returns(Task.CompletedTask);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegisterAsync(request, uid, email, token));

        Assert.Same(failure, exception);
        Assert.NotNull(savedUser);
        var result = await _service.RegisterAsync(request, uid, email, token);

        Assert.Equal(savedUser.FirebaseUid, result.FirebaseUid);
        Assert.Equal(savedUser.Username, result.Username);
        Assert.Equal(UserRole.Customer, result.Role);
        _userRepository.Verify(
            repository => repository.SaveAsync(It.IsAny<QatuUser>(), token), Times.Once);
        _roleService.Verify(
            service => service.AddNewRoleAsync(uid, UserRole.Customer, token), Times.Exactly(2));
        _roleService.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("", "Valid name", "Username is mandatory")]
    [InlineData("   ", "Valid name", "Username is mandatory")]
    [InlineData("valid-username", "", "Name is mandatory")]
    [InlineData("valid-username", "   ", "Name is mandatory")]
    public async Task RegisterAsync_WithEmptyRequiredField_ThrowsInvalidStructureException(
        string username,
        string name,
        string expectedMessage)
    {
        var registerDto = new UserRegisterDto
        {
            Username = username,
            Name = name
        };

        var exception = await Assert.ThrowsAsync<InvalidStructureException>(
            () => _service.RegisterAsync(registerDto, "firebase-uid-1", "test@mail.com"));

        Assert.Equal(expectedMessage, exception.Message);
        _userRepository.Verify(
            repository => repository.GetByFirebaseUid(
                It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _userRepository.Verify(
            repository => repository.SaveAsync(It.IsAny<QatuUser>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidEmail_ThrowsInvalidStructureException()
    {
        var registerDto = CreateValidRequest();

        var exception = await Assert.ThrowsAsync<InvalidStructureException>(
            () => _service.RegisterAsync(registerDto, "firebase-uid-1", "invalid-email"));

        Assert.Equal("Invalid email", exception.Message);
        _userRepository.Verify(
            repository => repository.GetByFirebaseUid(
                It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _userRepository.Verify(
            repository => repository.SaveAsync(It.IsAny<QatuUser>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static UserRegisterDto CreateValidRequest()
    {
        return new UserRegisterDto
        {
            Name = "Test User",
            Username = "test-user"
        };
    }

    private static QatuUser CreateUser(UserRegisterDto dto, string uid, string email)
    {
        return new QatuUser
        {
            FirebaseUid = uid,
            Username = dto.Username,
            Name = dto.Name,
            Email = email
        };
    }
}
