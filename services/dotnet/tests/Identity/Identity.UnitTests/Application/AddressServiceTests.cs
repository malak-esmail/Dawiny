using FluentAssertions;
using Identity.Application.Abstractions;
using Identity.Application.Features.Addresses.DTOs;
using Identity.Application.Features.Addresses.Services;
using Identity.Domain.Entities;
using NSubstitute;
using Xunit;

namespace Identity.UnitTests.Application;

public sealed class AddressServiceTests
{
    private readonly IAddressRepository _addrRepo = Substitute.For<IAddressRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task CreateAddressAsync_WhenFirstAddress_ShouldAutomaticallyBeDefault()
    {
        var userId = Guid.NewGuid();
        _addrRepo.GetByUserIdAsync(userId, Arg.Any<CancellationToken>()).Returns(Array.Empty<UserAddress>());

        var sut = new AddressService(_addrRepo, _uow);

        var result = await sut.CreateAsync(
            userId,
            new CreateAddressRequest("123 St", 31.2, 29.9, "B1", "1", "2", "Main", null, IsDefault: false));

        result.IsSuccess.Should().BeTrue();
        result.Value.IsDefault.Should().BeTrue();
    }

    [Fact]
    public async Task SetDefaultAddressAsync_ShouldSwitchDefaultToTarget()
    {
        var userId = Guid.NewGuid();
        var addr1 = UserAddress.Create(userId, "Addr 1", 31.2, 29.9, "B1", "1", "1", "S1", null, true);
        var addr2 = UserAddress.Create(userId, "Addr 2", 31.3, 29.8, "B2", "2", "2", "S2", null, false);
        _addrRepo.GetByUserIdAsync(userId, Arg.Any<CancellationToken>()).Returns(new[] { addr1, addr2 });

        var sut = new AddressService(_addrRepo, _uow);

        var result = await sut.SetDefaultAsync(userId, addr2.Id);

        result.IsSuccess.Should().BeTrue();
        addr1.IsDefault.Should().BeFalse();
        addr2.IsDefault.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAddressAsync_WhenDeletingDefault_ShouldPromoteNextAddress()
    {
        var userId = Guid.NewGuid();
        var first = UserAddress.Create(userId, "Addr 1", 31.2, 29.9, "B1", "1", "1", "S1", null, true);
        var second = UserAddress.Create(userId, "Addr 2", 31.3, 29.8, "B2", "2", "2", "S2", null, false);

        _addrRepo.GetByIdAsync(first.Id, userId, Arg.Any<CancellationToken>()).Returns(first);
        _addrRepo.GetByUserIdAsync(userId, Arg.Any<CancellationToken>()).Returns(new[] { first, second });

        var sut = new AddressService(_addrRepo, _uow);

        var result = await sut.DeleteAsync(userId, first.Id);

        result.IsSuccess.Should().BeTrue();
        _addrRepo.Received(1).Remove(first);
        second.IsDefault.Should().BeTrue();
    }
}
