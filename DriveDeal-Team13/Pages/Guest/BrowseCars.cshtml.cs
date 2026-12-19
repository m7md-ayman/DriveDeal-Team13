using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Guest;

public class BrowseCarsModel : PageModel
{
    private readonly IConfiguration _configuration;
    public BrowseCarsModel(IConfiguration configuration) { _configuration = configuration; }

    public List<CarRow> Cars { get; set; } = new();
    public string? Q { get; set; }

    public class CarRow
    {
        public int CarId { get; set; }
        public int Year { get; set; }
        public string Brand { get; set; } = "";
        public string ModelName { get; set; } = "";
        public string Color { get; set; } = "";
        public int Mileage { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; } = "";
    }

    public async Task OnGetAsync(string? q)
    {
        Q = q;
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await conn.OpenAsync();

        const string sql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, b.Brand_Name, m.Model_Name, c.Color, c.Mileage, c.Asking_Price, c.Status
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            JOIN dbo.Brand b ON b.Brand_ID = m.Brand_ID
            WHERE c.Status = 'Available'
              AND (@Q IS NULL OR @Q = '' OR m.Model_Name LIKE @Like OR b.Brand_Name LIKE @Like OR c.Color LIKE @Like OR CAST(c.Manufacturing_Year AS varchar(10)) LIKE @Like)
            ORDER BY c.Car_ID DESC";
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Q", (object?)q ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Like", $"%{q?.Trim()}%");
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            Cars.Add(new CarRow
            {
                CarId = reader.GetInt32(0),
                Year = reader.GetInt32(1),
                Brand = reader.GetString(2),
                ModelName = reader.GetString(3),
                Color = reader.IsDBNull(4) ? "" : reader.GetString(4),
                Mileage = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
                Price = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6),
                Status = reader.IsDBNull(7) ? "" : reader.GetString(7)
            });
        }
    }
}
