// Import the Razor Pages framework for creating page models
using Microsoft.AspNetCore.Mvc.RazorPages; // (see comment above)
// Import SQL Server data access library
using Microsoft.Data.SqlClient; // (see comment above)

// Define the namespace for this Guest module page
namespace DriveDeal_Team13.Pages.Guest; // (see comment above)

// Create a public class for the CarDetails page model that inherits from PageModel
public class CarDetailsModel : PageModel // (see comment above)
{ // Open block
    // Private field to hold configuration settings
    private readonly IConfiguration _configuration; // (see comment above)
    // Constructor that accepts and stores the configuration parameter
    public CarDetailsModel(IConfiguration configuration) { _configuration = configuration; } // (see comment above)

    // Public nullable property to hold the car detail data
    public CarDetail? Car { get; set; } // (see comment above)

    // Define a nested class to represent detailed car information
    public class CarDetail // (see comment above)
    { // Open block
        // Property to store the unique car identifier
        public int CarId { get; set; } // (see comment above)
        // Property to store the manufacturing year of the car
        public int Year { get; set; } // (see comment above)
        // Property to store the car brand name
        public string Brand { get; set; } = ""; // (see comment above)
        // Property to store the car model name
        public string ModelName { get; set; } = ""; // (see comment above)
        // Property to store the body type of the car
        public string BodyType { get; set; } = ""; // (see comment above)
        // Property to store the fuel type of the car
        public string FuelType { get; set; } = ""; // (see comment above)
        // Property to store the transmission type of the car
        public string Transmission { get; set; } = ""; // (see comment above)
        // Property to store the car color
        public string Color { get; set; } = ""; // (see comment above)
        // Property to store the car mileage in kilometers
        public int Mileage { get; set; } // (see comment above)
        // Property to store the asking price of the car
        public decimal Price { get; set; } // (see comment above)
    } // End block

    // Async method to handle GET requests with car ID parameter
    public async Task OnGetAsync(int id) // (see comment above)
    { // Open block
        // Create a new SQL connection using the connection string from configuration
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously
        await conn.OpenAsync(); // (see comment above)
        // Define a constant SQL query string to get car details with joins
        const string sql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, b.Brand_Name, m.Model_Name, m.Body_Type, m.Fuel_Type,
                   c.Transmission, c.Color, c.Mileage, c.Asking_Price
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            JOIN dbo.Brand b ON b.Brand_ID = m.Brand_ID
            WHERE c.Car_ID = @Id AND c.Status = 'Available'";
        // Create a SQL command with the query and connection
        await using var cmd = new SqlCommand(sql, conn); // (see comment above)
        // Add the car ID parameter to the command
        cmd.Parameters.AddWithValue("@Id", id); // (see comment above)
        // Execute the command and get a data reader
        await using var reader = await cmd.ExecuteReaderAsync(); // (see comment above)
        // Check if there is data in the current row
        if (await reader.ReadAsync()) // (see comment above)
        { // Open block
            // Create a new CarDetail object with data from the current row
            Car = new CarDetail // (see comment above)
            { // Open block
                // Get the car ID from the first column
                CarId = reader.GetInt32(0), // (see comment above)
                // Get the manufacturing year from the second column
                Year = reader.GetInt32(1), // (see comment above)
                // Get the brand name from the third column
                Brand = reader.GetString(2), // (see comment above)
                // Get the model name from the fourth column
                ModelName = reader.GetString(3), // (see comment above)
                // Get the body type from the fifth column, or empty string if null
                BodyType = reader.IsDBNull(4) ? "" : reader.GetString(4), // (see comment above)
                // Get the fuel type from the sixth column, or empty string if null
                FuelType = reader.IsDBNull(5) ? "" : reader.GetString(5), // (see comment above)
                // Get the transmission from the seventh column, or empty string if null
                Transmission = reader.IsDBNull(6) ? "" : reader.GetString(6), // (see comment above)
                // Get the color from the eighth column, or empty string if null
                Color = reader.IsDBNull(7) ? "" : reader.GetString(7), // (see comment above)
                // Get the mileage from the ninth column, or 0 if null
                Mileage = reader.IsDBNull(8) ? 0 : reader.GetInt32(8), // (see comment above)
                // Get the price from the tenth column, or 0 if null
                Price = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9) // (see comment above)
            }; // End block
        } // End block
    } // End block
} // End block
