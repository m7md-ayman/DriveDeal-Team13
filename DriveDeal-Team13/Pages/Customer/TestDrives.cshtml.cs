// Import data-annotation attributes like [Required] and [DataType] for form validation
using System.ComponentModel.DataAnnotations; // (see comment above)
// Import ASP.NET Core MVC attributes and IActionResult types used by Razor Pages handlers
using Microsoft.AspNetCore.Mvc; // (see comment above)
// Import Razor Pages base classes and PageModel used by this page
using Microsoft.AspNetCore.Mvc.RazorPages; // (see comment above)
// Import SQL Server ADO.NET types used to query the database directly
using Microsoft.Data.SqlClient; // (see comment above)

// Declare the namespace for the Customer area Razor Pages
namespace DriveDeal_Team13.Pages.Customer; // (see comment above)

// Define the page model class for the Customer Test Drives page
public class TestDrivesModel : PageModel // (see comment above)
{ // Open block
    // Store the application configuration so the page can read the database connection string
    private readonly IConfiguration _configuration; // (see comment above)

    // Constructor that receives configuration through dependency injection and saves it
    public TestDrivesModel(IConfiguration configuration) // (see comment above)
    { // Open block
        // Save the injected configuration instance into the private field
        _configuration = configuration; // (see comment above)
    } // End block

    // The logged-in customer's ID (confirmed from database)
    public int CustomerId { get; set; } // (see comment above)
    // The logged-in customer's display name
    public string CustomerName { get; set; } = ""; // (see comment above)

    // List of the customer's existing test drive bookings to display
    public List<TestDriveInfo> TestDrives { get; set; } = new(); // (see comment above)
    // List of available cars for the "schedule test drive" dropdown
    public List<CarOption> AvailableCars { get; set; } = new(); // (see comment above)

    // Bind the new-test-drive form fields from the POST request body
    [BindProperty] // (see comment above)
    public NewTestDriveInput NewTestDrive { get; set; } = new(); // (see comment above)

    // Success/info message shown after a successful booking
    public string? Message { get; set; } // (see comment above)
    // Error message shown when a booking fails
    public string? ErrorMessage { get; set; } // (see comment above)

    // Nested class representing one test drive row shown in the list
    public class TestDriveInfo // (see comment above)
    { // Open block
        // Unique identifier of the test drive
        public int TestDriveId { get; set; } // (see comment above)
        // Scheduled date of the test drive
        public DateTime TestDate { get; set; } // (see comment above)
        // Scheduled time of the test drive
        public DateTime TestTime { get; set; } // (see comment above)
        // Human-readable description of the car (year + model + color)
        public string Car { get; set; } = ""; // (see comment above)
        // Current status of the test drive (Pending/Confirmed/Declined/Completed)
        public string Status { get; set; } = ""; // (see comment above)
        // Name of the assigned agent, or "Not assigned yet"
        public string Agent { get; set; } = ""; // (see comment above)
        // Notes field (kept for display compatibility; schema has no notes column)
        public string Notes { get; set; } = ""; // (see comment above)
    } // End block

    // Nested class representing a car option in the booking dropdown
    public class CarOption // (see comment above)
    { // Open block
        // Unique identifier of the car
        public int CarId { get; set; } // (see comment above)
        // Manufacturing year of the car
        public int Year { get; set; } // (see comment above)
        // Model name of the car
        public string ModelName { get; set; } = ""; // (see comment above)
        // Exterior color of the car
        public string Color { get; set; } = ""; // (see comment above)
    } // End block

    // Nested class holding the fields submitted by the schedule-test-drive form
    public class NewTestDriveInput // (see comment above)
    { // Open block
        // The selected car id (required)
        [Required] // (see comment above)
        public int? CarId { get; set; } // (see comment above)

        // The requested test drive date (required, date-only input)
        [Required] // (see comment above)
        [DataType(DataType.Date)] // (see comment above)
        public DateTime? TestDate { get; set; } // (see comment above)

        // The requested test drive time (required, time-only input)
        [Required] // (see comment above)
        [DataType(DataType.Time)] // (see comment above)
        public DateTime? TestTime { get; set; } // (see comment above)

        // Optional notes from the customer (not stored in DB in this implementation)
        public string? Notes { get; set; } // (see comment above)
    } // End block

