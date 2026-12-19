using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Guest;

public class CarDetailsModel : PageModel
{
    private readonly IConfiguration _configuration;
    public CarDetailsModel(IConfiguration configuration) { _configuration = configuration; }

    public CarDetail? Car { get; set; }

    public class CarDetail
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
    }

    public async Task OnGetAsync(int id)
    {
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await conn.OpenAsync();
        const string sql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, b.Brand_Name, m.Model_Name, m.Body_Type, m.Fuel_Type,
                   c.Transmission, c.Color, c.Mileage, c.Asking_Price
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            JOIN dbo.Brand b ON b.Brand_ID = m.Brand_ID
            WHERE c.Car_ID = @Id AND c.Status = 'Available'";
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            Car = new CarDetail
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
                Price = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9)
            };
        }
    }
}
