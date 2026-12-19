using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Customer;

public class BrowseCarsModel : PageModel
{
    private readonly IConfiguration _configuration;
    public BrowseCarsModel(IConfiguration configuration) { _configuration = configuration; }

    public List<CarRow> Cars { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string Status { get; set; } = "Available";

    public class CarRow
    {
        public int CarId { get; set; }
        public int Year { get; set; }
        public string Brand { get; set; } = "";
        public string ModelName { get; set; } = "";
        public string BodyType { get; set; } = "";
        public string FuelType { get; set; } = "";
        public string Transmission { get; set; } = "";
        public string Color { get; set; } = "";
        public int Mileage { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; } = "";
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (role != "Customer") return RedirectToPage("/Login");

        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await conn.OpenAsync();

        var sql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, b.Brand_Name, m.Model_Name, m.Body_Type, m.Fuel_Type,
                   c.Transmission, c.Color, c.Mileage, c.Asking_Price, c.Status
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            JOIN dbo.Brand b ON b.Brand_ID = m.Brand_ID
            WHERE (@Status = 'All' OR c.Status = @Status)
              AND (@Q IS NULL OR @Q = '' OR m.Model_Name LIKE @Like OR b.Brand_Name LIKE @Like OR c.Color LIKE @Like OR CAST(c.Manufacturing_Year AS varchar(10)) LIKE @Like)
            ORDER BY CASE WHEN c.Status='Available' THEN 0 WHEN c.Status='Reserved' THEN 1 ELSE 2 END, c.Car_ID DESC";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Status", string.IsNullOrWhiteSpace(Status) ? "Available" : Status);
        cmd.Parameters.AddWithValue("@Q", (object?)Q ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Like", $"%{Q?.Trim()}%");

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            Cars.Add(new CarRow
            {
                CarId = reader.GetInt32(0),
                Year = reader.GetInt32(1),
                Brand = reader.GetString(2),
                ModelName = reader.GetString(3),
                BodyType = reader.IsDBNull(4) ? "" : reader.GetString(4),
                FuelType = reader.IsDBNull(5) ? "" : reader.GetString(5),
                Transmission = reader.IsDBNull(6) ? "" : reader.GetString(6),
                Color = reader.IsDBNull(7) ? "" : reader.GetString(7),
                Mileage = reader.IsDBNull(8) ? 0 : reader.GetInt32(8),
                Price = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9),
                Status = reader.IsDBNull(10) ? "" : reader.GetString(10)
            });
        }

        return Page();
    }
}
