// Import ASP.NET Core MVC attributes and IActionResult types used by Razor Pages handlers
using Microsoft.AspNetCore.Mvc; // (see comment above)
// Import Razor Pages base classes and PageModel used by this page
using Microsoft.AspNetCore.Mvc.RazorPages; // (see comment above)
// Import SQL Server ADO.NET types used to query the database directly
using Microsoft.Data.SqlClient; // (see comment above)

// Declare the namespace for the Customer area Razor Pages
namespace DriveDeal_Team13.Pages.Customer; // (see comment above)

// Define the page model class for the Customer Car Details page, inheriting Razor Pages PageModel
public class CarDetailsModel : PageModel // (see comment above)
{ // Open block
    // Store the application configuration so the page can read the database connection string
    private readonly IConfiguration _configuration; // (see comment above)
    // Constructor that receives configuration through dependency injection and saves it
    public CarDetailsModel(IConfiguration configuration) { _configuration = configuration; } // (see comment above)

    // Nullable property holding the selected car's details; null means not found
    public CarDetail? Car { get; set; } // (see comment above)

    // Nested class that represents the full details of a single car
    public class CarDetail // (see comment above)
    { // Open block
        // Unique identifier of the car
        public int CarId { get; set; } // (see comment above)
        // Manufacturing year of the car
        public int Year { get; set; } // (see comment above)
        // Brand name of the car
        public string Brand { get; set; } = ""; // (see comment above)
        // Model name of the car
        public string ModelName { get; set; } = ""; // (see comment above)
        // Body type of the car
        public string BodyType { get; set; } = ""; // (see comment above)
        // Fuel type of the car
        public string FuelType { get; set; } = ""; // (see comment above)
        // Transmission type of the car
        public string Transmission { get; set; } = ""; // (see comment above)
        // Exterior color of the car
        public string Color { get; set; } = ""; // (see comment above)
        // Mileage of the car in kilometers
        public int Mileage { get; set; } // (see comment above)
        // Asking price of the car
        public decimal Price { get; set; } // (see comment above)
        // Current status of the car (Available, Reserved, Sold)
        public string Status { get; set; } = ""; // (see comment above)
        // Chassis (VIN) number of the car
        public string ChassisNumber { get; set; } = ""; // (see comment above)
        // Plate number of the car
        public string PlateNumber { get; set; } = ""; // (see comment above)
    } // End block

    // GET handler that loads a single car by id for a logged-in customer
    public async Task<IActionResult> OnGetAsync(int id) // (see comment above)
    { // Open block
        // Read the logged-in user's role from session to enforce customer-only access
        var role = HttpContext.Session.GetString("UserRole"); // (see comment above)
        // If the current session is not a logged-in Customer, redirect to the Login page
        if (role != "Customer") return RedirectToPage("/Login"); // (see comment above)

        // Create a SQL connection using the configured DefaultConnection connection string
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously before running queries
        await conn.OpenAsync(); // (see comment above)

        // Define the SQL query that joins Car/Car_Model/Brand and filters by the requested car id
        const string sql = @"
            SELECT c.Car_ID, c.Manufacturing_Year, b.Brand_Name, m.Model_Name, m.Body_Type, m.Fuel_Type,
                   c.Transmission, c.Color, c.Mileage, c.Asking_Price, c.Status, c.Chassis_Number, c.Plate_Number
            FROM dbo.Car c
            JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
            JOIN dbo.Brand b ON b.Brand_ID = m.Brand_ID
            WHERE c.Car_ID = @Id";

        // Create a SQL command with the query text and the open connection
        await using var cmd = new SqlCommand(sql, conn); // (see comment above)
        // Bind the car id route parameter to the @Id SQL parameter
        cmd.Parameters.AddWithValue("@Id", id); // (see comment above)
        // Execute the query and obtain a reader for the (at most one) result row
        await using var reader = await cmd.ExecuteReaderAsync(); // (see comment above)
        // If a matching row exists, map it into the Car property
        if (await reader.ReadAsync()) // (see comment above)
        { // Open block
            // Construct a CarDetail object from the current database row
            Car = new CarDetail // (see comment above)
            { // Open block
                // Read the car ID (integer column 0)
                CarId = reader.GetInt32(0), // (see comment above)
                // Read the manufacturing year (integer column 1)
                Year = reader.GetInt32(1), // (see comment above)
                // Read the brand name (string column 2)
                Brand = reader.GetString(2), // (see comment above)
                // Read the model name (string column 3)
                ModelName = reader.GetString(3), // (see comment above)
                // Read body type (column 4) or empty string when NULL
                BodyType = reader.IsDBNull(4) ? "" : reader.GetString(4), // (see comment above)
                // Read fuel type (column 5) or empty string when NULL
                FuelType = reader.IsDBNull(5) ? "" : reader.GetString(5), // (see comment above)
                // Read transmission (column 6) or empty string when NULL
                Transmission = reader.IsDBNull(6) ? "" : reader.GetString(6), // (see comment above)
                // Read color (column 7) or empty string when NULL
                Color = reader.IsDBNull(7) ? "" : reader.GetString(7), // (see comment above)
                // Read mileage (column 8) or 0 when NULL
                Mileage = reader.IsDBNull(8) ? 0 : reader.GetInt32(8), // (see comment above)
                // Read asking price (column 9) or 0 when NULL
                Price = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9), // (see comment above)
                // Read status (column 10) or empty string when NULL
                Status = reader.IsDBNull(10) ? "" : reader.GetString(10), // (see comment above)
                // Read chassis number (column 11) or empty string when NULL
                ChassisNumber = reader.IsDBNull(11) ? "" : reader.GetString(11), // (see comment above)
                // Read plate number (column 12) or empty string when NULL
                PlateNumber = reader.IsDBNull(12) ? "" : reader.GetString(12) // (see comment above)
            }; // End block
        } // End block

        // Render the page (Car will be null if the id was not found)
        return Page(); // (see comment above)
    } // End block
} // End block
