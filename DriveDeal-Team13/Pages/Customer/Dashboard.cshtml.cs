using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Customer;

public class DashboardModel : PageModel
{
    private readonly IConfiguration _configuration;

    public DashboardModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string CustomerName { get; set; } = string.Empty;
    public int CustomerId { get; set; }

    public List<CarInfo> AvailableCars { get; set; } = new();
    public List<InquiryInfo> RecentInquiries { get; set; } = new();

    public class CarInfo
    {
        public int CarId { get; set; }
        public int Year { get; set; }
        public string ModelName { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public int Mileage { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class InquiryInfo
    {
        public int InquiryId { get; set; }
        public DateTime Date { get; set; }
        public string Car { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? Reply { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (role != "Customer" || !int.TryParse(HttpContext.Session.GetString("UserId"), out var userId))
        {
            return RedirectToPage("/Login");
        }

        await using var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await connection.OpenAsync();

        const string customerSql = @"
            SELECT c.Customer_ID, u.First_Name, u.Last_Name
            FROM dbo.Customer c
            JOIN dbo.Users u ON u.User_ID = c.Customer_ID
            WHERE c.Customer_ID = @CustomerId AND u.Account_Status = 'Active'";

        await using (var customerCommand = new SqlCommand(customerSql, connection))
        {
            customerCommand.Parameters.AddWithValue("@CustomerId", userId);
            await using var customerReader = await customerCommand.ExecuteReaderAsync();
            if (await customerReader.ReadAsync())
            {
                CustomerId = customerReader.GetInt32(0);
                CustomerName = $"{customerReader.GetString(1)} {customerReader.GetString(2)}";
            }
            else
            {
                return RedirectToPage("/Login");
            }
        }

        const string carsSql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, m.Model_Name, c.Color,
                   c.Mileage, c.Asking_Price, c.Status
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            WHERE c.Status = 'Available'
            ORDER BY c.Car_ID";

        await using (var carsCommand = new SqlCommand(carsSql, connection))
        {
            await using var carsReader = await carsCommand.ExecuteReaderAsync();
            while (await carsReader.ReadAsync())
            {
                AvailableCars.Add(new CarInfo
                {
                    CarId = carsReader.GetInt32(0),
                    Year = carsReader.GetInt32(1),
                    ModelName = carsReader.GetString(2),
                    Color = carsReader.IsDBNull(3) ? "" : carsReader.GetString(3),
                    Mileage = carsReader.IsDBNull(4) ? 0 : carsReader.GetInt32(4),
                    Price = carsReader.IsDBNull(5) ? 0 : carsReader.GetDecimal(5),
                    Status = carsReader.IsDBNull(6) ? "" : carsReader.GetString(6)
                });
            }
        }

        const string inquiriesSql = @"
            SELECT TOP (5) i.Inquiry_ID, i.Date_Sent, i.Status, ir.Reply,
                   CASE WHEN c.Car_ID IS NULL THEN 'General inquiry'
                        ELSE CONCAT(c.Manufacturing_Year, ' ', cm.Model_Name)
                   END AS Car
            FROM dbo.Inquiry i
            LEFT JOIN dbo.Inquiry_Reply ir ON ir.Inquiry_ID = i.Inquiry_ID
            LEFT JOIN dbo.Car c ON c.Car_ID = i.Car_ID
            LEFT JOIN dbo.Car_Model cm ON cm.Model_ID = c.Model_ID
            WHERE i.Customer_ID = @CustomerId
            ORDER BY i.Date_Sent DESC, i.Inquiry_ID DESC";

        await using (var inquiriesCommand = new SqlCommand(inquiriesSql, connection))
        {
            inquiriesCommand.Parameters.AddWithValue("@CustomerId", CustomerId);
            await using var inquiriesReader = await inquiriesCommand.ExecuteReaderAsync();
            while (await inquiriesReader.ReadAsync())
            {
                RecentInquiries.Add(new InquiryInfo
                {
                    InquiryId = inquiriesReader.GetInt32(0),
                    Date = inquiriesReader.GetDateTime(1),
                    Status = inquiriesReader.IsDBNull(2) ? "" : inquiriesReader.GetString(2),
                    Reply = inquiriesReader.IsDBNull(3) ? null : inquiriesReader.GetString(3),
                    Car = inquiriesReader.IsDBNull(4) ? "" : inquiriesReader.GetString(4)
                });
            }
        }

        return Page();
    }
}
