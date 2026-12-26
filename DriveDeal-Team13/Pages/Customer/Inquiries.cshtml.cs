// Import ASP.NET Core MVC attributes and IActionResult types used by Razor Pages handlers
using Microsoft.AspNetCore.Mvc; // (see comment above)
// Import Razor Pages base classes and PageModel used by this page
using Microsoft.AspNetCore.Mvc.RazorPages; // (see comment above)
// Import SQL Server ADO.NET types used to query the database directly
using Microsoft.Data.SqlClient; // (see comment above)

// Declare the namespace for the Customer area Razor Pages
namespace DriveDeal_Team13.Pages.Customer; // (see comment above)

// Define the page model class for the Customer Inquiries page
public class InquiriesModel : PageModel // (see comment above)
{ // Open block
    // Store the application configuration so the page can read the database connection string
    private readonly IConfiguration _configuration; // (see comment above)

    // Constructor that receives configuration through dependency injection and saves it
    public InquiriesModel(IConfiguration configuration) // (see comment above)
    { // Open block
        // Save the injected configuration instance into the private field
        _configuration = configuration; // (see comment above)
    } // End block

    // The logged-in customer's display name
    public string CustomerName { get; set; } = string.Empty; // (see comment above)
    // The logged-in customer's ID (confirmed from database)
    public int CustomerId { get; set; } // (see comment above)

    // List of this customer's inquiries to display
    public List<InquiryInfo> Inquiries { get; set; } = new(); // (see comment above)
    // List of available cars for the "new inquiry" form dropdown
    public List<CarInfo> AvailableCars { get; set; } = new(); // (see comment above)

    // Bind the new-inquiry form fields from the POST request body
    [BindProperty] // (see comment above)
    public NewInquiryForm NewInquiry { get; set; } = new(); // (see comment above)

    // Nested class representing one inquiry row shown in the list
    public class InquiryInfo // (see comment above)
    { // Open block
        // Unique identifier of the inquiry
        public int InquiryId { get; set; } // (see comment above)
        // Date the inquiry was sent
        public DateTime Date { get; set; } // (see comment above)
        // Description of the car the inquiry is about (or "General inquiry")
        public string Car { get; set; } = string.Empty; // (see comment above)
        // The inquiry message text the customer wrote
        public string Message { get; set; } = string.Empty; // (see comment above)
        // Current status of the inquiry (Unassigned/Assigned/Replied)
        public string Status { get; set; } = string.Empty; // (see comment above)
        // Reply text from staff, if any (null when not replied)
        public string? Reply { get; set; } // (see comment above)
    } // End block

    // Nested class representing a car option in the new-inquiry dropdown
    public class CarInfo // (see comment above)
    { // Open block
        // Unique identifier of the car
        public int CarId { get; set; } // (see comment above)
        // Manufacturing year of the car
        public int Year { get; set; } // (see comment above)
        // Model name of the car
        public string ModelName { get; set; } = string.Empty; // (see comment above)
        // Exterior color of the car
        public string Color { get; set; } = string.Empty; // (see comment above)
    } // End block

    // Nested class holding the fields submitted by the new-inquiry form
    public class NewInquiryForm // (see comment above)
    { // Open block
        // Optional car the inquiry is about (null means general inquiry)
        public int? CarId { get; set; } // (see comment above)
        // The message body of the inquiry
        public string Message { get; set; } = string.Empty; // (see comment above)
    } // End block

    // GET handler that loads the customer's inquiries and pre-selects a car if carId was passed
    public async Task<IActionResult> OnGetAsync(int? carId) // (see comment above)
    { // Open block
        // Authenticate and load the current customer; redirect if not valid
        var auth = await LoadCustomerAsync(); // (see comment above)
        // If authentication returned a redirect result, return it immediately
        if (auth != null) return auth; // (see comment above)
        // If a carId was provided in the query string, pre-select it in the form
        if (carId.HasValue) NewInquiry.CarId = carId.Value; // (see comment above)
        // Load the inquiries list and available cars for the page
        await LoadDataAsync(); // (see comment above)
        // Render the page
        return Page(); // (see comment above)
    } // End block

