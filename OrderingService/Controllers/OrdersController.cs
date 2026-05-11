using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using Dapper;
using OrderingService.Models;
using System.Text.Json;

namespace OrderingService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _clientFactory;
    private readonly string _connectionString;

    public OrdersController(IConfiguration config, IHttpClientFactory clientFactory)
    {
        _config = config;
        _clientFactory = clientFactory;
        _connectionString = _config.GetConnectionString("MariaDBConnection")
            ?? "Server=localhost;Port=3306;Database=OrderingDB;Uid=root;Pwd=;";
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder(int userId, int courseId)
    {
        var client = _clientFactory.CreateClient();
        var errors = new List<string>();

        var identityUrl = _config["ServiceUrls:IdentityService"] ?? "https://localhost:5002";
        try
        {
            var userResponse = await client.GetAsync($"{identityUrl}/api/users/{userId}");
            if (!userResponse.IsSuccessStatusCode)
            {
                errors.Add("User không tồn tại hoặc Identity Service trả về lỗi");
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Không thể kết nối đến Identity Service: {ex.Message}");
        }

        var catalogUrl = _config["ServiceUrls:CatalogService"] ?? "https://localhost:5001";
        try
        {
            var courseResponse = await client.GetAsync($"{catalogUrl}/api/courses/{courseId}");
            if (!courseResponse.IsSuccessStatusCode)
            {
                errors.Add("Khóa học không tồn tại hoặc Catalog Service trả về lỗi");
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

        // 3. Lưu đơn hàng vào OrderingDB
        using var connection = new MySqlConnection(_connectionString);
        var orderId = await connection.ExecuteScalarAsync<int>(
            @"INSERT INTO Orders (UserId, CourseId, OrderDate) 
              VALUES (@UserId, @CourseId, NOW());
              SELECT LAST_INSERT_ID();",
            new { UserId = userId, CourseId = courseId });

        return Ok(new
        {
            OrderId = orderId,
            Message = $"Đăng ký khóa học thành công! (UserId={userId}, CourseId={courseId})"
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAllOrders()
    {
        using var connection = new MySqlConnection(_connectionString);
        var orders = await connection.QueryAsync<Order>("SELECT Id, UserId, CourseId, OrderDate FROM Orders");
        return Ok(orders);
    }
}