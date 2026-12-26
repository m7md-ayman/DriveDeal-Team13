// Import ASP.NET Core MVC framework for controllers and actions
using Microsoft.AspNetCore.Mvc; // (see comment above)
// Import Razor Pages framework for creating page models
using Microsoft.AspNetCore.Mvc.RazorPages; // (see comment above)
// Import SQL Server data access library
using Microsoft.Data.SqlClient; // (see comment above)

// Define the namespace for this Guest module page
namespace DriveDeal_Team13.Pages.Guest; // (see comment above)

// Create a public class for the Inquiry page model that inherits from PageModel
public class InquiryModel : PageModel // (see comment above)
{ // Open block
    // Private field to hold configuration settings
    private readonly IConfiguration _configuration; // (see comment above)

    // Constructor that accepts and stores the configuration parameter
    public InquiryModel(IConfiguration configuration) // (see comment above)
    { // Open block
        _configuration = configuration; // (see comment above)
    } // End block

    // Public property to bind guest name from form submission
    [BindProperty] public string GuestName { get; set; } = ""; // (see comment above)
    // Public property to bind guest email from form submission
    [BindProperty] public string GuestEmail { get; set; } = ""; // (see comment above)
    // Public property to bind selected car ID from form submission (nullable)
    [BindProperty] public int? CarId { get; set; } // (see comment above)
    // Public property to bind inquiry message from form submission
    [BindProperty] public string InquiryMessage { get; set; } = ""; // (see comment above)

    // Public property to hold success message for display
    public string? Message { get; set; } // (see comment above)
    // Public property to hold error message for display
    public string? ErrorMessage { get; set; } // (see comment above)
    // Public property to hold list of available cars for dropdown
    public List<CarOption> AvailableCars { get; set; } = new(); // (see comment above)

    // Define a nested class to represent car information for dropdown options
    public class CarOption // (see comment above)
    { // Open block
        // Property to store the unique car identifier
        public int CarId { get; set; } // (see comment above)
        // Property to store the manufacturing year of the car
        public int Year { get; set; } // (see comment above)
        // Property to store the car model name
        public string ModelName { get; set; } = ""; // (see comment above)
        // Property to store the car color
        public string Color { get; set; } = ""; // (see comment above)
    } // End block

    // Async method to handle GET requests with optional car ID parameter
    public async Task OnGetAsync(int? carId) // (see comment above)
    { // Open block
        // Store the car ID if provided
        CarId = carId; // (see comment above)
        // Load available cars for dropdown
        await LoadCarsAsync(); // (see comment above)
    } // End block

