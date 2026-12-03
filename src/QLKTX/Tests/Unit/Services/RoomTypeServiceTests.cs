using AutoFixture;
using AutoFixture.AutoMoq;
using AutoMapper;
using FluentAssertions;
using Moq;
using QLKTX.Data.DTOs;
using QLKTX.Data.Repositories;
using QLKTX.Data.Services;
using QLKTX.Models.Entities;
using Xunit;

namespace QLKTX.Tests.Unit.Services;

public class RoomTypeServiceTests
{
    private readonly IFixture _fixture;
    private readonly Mock<IRoomTypeRepository> _repositoryMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly Mock<ILogger<RoomTypeService>> _loggerMock;
    private readonly RoomTypeService _sut;

    public RoomTypeServiceTests()
    {
        _fixture = new Fixture().Customize(new AutoMoqCustomization());
        _fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
            .ForEach(b => _fixture.Behaviors.Remove(b));
        _fixture.Behaviors.Add(new OmitOnRecursionBehavior());

        _repositoryMock = _fixture.Freeze<Mock<IRoomTypeRepository>>();
        _mapperMock = _fixture.Freeze<Mock<IMapper>>();
        _loggerMock = _fixture.Freeze<Mock<ILogger<RoomTypeService>>>();

        _sut = new RoomTypeService(_repositoryMock.Object, _mapperMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsSuccess()
    {
        // Arrange
        var entity = _fixture.Build<RoomType>().With(r => r.Id, 1).Create();
        var dto = _fixture.Build<RoomTypeDto>().With(d => d.Id, 1).Create();

        _repositoryMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);
        _mapperMock.Setup(x => x.Map<RoomTypeDto>(entity)).Returns(dto);

        // Act
        var result = await _sut.GetByIdAsync(1, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(dto);
        _repositoryMock.Verify(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingId_ReturnsNotFound()
    {
        // Arrange
        _repositoryMock.Setup(x => x.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RoomType?)null);

        // Act
        var result = await _sut.GetByIdAsync(999, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("NotFound");
    }

    [Fact]
    public async Task CreateAsync_ValidDto_UniqueCode_ReturnsCreated()
    {
        // Arrange
        var createDto = _fixture.Create<RoomTypeCreateDto>();
        var entity = _fixture.Build<RoomType>().With(r => r.Code, createDto.Code).Create();
        var dto = _fixture.Build<RoomTypeDto>().With(d => d.Code, createDto.Code).Create();

        _repositoryMock.Setup(x => x.IsCodeUniqueAsync(createDto.Code, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mapperMock.Setup(x => x.Map<RoomType>(createDto)).Returns(entity);
        _mapperMock.Setup(x => x.Map<RoomTypeDto>(entity)).Returns(dto);
        _repositoryMock.Setup(x => x.AddAsync(entity, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.CreateAsync(createDto, 1, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Code.Should().Be(createDto.Code);
        _repositoryMock.Verify(x => x.AddAsync(entity, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_DuplicateCode_ReturnsConflict()
    {
        // Arrange
        var createDto = _fixture.Create<RoomTypeCreateDto>();

        _repositoryMock.Setup(x => x.IsCodeUniqueAsync(createDto.Code, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _sut.CreateAsync(createDto, 1, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Conflict");
        result.Error.Message.Should().Contain(createDto.Code);
        _repositoryMock.Verify(x => x.AddAsync(It.IsAny<RoomType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ExistingId_ValidDto_ReturnsUpdated()
    {
        // Arrange
        var entity = _fixture.Build<RoomType>().With(r => r.Id, 1).Create();
        var updateDto = _fixture.Create<RoomTypeUpdateDto>();
        var dto = _fixture.Build<RoomTypeDto>().With(d => d.Id, 1).Create();

        _repositoryMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);
        _mapperMock.Setup(x => x.Map<RoomTypeDto>(entity)).Returns(dto);
        _repositoryMock.Setup(x => x.UpdateAsync(entity, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.UpdateAsync(1, updateDto, 1, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _mapperMock.Verify(x => x.Map(updateDto, entity), Times.Once);
        _repositoryMock.Verify(x => x.UpdateAsync(entity, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ExistingId_NoRooms_ReturnsSuccess()
    {
        // Arrange
        var entity = _fixture.Build<RoomType>().With(r => r.Id, 1).With(r => r.Rooms, new List<Room>()).Create();

        _repositoryMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);
        _repositoryMock.Setup(x => x.DeleteAsync(entity, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.DeleteAsync(1, 1, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _repositoryMock.Verify(x => x.DeleteAsync(entity, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ExistingId_HasRooms_ReturnsConflict()
    {
        // Arrange
        var entity = _fixture.Build<RoomType>()
            .With(r => r.Id, 1)
            .With(r => r.Rooms, new List<Room> { _fixture.Create<Room>() })
            .Create();

        _repositoryMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        // Act
        var result = await _sut.DeleteAsync(1, 1, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Conflict");
        result.Error.Message.Should().Contain("đang có phòng");
        _repositoryMock.Verify(x => x.DeleteAsync(It.IsAny<RoomType>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ActivateAsync_ExistingId_ReturnsSuccess()
    {
        // Arrange
        var entity = _fixture.Build<RoomType>().With(r => r.Id, 1).With(r => r.IsActive, false).Create();

        _repositoryMock.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);
        _repositoryMock.Setup(x => x.UpdateAsync(entity, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.ActivateAsync(1, true, 1, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        entity.IsActive.Should().BeTrue();
        _repositoryMock.Verify(x => x.UpdateAsync(entity, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(1, 20, "code", false)]
    [InlineData(2, 10, "name", true)]
    public async Task GetPagedAsync_WithVariousParameters_ReturnsPagedResult(
        int page, int pageSize, string sortBy, bool sortDesc)
    {
        // Arrange
        var entities = _fixture.CreateMany<RoomType>(3).ToList();
        var dtos = _fixture.CreateMany<RoomTypeDto>(3).ToList();

        _repositoryMock.Setup(x => x.GetPagedAsync(page, pageSize, null, null, sortBy, sortDesc, It.IsAny<CancellationToken>()))
            .ReturnsAsync((entities, 15));
        _mapperMock.Setup(x => x.Map<List<RoomTypeDto>>(entities)).Returns(dtos);

        // Act
        var result = await _sut.GetPagedAsync(page, pageSize, null, null, sortBy, sortDesc, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Page.Should().Be(page);
        result.Value.PageSize.Should().Be(pageSize);
        result.Value.TotalCount.Should().Be(15);
        result.Value.TotalPages.Should().Be(1); // 15 items / 10-20 per page = 1 page
        result.Value.Items.Should().HaveCount(3);
    }
}