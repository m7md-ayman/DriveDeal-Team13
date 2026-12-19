using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Customer;

public class TestDrivesModel : PageModel
{
    private readonly IConfiguration _configuration;

    public TestDrivesModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = "";

    public List<TestDriveInfo> TestDrives { get; set; } = new();
    public List<CarOption> AvailableCars { get; set; } = new();

    [BindProperty]
    public NewTestDriveInput NewTestDrive { get; set; } = new();

    public string? Message { get; set; }
    public string? ErrorMessage { get; set; }

    public class TestDriveInfo
    {
        public int TestDriveId { get; set; }
        public DateTime TestDate { get; set; }
        public DateTime TestTime { get; set; }
        public string Car { get; set; } = "";
        public string Status { get; set; } = "";
        public string Agent { get; set; } = "";
        public string Notes { get; set; } = "";
    }

    public class CarOption
    {
        public int CarId { get; set; }
        public int Year { get; set; }
        public string ModelName { get; set; } = "";
        public string Color { get; set; } = "";
    }

    public class NewTestDriveInput
    {
        [Required]
        public int? CarId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime? TestDate { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public DateTime? TestTime { get; set; }

        public string? Notes { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int? carId)
    {
        var auth = await LoadCustomerAsync();
        if (auth != null) return auth;

        if (carId.HasValue)
        {
            NewTestDrive.CarId = carId.Value;
        }

        await LoadPageDataAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostScheduleTestDriveAsync()
    {
        var auth = await LoadCustomerAsync();
        if (auth != null) return auth;

        if (!ModelState.IsValid)
        {
            await LoadPageDataAsync();
            return Page();
        }

        if (NewTestDrive.TestDate.HasValue && NewTestDrive.TestDate.Value.Date < DateTime.Today)
        {
            ModelState.AddModelError("NewTestDrive.TestDate", "Please choose today or a future date.");
            await LoadPageDataAsync();
            return Page();
        }

        try
        {
            await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            await conn.OpenAsync();

            const string carSql = "SELECT COUNT(*) FROM dbo.Car WHERE Car_ID = @CarId AND Status = 'Available'";
            await using (var carCmd = new SqlCommand(carSql, conn))
            {
                carCmd.Parameters.AddWithValue("@CarId", NewTestDrive.CarId!.Value);
                var exists = Convert.ToInt32(await carCmd.ExecuteScalarAsync());
                if (exists == 0)
                {
                    ErrorMessage = "The selected car is not available for a test drive.";
                    await LoadPageDataAsync();
                    return Page();
                }
            }

            const string nextIdSql = "SELECT ISNULL(MAX(Test_Drive_ID), 0) + 1 FROM dbo.Test_Drive WITH (UPDLOCK, HOLDLOCK)";
            int nextId;
            await using (var nextIdCmd = new SqlCommand(nextIdSql, conn))
            {
                nextId = Convert.ToInt32(await nextIdCmd.ExecuteScalarAsync());
            }

            const string insertSql = @"
                INSERT INTO dbo.Test_Drive (Test_Drive_ID, Test_Date, Test_Time, Status, Customer_ID, Car_ID, Agent_ID)
                SELECT @Id, @Date, @Time, @Status, @CustomerId, @CarId,
                    COALESCE(
                        (SELECT ca.Agent_ID FROM dbo.Customer_Assignment ca JOIN dbo.Users u ON u.User_ID = ca.Agent_ID
                         WHERE ca.Customer_ID = @CustomerId AND u.Account_Status = 'Active'),
                        (SELECT TOP (1) sa.Agent_ID FROM dbo.Sales_Agent sa JOIN dbo.Users u ON u.User_ID = sa.Agent_ID
                         WHERE u.Account_Status = 'Active' ORDER BY sa.Agent_ID))
                WHERE EXISTS (SELECT 1 FROM dbo.Sales_Agent sa JOIN dbo.Users u ON u.User_ID = sa.Agent_ID
                              WHERE u.Account_Status = 'Active')";

            await using (var insertCmd = new SqlCommand(insertSql, conn))
            {
                insertCmd.Parameters.AddWithValue("@Id", nextId);
                insertCmd.Parameters.AddWithValue("@Date", NewTestDrive.TestDate!.Value.Date);
                insertCmd.Parameters.AddWithValue("@Time", NewTestDrive.TestTime!.Value.TimeOfDay);
                insertCmd.Parameters.AddWithValue("@Status", "Pending");
                insertCmd.Parameters.AddWithValue("@CustomerId", CustomerId);
                insertCmd.Parameters.AddWithValue("@CarId", NewTestDrive.CarId!.Value);
                if (await insertCmd.ExecuteNonQueryAsync() == 0)
                {
                    ErrorMessage = "No active sales agent is available at the moment.";
                    await LoadPageDataAsync();
                    return Page();
                }
            }

            Message = "Your test drive request was submitted. An agent will confirm it soon.";
            NewTestDrive = new NewTestDriveInput();
            ModelState.Clear();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not schedule the test drive: {ex.Message}";
        }

        await LoadPageDataAsync();
        return Page();
    }

    private async Task<IActionResult?> LoadCustomerAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (role != "Customer" || !int.TryParse(HttpContext.Session.GetString("UserId"), out var userId))
        {
            return RedirectToPage("/Login");
        }

        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await conn.OpenAsync();

        const string sql = @"
            SELECT c.Customer_ID, u.First_Name, u.Last_Name
            FROM dbo.Customer c
            JOIN dbo.Users u ON u.User_ID = c.Customer_ID
            WHERE c.Customer_ID = @CustomerId AND u.Account_Status = 'Active'";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@CustomerId", userId);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return RedirectToPage("/Login");
        }