    // POST handler that creates a new inquiry for the logged-in customer
    public async Task<IActionResult> OnPostNewInquiryAsync() // (see comment above)
    { // Open block
        // Authenticate and load the current customer; redirect if not valid
        var auth = await LoadCustomerAsync(); // (see comment above)
        // If authentication returned a redirect result, return it immediately
        if (auth != null) return auth; // (see comment above)

        // Validate that the message is not empty
        if (string.IsNullOrWhiteSpace(NewInquiry.Message)) // (see comment above)
        { // Open block
            // Add a model-state error so the view can display it
            ModelState.AddModelError("NewInquiry.Message", "Message is required."); // (see comment above)
            // Reload page data so the form can re-render with the error
            await LoadDataAsync(); // (see comment above)
            // Return the page with validation errors
            return Page(); // (see comment above)
        } // End block

        // Create a SQL connection using the configured DefaultConnection connection string
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously
        await conn.OpenAsync(); // (see comment above)

        // SQL to compute the next Inquiry_ID manually, with locks to avoid race conditions
        const string nextIdSql = "SELECT ISNULL(MAX(Inquiry_ID),0)+1 FROM dbo.Inquiry WITH (UPDLOCK, HOLDLOCK)"; // (see comment above)
        // Variable to hold the generated inquiry id
        int inquiryId; // (see comment above)
        // Execute the next-id query in its own command scope
        await using (var nextIdCommand = new SqlCommand(nextIdSql, conn)) // (see comment above)
        { // Open block
            // Read the scalar result and convert it to int
            inquiryId = Convert.ToInt32(await nextIdCommand.ExecuteScalarAsync()); // (see comment above)
        } // End block

        // SQL to insert the new inquiry row (customer inquiry: Customer_ID set, Guest_ID NULL, Status Unassigned)
        const string insertSql = @"
            INSERT INTO dbo.Inquiry (Inquiry_ID, Message, Reply, Date_Sent, Status, Guest_ID, Agent_ID, Admin_Id, Customer_ID, Car_ID)
            VALUES (@InquiryId, @Message, NULL, @DateSent, @Status, NULL, NULL, NULL, @CustomerId, @CarId)";

        // Execute the insert command in its own scope
        await using (var insertCommand = new SqlCommand(insertSql, conn)) // (see comment above)
        { // Open block
            // Bind the generated inquiry id
            insertCommand.Parameters.AddWithValue("@InquiryId", inquiryId); // (see comment above)
            // Bind the trimmed message text
            insertCommand.Parameters.AddWithValue("@Message", NewInquiry.Message.Trim()); // (see comment above)
            // Bind today's date as the date sent
            insertCommand.Parameters.AddWithValue("@DateSent", DateTime.Today); // (see comment above)
            // Bind the initial status as Unassigned (staff will assign/reply later)
            insertCommand.Parameters.AddWithValue("@Status", "Unassigned"); // (see comment above)
            // Bind the logged-in customer's id
            insertCommand.Parameters.AddWithValue("@CustomerId", CustomerId); // (see comment above)
            // Bind the optional car id, or DBNull when no car was selected
            insertCommand.Parameters.AddWithValue("@CarId", (object?)NewInquiry.CarId ?? DBNull.Value); // (see comment above)
            // Execute the insert (no result set expected)
            await insertCommand.ExecuteNonQueryAsync(); // (see comment above)
        } // End block

        // Redirect back to the inquiries page (PRG pattern) so refresh doesn't resubmit
        return RedirectToPage("/Customer/Inquiries"); // (see comment above)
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
        await using var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously
        await connection.OpenAsync(); // (see comment above)

        // SQL to confirm the session user is an active customer and fetch their name
        const string customerSql = @"
            SELECT c.Customer_ID, u.First_Name, u.Last_Name
            FROM dbo.Customer c
            JOIN dbo.Users u ON u.User_ID = c.Customer_ID
            WHERE c.Customer_ID = @CustomerId AND u.Account_Status = 'Active'";

        // Create a command for the customer lookup
        await using var customerCommand = new SqlCommand(customerSql, connection); // (see comment above)
        // Bind the session user id to the @CustomerId parameter
        customerCommand.Parameters.AddWithValue("@CustomerId", userId); // (see comment above)

        // Execute the query and get a reader for the result
        await using var customerReader = await customerCommand.ExecuteReaderAsync(); // (see comment above)
        // If an active customer row is found, capture id and name
        if (await customerReader.ReadAsync()) // (see comment above)
        { // Open block
            // Store the confirmed customer id
            CustomerId = customerReader.GetInt32(0); // (see comment above)
            // Build and store the customer's full name from first and last name
            CustomerName = $"{customerReader.GetString(1)} {customerReader.GetString(2)}"; // (see comment above)
            // Return null to indicate authentication succeeded (no redirect needed)
            return null; // (see comment above)
        } // End block

        // No active customer found for this session user -> signal redirect to Login
        return RedirectToPage("/Login"); // (see comment above)
    } // End block