    // GET handler that loads the page and optionally pre-selects a car
    public async Task<IActionResult> OnGetAsync(int? carId) // (see comment above)
    { // Open block
        // Authenticate and load the current customer; redirect if not valid
        var auth = await LoadCustomerAsync(); // (see comment above)
        // If authentication returned a redirect result, return it immediately
        if (auth != null) return auth; // (see comment above)

        // If a carId was provided in the query string, pre-select it in the form
        if (carId.HasValue) // (see comment above)
        { // Open block
            // Set the selected car id on the bound form model
            NewTestDrive.CarId = carId.Value; // (see comment above)
        } // End block

        // Load the test drives list and available cars for the page
        await LoadPageDataAsync(); // (see comment above)
        // Render the page
        return Page(); // (see comment above)
    } // End block

    // POST handler that schedules a new test drive for the logged-in customer
    public async Task<IActionResult> OnPostScheduleTestDriveAsync() // (see comment above)
    { // Open block
        // Authenticate and load the current customer; redirect if not valid
        var auth = await LoadCustomerAsync(); // (see comment above)
        // If authentication returned a redirect result, return it immediately
        if (auth != null) return auth; // (see comment above)

        // If model validation failed (missing required fields), reload and re-render the form
        if (!ModelState.IsValid) // (see comment above)
        { // Open block
            // Reload page data so the form can re-render
            await LoadPageDataAsync(); // (see comment above)
            // Return the page with validation errors
            return Page(); // (see comment above)
        } // End block

        // Validate that the requested date is not in the past
        if (NewTestDrive.TestDate.HasValue && NewTestDrive.TestDate.Value.Date < DateTime.Today) // (see comment above)
        { // Open block
            // Add a field-level validation error for the date
            ModelState.AddModelError("NewTestDrive.TestDate", "Please choose today or a future date."); // (see comment above)
            // Reload page data so the form can re-render
            await LoadPageDataAsync(); // (see comment above)
            // Return the page with the validation error
            return Page(); // (see comment above)
        } // End block

        // Wrap database work in try/catch so errors can be shown as a friendly message
        try // (see comment above)
        { // Open block
            // Create a SQL connection using the configured DefaultConnection connection string
            await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
            // Open the database connection asynchronously
            await conn.OpenAsync(); // (see comment above)

            // SQL to verify the selected car exists and is still Available
            const string carSql = "SELECT COUNT(*) FROM dbo.Car WHERE Car_ID = @CarId AND Status = 'Available'"; // (see comment above)
            // Execute the availability check in its own command scope
            await using (var carCmd = new SqlCommand(carSql, conn)) // (see comment above)
            { // Open block
                // Bind the selected car id parameter
                carCmd.Parameters.AddWithValue("@CarId", NewTestDrive.CarId!.Value); // (see comment above)
                // Execute scalar to get the matching count
                var exists = Convert.ToInt32(await carCmd.ExecuteScalarAsync()); // (see comment above)
                // If no available car matched, show an error and stop
                if (exists == 0) // (see comment above)
                { // Open block
                    // Set a user-facing error message
                    ErrorMessage = "The selected car is not available for a test drive."; // (see comment above)
                    // Reload page data so the form can re-render
                    await LoadPageDataAsync(); // (see comment above)
                    // Return the page with the error
                    return Page(); // (see comment above)
                } // End block
            } // End block

            // SQL to compute the next Test_Drive_ID manually, with locks to avoid race conditions
            const string nextIdSql = "SELECT ISNULL(MAX(Test_Drive_ID), 0) + 1 FROM dbo.Test_Drive WITH (UPDLOCK, HOLDLOCK)"; // (see comment above)
            // Variable to hold the generated test drive id
            int nextId; // (see comment above)
            // Execute the next-id query in its own command scope
            await using (var nextIdCmd = new SqlCommand(nextIdSql, conn)) // (see comment above)
            { // Open block
                // Read the scalar result and convert it to int
                nextId = Convert.ToInt32(await nextIdCmd.ExecuteScalarAsync()); // (see comment above)
            } // End block

            // SQL to insert the new test drive row with Status Pending and no agent assigned yet
            const string insertSql = @"
                INSERT INTO dbo.Test_Drive (Test_Drive_ID, Test_Date, Test_Time, Status, Customer_ID, Car_ID, Agent_ID)
                VALUES (@Id, @Date, @Time, @Status, @CustomerId, @CarId, NULL)";

            // Execute the insert command in its own scope
            await using (var insertCmd = new SqlCommand(insertSql, conn)) // (see comment above)
            { // Open block
                // Bind the generated test drive id
                insertCmd.Parameters.AddWithValue("@Id", nextId); // (see comment above)
                // Bind the requested date (date portion only)
                insertCmd.Parameters.AddWithValue("@Date", NewTestDrive.TestDate!.Value.Date); // (see comment above)
                // Bind the requested time (time-of-day portion)
                insertCmd.Parameters.AddWithValue("@Time", NewTestDrive.TestTime!.Value.TimeOfDay); // (see comment above)
                // Bind the initial status as Pending
                insertCmd.Parameters.AddWithValue("@Status", "Pending"); // (see comment above)
                // Bind the logged-in customer's id
                insertCmd.Parameters.AddWithValue("@CustomerId", CustomerId); // (see comment above)
                // Bind the selected car id
                insertCmd.Parameters.AddWithValue("@CarId", NewTestDrive.CarId!.Value); // (see comment above)
                // Execute the insert (no result set expected)
                await insertCmd.ExecuteNonQueryAsync(); // (see comment above)
            } // End block

            // Set a success message to display after booking
            Message = "Your test drive request was submitted. An agent will confirm it soon."; // (see comment above)
            // Reset the form model to clear the inputs
            NewTestDrive = new NewTestDriveInput(); // (see comment above)
            // Clear ModelState so the cleared form values render cleanly
            ModelState.Clear(); // (see comment above)
        } // End block
        // Catch any exception (e.g., DB connection issues) and surface a friendly error
        catch (Exception ex) // (see comment above)
        { // Open block
            // Store a user-facing error message including the exception detail
            ErrorMessage = $"Could not schedule the test drive: {ex.Message}"; // (see comment above)
        } // End block

        // Reload page data so the updated list is shown
        await LoadPageDataAsync(); // (see comment above)
        // Render the page with the result message or errors
        return Page(); // (see comment above)
    } // End block

