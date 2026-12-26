// Import ASP.NET Core MVC attributes and IActionResult types used by Razor Pages handlers
using Microsoft.AspNetCore.Mvc; // (see comment above)
// Import Razor Pages base classes and PageModel used by this page
using Microsoft.AspNetCore.Mvc.RazorPages; // (see comment above)
// Import SQL Server ADO.NET types used to query the database directly
using Microsoft.Data.SqlClient; // (see comment above)

// Declare the namespace for the Customer area Razor Pages
namespace DriveDeal_Team13.Pages.Customer; // (see comment above)

// Define the page model class for the Customer Sales/Purchases page
public class SalesModel : PageModel // (see comment above)
{ // Open block
    // Store the application configuration so the page can read the database connection string
    private readonly IConfiguration _configuration; // (see comment above)

    // Constructor that receives configuration through dependency injection and saves it
    public SalesModel(IConfiguration configuration) // (see comment above)
    { // Open block
        // Save the injected configuration instance into the private field
        _configuration = configuration; // (see comment above)
    } // End block

    // The logged-in customer's ID (loaded from the database after session validation)
    public int CustomerId { get; set; } // (see comment above)
    // The logged-in customer's display name
    public string CustomerName { get; set; } = ""; // (see comment above)
    // Optional error message to show on the page when loading fails
    public string? ErrorMessage { get; set; } // (see comment above)
    // List of sale/purchase records to display to the customer
    public List<SaleInfo> Sales { get; set; } = new(); // (see comment above)

    // Nested class representing one purchase/sale row shown in the view
    public class SaleInfo // (see comment above)
    { // Open block
        // Unique identifier of the sale
        public int SaleId { get; set; } // (see comment above)
        // Date when the sale was made
        public DateTime SaleDate { get; set; } // (see comment above)
        // Human-readable description of the car (year + model + color)
        public string Car { get; set; } = ""; // (see comment above)
        // Final agreed price of the sale
        public decimal FinalPrice { get; set; } // (see comment above)
        // Payment type (e.g., Cash, Installments)
        public string PaymentType { get; set; } = ""; // (see comment above)
        // Current status of the sale
        public string Status { get; set; } = ""; // (see comment above)
        // Remaining balance = Final_Price minus sum of paid payments (computed in SQL)
        public decimal RemainingBalance { get; set; } // (see comment above)
    } // End block

    // GET handler that loads the logged-in customer's purchases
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

        // Wrap database work in try/catch so errors can be shown as a friendly message
        try // (see comment above)
        { // Open block
            // Create a SQL connection using the configured DefaultConnection connection string
            await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
            // Open the database connection asynchronously
            await conn.OpenAsync(); // (see comment above)

            // SQL to confirm the session user is an active customer and fetch their name
            const string customerSql = @"
                SELECT c.Customer_ID, u.First_Name, u.Last_Name
                FROM dbo.Customer c
                JOIN dbo.Users u ON u.User_ID = c.Customer_ID
                WHERE c.Customer_ID = @CustomerId AND u.Account_Status = 'Active'";
            // Execute the customer lookup in its own command scope
            await using (var customerCmd = new SqlCommand(customerSql, conn)) // (see comment above)
            { // Open block
                // Bind the session user id to the @CustomerId parameter
                customerCmd.Parameters.AddWithValue("@CustomerId", userId); // (see comment above)
                // Execute the query and get a reader for the result
                await using var reader = await customerCmd.ExecuteReaderAsync(); // (see comment above)
                // If no active customer row is found, the session is invalid -> redirect to Login
                if (!await reader.ReadAsync()) return RedirectToPage("/Login"); // (see comment above)
                // Store the confirmed customer id
                CustomerId = reader.GetInt32(0); // (see comment above)
                // Build and store the customer's full name from first and last name
                CustomerName = $"{reader.GetString(1)} {reader.GetString(2)}".Trim(); // (see comment above)
            } // End block

            // SQL to load this customer's sales with car info and a computed remaining balance
            // RemainingBalance is calculated via a correlated subquery summing Paid payments for the sale
            const string salesSql = @"
                SELECT s.Sale_ID, s.Sale_Date, s.Final_Price, s.Payment_Type, s.Status,
                       c.Manufacturing_Year, m.Model_Name, c.Color,
                       s.Final_Price - ISNULL((SELECT SUM(p.Amount) FROM dbo.Payment p WHERE p.Sale_ID = s.Sale_ID AND p.Status = 'Paid'), 0) AS RemainingBalance
                FROM dbo.Sale s
                JOIN dbo.Car c ON c.Car_ID = s.Car_ID
                JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
                WHERE s.Customer_ID = @CustomerId
                ORDER BY s.Sale_Date DESC, s.Sale_ID DESC";
            // Execute the sales query in its own command scope
            await using (var salesCmd = new SqlCommand(salesSql, conn)) // (see comment above)
            { // Open block
                // Bind the confirmed customer id to the query parameter
                salesCmd.Parameters.AddWithValue("@CustomerId", CustomerId); // (see comment above)
                // Execute the query and get a reader for the sale rows
                await using var reader = await salesCmd.ExecuteReaderAsync(); // (see comment above)
                // Iterate over each sale row returned
                while (await reader.ReadAsync()) // (see comment above)
                { // Open block
                    // Read the car manufacturing year from column 5
                    var year = reader.GetInt32(5); // (see comment above)
                    // Read the car model name from column 6
                    var model = reader.GetString(6); // (see comment above)
                    // Read the car color from column 7, defaulting to empty string if NULL
                    var color = reader.IsDBNull(7) ? "" : reader.GetString(7); // (see comment above)
                    // Map the row into a SaleInfo object and add it to the Sales list
                    Sales.Add(new SaleInfo // (see comment above)
                    { // Open block
                        // Read the sale ID (column 0)
                        SaleId = reader.GetInt32(0), // (see comment above)
                        // Read the sale date (column 1)
                        SaleDate = reader.GetDateTime(1), // (see comment above)
                        // Read the final price (column 2)
                        FinalPrice = reader.GetDecimal(2), // (see comment above)
                        // Read the payment type (column 3) or empty string if NULL
                        PaymentType = reader.IsDBNull(3) ? "" : reader.GetString(3), // (see comment above)
                        // Read the sale status (column 4) or empty string if NULL
                        Status = reader.IsDBNull(4) ? "" : reader.GetString(4), // (see comment above)
                        // Compose a friendly car description string
                        Car = $"{year} {model} ({color})", // (see comment above)
                        // Read the computed remaining balance (column 8), defaulting to 0 if NULL
                        RemainingBalance = reader.IsDBNull(8) ? 0 : reader.GetDecimal(8) // (see comment above)
                    }); // (see comment above)
                } // End block
            } // End block
        } // End block
        // Catch any exception (e.g., DB connection issues) and surface a friendly error
        catch (Exception ex) // (see comment above)
        { // Open block
            // Store a user-facing error message including the exception detail
            ErrorMessage = $"Could not load purchases: {ex.Message}"; // (see comment above)
        } // End block

        // Render the page with the loaded sales (or an error message)
        return Page(); // (see comment above)
    } // End block
} // End block