    // Helper that loads the customer's inquiries and the available-cars dropdown data
    private async Task LoadDataAsync() // (see comment above)
    { // Open block
        // Clear any previously loaded inquiries to avoid duplicates on re-render
        Inquiries.Clear(); // (see comment above)
        // Clear any previously loaded car options to avoid duplicates on re-render
        AvailableCars.Clear(); // (see comment above)

        // Create a SQL connection using the configured DefaultConnection connection string
        await using var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously
        await connection.OpenAsync(); // (see comment above)

        // SQL to load all inquiries for this customer, with a computed car label
        const string inquiriesSql = @"
            SELECT i.Inquiry_ID, i.Date_Sent, i.Message, i.Status, i.Reply,
                   CASE WHEN c.Car_ID IS NULL THEN 'General inquiry'
                        ELSE CONCAT(c.Manufacturing_Year, ' ', cm.Model_Name)
                   END AS Car
            FROM dbo.Inquiry i
            LEFT JOIN dbo.Car c ON c.Car_ID = i.Car_ID
            LEFT JOIN dbo.Car_Model cm ON cm.Model_ID = c.Model_ID
            WHERE i.Customer_ID = @CustomerId
            ORDER BY i.Date_Sent DESC, i.Inquiry_ID DESC";

        // Execute the inquiries query in its own command/reader scope
        await using (var inquiriesCommand = new SqlCommand(inquiriesSql, connection)) // (see comment above)
        { // Open block
            // Bind the confirmed customer id to the @CustomerId parameter
            inquiriesCommand.Parameters.AddWithValue("@CustomerId", CustomerId); // (see comment above)
            // Execute the query and get a reader for the inquiry rows
            await using var inquiriesReader = await inquiriesCommand.ExecuteReaderAsync(); // (see comment above)
            // Iterate over each inquiry row
            while (await inquiriesReader.ReadAsync()) // (see comment above)
            { // Open block
                // Map the row into an InquiryInfo object and add it to the Inquiries list
                Inquiries.Add(new InquiryInfo // (see comment above)
                { // Open block
                    // Read the inquiry ID (column 0)
                    InquiryId = inquiriesReader.GetInt32(0), // (see comment above)
                    // Read the date sent (column 1)
                    Date = inquiriesReader.GetDateTime(1), // (see comment above)
                    // Read the message text (column 2) or empty string if NULL
                    Message = inquiriesReader.IsDBNull(2) ? "" : inquiriesReader.GetString(2), // (see comment above)
                    // Read the status (column 3) or empty string if NULL
                    Status = inquiriesReader.IsDBNull(3) ? "" : inquiriesReader.GetString(3), // (see comment above)
                    // Read the reply text (column 4) or null if no reply yet
                    Reply = inquiriesReader.IsDBNull(4) ? null : inquiriesReader.GetString(4), // (see comment above)
                    // Read the computed car label (column 5) or empty string if NULL
                    Car = inquiriesReader.IsDBNull(5) ? "" : inquiriesReader.GetString(5) // (see comment above)
                }); // (see comment above)
            } // End block
        } // End block

        // SQL to load available cars for the new-inquiry dropdown
        const string carsSql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, m.Model_Name, c.Color
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            WHERE c.Status = 'Available'
            ORDER BY c.Car_ID";

        // Execute the cars query in its own command/reader scope
        await using (var carsCommand = new SqlCommand(carsSql, connection)) // (see comment above)
        { // Open block
            // Execute the query and get a reader for the car rows
            await using var carsReader = await carsCommand.ExecuteReaderAsync(); // (see comment above)
            // Iterate over each available car row
            while (await carsReader.ReadAsync()) // (see comment above)
            { // Open block
                // Map the row into a CarInfo object and add it to the AvailableCars list
                AvailableCars.Add(new CarInfo // (see comment above)
                { // Open block
                    // Read the car ID (column 0)
                    CarId = carsReader.GetInt32(0), // (see comment above)
                    // Read the manufacturing year (column 1)
                    Year = carsReader.GetInt32(1), // (see comment above)
                    // Read the model name (column 2)
                    ModelName = carsReader.GetString(2), // (see comment above)
                    // Read the color (column 3) or empty string if NULL
                    Color = carsReader.IsDBNull(3) ? "" : carsReader.GetString(3) // (see comment above)
                }); // (see comment above)
            } // End block
        } // End block
    } // End block
} // End block
