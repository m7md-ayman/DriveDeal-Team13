using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Customer;

public class InquiriesModel : PageModel
{
    private readonly IConfiguration _configuration;

    public InquiriesModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string CustomerName { get; set; } = string.Empty;
    public int CustomerId { get; set; }

    public List<InquiryInfo> Inquiries { get; set; } = new();
    public List<CarInfo> AvailableCars { get; set; } = new();

    [BindProperty]
    public NewInquiryForm NewInquiry { get; set; } = new();

    public class InquiryInfo
    {
        public int InquiryId { get; set; }
        public DateTime Date { get; set; }
        public string Car { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? Reply { get; set; }
    }

    public class CarInfo
    {
        public int CarId { get; set; }
        public int Year { get; set; }
        public string ModelName { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
    }

    public class NewInquiryForm
    {
        public int? CarId { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public async Task<IActionResult> OnGetAsync(int? carId)
    {
        var auth = await LoadCustomerAsync();
        if (auth != null) return auth;
        if (carId.HasValue) NewInquiry.CarId = carId.Value;
        await LoadDataAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostNewInquiryAsync()
    {
        var auth = await LoadCustomerAsync();
        if (auth != null) return auth;

        if (string.IsNullOrWhiteSpace(NewInquiry.Message))
        {
            ModelState.AddModelError("NewInquiry.Message", "Message is required.");
            await LoadDataAsync();
            return Page();
        }

        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await conn.OpenAsync();

        const string nextIdSql = "SELECT ISNULL(MAX(Inquiry_ID),0)+1 FROM dbo.Inquiry WITH (UPDLOCK, HOLDLOCK)";
        int inquiryId;
        await using (var nextIdCommand = new SqlCommand(nextIdSql, conn))
        {
            inquiryId = Convert.ToInt32(await nextIdCommand.ExecuteScalarAsync());
        }

        const string insertSql = @"
            INSERT INTO dbo.Inquiry (Inquiry_ID, Message, Date_Sent, Status, Guest_ID, Customer_ID, Car_ID)
            VALUES (@InquiryId, @Message, @DateSent, @Status, NULL, @CustomerId, @CarId)";

        await using (var insertCommand = new SqlCommand(insertSql, conn))
        {
            insertCommand.Parameters.AddWithValue("@InquiryId", inquiryId);
            insertCommand.Parameters.AddWithValue("@Message", NewInquiry.Message.Trim());
            insertCommand.Parameters.AddWithValue("@DateSent", DateTime.Today);
            insertCommand.Parameters.AddWithValue("@Status", "Unassigned");
            insertCommand.Parameters.AddWithValue("@CustomerId", CustomerId);
            insertCommand.Parameters.AddWithValue("@CarId", (object?)NewInquiry.CarId ?? DBNull.Value);
            await insertCommand.ExecuteNonQueryAsync();
        }

        return RedirectToPage("/Customer/Inquiries");
    }

    private async Task<IActionResult?> LoadCustomerAsync()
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

        await using var customerCommand = new SqlCommand(customerSql, connection);
        customerCommand.Parameters.AddWithValue("@CustomerId", userId);

        await using var customerReader = await customerCommand.ExecuteReaderAsync();
        if (await customerReader.ReadAsync())
        {
            CustomerId = customerReader.GetInt32(0);
            CustomerName = $"{customerReader.GetString(1)} {customerReader.GetString(2)}";
            return null;
        }

        return RedirectToPage("/Login");
    }

    private async Task LoadDataAsync()
    {
        Inquiries.Clear();
        AvailableCars.Clear();

        await using var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await connection.OpenAsync();

        const string inquiriesSql = @"
            SELECT i.Inquiry_ID, i.Date_Sent, i.Message, i.Status, ir.Reply,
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
                Inquiries.Add(new InquiryInfo
                {
                    InquiryId = inquiriesReader.GetInt32(0),
                    Date = inquiriesReader.GetDateTime(1),
                    Message = inquiriesReader.IsDBNull(2) ? "" : inquiriesReader.GetString(2),
                    Status = inquiriesReader.IsDBNull(3) ? "" : inquiriesReader.GetString(3),
                    Reply = inquiriesReader.IsDBNull(4) ? null : inquiriesReader.GetString(4),
                    Car = inquiriesReader.IsDBNull(5) ? "" : inquiriesReader.GetString(5)
                });
            }
        }

        const string carsSql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, m.Model_Name, c.Color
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
                    Color = carsReader.IsDBNull(3) ? "" : carsReader.GetString(3)
                });
            }
        }
    }
}
