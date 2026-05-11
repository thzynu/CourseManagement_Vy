using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using Dapper;
using OrderingService.Models;
using System.Net.Http;

namespace OrderingService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IConfiguration _config;
    private readonly HttpClient _httpClient;
    private readonly string _connectionString;

    public OrdersController(IConfiguration config)
    {
        _config = config;

        // Bỏ qua SSL certificate errors
        var handler = new HttpClientHandler();
        handler.ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true;
        _httpClient = new HttpClient(handler);

        _connectionString = _config.GetConnectionString("MariaDBConnection")
            ?? "Server=localhost;Port=3306;Database=OrderingDB;Uid=root;Pwd=123456;";
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder(int userId, int courseId)
    {
        var identityUrl = _config["ServiceUrls:IdentityService"] ?? "https://localhost:5002";
        var catalogUrl = _config["ServiceUrls:CatalogService"] ?? "https://localhost:5001";
        var errors = new List<string>();

        // 1. Kiểm tra User
        try
        {
            var userResponse = await _httpClient.GetAsync($"{identityUrl}/api/users/{userId}");
            if (!userResponse.IsSuccessStatusCode)
            {
                errors.Add($"User không tồn tại (Status: {userResponse.StatusCode})");
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Không thể kết nối đến Identity Service: {ex.Message}");
        }

        // 2. Kiểm tra Khóa học
        try
        {
            var courseResponse = await _httpClient.GetAsync($"{catalogUrl}/api/courses/{courseId}");
            if (!courseResponse.IsSuccessStatusCode)
            {
                errors.Add($"Khóa học không tồn tại (Status: {courseResponse.StatusCode})");
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Không thể kết nối đến Catalog Service: {ex.Message}");
        }

        if (errors.Any())
        {
            return BadRequest(new { Errors = errors });
        }

        // 3. Lưu đơn hàng
        using var connection = new MySqlConnection(_connectionString);
        var orderId = await connection.ExecuteScalarAsync<int>(
            @"INSERT INTO Orders (UserId, CourseId, OrderDate) 
              VALUES (@UserId, @CourseId, NOW());
              SELECT LAST_INSERT_ID();",
            new { UserId = userId, CourseId = courseId });

        return Ok(new
        {
            OrderId = orderId,
            Message = $"Đăng ký khóa học thành công!"
        });
    }
}