    // Helper that validates the session and loads the current customer's identity; returns a redirect on failure
    private async Task<IActionResult?> LoadCustomerAsync() // (see comment above)
    { // Open block
        // Read the logged-in user's role from session to enforce customer-only access
        var role = HttpContext.Session.GetString("UserRole"); // (see comment above)
        // If not a customer or the session user id is missing/invalid, signal a redirect to Login
        if (role != "Customer" || !int.TryParse(HttpContext.Session.GetString("UserId"), out var userId)) // (see comment above)
        { // Open block
            // Return a redirect result to the login page
            return RedirectToPage("/Login"); // (see comment above)
        } // End block

        // Create a SQL connection using the configured DefaultConnection connection string
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously
        await conn.OpenAsync(); // (see comment above)

        // SQL to confirm the session user is an active customer and fetch their name
        const string sql = @"
            SELECT c.Customer_ID, u.First_Name, u.Last_Name
            FROM dbo.Customer c
            JOIN dbo.Users u ON u.User_ID = c.Customer_ID
            WHERE c.Customer_ID = @CustomerId AND u.Account_Status = 'Active'";

        // Create a command for the customer lookup
        await using var cmd = new SqlCommand(sql, conn); // (see comment above)
        // Bind the session user id parameter
        cmd.Parameters.AddWithValue("@CustomerId", userId); // (see comment above)

        // Execute the query and get a reader for the result
        await using var reader = await cmd.ExecuteReaderAsync(); // (see comment above)
        // If no active customer row is found, the session is invalid
        if (!await reader.ReadAsync()) // (see comment above)
        { // Open block
            // Return a redirect result to the login page
            return RedirectToPage("/Login"); // (see comment above)
        } // End block

        // Store the confirmed customer id
        CustomerId = reader.GetInt32(0); // (see comment above)
        // Build and store the customer's full name from first and last name
        CustomerName = $"{reader.GetString(1)} {reader.GetString(2)}".Trim(); // (see comment above)
        // Return null to indicate authentication succeeded (no redirect needed)
        return null; // (see comment above)
    } // End block

