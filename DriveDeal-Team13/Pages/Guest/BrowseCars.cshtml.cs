// Import the Razor Pages framework for creating page models
using Microsoft.AspNetCore.Mvc.RazorPages; // (see comment above)
// Import SQL Server data access library
using Microsoft.Data.SqlClient; // (see comment above)

// Define the namespace for this Guest module page
namespace DriveDeal_Team13.Pages.Guest; // (see comment above)

// Create a public class for the BrowseCars page model that inherits from PageModel
public class BrowseCarsModel : PageModel // (see comment above)
{ // Open block
    // Private field to hold configuration settings
    private readonly IConfiguration _configuration; // (see comment above)
    // Constructor that accepts and stores the configuration parameter
    public BrowseCarsModel(IConfiguration configuration) { _configuration = configuration; } // (see comment above)

    // Public property to hold a list of car data rows
    public List<CarRow> Cars { get; set; } = new(); // (see comment above)
    // Public property to hold the search query parameter from the URL
    public string? Q { get; set; } // (see comment above)

    // Define a nested class to represent car information in the list
    public class CarRow // (see comment above)
    { // Open block
        // Property to store the unique car identifier
        public int CarId { get; set; } // (see comment above)
        // Property to store the manufacturing year of the car
        public int Year { get; set; } // (see comment above)
        // Property to store the car brand name
        public string Brand { get; set; } = ""; // (see comment above)
        // Property to store the car model name
        public string ModelName { get; set; } = ""; // (see comment above)
        // Property to store the car color
        public string Color { get; set; } = ""; // (see comment above)
        // Property to store the car mileage in kilometers
        public int Mileage { get; set; } // (see comment above)
        // Property to store the asking price of the car
        public decimal Price { get; set; } // (see comment above)
        // Property to store the current status of the car
        public string Status { get; set; } = ""; // (see comment above)
    } // End block

    // Async method to handle GET requests to load car data
    public async Task OnGetAsync(string? q) // (see comment above)
    { // Open block
        // Store the search query parameter in the class property
        Q = q; // (see comment above)
        // Create a new SQL connection using the connection string from configuration
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously
        await conn.OpenAsync(); // (see comment above)

        // Define a constant SQL query string to select available cars with joins
        const string sql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, b.Brand_Name, m.Model_Name, c.Color, c.Mileage, c.Asking_Price, c.Status
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            JOIN dbo.Brand b ON b.Brand_ID = m.Brand_ID
            WHERE c.Status = 'Available'
              AND (@Q IS NULL OR @Q = '' OR m.Model_Name LIKE @Like OR b.Brand_Name LIKE @Like OR c.Color LIKE @Like OR CAST(c.Manufacturing_Year AS varchar(10)) LIKE @Like)
            ORDER BY c.Car_ID DESC";
        // Create a SQL command with the query and connection
        await using var cmd = new SqlCommand(sql, conn); // (see comment above)
        // Add the search query parameter to the command, handling null values
        cmd.Parameters.AddWithValue("@Q", (object?)q ?? DBNull.Value); // (see comment above)
        // Add the LIKE pattern parameter for searching
        cmd.Parameters.AddWithValue("@Like", $"%{q?.Trim()}%"); // (see comment above)
        // Execute the command and get a data reader
        await using var reader = await cmd.ExecuteReaderAsync(); // (see comment above)
        // Loop through each row in the result set
        while (await reader.ReadAsync()) // (see comment above)
        { // Open block
            // Add a new car row to the list with data from the current row
            Cars.Add(new CarRow // (see comment above)
            { // Open block
                // Get the car ID from the first column
                CarId = reader.GetInt32(0), // (see comment above)
                // Get the manufacturing year from the second column
                Year = reader.GetInt32(1), // (see comment above)
                // Get the brand name from the third column
                Brand = reader.GetString(2), // (see comment above)
                // Get the model name from the fourth column
                ModelName = reader.GetString(3), // (see comment above)
                // Get the color from the fifth column, or empty string if null
                Color = reader.IsDBNull(4) ? "" : reader.GetString(4), // (see comment above)
                // Get the mileage from the sixth column, or 0 if null
                Mileage = reader.IsDBNull(5) ? 0 : reader.GetInt32(5), // (see comment above)
                // Get the price from the seventh column, or 0 if null
                Price = reader.IsDBNull(6) ? 0 : reader.GetDecimal(6), // (see comment above)
                // Get the status from the eighth column, or empty string if null
                Status = reader.IsDBNull(7) ? "" : reader.GetString(7) // (see comment above)
            }); // (see comment above)
        } // End block
    } // End block
} // End block