    // Async method to handle POST requests for submitting inquiries
    public async Task<IActionResult> OnPostAsync() // (see comment above)
    { // Open block
        // Validate required fields - name, email, and message cannot be empty
        if (string.IsNullOrWhiteSpace(GuestName) || string.IsNullOrWhiteSpace(GuestEmail) || string.IsNullOrWhiteSpace(InquiryMessage)) // (see comment above)
        { // Open block
            // Set error message for missing required fields
            ErrorMessage = "Name, email, and message are required."; // (see comment above)
            // Reload available cars for dropdown
            await LoadCarsAsync(); // (see comment above)
            // Return the page with error display
            return Page(); // (see comment above)
        } // End block

        try // (see comment above)
        { // Open block
            // Create a new SQL connection using the connection string from configuration
            await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
            // Open the database connection asynchronously
            await conn.OpenAsync(); // (see comment above)
            // Begin a database transaction for atomic operations
            await using var tx = conn.BeginTransaction(); // (see comment above)

            int guestId; // (see comment above)
            // SQL query to check if guest already exists by email
            const string existingGuestSql = "SELECT TOP (1) Guest_ID FROM dbo.Guest WHERE Guest_Email = @Email ORDER BY Guest_ID DESC"; // (see comment above)
            // Execute query to check existing guest
            await using (var existingCmd = new SqlCommand(existingGuestSql, conn, tx)) // (see comment above)
            { // Open block
                // Add email parameter with trimmed value
                existingCmd.Parameters.AddWithValue("@Email", GuestEmail.Trim()); // (see comment above)
                // Execute scalar to get existing guest ID
                var existing = await existingCmd.ExecuteScalarAsync(); // (see comment above)
                if (existing != null && existing != DBNull.Value) // (see comment above)
                { // Open block
                    // Guest exists, get their ID
                    guestId = Convert.ToInt32(existing); // (see comment above)
                    // Update guest name if different
                    await using var updateGuest = new SqlCommand("UPDATE dbo.Guest SET Guest_Name = @Name WHERE Guest_ID = @Id", conn, tx); // (see comment above)
                    updateGuest.Parameters.AddWithValue("@Name", GuestName.Trim()); // (see comment above)
                    updateGuest.Parameters.AddWithValue("@Id", guestId); // (see comment above)
                    await updateGuest.ExecuteNonQueryAsync(); // (see comment above)
                } // End block
                else // (see comment above)
                { // Open block
                    // Guest doesn't exist, generate new ID
                    const string nextGuestIdSql = "SELECT ISNULL(MAX(Guest_ID),0)+1 FROM dbo.Guest WITH (UPDLOCK, HOLDLOCK)"; // (see comment above)
                    await using var nextGuestCmd = new SqlCommand(nextGuestIdSql, conn, tx); // (see comment above)
                    guestId = Convert.ToInt32(await nextGuestCmd.ExecuteScalarAsync()); // (see comment above)
                    // Insert new guest record
                    await using var insertGuest = new SqlCommand("INSERT INTO dbo.Guest (Guest_ID, Guest_Name, Guest_Email) VALUES (@Id, @Name, @Email)", conn, tx); // (see comment above)
                    insertGuest.Parameters.AddWithValue("@Id", guestId); // (see comment above)
                    insertGuest.Parameters.AddWithValue("@Name", GuestName.Trim()); // (see comment above)
                    insertGuest.Parameters.AddWithValue("@Email", GuestEmail.Trim()); // (see comment above)
                    await insertGuest.ExecuteNonQueryAsync(); // (see comment above)
                } // End block
            } // End block

            // Generate next inquiry ID with locking to prevent concurrency issues
            const string nextInquiryIdSql = "SELECT ISNULL(MAX(Inquiry_ID),0)+1 FROM dbo.Inquiry WITH (UPDLOCK, HOLDLOCK)"; // (see comment above)
            int inquiryId; // (see comment above)
            await using (var nextInquiryCmd = new SqlCommand(nextInquiryIdSql, conn, tx)) // (see comment above)
            { // Open block
                inquiryId = Convert.ToInt32(await nextInquiryCmd.ExecuteScalarAsync()); // (see comment above)
            } // End block

            // SQL query to insert new inquiry record
            const string insertInquirySql = @"
                INSERT INTO dbo.Inquiry (Inquiry_ID, Message, Reply, Date_Sent, Status, Guest_ID, Agent_ID, Admin_Id, Customer_ID, Car_ID)
                VALUES (@Id, @Message, NULL, @DateSent, 'Unassigned', @GuestId, NULL, NULL, NULL, @CarId)";
            // Execute insert inquiry command
            await using (var insertInquiry = new SqlCommand(insertInquirySql, conn, tx)) // (see comment above)
            { // Open block
                insertInquiry.Parameters.AddWithValue("@Id", inquiryId); // (see comment above)
                insertInquiry.Parameters.AddWithValue("@Message", InquiryMessage.Trim()); // (see comment above)
                insertInquiry.Parameters.AddWithValue("@DateSent", DateTime.Today); // (see comment above)
                insertInquiry.Parameters.AddWithValue("@GuestId", guestId); // (see comment above)
                insertInquiry.Parameters.AddWithValue("@CarId", (object?)CarId ?? DBNull.Value); // (see comment above)
                await insertInquiry.ExecuteNonQueryAsync(); // (see comment above)
            } // End block

            // Commit the transaction to persist both guest and inquiry records
            await tx.CommitAsync(); // (see comment above)
            // Set success message
            Message = "Your inquiry was sent. Our team will review it soon."; // (see comment above)
            // Clear form fields
            InquiryMessage = ""; // (see comment above)
            CarId = null; // (see comment above)
        } // End block
        catch (Exception ex) // (see comment above)
        { // Open block
            // Handle any exceptions and set error message
            ErrorMessage = $"Could not send inquiry: {ex.Message}"; // (see comment above)
        } // End block

        // Reload available cars for dropdown
        await LoadCarsAsync(); // (see comment above)
        // Return the page with appropriate message
        return Page(); // (see comment above)
    } // End block

    // Private async method to load available cars for dropdown
    private async Task LoadCarsAsync() // (see comment above)
    { // Open block
        // Clear existing cars list
        AvailableCars.Clear(); // (see comment above)
        // Create new SQL connection
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open database connection
        await conn.OpenAsync(); // (see comment above)
        // SQL query to get available cars with joins
        const string carsSql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, m.Model_Name, c.Color
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            WHERE c.Status = 'Available'
            ORDER BY c.Car_ID";
        // Execute cars query
        await using var cmd = new SqlCommand(carsSql, conn); // (see comment above)
        await using var reader = await cmd.ExecuteReaderAsync(); // (see comment above)
        // Loop through each car in result set
        while (await reader.ReadAsync()) // (see comment above)
        { // Open block
            // Add car option to dropdown list
            AvailableCars.Add(new CarOption // (see comment above)
            { // Open block
                CarId = reader.GetInt32(0), // (see comment above)
                Year = reader.GetInt32(1), // (see comment above)
                ModelName = reader.GetString(2), // (see comment above)
                Color = reader.IsDBNull(3) ? "" : reader.GetString(3) // (see comment above)
            }); // (see comment above)
        } // End block
    } // End block
} // End block
