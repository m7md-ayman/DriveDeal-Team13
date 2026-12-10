using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Customer;

public class SalesModel : PageModel
{
    private readonly IConfiguration _configuration;

    public SalesModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string? ErrorMessage { get; set; }
    public List<SaleInfo> Sales { get; set; } = new();

    public class SaleInfo
    {
        public int SaleId { get; set; }
        public DateTime SaleDate { get; set; }
        public string Car { get; set; } = "";
        public decimal FinalPrice { get; set; }
        public string PaymentType { get; set; } = "";
        public string Status { get; set; } = "";
        public decimal RemainingBalance { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (role != "Customer" || !int.TryParse(HttpContext.Session.GetString("UserId"), out var userId))
        {
            return RedirectToPage("/Login");
        }

        try
        {
            await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            await conn.OpenAsync();

            const string customerSql = @"
                SELECT c.Customer_ID, u.First_Name, u.Last_Name
                FROM dbo.Customer c
                JOIN dbo.Users u ON u.User_ID = c.Customer_ID
                WHERE c.Customer_ID = @CustomerId AND u.Account_Status = 'Active'";
            await using (var customerCmd = new SqlCommand(customerSql, conn))
            {
                customerCmd.Parameters.AddWithValue("@CustomerId", userId);
                await using var reader = await customerCmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync()) return RedirectToPage("/Login");
                CustomerId = reader.GetInt32(0);
                CustomerName = $"{reader.GetString(1)} {reader.GetString(2)}".Trim();
            }

            const string salesSql = @"
                SELECT s.Sale_ID, s.Sale_Date, s.Final_Price, s.Payment_Type, s.Status,
                       c.Manufacturing_Year, m.Model_Name, c.Color,
                       s.Final_Price - ISNULL((SELECT SUM(p.Amount) FROM dbo.Payment p WHERE p.Sale_ID = s.Sale_ID AND p.Status = 'Paid'), 0) AS RemainingBalance
                FROM dbo.Sale s
                JOIN dbo.Car c ON c.Car_ID = s.Car_ID
                JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
                WHERE s.Customer_ID = @CustomerId
                ORDER BY s.Sale_Date DESC, s.Sale_ID DESC";
            await using (var salesCmd = new SqlCommand(salesSql, conn))
            {
                salesCmd.Parameters.AddWithValue("@CustomerId", CustomerId);
                await using var reader = await salesCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var year = reader.GetInt32(5);
                    var model = reader.GetString(6);
                    var color = reader.IsDBNull(7) ? "" : reader.GetString(7);
                    Sales.Add(new SaleInfo
                    {
                        SaleId = reader.GetInt32(0),
                        SaleDate = reader.GetDateTime(1),
                        FinalPrice = reader.GetDecimal(2),
                        PaymentType = reader.IsDBNull(3) ? "" : reader.GetString(3),
                        Status = reader.IsDBNull(4) ? "" : reader.GetString(4),
                        Car = $"{year} {model} ({color})",
                        RemainingBalance = reader.IsDBNull(8) ? 0 : reader.GetDecimal(8)
                    });
                }
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load purchases: {ex.Message}";
        }

        return Page();
    }
}
