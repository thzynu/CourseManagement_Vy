using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using Dapper;
using CatalogService.Models;

namespace CatalogService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly string _connectionString;

    public CoursesController(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("MariaDBConnection")
            ?? "Server=localhost;Port=3306;Database=CatalogDB;Uid=root;Pwd=123456;";
    }

    [HttpGet]
    public async Task<IActionResult> GetAllCourses()
    {
        using var connection = new MySqlConnection(_connectionString);
        var courses = await connection.QueryAsync<Course>("SELECT Id, Title, Price FROM Courses");
        return Ok(courses);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetCourse(int id)
    {
        using var connection = new MySqlConnection(_connectionString);
        var course = await connection.QueryFirstOrDefaultAsync<Course>(
            "SELECT Id, Title, Price FROM Courses WHERE Id = @Id",
            new { Id = id });

        if (course == null)
            return NotFound(new { Message = $"Không tìm thấy khóa học có Id = {id}" });

        return Ok(course);
    }
}