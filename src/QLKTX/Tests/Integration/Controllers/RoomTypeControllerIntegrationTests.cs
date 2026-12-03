using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using QLKTX.Data.DTOs;
using QLKTX.Models.Entities;
using Xunit;

namespace QLKTX.Tests.Integration.Controllers;

public class RoomTypeControllerIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public RoomTypeControllerIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("BQL_KTX")]
    public async Task Index_AuthorizedRole_ReturnsOk(string role)
    {
        // Arrange
        var token = _factory.GetAuthToken(role);
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/Admin/RoomType?page=1&pageSize=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Quản lý loại phòng");
    }

    [Fact]
    public async Task Index_Unauthorized_ReturnsRedirectToLogin()
    {
        // Act
        var response = await _client.GetAsync("/Admin/RoomType");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.ToString().Should().Contain("/Account/Login");
    }

    [Fact]
    public async Task Create_Get_ReturnsForm()
    {
        // Arrange
        var token = _factory.GetAuthToken("Admin");
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/Admin/RoomType/Create");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("Thêm loại phòng");
        content.Should().Contain("name=\"Code\"");
    }

    [Fact]
    public async Task Create_Post_ValidData_ReturnsRedirect()
    {
        // Arrange
        var token = _factory.GetAuthToken("Admin");
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var createDto = new RoomTypeCreateDto
        {
            Code = "TEST_TYPE",
            Name = "Phòng test",
            Capacity = 2,
            BasePrice = 1000000,
            Description = "Test integration",
            IsActive = true
        };

        var formData = new Dictionary<string, string>
        {
            ["Code"] = createDto.Code,
            ["Name"] = createDto.Name,
            ["Capacity"] = createDto.Capacity.ToString(),
            ["BasePrice"] = createDto.BasePrice.ToString(),
            ["Description"] = createDto.Description,
            ["IsActive"] = "true",
            ["SortOrder"] = "0"
        };

        // Act
        var response = await _client.PostAsync("/Admin/RoomType/Create", new FormUrlEncodedContent(formData));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.ToString().Should().Contain("/Admin/RoomType");
    }

    [Fact]
    public async Task Create_Post_DuplicateCode_ReturnsValidationError()
    {
        // Arrange
        var token = _factory.GetAuthToken("Admin");
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // First create
        var createDto = new RoomTypeCreateDto
        {
            Code = "DUPLICATE_TEST",
            Name = "Phòng test 1",
            Capacity = 2,
            BasePrice = 1000000
        };
        await _client.PostAsync("/Admin/RoomType/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Code"] = createDto.Code,
            ["Name"] = createDto.Name,
            ["Capacity"] = createDto.Capacity.ToString(),
            ["BasePrice"] = createDto.BasePrice.ToString(),
            ["IsActive"] = "true"
        }));

        // Second create with same code
        var createDto2 = new RoomTypeCreateDto
        {
            Code = "DUPLICATE_TEST",
            Name = "Phòng test 2",
            Capacity = 3,
            BasePrice = 1500000
        };

        // Act
        var response = await _client.PostAsync("/Admin/RoomType/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Code"] = createDto2.Code,
            ["Name"] = createDto2.Name,
            ["Capacity"] = createDto2.Capacity.ToString(),
            ["BasePrice"] = createDto2.BasePrice.ToString(),
            ["IsActive"] = "true"
        }));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK); // Returns view with error
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("đã tồn tại");
    }

    [Fact]
    public async Task CheckCode_Api_ReturnsValidJson()
    {
        // Arrange
        var token = _factory.GetAuthToken("Admin");
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act - Check unique code
        var response1 = await _client.GetAsync("/Admin/RoomType/CheckCode?code=UNIQUE_CODE_123");
        var result1 = await response1.Content.ReadFromJsonAsync<JsonElement>();

        // Act - Check existing code
        var response2 = await _client.GetAsync("/Admin/RoomType/CheckCode?code=SINGLE");
        var result2 = await response2.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        response1.StatusCode.Should().Be(HttpStatusCode.OK);
        result1.GetProperty("valid").GetBoolean().Should().BeTrue();

        response2.StatusCode.Should().Be(HttpStatusCode.OK);
        result2.GetProperty("valid").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task SelectList_Api_ReturnsActiveRoomTypes()
    {
        // Arrange
        var token = _factory.GetAuthToken("Admin");
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/Admin/RoomType/SelectList");
        var result = await response.Content.ReadFromJsonAsync<List<RoomTypeSelectDto>>();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        result.Should().NotBeNull();
        result.Should().HaveCountGreaterOrEqualTo(4); // Seeded: SINGLE, DOUBLE, QUAD, VIP
        result.Should().AllSatisfy(r => r.Id > 0);
    }
}