using Dapper;
using IdentityService.Models;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace IdentityService.Controllers;
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly string _connectionString;

    public UsersController(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("MariaDBConnection") ?? "Server = localhost; Port = 3306; Database = IdentityDB; Uid = root; Pwd = 123456;";

    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetUser(int id)
    {
        using var connection = new MySqlConnection(_connectionString);
        var user = await connection.QueryFirstOrDefaultAsync<User>(
            "SELECT Id, Name, Email FROM Users WHERE Id = @Id",
            new { Id = id });

        if (user == null)
            return NotFound(new { Message = $"Không tìm thấy User có Id = {id}" });

        return Ok(user);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllUsers()
    {
        using var connection = new MySqlConnection(_connectionString);
        var users = await connection.QueryAsync<User>("SELECT Id, Name, Email FROM Users");
        return Ok(users);
    }
}