    // Helper that loads the customer's test drives and the available-cars dropdown data
    private async Task LoadPageDataAsync() // (see comment above)
    { // Open block
        // Clear any previously loaded test drives to avoid duplicates on re-render
        TestDrives.Clear(); // (see comment above)
        // Clear any previously loaded car options to avoid duplicates on re-render
        AvailableCars.Clear(); // (see comment above)

        // Create a SQL connection using the configured DefaultConnection connection string
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously
        await conn.OpenAsync(); // (see comment above)

        // SQL to load this customer's test drives with car and agent info (agent is LEFT JOIN because it may be NULL)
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

        // Execute the test drives query in its own command/reader scope
        await using (var cmd = new SqlCommand(drivesSql, conn)) // (see comment above)
        { // Open block
            // Bind the confirmed customer id parameter
            cmd.Parameters.AddWithValue("@CustomerId", CustomerId); // (see comment above)
            // Execute the query and get a reader for the test drive rows
            await using var reader = await cmd.ExecuteReaderAsync(); // (see comment above)
            // Iterate over each test drive row
            while (await reader.ReadAsync()) // (see comment above)
            { // Open block
                // Read the car manufacturing year (column 4)
                var year = reader.GetInt32(4); // (see comment above)
                // Read the car model name (column 5)
                var model = reader.GetString(5); // (see comment above)
                // Read the car color (column 6) or empty string if NULL
                var color = reader.IsDBNull(6) ? "" : reader.GetString(6); // (see comment above)
                // Read the agent's name if assigned, otherwise show "Not assigned yet"
                var agent = reader.IsDBNull(7) ? "Not assigned yet" : $"{reader.GetString(7)} {reader.GetString(8)}".Trim(); // (see comment above)
                // Notes column does not exist in schema; keep a safe empty default (variable kept to mirror original logic)
                var notes = NewTestDrive.Notes ?? ""; // no notes column in schema; keep display-safe

                // Map the row into a TestDriveInfo object and add it to the TestDrives list
                TestDrives.Add(new TestDriveInfo // (see comment above)
                { // Open block
                    // Read the test drive ID (column 0)
                    TestDriveId = reader.GetInt32(0), // (see comment above)
                    // Read the scheduled date (column 1)
                    TestDate = reader.GetDateTime(1), // (see comment above)
                    // Read the scheduled time (column 2, stored as SQL time) and attach to today's date for display
                    TestTime = DateTime.Today.Add(reader.GetTimeSpan(2)), // (see comment above)
                    // Read the status (column 3)
                    Status = reader.GetString(3), // (see comment above)
                    // Compose a friendly car description string
                    Car = $"{year} {model} ({color})", // (see comment above)
                    // Store the resolved agent display name
                    Agent = agent, // (see comment above)
                    // Notes are not stored in DB; keep empty string for display
                    Notes = "" // (see comment above)
                }); // (see comment above)
            } // End block
        } // End block

        // SQL to load available cars for the scheduling dropdown
        const string carsSql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, m.Model_Name, c.Color
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            WHERE c.Status = 'Available'
            ORDER BY c.Car_ID";

        // Execute the cars query in its own command/reader scope
        await using (var cmd = new SqlCommand(carsSql, conn)) // (see comment above)
        { // Open block
            // Execute the query and get a reader for the car rows
            await using var reader = await cmd.ExecuteReaderAsync(); // (see comment above)
            // Iterate over each available car row
            while (await reader.ReadAsync()) // (see comment above)
            { // Open block
                // Map the row into a CarOption object and add it to the AvailableCars list
                AvailableCars.Add(new CarOption // (see comment above)
                { // Open block
                    // Read the car ID (column 0)
                    CarId = reader.GetInt32(0), // (see comment above)
                    // Read the manufacturing year (column 1)
                    Year = reader.GetInt32(1), // (see comment above)
                    // Read the model name (column 2)
                    ModelName = reader.GetString(2), // (see comment above)
                    // Read the color (column 3) or empty string if NULL
                    Color = reader.IsDBNull(3) ? "" : reader.GetString(3) // (see comment above)
                }); // (see comment above)
            } // End block
        } // End block
    } // End block
} // End block
