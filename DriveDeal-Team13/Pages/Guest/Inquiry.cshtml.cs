using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Guest;

public class InquiryModel : PageModel
{
    private readonly IConfiguration _configuration;

    public InquiryModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [BindProperty] public string GuestName { get; set; } = "";
    [BindProperty] public string GuestEmail { get; set; } = "";
    [BindProperty] public int? CarId { get; set; }
    [BindProperty] public string InquiryMessage { get; set; } = "";

    public string? Message { get; set; }
    public string? ErrorMessage { get; set; }
    public List<CarOption> AvailableCars { get; set; } = new();

    public class CarOption
    {
        public int CarId { get; set; }
        public int Year { get; set; }
        public string ModelName { get; set; } = "";
        public string Color { get; set; } = "";
    }

    public async Task OnGetAsync(int? carId)
    {
        CarId = carId;
        await LoadCarsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(GuestName) || string.IsNullOrWhiteSpace(GuestEmail) || string.IsNullOrWhiteSpace(InquiryMessage))
        {
            ErrorMessage = "Name, email, and message are required.";
            await LoadCarsAsync();
            return Page();
        }

        try
        {
            await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            await conn.OpenAsync();
            await using var tx = conn.BeginTransaction();

            int guestId;
            const string existingGuestSql = "SELECT TOP (1) Guest_ID FROM dbo.Guest WHERE Guest_Email = @Email ORDER BY Guest_ID DESC";
            await using (var existingCmd = new SqlCommand(existingGuestSql, conn, tx))
            {
                existingCmd.Parameters.AddWithValue("@Email", GuestEmail.Trim());
                var existing = await existingCmd.ExecuteScalarAsync();
                if (existing != null && existing != DBNull.Value)
                {
                    guestId = Convert.ToInt32(existing);
                    await using var updateGuest = new SqlCommand("UPDATE dbo.Guest SET Guest_Name = @Name WHERE Guest_ID = @Id", conn, tx);
                    updateGuest.Parameters.AddWithValue("@Name", GuestName.Trim());
                    updateGuest.Parameters.AddWithValue("@Id", guestId);
                    await updateGuest.ExecuteNonQueryAsync();
                }
                else
                {
                    const string nextGuestIdSql = "SELECT ISNULL(MAX(Guest_ID),0)+1 FROM dbo.Guest WITH (UPDLOCK, HOLDLOCK)";
                    await using var nextGuestCmd = new SqlCommand(nextGuestIdSql, conn, tx);
                    guestId = Convert.ToInt32(await nextGuestCmd.ExecuteScalarAsync());
                    await using var insertGuest = new SqlCommand("INSERT INTO dbo.Guest (Guest_ID, Guest_Name, Guest_Email) VALUES (@Id, @Name, @Email)", conn, tx);
                    insertGuest.Parameters.AddWithValue("@Id", guestId);
                    insertGuest.Parameters.AddWithValue("@Name", GuestName.Trim());
                    insertGuest.Parameters.AddWithValue("@Email", GuestEmail.Trim());
                    await insertGuest.ExecuteNonQueryAsync();
                }
            }

            const string nextInquiryIdSql = "SELECT ISNULL(MAX(Inquiry_ID),0)+1 FROM dbo.Inquiry WITH (UPDLOCK, HOLDLOCK)";
            int inquiryId;
            await using (var nextInquiryCmd = new SqlCommand(nextInquiryIdSql, conn, tx))
            {
                inquiryId = Convert.ToInt32(await nextInquiryCmd.ExecuteScalarAsync());
            }

            const string insertInquirySql = @"
                INSERT INTO dbo.Inquiry (Inquiry_ID, Message, Date_Sent, Status, Guest_ID, Customer_ID, Car_ID)
                VALUES (@Id, @Message, @DateSent, 'Unassigned', @GuestId, NULL, @CarId)";
            await using (var insertInquiry = new SqlCommand(insertInquirySql, conn, tx))
            {
                insertInquiry.Parameters.AddWithValue("@Id", inquiryId);
                insertInquiry.Parameters.AddWithValue("@Message", InquiryMessage.Trim());
                insertInquiry.Parameters.AddWithValue("@DateSent", DateTime.Today);
                insertInquiry.Parameters.AddWithValue("@GuestId", guestId);
                insertInquiry.Parameters.AddWithValue("@CarId", (object?)CarId ?? DBNull.Value);
                await insertInquiry.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            Message = "Your inquiry was sent. Our team will review it soon.";
            InquiryMessage = "";
            CarId = null;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not send inquiry: {ex.Message}";
        }

        await LoadCarsAsync();
        return Page();
    }

    private async Task LoadCarsAsync()
    {
        AvailableCars.Clear();
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await conn.OpenAsync();
        const string carsSql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, m.Model_Name, c.Color
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            WHERE c.Status = 'Available'
            ORDER BY c.Car_ID";
        await using var cmd = new SqlCommand(carsSql, conn);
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