        CustomerId = reader.GetInt32(0);
        CustomerName = $"{reader.GetString(1)} {reader.GetString(2)}".Trim();
        return null;
    }

    private async Task LoadPageDataAsync()
    {
        TestDrives.Clear();
        AvailableCars.Clear();

        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await conn.OpenAsync();

        const string drivesSql = @"
            SELECT td.Test_Drive_ID, td.Test_Date, td.Test_Time, td.Status,
                   c.Manufacturing_Year, m.Model_Name, c.Color,
                   u.First_Name, u.Last_Name
            FROM dbo.Test_Drive td
            JOIN dbo.Car c ON c.Car_ID = td.Car_ID
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            LEFT JOIN dbo.Users u ON u.User_ID = td.Agent_ID
            WHERE td.Customer_ID = @CustomerId
            ORDER BY td.Test_Date DESC, td.Test_Time DESC, td.Test_Drive_ID DESC";

        await using (var cmd = new SqlCommand(drivesSql, conn))
        {
            cmd.Parameters.AddWithValue("@CustomerId", CustomerId);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var year = reader.GetInt32(4);
                var model = reader.GetString(5);
                var color = reader.IsDBNull(6) ? "" : reader.GetString(6);
                var agent = reader.IsDBNull(7) ? "Not assigned yet" : $"{reader.GetString(7)} {reader.GetString(8)}".Trim();
                var notes = NewTestDrive.Notes ?? ""; // no notes column in schema; keep display-safe

                TestDrives.Add(new TestDriveInfo
                {
                    TestDriveId = reader.GetInt32(0),
                    TestDate = reader.GetDateTime(1),
                    TestTime = DateTime.Today.Add(reader.GetTimeSpan(2)),
                    Status = reader.GetString(3),
                    Car = $"{year} {model} ({color})",
                    Agent = agent,
                    Notes = ""
                });
            }
        }

        const string carsSql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, m.Model_Name, c.Color
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            WHERE c.Status = 'Available'
            ORDER BY c.Car_ID";

        await using (var cmd = new SqlCommand(carsSql, conn))
        {
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                AvailableCars.Add(new CarOption
                {
                    CarId = reader.GetInt32(0),
                    Year = reader.GetInt32(1),
                    ModelName = reader.GetString(2),
                    Color = reader.IsDBNull(3) ? "" : reader.GetString(3)
                });
            }
        }
    }
}

