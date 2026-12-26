// Import ASP.NET Core MVC attributes and IActionResult types used by Razor Pages handlers
using Microsoft.AspNetCore.Mvc; // (see comment above)
// Import Razor Pages base classes and PageModel used by this page
using Microsoft.AspNetCore.Mvc.RazorPages; // (see comment above)
// Import SQL Server ADO.NET types used to query the database directly
using Microsoft.Data.SqlClient; // (see comment above)

// Declare the namespace for the Customer area Razor Pages
namespace DriveDeal_Team13.Pages.Customer; // (see comment above)

// Define the page model class for the Customer Browse Cars page, inheriting Razor Pages PageModel
public class BrowseCarsModel : PageModel // (see comment above)
{ // Open block
    // Store the application configuration so the page can read the database connection string
    private readonly IConfiguration _configuration; // (see comment above)
    // Constructor that receives configuration through dependency injection and saves it
    public BrowseCarsModel(IConfiguration configuration) { _configuration = configuration; } // (see comment above)

    // Public list property that holds the car rows to display in the view
    public List<CarRow> Cars { get; set; } = new(); // (see comment above)
    // Bindable query-string property for the search text; SupportsGet allows binding on GET requests
    [BindProperty(SupportsGet = true)] public string? Q { get; set; } // (see comment above)
    // Bindable query-string property for the selected status filter, defaulting to Available
    [BindProperty(SupportsGet = true)] public string Status { get; set; } = "Available"; // (see comment above)

    // Nested class that represents one car record shown in the browse list
    public class CarRow // (see comment above)
    { // Open block
        // Unique identifier of the car
        public int CarId { get; set; } // (see comment above)
        // Manufacturing year of the car
        public int Year { get; set; } // (see comment above)
        // Brand name of the car (e.g., Toyota)
        public string Brand { get; set; } = ""; // (see comment above)
        // Model name of the car (e.g., Corolla)
        public string ModelName { get; set; } = ""; // (see comment above)
        // Body type of the car (e.g., Sedan, SUV)
        public string BodyType { get; set; } = ""; // (see comment above)
        // Fuel type of the car (e.g., Petrol)
        public string FuelType { get; set; } = ""; // (see comment above)
        // Transmission type of the car (e.g., Automatic)
        public string Transmission { get; set; } = ""; // (see comment above)
        // Exterior color of the car
        public string Color { get; set; } = ""; // (see comment above)
        // Mileage of the car in kilometers
        public int Mileage { get; set; } // (see comment above)
        // Asking price of the car
        public decimal Price { get; set; } // (see comment above)
        // Current status of the car (Available, Reserved, Sold)
        public string Status { get; set; } = ""; // (see comment above)
    } // End block

    // GET handler that loads cars for the logged-in customer, with optional search and status filters
    public async Task<IActionResult> OnGetAsync() // (see comment above)
    { // Open block
        // Read the logged-in user's role from session to enforce customer-only access
        var role = HttpContext.Session.GetString("UserRole"); // (see comment above)
        // If the current session is not a logged-in Customer, redirect to the Login page
        if (role != "Customer") return RedirectToPage("/Login"); // (see comment above)

        // Create a SQL connection using the configured DefaultConnection connection string
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously before running queries
        await conn.OpenAsync(); // (see comment above)

        // Define the SQL query that joins Car, Car_Model, and Brand and applies status + search filters
        var sql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, b.Brand_Name, m.Model_Name, m.Body_Type, m.Fuel_Type,
                   c.Transmission, c.Color, c.Mileage, c.Asking_Price, c.Status
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            JOIN dbo.Brand b ON b.Brand_ID = m.Brand_ID
            WHERE (@Status = 'All' OR c.Status = @Status)
              AND (@Q IS NULL OR @Q = '' OR m.Model_Name LIKE @Like OR b.Brand_Name LIKE @Like OR c.Color LIKE @Like OR CAST(c.Manufacturing_Year AS varchar(10)) LIKE @Like)
            ORDER BY CASE WHEN c.Status='Available' THEN 0 WHEN c.Status='Reserved' THEN 1 ELSE 2 END, c.Car_ID DESC";

        // Create a SQL command with the query text and the open connection
        await using var cmd = new SqlCommand(sql, conn); // (see comment above)
        // Bind the status filter parameter; fall back to Available when the value is missing/blank
        cmd.Parameters.AddWithValue("@Status", string.IsNullOrWhiteSpace(Status) ? "Available" : Status); // (see comment above)
        // Bind the raw search query parameter, converting null to DBNull for SQL
        cmd.Parameters.AddWithValue("@Q", (object?)Q ?? DBNull.Value); // (see comment above)
        // Bind the LIKE pattern parameter by wrapping the trimmed search text with % wildcards
        cmd.Parameters.AddWithValue("@Like", $"%{Q?.Trim()}%"); // (see comment above)

        // Execute the query and obtain a forward-only reader for the result rows
        await using var reader = await cmd.ExecuteReaderAsync(); // (see comment above)
        // Loop through each returned row asynchronously
        while (await reader.ReadAsync()) // (see comment above)
        { // Open block
            // Map the current database row into a CarRow object and add it to the Cars list
            Cars.Add(new CarRow // (see comment above)
            { // Open block
                // Read the car ID (integer column 0)
                CarId = reader.GetInt32(0), // (see comment above)
                // Read the manufacturing year (integer column 1)
                Year = reader.GetInt32(1), // (see comment above)
                // Read the brand name (string column 2)
                Brand = reader.GetString(2), // (see comment above)
                // Read the model name (string column 3)
                ModelName = reader.GetString(3), // (see comment above)
                // Read body type (column 4) or use empty string when NULL
                BodyType = reader.IsDBNull(4) ? "" : reader.GetString(4), // (see comment above)
                // Read fuel type (column 5) or use empty string when NULL
                FuelType = reader.IsDBNull(5) ? "" : reader.GetString(5), // (see comment above)
                // Read transmission (column 6) or use empty string when NULL
                Transmission = reader.IsDBNull(6) ? "" : reader.GetString(6), // (see comment above)
                // Read color (column 7) or use empty string when NULL
                Color = reader.IsDBNull(7) ? "" : reader.GetString(7), // (see comment above)
                // Read mileage (column 8) or use 0 when NULL
                Mileage = reader.IsDBNull(8) ? 0 : reader.GetInt32(8), // (see comment above)
                // Read asking price (column 9) or use 0 when NULL
                Price = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9), // (see comment above)
                // Read status (column 10) or use empty string when NULL
                Status = reader.IsDBNull(10) ? "" : reader.GetString(10) // (see comment above)
            }); // (see comment above)
        } // End block

        // Render the page with the populated Cars list
        return Page(); // (see comment above)
    } // End block
} // End block
