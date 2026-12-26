// Import ASP.NET Core MVC attributes and IActionResult types used by Razor Pages handlers
using Microsoft.AspNetCore.Mvc; // (see comment above)
// Import Razor Pages base classes and PageModel used by this page
using Microsoft.AspNetCore.Mvc.RazorPages; // (see comment above)
// Import SQL Server ADO.NET types used to query the database directly
using Microsoft.Data.SqlClient; // (see comment above)

// Declare the namespace for the Customer area Razor Pages
namespace DriveDeal_Team13.Pages.Customer; // (see comment above)

// Define the page model class for the Customer Dashboard page
public class DashboardModel : PageModel // (see comment above)
{ // Open block
    // Store the application configuration so the page can read the database connection string
    private readonly IConfiguration _configuration; // (see comment above)

    // Constructor that receives configuration through dependency injection and saves it
    public DashboardModel(IConfiguration configuration) // (see comment above)
    { // Open block
        // Save the injected configuration instance into the private field
        _configuration = configuration; // (see comment above)
    } // End block

    // The logged-in customer's display name shown on the dashboard
    public string CustomerName { get; set; } = string.Empty; // (see comment above)
    // The logged-in customer's ID (confirmed from database)
    public int CustomerId { get; set; } // (see comment above)

    // List of available cars to show as a quick preview on the dashboard
    public List<CarInfo> AvailableCars { get; set; } = new(); // (see comment above)
    // List of the customer's most recent inquiries to show on the dashboard
    public List<InquiryInfo> RecentInquiries { get; set; } = new(); // (see comment above)

    // Nested class representing a car summary shown on the dashboard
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
        // Mileage of the car in kilometers
        public int Mileage { get; set; } // (see comment above)
        // Asking price of the car
        public decimal Price { get; set; } // (see comment above)
        // Current status of the car
        public string Status { get; set; } = string.Empty; // (see comment above)
    } // End block

    // Nested class representing an inquiry summary shown on the dashboard
    public class InquiryInfo // (see comment above)
    { // Open block
        // Unique identifier of the inquiry
        public int InquiryId { get; set; } // (see comment above)
        // Date the inquiry was sent
        public DateTime Date { get; set; } // (see comment above)
        // Description of the car the inquiry is about (or "General inquiry")
        public string Car { get; set; } = string.Empty; // (see comment above)
        // Current status of the inquiry (Unassigned/Assigned/Replied)
        public string Status { get; set; } = string.Empty; // (see comment above)
        // Reply text from staff, if any (null when not replied)
        public string? Reply { get; set; } // (see comment above)
    } // End block

    // GET handler that loads dashboard data for the logged-in customer
    public async Task<IActionResult> OnGetAsync() // (see comment above)
    { // Open block
        // Read the logged-in user's role from session to enforce customer-only access
        var role = HttpContext.Session.GetString("UserRole"); // (see comment above)
        // If not a customer or the session user id is missing/invalid, redirect to Login
        if (role != "Customer" || !int.TryParse(HttpContext.Session.GetString("UserId"), out var userId)) // (see comment above)
        { // Open block
            // Redirect unauthenticated/invalid sessions to the login page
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

        // Execute the customer lookup in its own command/reader scope
        await using (var customerCommand = new SqlCommand(customerSql, connection)) // (see comment above)
        { // Open block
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
            } // End block
            else // (see comment above)
            { // Open block
                // No active customer found for this session user -> force re-login
                return RedirectToPage("/Login"); // (see comment above)
            } // End block
        } // End block

        // SQL to load all currently available cars for the dashboard preview
        const string carsSql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, m.Model_Name, c.Color,
                   c.Mileage, c.Asking_Price, c.Status
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            WHERE c.Status = 'Available'
            ORDER BY c.Car_ID";

        // Execute the available-cars query in its own command/reader scope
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
                    Color = carsReader.IsDBNull(3) ? "" : carsReader.GetString(3), // (see comment above)
                    // Read the mileage (column 4) or 0 if NULL
                    Mileage = carsReader.IsDBNull(4) ? 0 : carsReader.GetInt32(4), // (see comment above)
                    // Read the asking price (column 5) or 0 if NULL
                    Price = carsReader.IsDBNull(5) ? 0 : carsReader.GetDecimal(5), // (see comment above)
                    // Read the status (column 6) or empty string if NULL
                    Status = carsReader.IsDBNull(6) ? "" : carsReader.GetString(6) // (see comment above)
                }); // (see comment above)
            } // End block
        } // End block

        // SQL to load the 5 most recent inquiries for this customer (with car label or "General inquiry")
        const string inquiriesSql = @"
            SELECT TOP (5) i.Inquiry_ID, i.Date_Sent, i.Status, i.Reply,
                   CASE WHEN c.Car_ID IS NULL THEN 'General inquiry'
                        ELSE CONCAT(c.Manufacturing_Year, ' ', cm.Model_Name)
                   END AS Car
            FROM dbo.Inquiry i
            LEFT JOIN dbo.Car c ON c.Car_ID = i.Car_ID
            LEFT JOIN dbo.Car_Model cm ON cm.Model_ID = c.Model_ID
            WHERE i.Customer_ID = @CustomerId
            ORDER BY i.Date_Sent DESC, i.Inquiry_ID DESC";

        // Execute the recent-inquiries query in its own command/reader scope
        await using (var inquiriesCommand = new SqlCommand(inquiriesSql, connection)) // (see comment above)
        { // Open block
            // Bind the confirmed customer id to the @CustomerId parameter
            inquiriesCommand.Parameters.AddWithValue("@CustomerId", CustomerId); // (see comment above)
            // Execute the query and get a reader for the inquiry rows
            await using var inquiriesReader = await inquiriesCommand.ExecuteReaderAsync(); // (see comment above)
            // Iterate over each recent inquiry row
            while (await inquiriesReader.ReadAsync()) // (see comment above)
            { // Open block
                // Map the row into an InquiryInfo object and add it to the RecentInquiries list
                RecentInquiries.Add(new InquiryInfo // (see comment above)
                { // Open block
                    // Read the inquiry ID (column 0)
                    InquiryId = inquiriesReader.GetInt32(0), // (see comment above)
                    // Read the date the inquiry was sent (column 1)
                    Date = inquiriesReader.GetDateTime(1), // (see comment above)
                    // Read the status (column 2) or empty string if NULL
                    Status = inquiriesReader.IsDBNull(2) ? "" : inquiriesReader.GetString(2), // (see comment above)
                    // Read the reply text (column 3) or null if no reply yet
                    Reply = inquiriesReader.IsDBNull(3) ? null : inquiriesReader.GetString(3), // (see comment above)
                    // Read the computed car label (column 4) or empty string if NULL
                    Car = inquiriesReader.IsDBNull(4) ? "" : inquiriesReader.GetString(4) // (see comment above)
                }); // (see comment above)
            } // End block
        } // End block

        // Render the dashboard page with the loaded data
        return Page(); // (see comment above)
    } // End block
} // End block
