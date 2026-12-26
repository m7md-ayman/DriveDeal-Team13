// Import necessary namespaces for data handling, globalization, and SQL operations
using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Models;

// Data record for admin dashboard information containing key metrics and statistics
public sealed record AdminDashboardData(
    int TotalCustomers,           // Total number of customers in the system
    int ActiveCustomers,         // Number of customers with active accounts
    int TotalAgents,             // Total number of sales agents
    int ActiveAgents,           // Number of active sales agents
    int AvailableCars,         // Number of cars available for sale
    int ReservedCars,           // Number of cars under reservation
    int SoldCars,              // Number of cars sold
    int TotalBrands,           // Total number of car brands
    int TotalModels,           // Total number of car models
    int UnassignedInquiries,   // Number of inquiries not yet assigned to agents
    int AssignedInquiries,     // Number of inquiries assigned to agents
    int RepliedInquiries,      // Number of inquiries that have been replied to
    int PendingTestDrives,     // Number of scheduled test drives pending confirmation
    int ActiveReservations,   // Number of active sale reservations
    decimal TotalSalesRevenue, // Total revenue from completed sales
    string ChartData,         // JSON data for dashboard charts
    IReadOnlyList<AdminInquiryRow> RecentUnassignedInquiries, // List of recent unassigned inquiries
    IReadOnlyList<AdminSaleRow> RecentSales);                 // List of recent sales

// Data record for customer information displayed in admin interface
public sealed record AdminCustomerRow(
    int Id,                    // Customer's unique identifier
    string Username,          // Customer's username for login
    string FirstName,         // Customer's first name
    string LastName,          // Customer's last name
    string Email,             // Customer's email address
    string Phone,             // Customer's phone number
    string Status,            // Account status (Active, Suspended, etc.)
    int AssignedAgentId,      // ID of assigned sales agent
    string AssignedAgentName, // Name of assigned sales agent
    int AssignedAdminId,      // ID of admin who created the customer
    string AssignedAdminName) // Name of admin who created the customer
{
    // Computed property to get full name by combining first and last names
    public string FullName => $"{FirstName} {LastName}".Trim();
}

// Data record for sales agent information displayed in admin interface
public sealed record AdminAgentRow(
    int Id,                   // Agent's unique identifier
    string Username,         // Agent's username for login
    string FirstName,        // Agent's first name
    string LastName,         // Agent's last name
    string Email,            // Agent's email address
    string Phone,            // Agent's phone number
    string Status,           // Account status (Active, Suspended, etc.)
    DateTime HireDate,       // Date when the agent was hired
    decimal CommissionRate,  // Commission percentage for the agent
    string CreatedBy,        // Name of admin who created the agent
    int CustomerCount,      // Number of customers assigned to this agent
    int SaleCount)          // Number of sales made by this agent
{
    // Computed property to get full name by combining first and last names
    public string FullName => $"{FirstName} {LastName}".Trim();
}

// Simple option record for dropdown lists and selections
public sealed record AdminOption(int Id, string Label);

// Data record for car brand information
public sealed record AdminBrandRow(int Id, string Name, string AddedBy, int ModelCount, int CarCount);

// Data record for car model information
public sealed record AdminCarModelRow(
    int Id,          // Model's unique identifier
    string Name,     // Model name
    string BodyType, // Body type (e.g., Sedan, SUV, Hatchback)
    string FuelType, // Fuel type (e.g., Gasoline, Diesel, Electric)
    int BrandId,     // ID of the brand this model belongs to
    string BrandName, // Name of the brand this model belongs to
    string AddedBy,  // Name of admin who added this model
    int CarCount);   // Number of cars of this model

// Data record for car information
public sealed record AdminCarRow(
    int Id,              // Car's unique identifier
    string ChassisNumber, // Car's chassis number
    string PlateNumber,   // Car's license plate number
    int ManufacturingYear, // Manufacturing year
    string Transmission,  // Transmission type (Automatic, Manual)
    string Status,       // Current status (Available, Reserved, Sold)
    string Color,        // Car color
    decimal AskingPrice, // Asking price for the car
    int Mileage,        // Car's mileage in kilometers
    int ModelId,        // ID of the car model
    string ModelName,   // Name of the car model
    int BrandId,        // ID of the car brand
    string BrandName,   // Name of the car brand
    string AddedBy,     // Name of admin who added this car
    int InspectionCount) // Number of inspections performed on this car
{
    // Computed property to get display title combining year, brand, and model
    public string DisplayTitle => $"{ManufacturingYear} {BrandName} {ModelName}".Trim();
}

// Data record for car inspection items
public sealed record AdminInspectionItemRow(
    int CarId,          // ID of the car being inspected
    int ItemNumber,    // Sequential number of the inspection item
    string PartChecked, // Name of the part being checked
    string ItemCondition, // Condition of the part (Good, Needs Repair, etc.)
    string Notes,       // Additional notes about the inspection
    string InspectedBy); // Name of person who performed the inspection

// Data record for customer inquiries
public sealed record AdminInquiryRow(
    int Id,              // Inquiry's unique identifier
    string SenderName,  // Name of the person who sent the inquiry
    string SenderEmail,  // Email of the person who sent the inquiry
    string SenderType,   // Type of sender (Customer, Guest)
    string CarLabel,    // Label of the car inquired about (or "General inquiry")
    string Message,      // The inquiry message content
    string? Reply,      // Admin's reply to the inquiry (nullable)
    DateTime DateSent,   // Date when the inquiry was sent
    string Status,      // Current status (Unassigned, Assigned, Replied)
    int? AgentId,       // ID of assigned agent (nullable)
    string AgentName,   // Name of assigned agent
    string AssignedByAdmin); // Name of admin who assigned the inquiry

// Data record for sale payments
public sealed record AdminSalePaymentRow(
    int PaymentId,      // Payment's unique identifier
    int SaleId,         // ID of the sale this payment belongs to
    string Purpose,     // Purpose of the payment (Down payment, Installment, etc.)
    decimal Amount,     // Payment amount
    DateTime? PaymentDate, // Date when payment was made (nullable)
    DateTime? DueDate,  // Due date for the payment (nullable)
    string Status);     // Payment status (Paid, Pending, Overdue)

// Data record for sales information
public sealed record AdminSaleRow(
    int Id,                     // Sale's unique identifier
    DateTime SaleDate,         // Date when the sale was completed
    string Vehicle,            // Vehicle description (Year Brand Model)
    string ChassisNumber,      // Car's chassis number
    string CustomerName,       // Name of the customer who made the purchase
    int AgentId,              // ID of the sales agent who made the sale
    string AgentName,         // Name of the sales agent who made the sale
    decimal FinalPrice,        // Final sale price
    string PaymentType,       // Payment method (Cash, Installment)
    DateTime? ReservationExpiry, // Expiry date for reservation (nullable)
    string Status,             // Sale status (Completed, Active, Reserved)
    decimal PaidAmount)       // Amount already paid by the customer
{
    // Computed property to calculate remaining balance
    public decimal Balance => Math.Max(0, FinalPrice - PaidAmount);
    // Computed property to get formatted date label
    public string DateLabel => SaleDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
}

// Data record for admin profile information
public sealed record AdminProfileData(
    int AdminId,        // Admin's unique identifier
    string Username,    // Admin's username for login
    string FirstName,   // Admin's first name
    string LastName,    // Admin's last name
    string Email,      // Admin's email address
    string Phone,      // Admin's phone number
    string AccountStatus, // Account status (Active, Suspended, etc.)
    int OwnerId,       // ID of the owner this admin reports to
    string OwnerName); // Name of the owner this admin reports to

// Main class for admin operations and database interactions
public sealed class AdminStore(IConfiguration config)
{
    // Connection string for database connection, retrieved from configuration
    private readonly string _connectionString = config.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Missing DefaultConnection in appsettings.");

    // Method to create a new SQL connection using the connection string
    private SqlConnection CreateConnection() => new(_connectionString);

    // Helper method to safely read string values from SQLDataReader, handling DBNull
    private static string Text(SqlDataReader r, string col) =>
        r[col] == DBNull.Value ? "" : Convert.ToString(r[col], CultureInfo.InvariantCulture) ?? "";

    // Helper method to safely read integer values from SQLDataReader, handling DBNull
    private static int Int(SqlDataReader r, string col) =>
        r[col] == DBNull.Value ? 0 : Convert.ToInt32(r[col], CultureInfo.InvariantCulture);

    // Helper method to safely read nullable integer values from SQLDataReader, handling DBNull
    private static int? NullableInt(SqlDataReader r, string col) =>
        r[col] == DBNull.Value ? null : Convert.ToInt32(r[col], CultureInfo.InvariantCulture);

    // Helper method to safely read decimal values from SQLDataReader, handling DBNull
    private static decimal Money(SqlDataReader r, string col) =>
        r[col] == DBNull.Value ? 0m : Convert.ToDecimal(r[col], CultureInfo.InvariantCulture);

    // Helper method to safely read nullable DateTime values from SQLDataReader, handling DBNull
    private static DateTime? NullableDate(SqlDataReader r, string col) =>
        r[col] == DBNull.Value ? null : r.GetDateTime(r.GetOrdinal(col));

    // Async method to execute a SQL query and return a single integer result
    private static async Task<int> ScalarIntAsync(SqlConnection conn, string sql, CancellationToken ct)
    {
        await using var cmd = new SqlCommand(sql, conn);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
    }

    // Async method to execute a SQL query and return a single decimal result
    private static async Task<decimal> ScalarDecimalAsync(SqlConnection conn, string sql, CancellationToken ct)
    {
        await using var cmd = new SqlCommand(sql, conn);
        return Convert.ToDecimal(await cmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
    }

    // Async method to get the next available ID for a database table with locking to prevent race conditions
    private static async Task<int> NextIdAsync(SqlConnection conn, SqlTransaction tx, string table, string key, CancellationToken ct)
    {
        // table and key are fixed literals provided by this class only.
        await using var cmd = new SqlCommand($"SELECT ISNULL(MAX({key}), 0) + 1 FROM dbo.{table} WITH (UPDLOCK, HOLDLOCK);", conn, tx);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
    }

    // -------------------------------------------------------------------------
    // PAGE 23: Admin Dashboard
    // -------------------------------------------------------------------------
    public async Task<AdminDashboardData> GetDashboardAsync(CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);

        var totalCustomers = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Customer;", ct);
        var activeCustomers = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID = c.Customer_ID WHERE u.Account_Status = 'Active';", ct);
        var totalAgents = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Sales_Agent;", ct);
        var activeAgents = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Sales_Agent sa JOIN dbo.Users u ON u.User_ID = sa.Agent_ID WHERE u.Account_Status = 'Active';", ct);
        var availableCars = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Car WHERE Status = 'Available';", ct);
        var reservedCars = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Car WHERE Status = 'Reserved';", ct);
        var soldCars = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Car WHERE Status = 'Sold';", ct);
        var totalBrands = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Brand;", ct);
        var totalModels = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Car_Model;", ct);
        var unassignedInquiries = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Inquiry i LEFT JOIN dbo.Inquiry_Assignment ia ON ia.Inquiry_ID = i.Inquiry_ID WHERE ia.Agent_ID IS NULL OR i.Status = 'Unassigned';", ct);
        var assignedInquiries = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Inquiry WHERE Status = 'Assigned';", ct);
        var repliedInquiries = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Inquiry WHERE Status = 'Replied';", ct);
        var pendingTestDrives = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Test_Drive WHERE Status = 'Pending';", ct);
        var activeReservations = await ScalarIntAsync(conn, "SELECT COUNT(*) FROM dbo.Sale WHERE Status = 'Reserved';", ct);
        var totalSalesRevenue = await ScalarDecimalAsync(conn, "SELECT COALESCE(SUM(Final_Price), 0) FROM dbo.Sale WHERE Status IN ('Completed', 'Active');", ct);

        // Top 6 brands by car count for chart
        var brandNames = new List<string>();
        var brandCounts = new List<int>();
        const string brandSql = """
            SELECT TOP (6) b.Brand_Name, COUNT(c.Car_ID) AS CarCount
            FROM dbo.Brand b
            LEFT JOIN dbo.Car_Model cm ON cm.Brand_ID = b.Brand_ID
            LEFT JOIN dbo.Car c ON c.Model_ID = cm.Model_ID
            GROUP BY b.Brand_ID, b.Brand_Name
            ORDER BY COUNT(c.Car_ID) DESC, b.Brand_Name ASC;
            """;
        await using (var cmd = new SqlCommand(brandSql, conn))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
            {
                brandNames.Add(r.GetString(0));
                brandCounts.Add(r.GetInt32(1));
            }
        }

        // Latest 6 months sales count & revenue
        var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var months = Enumerable.Range(0, 6).Select(i => start.AddMonths(i)).ToArray();
        var monthlyRevenue = months.ToDictionary(d => d, _ => 0m);
        const string monthSql = """
            SELECT YEAR(Sale_Date), MONTH(Sale_Date), COALESCE(SUM(Final_Price), 0)
            FROM dbo.Sale
            WHERE Sale_Date >= @Start
            GROUP BY YEAR(Sale_Date), MONTH(Sale_Date);
            """;
        await using (var cmd = new SqlCommand(monthSql, conn))
        {
            cmd.Parameters.Add("@Start", SqlDbType.Date).Value = start;
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                var key = new DateTime(r.GetInt32(0), r.GetInt32(1), 1);
                if (monthlyRevenue.ContainsKey(key)) monthlyRevenue[key] = r.GetDecimal(2);
            }
        }

        // Recent unassigned inquiries (top 5)
        var recentUnassigned = new List<AdminInquiryRow>();
        const string recentInqSql = """
            SELECT TOP (5)
                i.Inquiry_ID,
                COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(cu.First_Name, ' ', cu.Last_Name))), ''), g.Guest_Name, 'Guest') AS SenderName,
                COALESCE(cu.Email, g.Guest_Email, '') AS SenderEmail,
                CASE WHEN i.Customer_ID IS NOT NULL THEN 'Customer' ELSE 'Guest' END AS SenderType,
                CASE WHEN c.Car_ID IS NULL THEN 'General inquiry' ELSE CONCAT(c.Manufacturing_Year, ' ', b.Brand_Name, ' ', cm.Model_Name) END AS CarLabel,
                CONVERT(VARCHAR(MAX), i.Message) AS Message,
                CONVERT(VARCHAR(MAX), ir.Reply) AS Reply,
                i.Date_Sent,
                i.Status,
                ia.Agent_ID,
                COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(au.First_Name, ' ', au.Last_Name))), ''), 'Unassigned') AS AgentName,
                COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(adm.First_Name, ' ', adm.Last_Name))), ''), '—') AS AdminName
            FROM dbo.Inquiry i
            LEFT JOIN dbo.Users cu ON cu.User_ID = i.Customer_ID
            LEFT JOIN dbo.Guest g ON g.Guest_ID = i.Guest_ID
            LEFT JOIN dbo.Car c ON c.Car_ID = i.Car_ID
            LEFT JOIN dbo.Car_Model cm ON cm.Model_ID = c.Model_ID
            LEFT JOIN dbo.Brand b ON b.Brand_ID = cm.Brand_ID
            LEFT JOIN dbo.Inquiry_Assignment ia ON ia.Inquiry_ID = i.Inquiry_ID
            LEFT JOIN dbo.Inquiry_Reply ir ON ir.Inquiry_ID = i.Inquiry_ID
            LEFT JOIN dbo.Users au ON au.User_ID = ia.Agent_ID
            LEFT JOIN dbo.Users adm ON adm.User_ID = ia.Admin_Id
            WHERE ia.Agent_ID IS NULL OR i.Status = 'Unassigned'
            ORDER BY i.Date_Sent DESC, i.Inquiry_ID DESC;
            """;
        await using (var cmd = new SqlCommand(recentInqSql, conn))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
                recentUnassigned.Add(ReadInquiry(r));
        }

        // Recent sales (top 5)
        var recentSales = new List<AdminSaleRow>();
        const string recentSalesSql = """
            SELECT TOP (5)
                s.Sale_ID, s.Sale_Date,
                CONCAT(c.Manufacturing_Year, ' ', b.Brand_Name, ' ', cm.Model_Name) AS Vehicle,
                c.Chassis_Number,
                CONCAT(cu.First_Name, ' ', cu.Last_Name) AS CustomerName,
                s.Agent_ID,
                CONCAT(au.First_Name, ' ', au.Last_Name) AS AgentName,
                s.Final_Price, s.Payment_Type, s.Reservation_Expiry, s.Status,
                COALESCE((SELECT SUM(p.Amount) FROM dbo.Payment p WHERE p.Sale_ID = s.Sale_ID AND p.Status = 'Paid'), 0) AS PaidAmount
            FROM dbo.Sale s
            JOIN dbo.Car c ON c.Car_ID = s.Car_ID
            JOIN dbo.Car_Model cm ON cm.Model_ID = c.Model_ID
            JOIN dbo.Brand b ON b.Brand_ID = cm.Brand_ID
            JOIN dbo.Users cu ON cu.User_ID = s.Customer_ID
            JOIN dbo.Users au ON au.User_ID = s.Agent_ID
            ORDER BY s.Sale_Date DESC, s.Sale_ID DESC;
            """;
        await using (var cmd = new SqlCommand(recentSalesSql, conn))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
                recentSales.Add(ReadSale(r));
        }

        var chartJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            inventory = new[] { availableCars, reservedCars, soldCars },
            inquiries = new[] { unassignedInquiries, assignedInquiries, repliedInquiries },
            brandNames,
            brandCounts,
            months = months.Select(d => d.ToString("MMM yyyy", CultureInfo.InvariantCulture)).ToArray(),
            monthlyRevenue = months.Select(d => monthlyRevenue[d]).ToArray()
        });

        return new AdminDashboardData(
            totalCustomers, activeCustomers, totalAgents, activeAgents,
            availableCars, reservedCars, soldCars, totalBrands, totalModels,
            unassignedInquiries, assignedInquiries, repliedInquiries,
            pendingTestDrives, activeReservations, totalSalesRevenue,
            chartJson, recentUnassigned, recentSales);
    }

    // -------------------------------------------------------------------------
    // PAGE 24: Manage Accounts (Customers & Sales Agents)
    // -------------------------------------------------------------------------
    public async Task<List<AdminCustomerRow>> GetCustomersAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.User_ID, u.Username, u.First_Name, u.Last_Name, u.Email, u.Phone, u.Account_Status,
                   ca.Agent_ID AS Assigned_Agent_ID,
                   CONCAT(ag.First_Name, ' ', ag.Last_Name) AS AgentName,
                   c.Created_By_User_ID AS Assigned_Admin_ID,
                   CONCAT('Created by: ', ad.First_Name, ' ', ad.Last_Name) AS AdminName
            FROM dbo.Customer c
            JOIN dbo.Users u ON u.User_ID = c.Customer_ID
            LEFT JOIN dbo.Customer_Assignment ca ON ca.Customer_ID = c.Customer_ID
            LEFT JOIN dbo.Users ag ON ag.User_ID = ca.Agent_ID
            LEFT JOIN dbo.Users ad ON ad.User_ID = c.Created_By_User_ID
            ORDER BY u.User_ID DESC;
            """;
        var rows = new List<AdminCustomerRow>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            rows.Add(new AdminCustomerRow(
                Int(r, "User_ID"), Text(r, "Username"), Text(r, "First_Name"), Text(r, "Last_Name"),
                Text(r, "Email"), Text(r, "Phone"), Text(r, "Account_Status"),
                Int(r, "Assigned_Agent_ID"), Text(r, "AgentName").Trim(),
                Int(r, "Assigned_Admin_ID"), Text(r, "AdminName").Trim()));
        }
        return rows;
    }

    public async Task<List<AdminAgentRow>> GetSalesAgentsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.User_ID, u.Username, u.First_Name, u.Last_Name, u.Email, u.Phone, u.Account_Status,
                   sa.Hire_Date, sa.Commision_Rate,
                   CONCAT(creator.First_Name, ' ', creator.Last_Name) AS CreatedBy,
                   (SELECT COUNT(*) FROM dbo.Customer_Assignment ca WHERE ca.Agent_ID = sa.Agent_ID) AS CustomerCount,
                   (SELECT COUNT(*) FROM dbo.Sale s WHERE s.Agent_ID = sa.Agent_ID) AS SaleCount
            FROM dbo.Sales_Agent sa
            JOIN dbo.Users u ON u.User_ID = sa.Agent_ID
            JOIN dbo.Users creator ON creator.User_ID = sa.Created_By_User_ID
            ORDER BY u.User_ID DESC;
            """;
        var rows = new List<AdminAgentRow>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            rows.Add(new AdminAgentRow(
                Int(r, "User_ID"), Text(r, "Username"), Text(r, "First_Name"), Text(r, "Last_Name"),
                Text(r, "Email"), Text(r, "Phone"), Text(r, "Account_Status"),
                r.GetDateTime(r.GetOrdinal("Hire_Date")), Money(r, "Commision_Rate"),
                Text(r, "CreatedBy"), Int(r, "CustomerCount"), Int(r, "SaleCount")));
        }
        return rows;
    }

    public async Task<List<AdminOption>> GetActiveAgentOptionsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT sa.Agent_ID, CONCAT(u.First_Name, ' ', u.Last_Name) AS FullName
            FROM dbo.Sales_Agent sa
            JOIN dbo.Users u ON u.User_ID = sa.Agent_ID
            WHERE u.Account_Status = 'Active'
            ORDER BY u.First_Name, u.Last_Name;
            """;
        var rows = new List<AdminOption>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            rows.Add(new AdminOption(r.GetInt32(0), r.GetString(1)));
        return rows;
    }

    public async Task<List<AdminOption>> GetAllAgentOptionsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT sa.Agent_ID, CONCAT(u.First_Name, ' ', u.Last_Name, CASE WHEN u.Account_Status = 'Suspended' THEN ' (Suspended)' ELSE '' END) AS FullName
            FROM dbo.Sales_Agent sa
            JOIN dbo.Users u ON u.User_ID = sa.Agent_ID
            ORDER BY u.First_Name, u.Last_Name;
            """;
        var rows = new List<AdminOption>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            rows.Add(new AdminOption(r.GetInt32(0), r.GetString(1)));
        return rows;
    }

    public async Task CreateCustomerAsync(
        int adminId, string username, string firstName, string lastName, string email, string? phone,
        string password, int assignedAgentId, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await using (var checkAgent = new SqlCommand("SELECT COUNT(*) FROM dbo.Sales_Agent WHERE Agent_ID = @AgentId;", conn, tx))
            {
                checkAgent.Parameters.Add("@AgentId", SqlDbType.Int).Value = assignedAgentId;
                if (Convert.ToInt32(await checkAgent.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) != 1)
                    throw new InvalidOperationException("Select a valid sales agent for this customer.");
            }

            var userId = await NextIdAsync(conn, tx, "Users", "User_ID", ct);
            await using (var cmd = new SqlCommand(
                "INSERT INTO dbo.Users (User_ID, Username, Email, Password, First_Name, Last_Name, Phone, Account_Status) VALUES (@Id, @Username, @Email, @Password, @First, @Last, @Phone, 'Active');",
                conn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = username;
                cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email;
                cmd.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = DatabaseStore.HashPassword(username, password);
                cmd.Parameters.Add("@First", SqlDbType.VarChar, 50).Value = firstName;
                cmd.Parameters.Add("@Last", SqlDbType.VarChar, 50).Value = lastName;
                cmd.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone;
                await cmd.ExecuteNonQueryAsync(ct);
            }

            await using (var cmd = new SqlCommand(
                "INSERT INTO dbo.Customer (Customer_ID, Created_By_User_ID) VALUES (@Id, @AdminId); INSERT INTO dbo.Customer_Assignment (Customer_ID, Agent_ID) VALUES (@Id, @AgentId);",
                conn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
                cmd.Parameters.Add("@AgentId", SqlDbType.Int).Value = assignedAgentId;
                await cmd.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException("That username, email, or phone number is already in use.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task CreateSalesAgentAsync(
        int adminId, string username, string firstName, string lastName, string email, string? phone,
        string password, DateTime hireDate, decimal commissionRate, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var userId = await NextIdAsync(conn, tx, "Users", "User_ID", ct);
            await using (var cmd = new SqlCommand(
                "INSERT INTO dbo.Users (User_ID, Username, Email, Password, First_Name, Last_Name, Phone, Account_Status) VALUES (@Id, @Username, @Email, @Password, @First, @Last, @Phone, 'Active');",
                conn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = username;
                cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email;
                cmd.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = DatabaseStore.HashPassword(username, password);
                cmd.Parameters.Add("@First", SqlDbType.VarChar, 50).Value = firstName;
                cmd.Parameters.Add("@Last", SqlDbType.VarChar, 50).Value = lastName;
                cmd.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone;
                await cmd.ExecuteNonQueryAsync(ct);
            }

            await using (var cmd = new SqlCommand(
                "INSERT INTO dbo.Sales_Agent (Agent_ID, Hire_Date, Commision_Rate, Created_By_User_ID) VALUES (@Id, @HireDate, @Rate, @AdminId);",
                conn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@HireDate", SqlDbType.Date).Value = hireDate.Date;
                cmd.Parameters.Add("@Rate", SqlDbType.Decimal).Value = commissionRate;
                cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
                await cmd.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException("That username, email, or phone number is already in use.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UpdateCustomerAsync(
        int adminId, int customerId, string firstName, string lastName, string email, string? phone,
        string status, int assignedAgentId, string? newPassword, CancellationToken ct = default)
    {
        if (status is not ("Active" or "Suspended"))
            throw new InvalidOperationException("Status must be Active or Suspended.");

        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            string username;
            await using (var check = new SqlCommand("SELECT u.Username FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID = c.Customer_ID WHERE c.Customer_ID = @Id;", conn, tx))
            {
                check.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                var val = await check.ExecuteScalarAsync(ct);
                if (val is null) throw new InvalidOperationException("Customer account not found.");
                username = Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
            }

            await using (var cmd = new SqlCommand(
                "UPDATE dbo.Users SET First_Name = @First, Last_Name = @Last, Email = @Email, Phone = @Phone, Account_Status = @Status WHERE User_ID = @Id;",
                conn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                cmd.Parameters.Add("@First", SqlDbType.VarChar, 50).Value = firstName;
                cmd.Parameters.Add("@Last", SqlDbType.VarChar, 50).Value = lastName;
                cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email;
                cmd.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone;
                cmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = status;
                await cmd.ExecuteNonQueryAsync(ct);
            }

            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                await using var pwdCmd = new SqlCommand("UPDATE dbo.Users SET Password = @Password WHERE User_ID = @Id;", conn, tx);
                pwdCmd.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                pwdCmd.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = DatabaseStore.HashPassword(username, newPassword);
                await pwdCmd.ExecuteNonQueryAsync(ct);
            }

            await using (var custCmd = new SqlCommand(
                "UPDATE dbo.Customer_Assignment SET Agent_ID = @AgentId WHERE Customer_ID = @Id; IF @@ROWCOUNT = 0 INSERT INTO dbo.Customer_Assignment (Customer_ID, Agent_ID) VALUES (@Id, @AgentId);",
                conn, tx))
            {
                custCmd.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                custCmd.Parameters.Add("@AgentId", SqlDbType.Int).Value = assignedAgentId;
                await custCmd.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException("That email or phone number is already in use by another account.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UpdateSalesAgentAsync(
        int agentId, string firstName, string lastName, string email, string? phone,
        string status, DateTime hireDate, decimal commissionRate, string? newPassword, CancellationToken ct = default)
    {
        if (status is not ("Active" or "Suspended"))
            throw new InvalidOperationException("Status must be Active or Suspended.");

        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            string username;
            await using (var check = new SqlCommand("SELECT u.Username FROM dbo.Sales_Agent sa JOIN dbo.Users u ON u.User_ID = sa.Agent_ID WHERE sa.Agent_ID = @Id;", conn, tx))
            {
                check.Parameters.Add("@Id", SqlDbType.Int).Value = agentId;
                var val = await check.ExecuteScalarAsync(ct);
                if (val is null) throw new InvalidOperationException("Sales agent account not found.");
                username = Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
            }

            await using (var cmd = new SqlCommand(
                "UPDATE dbo.Users SET First_Name = @First, Last_Name = @Last, Email = @Email, Phone = @Phone, Account_Status = @Status WHERE User_ID = @Id;",
                conn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = agentId;
                cmd.Parameters.Add("@First", SqlDbType.VarChar, 50).Value = firstName;
                cmd.Parameters.Add("@Last", SqlDbType.VarChar, 50).Value = lastName;
                cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email;
                cmd.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone;
                cmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = status;
                await cmd.ExecuteNonQueryAsync(ct);
            }

            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                await using var pwdCmd = new SqlCommand("UPDATE dbo.Users SET Password = @Password WHERE User_ID = @Id;", conn, tx);
                pwdCmd.Parameters.Add("@Id", SqlDbType.Int).Value = agentId;
                pwdCmd.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = DatabaseStore.HashPassword(username, newPassword);
                await pwdCmd.ExecuteNonQueryAsync(ct);
            }

            await using (var agentCmd = new SqlCommand(
                "UPDATE dbo.Sales_Agent SET Hire_Date = @HireDate, Commision_Rate = @Rate WHERE Agent_ID = @Id;",
                conn, tx))
            {
                agentCmd.Parameters.Add("@Id", SqlDbType.Int).Value = agentId;
                agentCmd.Parameters.Add("@HireDate", SqlDbType.Date).Value = hireDate.Date;
                agentCmd.Parameters.Add("@Rate", SqlDbType.Decimal).Value = commissionRate;
                await agentCmd.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException("That email or phone number is already in use by another account.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> ToggleManagedAccountStatusAsync(int userId, string accountType, CancellationToken ct = default)
    {
        var checkSql = accountType == "Agent"
            ? "SELECT COUNT(*) FROM dbo.Sales_Agent WHERE Agent_ID = @Id;"
            : "SELECT COUNT(*) FROM dbo.Customer WHERE Customer_ID = @Id;";

        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);
        await using (var roleCmd = new SqlCommand(checkSql, conn, tx))
        {
            roleCmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
            if (Convert.ToInt32(await roleCmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) != 1)
                return false;
        }

        const string updateSql = """
            UPDATE dbo.Users
            SET Account_Status = CASE Account_Status WHEN 'Active' THEN 'Suspended' WHEN 'Suspended' THEN 'Active' ELSE Account_Status END
            WHERE User_ID = @Id AND Account_Status IN ('Active', 'Suspended');
            """;
        await using var updateCmd = new SqlCommand(updateSql, conn, tx);
        updateCmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
        var changed = await updateCmd.ExecuteNonQueryAsync(ct) == 1;
        await tx.CommitAsync(ct);
        return changed;
    }

    public async Task DeleteCustomerAsync(int customerId, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);
        try
        {
            const string refSql = """
                SELECT (SELECT COUNT(*) FROM dbo.Sale WHERE Customer_ID = @Id)
                     + (SELECT COUNT(*) FROM dbo.Test_Drive WHERE Customer_ID = @Id)
                     + (SELECT COUNT(*) FROM dbo.Inquiry WHERE Customer_ID = @Id);
                """;
            await using (var refCmd = new SqlCommand(refSql, conn, tx))
            {
                refCmd.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                if (Convert.ToInt32(await refCmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) > 0)
                    throw new InvalidOperationException("Cannot delete this customer because they have sales, test drives, or inquiries on record. Suspend the account instead.");
            }

            await using (var cmd1 = new SqlCommand("DELETE FROM dbo.Customer_Assignment WHERE Customer_ID = @Id; DELETE FROM dbo.Customer WHERE Customer_ID = @Id;", conn, tx))
            {
                cmd1.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                if (await cmd1.ExecuteNonQueryAsync(ct) < 1)
                    throw new InvalidOperationException("Customer account not found.");
            }

            await using (var cmd2 = new SqlCommand("DELETE FROM dbo.Users WHERE User_ID = @Id;", conn, tx))
            {
                cmd2.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                await cmd2.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);
        }
        catch (SqlException)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException("Cannot delete this customer while other records reference them.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task DeleteSalesAgentAsync(int agentId, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);
        try
        {
            const string refSql = """
                SELECT (SELECT COUNT(*) FROM dbo.Customer_Assignment WHERE Agent_ID = @Id)
                     + (SELECT COUNT(*) FROM dbo.Sale WHERE Agent_ID = @Id)
                     + (SELECT COUNT(*) FROM dbo.Test_Drive WHERE Agent_ID = @Id)
                     + (SELECT COUNT(*) FROM dbo.Inquiry_Assignment WHERE Agent_ID = @Id);
                """;
            await using (var refCmd = new SqlCommand(refSql, conn, tx))
            {
                refCmd.Parameters.Add("@Id", SqlDbType.Int).Value = agentId;
                if (Convert.ToInt32(await refCmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) > 0)
                    throw new InvalidOperationException("Cannot delete this sales agent because customers, sales, test drives, or inquiries reference them. Reassign customers/inquiries or suspend the account instead.");
            }

            await using (var cmd1 = new SqlCommand("DELETE FROM dbo.Sales_Agent WHERE Agent_ID = @Id;", conn, tx))
            {
                cmd1.Parameters.Add("@Id", SqlDbType.Int).Value = agentId;
                if (await cmd1.ExecuteNonQueryAsync(ct) != 1)
                    throw new InvalidOperationException("Sales agent account not found.");
            }

            await using (var cmd2 = new SqlCommand("DELETE FROM dbo.Users WHERE User_ID = @Id;", conn, tx))
            {
                cmd2.Parameters.Add("@Id", SqlDbType.Int).Value = agentId;
                await cmd2.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);
        }
        catch (SqlException)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException("Cannot delete this sales agent while other records reference them.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    // -------------------------------------------------------------------------
    // PAGE 25: Manage Brands
    // -------------------------------------------------------------------------
    public async Task<List<AdminBrandRow>> GetBrandsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT b.Brand_ID, b.Brand_Name,
                   CONCAT(u.First_Name, ' ', u.Last_Name) AS AddedBy,
                   COUNT(DISTINCT cm.Model_ID) AS ModelCount,
                   COUNT(DISTINCT c.Car_ID) AS CarCount
            FROM dbo.Brand b
            JOIN dbo.Users u ON u.User_ID = b.Added_By_User_ID
            LEFT JOIN dbo.Car_Model cm ON cm.Brand_ID = b.Brand_ID
            LEFT JOIN dbo.Car c ON c.Model_ID = cm.Model_ID
            GROUP BY b.Brand_ID, b.Brand_Name, u.First_Name, u.Last_Name
            ORDER BY b.Brand_Name ASC;
            """;
        var rows = new List<AdminBrandRow>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            rows.Add(new AdminBrandRow(Int(r, "Brand_ID"), Text(r, "Brand_Name"), Text(r, "AddedBy"), Int(r, "ModelCount"), Int(r, "CarCount")));
        return rows;
    }

    public async Task<List<AdminOption>> GetBrandOptionsAsync(CancellationToken ct = default)
    {
        const string sql = "SELECT Brand_ID, Brand_Name FROM dbo.Brand ORDER BY Brand_Name ASC;";
        var rows = new List<AdminOption>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            rows.Add(new AdminOption(r.GetInt32(0), r.GetString(1)));
        return rows;
    }

    public async Task CreateBrandAsync(int adminId, string brandName, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await using (var dup = new SqlCommand("SELECT COUNT(*) FROM dbo.Brand WHERE LOWER(Brand_Name) = LOWER(@Name);", conn, tx))
            {
                dup.Parameters.Add("@Name", SqlDbType.VarChar, 50).Value = brandName;
                if (Convert.ToInt32(await dup.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) > 0)
                    throw new InvalidOperationException($"Brand '{brandName}' already exists.");
            }

            var id = await NextIdAsync(conn, tx, "Brand", "Brand_ID", ct);
            await using (var cmd = new SqlCommand("INSERT INTO dbo.Brand (Brand_ID, Brand_Name, Added_By_User_ID) VALUES (@Id, @Name, @AdminId);", conn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                cmd.Parameters.Add("@Name", SqlDbType.VarChar, 50).Value = brandName;
                cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
                await cmd.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UpdateBrandAsync(int brandId, string brandName, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using (var dup = new SqlCommand("SELECT COUNT(*) FROM dbo.Brand WHERE LOWER(Brand_Name) = LOWER(@Name) AND Brand_ID <> @Id;", conn))
        {
            dup.Parameters.Add("@Name", SqlDbType.VarChar, 50).Value = brandName;
            dup.Parameters.Add("@Id", SqlDbType.Int).Value = brandId;
            if (Convert.ToInt32(await dup.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) > 0)
                throw new InvalidOperationException($"Brand '{brandName}' already exists.");
        }

        await using var cmd = new SqlCommand("UPDATE dbo.Brand SET Brand_Name = @Name WHERE Brand_ID = @Id;", conn);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = brandId;
        cmd.Parameters.Add("@Name", SqlDbType.VarChar, 50).Value = brandName;
        if (await cmd.ExecuteNonQueryAsync(ct) != 1)
            throw new InvalidOperationException("Brand not found.");
    }

    public async Task DeleteBrandAsync(int brandId, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using (var check = new SqlCommand("SELECT COUNT(*) FROM dbo.Car_Model WHERE Brand_ID = @Id;", conn))
        {
            check.Parameters.Add("@Id", SqlDbType.Int).Value = brandId;
            if (Convert.ToInt32(await check.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) > 0)
                throw new InvalidOperationException("Cannot delete this brand because one or more car models belong to it.");
        }

        await using var cmd = new SqlCommand("DELETE FROM dbo.Brand WHERE Brand_ID = @Id;", conn);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = brandId;
        if (await cmd.ExecuteNonQueryAsync(ct) != 1)
            throw new InvalidOperationException("Brand could not be deleted.");
    }

    // -------------------------------------------------------------------------
    // PAGE 26: Manage Car Models
    // -------------------------------------------------------------------------
    public async Task<List<AdminCarModelRow>> GetCarModelsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT cm.Model_ID, cm.Model_Name, cm.Body_Type, cm.Fuel_Type,
                   b.Brand_ID, b.Brand_Name,
                   CONCAT(u.First_Name, ' ', u.Last_Name) AS AddedBy,
                   COUNT(c.Car_ID) AS CarCount
            FROM dbo.Car_Model cm
            JOIN dbo.Brand b ON b.Brand_ID = cm.Brand_ID
            JOIN dbo.Users u ON u.User_ID = cm.Added_By_User_ID
            LEFT JOIN dbo.Car c ON c.Model_ID = cm.Model_ID
            GROUP BY cm.Model_ID, cm.Model_Name, cm.Body_Type, cm.Fuel_Type, b.Brand_ID, b.Brand_Name, u.First_Name, u.Last_Name
            ORDER BY b.Brand_Name ASC, cm.Model_Name ASC;
            """;
        var rows = new List<AdminCarModelRow>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            rows.Add(new AdminCarModelRow(
                Int(r, "Model_ID"), Text(r, "Model_Name"), Text(r, "Body_Type"), Text(r, "Fuel_Type"),
                Int(r, "Brand_ID"), Text(r, "Brand_Name"), Text(r, "AddedBy"), Int(r, "CarCount")));
        }
        return rows;
    }

    public async Task<List<AdminOption>> GetModelOptionsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT cm.Model_ID, CONCAT(b.Brand_Name, ' ', cm.Model_Name, ' (', cm.Body_Type, ' · ', cm.Fuel_Type, ')') AS Label
            FROM dbo.Car_Model cm
            JOIN dbo.Brand b ON b.Brand_ID = cm.Brand_ID
            ORDER BY b.Brand_Name ASC, cm.Model_Name ASC;
            """;
        var rows = new List<AdminOption>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            rows.Add(new AdminOption(r.GetInt32(0), r.GetString(1)));
        return rows;
    }

    public async Task CreateCarModelAsync(int adminId, int brandId, string modelName, string bodyType, string fuelType, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var id = await NextIdAsync(conn, tx, "Car_Model", "Model_ID", ct);
            await using var cmd = new SqlCommand(
                "INSERT INTO dbo.Car_Model (Model_ID, Model_Name, Body_Type, Fuel_Type, Brand_ID, Added_By_User_ID) VALUES (@Id, @Name, @Body, @Fuel, @BrandId, @AdminId);",
                conn, tx);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            cmd.Parameters.Add("@Name", SqlDbType.VarChar, 50).Value = modelName;
            cmd.Parameters.Add("@Body", SqlDbType.VarChar, 30).Value = bodyType;
            cmd.Parameters.Add("@Fuel", SqlDbType.VarChar, 30).Value = fuelType;
            cmd.Parameters.Add("@BrandId", SqlDbType.Int).Value = brandId;
            cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
            await cmd.ExecuteNonQueryAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UpdateCarModelAsync(int modelId, int brandId, string modelName, string bodyType, string fuelType, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(
            "UPDATE dbo.Car_Model SET Model_Name = @Name, Body_Type = @Body, Fuel_Type = @Fuel, Brand_ID = @BrandId WHERE Model_ID = @Id;",
            conn);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = modelId;
        cmd.Parameters.Add("@Name", SqlDbType.VarChar, 50).Value = modelName;
        cmd.Parameters.Add("@Body", SqlDbType.VarChar, 30).Value = bodyType;
        cmd.Parameters.Add("@Fuel", SqlDbType.VarChar, 30).Value = fuelType;
        cmd.Parameters.Add("@BrandId", SqlDbType.Int).Value = brandId;
        if (await cmd.ExecuteNonQueryAsync(ct) != 1)
            throw new InvalidOperationException("Car model not found.");
    }

    public async Task DeleteCarModelAsync(int modelId, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using (var check = new SqlCommand("SELECT COUNT(*) FROM dbo.Car WHERE Model_ID = @Id;", conn))
        {
            check.Parameters.Add("@Id", SqlDbType.Int).Value = modelId;
            if (Convert.ToInt32(await check.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) > 0)
                throw new InvalidOperationException("Cannot delete this car model because vehicles in inventory use it.");
        }

        await using var cmd = new SqlCommand("DELETE FROM dbo.Car_Model WHERE Model_ID = @Id;", conn);
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = modelId;
        if (await cmd.ExecuteNonQueryAsync(ct) != 1)
            throw new InvalidOperationException("Car model could not be deleted.");
    }

    // -------------------------------------------------------------------------
    // PAGE 27: Manage Cars (Inventory)
    // -------------------------------------------------------------------------
    public async Task<List<AdminCarRow>> GetCarsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT c.Car_ID, c.Chassis_Number, c.Plate_Number, c.Manufacturing_Year,
                   c.Transmission, c.Status, c.Color, c.Asking_Price, c.Mileage,
                   cm.Model_ID, cm.Model_Name, b.Brand_ID, b.Brand_Name,
                   CONCAT(u.First_Name, ' ', u.Last_Name) AS AddedBy,
                   (SELECT COUNT(*) FROM dbo.Inspection_Item ii WHERE ii.Car_ID = c.Car_ID) AS InspectionCount
            FROM dbo.Car c
            JOIN dbo.Car_Model cm ON cm.Model_ID = c.Model_ID
            JOIN dbo.Brand b ON b.Brand_ID = cm.Brand_ID
            JOIN dbo.Users u ON u.User_ID = c.Added_By_User_ID
            ORDER BY c.Car_ID DESC;
            """;
        var rows = new List<AdminCarRow>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            rows.Add(new AdminCarRow(
                Int(r, "Car_ID"), Text(r, "Chassis_Number"), Text(r, "Plate_Number"),
                Int(r, "Manufacturing_Year"), Text(r, "Transmission"), Text(r, "Status"),
                Text(r, "Color"), Money(r, "Asking_Price"), Int(r, "Mileage"),
                Int(r, "Model_ID"), Text(r, "Model_Name"), Int(r, "Brand_ID"), Text(r, "Brand_Name"),
                Text(r, "AddedBy"), Int(r, "InspectionCount")));
        }
        return rows;
    }

    public async Task CreateCarAsync(
        int adminId, int modelId, string chassisNumber, string? plateNumber, int year,
        string transmission, string color, decimal askingPrice, int mileage, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var id = await NextIdAsync(conn, tx, "Car", "Car_ID", ct);
            const string sql = """
                INSERT INTO dbo.Car
                    (Car_ID, Chassis_Number, Plate_Number, Manufacturing_Year, Transmission, Status, Color, Asking_Price, Mileage, Added_By_User_ID, Model_ID)
                VALUES
                    (@Id, @Chassis, @Plate, @Year, @Transmission, 'Available', @Color, @Price, @Mileage, @AdminId, @ModelId);
                """;
            await using var cmd = new SqlCommand(sql, conn, tx);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            cmd.Parameters.Add("@Chassis", SqlDbType.VarChar, 17).Value = chassisNumber;
            cmd.Parameters.Add("@Plate", SqlDbType.VarChar, 15).Value = string.IsNullOrWhiteSpace(plateNumber) ? DBNull.Value : plateNumber;
            cmd.Parameters.Add("@Year", SqlDbType.Int).Value = year;
            cmd.Parameters.Add("@Transmission", SqlDbType.VarChar, 30).Value = transmission;
            cmd.Parameters.Add("@Color", SqlDbType.VarChar, 30).Value = color;
            cmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = askingPrice;
            cmd.Parameters.Add("@Mileage", SqlDbType.Int).Value = mileage;
            cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
            cmd.Parameters.Add("@ModelId", SqlDbType.Int).Value = modelId;
            await cmd.ExecuteNonQueryAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException("That chassis number or plate number already belongs to another vehicle.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UpdateCarAsync(
        int carId, int modelId, string chassisNumber, string? plateNumber, int year,
        string transmission, string status, string color, decimal askingPrice, int mileage, CancellationToken ct = default)
    {
        if (status is not ("Available" or "Reserved" or "Sold"))
            throw new InvalidOperationException("Vehicle status must be Available, Reserved, or Sold.");

        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        try
        {
            const string sql = """
                UPDATE dbo.Car
                SET Chassis_Number = @Chassis, Plate_Number = @Plate, Manufacturing_Year = @Year,
                    Transmission = @Transmission, Status = @Status, Color = @Color,
                    Asking_Price = @Price, Mileage = @Mileage, Model_ID = @ModelId
                WHERE Car_ID = @Id;
                """;
            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = carId;
            cmd.Parameters.Add("@Chassis", SqlDbType.VarChar, 17).Value = chassisNumber;
            cmd.Parameters.Add("@Plate", SqlDbType.VarChar, 15).Value = string.IsNullOrWhiteSpace(plateNumber) ? DBNull.Value : plateNumber;
            cmd.Parameters.Add("@Year", SqlDbType.Int).Value = year;
            cmd.Parameters.Add("@Transmission", SqlDbType.VarChar, 30).Value = transmission;
            cmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = status;
            cmd.Parameters.Add("@Color", SqlDbType.VarChar, 30).Value = color;
            cmd.Parameters.Add("@Price", SqlDbType.Decimal).Value = askingPrice;
            cmd.Parameters.Add("@Mileage", SqlDbType.Int).Value = mileage;
            cmd.Parameters.Add("@ModelId", SqlDbType.Int).Value = modelId;
            if (await cmd.ExecuteNonQueryAsync(ct) != 1)
                throw new InvalidOperationException("Vehicle not found.");
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            throw new InvalidOperationException("That chassis number or plate number already belongs to another vehicle.");
        }
    }

    public async Task DeleteCarAsync(int carId, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);
        try
        {
            const string refSql = """
                SELECT (SELECT COUNT(*) FROM dbo.Sale WHERE Car_ID = @Id)
                     + (SELECT COUNT(*) FROM dbo.Test_Drive WHERE Car_ID = @Id)
                     + (SELECT COUNT(*) FROM dbo.Inquiry WHERE Car_ID = @Id);
                """;
            await using (var refCmd = new SqlCommand(refSql, conn, tx))
            {
                refCmd.Parameters.Add("@Id", SqlDbType.Int).Value = carId;
                if (Convert.ToInt32(await refCmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) > 0)
                    throw new InvalidOperationException("Cannot delete this vehicle because sales, test drives, or inquiries reference it.");
            }

            await using (var delInsp = new SqlCommand("DELETE FROM dbo.Inspection_Item WHERE Car_ID = @Id;", conn, tx))
            {
                delInsp.Parameters.Add("@Id", SqlDbType.Int).Value = carId;
                await delInsp.ExecuteNonQueryAsync(ct);
            }

            await using (var delCar = new SqlCommand("DELETE FROM dbo.Car WHERE Car_ID = @Id;", conn, tx))
            {
                delCar.Parameters.Add("@Id", SqlDbType.Int).Value = carId;
                if (await delCar.ExecuteNonQueryAsync(ct) != 1)
                    throw new InvalidOperationException("Vehicle not found.");
            }

            await tx.CommitAsync(ct);
        }
        catch (SqlException)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException("Cannot delete this vehicle while other records reference it.");
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    // -------------------------------------------------------------------------
    // PAGE 28: Car Inspections
    // -------------------------------------------------------------------------
    public async Task<List<AdminInspectionItemRow>> GetInspectionItemsAsync(int carId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT ii.Car_ID, ii.Item_Number, ii.Part_Checked, ii.Item_Condition,
                   CONVERT(VARCHAR(MAX), ii.Notes) AS Notes,
                   CONCAT(u.First_Name, ' ', u.Last_Name) AS InspectedBy
            FROM dbo.Inspection_Item ii
            JOIN dbo.Users u ON u.User_ID = ii.Inspected_By_User_ID
            WHERE ii.Car_ID = @CarId
            ORDER BY ii.Item_Number ASC;
            """;
        var rows = new List<AdminInspectionItemRow>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@CarId", SqlDbType.Int).Value = carId;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            rows.Add(new AdminInspectionItemRow(
                Int(r, "Car_ID"), Int(r, "Item_Number"), Text(r, "Part_Checked"),
                Text(r, "Item_Condition"), Text(r, "Notes"), Text(r, "InspectedBy")));
        }
        return rows;
    }

    public async Task AddInspectionItemAsync(int adminId, int carId, string partChecked, string condition, string? notes, CancellationToken ct = default)
    {
        if (condition is not ("Excellent" or "Good" or "Fair" or "Poor"))
            throw new InvalidOperationException("Condition must be Excellent, Good, Fair, or Poor.");

        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            int nextItemNumber;
            await using (var nextCmd = new SqlCommand("SELECT ISNULL(MAX(Item_Number), 0) + 1 FROM dbo.Inspection_Item WITH (UPDLOCK, HOLDLOCK) WHERE Car_ID = @CarId;", conn, tx))
            {
                nextCmd.Parameters.Add("@CarId", SqlDbType.Int).Value = carId;
                nextItemNumber = Convert.ToInt32(await nextCmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
            }

            await using var cmd = new SqlCommand(
                "INSERT INTO dbo.Inspection_Item (Car_ID, Item_Number, Part_Checked, Item_Condition, Notes, Inspected_By_User_ID) VALUES (@CarId, @ItemNum, @Part, @Cond, @Notes, @AdminId);",
                conn, tx);
            cmd.Parameters.Add("@CarId", SqlDbType.Int).Value = carId;
            cmd.Parameters.Add("@ItemNum", SqlDbType.Int).Value = nextItemNumber;
            cmd.Parameters.Add("@Part", SqlDbType.VarChar, 50).Value = partChecked;
            cmd.Parameters.Add("@Cond", SqlDbType.VarChar, 10).Value = condition;
            cmd.Parameters.Add("@Notes", SqlDbType.VarChar, -1).Value = string.IsNullOrWhiteSpace(notes) ? DBNull.Value : notes;
            cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
            await cmd.ExecuteNonQueryAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UpdateInspectionItemAsync(int adminId, int carId, int itemNumber, string partChecked, string condition, string? notes, CancellationToken ct = default)
    {
        if (condition is not ("Excellent" or "Good" or "Fair" or "Poor"))
            throw new InvalidOperationException("Condition must be Excellent, Good, Fair, or Poor.");

        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(
            "UPDATE dbo.Inspection_Item SET Part_Checked = @Part, Item_Condition = @Cond, Notes = @Notes, Inspected_By_User_ID = @AdminId WHERE Car_ID = @CarId AND Item_Number = @ItemNum;",
            conn);
        cmd.Parameters.Add("@CarId", SqlDbType.Int).Value = carId;
        cmd.Parameters.Add("@ItemNum", SqlDbType.Int).Value = itemNumber;
        cmd.Parameters.Add("@Part", SqlDbType.VarChar, 50).Value = partChecked;
        cmd.Parameters.Add("@Cond", SqlDbType.VarChar, 10).Value = condition;
        cmd.Parameters.Add("@Notes", SqlDbType.VarChar, -1).Value = string.IsNullOrWhiteSpace(notes) ? DBNull.Value : notes;
        cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
        if (await cmd.ExecuteNonQueryAsync(ct) != 1)
            throw new InvalidOperationException("Inspection item not found.");
    }

    public async Task DeleteInspectionItemAsync(int carId, int itemNumber, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand("DELETE FROM dbo.Inspection_Item WHERE Car_ID = @CarId AND Item_Number = @ItemNum;", conn);
        cmd.Parameters.Add("@CarId", SqlDbType.Int).Value = carId;
        cmd.Parameters.Add("@ItemNum", SqlDbType.Int).Value = itemNumber;
        if (await cmd.ExecuteNonQueryAsync(ct) != 1)
            throw new InvalidOperationException("Inspection item not found.");
    }

    // -------------------------------------------------------------------------
    // PAGE 29: Assign Customers to Sales Agents
    // -------------------------------------------------------------------------
    public async Task AssignCustomerToAgentAsync(int adminId, int customerId, int agentId, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using (var check = new SqlCommand("SELECT COUNT(*) FROM dbo.Sales_Agent sa JOIN dbo.Users u ON u.User_ID = sa.Agent_ID WHERE sa.Agent_ID = @AgentId AND u.Account_Status = 'Active';", conn))
        {
            check.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId;
            if (Convert.ToInt32(await check.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) != 1)
                throw new InvalidOperationException("Select an active sales agent.");
        }

        await using var cmd = new SqlCommand(
            "UPDATE dbo.Customer_Assignment SET Agent_ID = @AgentId WHERE Customer_ID = @CustomerId; IF @@ROWCOUNT = 0 INSERT INTO dbo.Customer_Assignment (Customer_ID, Agent_ID) VALUES (@CustomerId, @AgentId);",
            conn);
        cmd.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId;
        cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
        if (await cmd.ExecuteNonQueryAsync(ct) != 1)
            throw new InvalidOperationException("Customer not found.");
    }

    // -------------------------------------------------------------------------
    // PAGE 30: Assign Inquiries to Sales Agents
    // -------------------------------------------------------------------------
    public async Task<List<AdminInquiryRow>> GetInquiriesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                i.Inquiry_ID,
                COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(cu.First_Name, ' ', cu.Last_Name))), ''), g.Guest_Name, 'Guest') AS SenderName,
                COALESCE(cu.Email, g.Guest_Email, '') AS SenderEmail,
                CASE WHEN i.Customer_ID IS NOT NULL THEN 'Customer' ELSE 'Guest' END AS SenderType,
                CASE WHEN c.Car_ID IS NULL THEN 'General inquiry' ELSE CONCAT(c.Manufacturing_Year, ' ', b.Brand_Name, ' ', cm.Model_Name) END AS CarLabel,
                CONVERT(VARCHAR(MAX), i.Message) AS Message,
                CONVERT(VARCHAR(MAX), ir.Reply) AS Reply,
                i.Date_Sent,
                i.Status,
                ia.Agent_ID,
                COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(au.First_Name, ' ', au.Last_Name))), ''), 'Unassigned') AS AgentName,
                COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(adm.First_Name, ' ', adm.Last_Name))), ''), '—') AS AdminName
            FROM dbo.Inquiry i
            LEFT JOIN dbo.Users cu ON cu.User_ID = i.Customer_ID
            LEFT JOIN dbo.Guest g ON g.Guest_ID = i.Guest_ID
            LEFT JOIN dbo.Car c ON c.Car_ID = i.Car_ID
            LEFT JOIN dbo.Car_Model cm ON cm.Model_ID = c.Model_ID
            LEFT JOIN dbo.Brand b ON b.Brand_ID = cm.Brand_ID
            LEFT JOIN dbo.Inquiry_Assignment ia ON ia.Inquiry_ID = i.Inquiry_ID
            LEFT JOIN dbo.Inquiry_Reply ir ON ir.Inquiry_ID = i.Inquiry_ID
            LEFT JOIN dbo.Users au ON au.User_ID = ia.Agent_ID
            LEFT JOIN dbo.Users adm ON adm.User_ID = ia.Admin_Id
            ORDER BY CASE WHEN i.Status = 'Unassigned' OR ia.Agent_ID IS NULL THEN 0 WHEN i.Status = 'Assigned' THEN 1 ELSE 2 END,
                     i.Date_Sent DESC, i.Inquiry_ID DESC;
            """;
        var rows = new List<AdminInquiryRow>();
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            rows.Add(ReadInquiry(r));
        return rows;
    }

    public async Task AssignInquiryAsync(int adminId, int inquiryId, int agentId, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using (var check = new SqlCommand("SELECT COUNT(*) FROM dbo.Sales_Agent sa JOIN dbo.Users u ON u.User_ID = sa.Agent_ID WHERE sa.Agent_ID = @AgentId AND u.Account_Status = 'Active';", conn))
        {
            check.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId;
            if (Convert.ToInt32(await check.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) != 1)
                throw new InvalidOperationException("Select an active sales agent.");
        }

        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await using var cmd = new SqlCommand(
                "UPDATE dbo.Inquiry SET Status = 'Assigned' WHERE Inquiry_ID = @InquiryId AND Status <> 'Replied';",
                conn, tx);
            cmd.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
            if (await cmd.ExecuteNonQueryAsync(ct) != 1)
                throw new InvalidOperationException("This inquiry could not be assigned (it may already be replied to).");

            await using var assignment = new SqlCommand(
                "UPDATE dbo.Inquiry_Assignment SET Agent_ID = @AgentId, Admin_Id = @AdminId WHERE Inquiry_ID = @InquiryId; IF @@ROWCOUNT = 0 INSERT INTO dbo.Inquiry_Assignment (Inquiry_ID, Agent_ID, Admin_Id) VALUES (@InquiryId, @AgentId, @AdminId);",
                conn, tx);
            assignment.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId;
            assignment.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
            assignment.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
            await assignment.ExecuteNonQueryAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UnassignInquiryAsync(int inquiryId, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            await using var cmd = new SqlCommand(
                "UPDATE dbo.Inquiry SET Status = 'Unassigned' WHERE Inquiry_ID = @InquiryId AND Status <> 'Replied' AND NOT EXISTS (SELECT 1 FROM dbo.Inquiry_Reply WHERE Inquiry_ID = @InquiryId);",
                conn, tx);
            cmd.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
            if (await cmd.ExecuteNonQueryAsync(ct) != 1)
                throw new InvalidOperationException("Cannot unassign an inquiry that already has a reply.");

            await using var assignment = new SqlCommand("DELETE FROM dbo.Inquiry_Assignment WHERE Inquiry_ID = @InquiryId;", conn, tx);
            assignment.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
            await assignment.ExecuteNonQueryAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    private static AdminInquiryRow ReadInquiry(SqlDataReader r) =>
        new(
            Int(r, "Inquiry_ID"),
            Text(r, "SenderName"),
            Text(r, "SenderEmail"),
            Text(r, "SenderType"),
            Text(r, "CarLabel"),
            Text(r, "Message"),
            r["Reply"] == DBNull.Value ? null : Text(r, "Reply"),
            r.GetDateTime(r.GetOrdinal("Date_Sent")),
            Text(r, "Status"),
            NullableInt(r, "Agent_ID"),
            Text(r, "AgentName"),
            Text(r, "AdminName"));

    // -------------------------------------------------------------------------
    // PAGE 31: Sales Overview
    // -------------------------------------------------------------------------
    public async Task<(List<AdminSaleRow> Sales, Dictionary<int, List<AdminSalePaymentRow>> PaymentsBySale)> GetSalesOverviewAsync(CancellationToken ct = default)
    {
        const string salesSql = """
            SELECT
                s.Sale_ID, s.Sale_Date,
                CONCAT(c.Manufacturing_Year, ' ', b.Brand_Name, ' ', cm.Model_Name) AS Vehicle,
                c.Chassis_Number,
                CONCAT(cu.First_Name, ' ', cu.Last_Name) AS CustomerName,
                s.Agent_ID,
                CONCAT(au.First_Name, ' ', au.Last_Name) AS AgentName,
                s.Final_Price, s.Payment_Type, s.Reservation_Expiry, s.Status,
                COALESCE((SELECT SUM(p.Amount) FROM dbo.Payment p WHERE p.Sale_ID = s.Sale_ID AND p.Status = 'Paid'), 0) AS PaidAmount
            FROM dbo.Sale s
            JOIN dbo.Car c ON c.Car_ID = s.Car_ID
            JOIN dbo.Car_Model cm ON cm.Model_ID = c.Model_ID
            JOIN dbo.Brand b ON b.Brand_ID = cm.Brand_ID
            JOIN dbo.Users cu ON cu.User_ID = s.Customer_ID
            JOIN dbo.Users au ON au.User_ID = s.Agent_ID
            ORDER BY s.Sale_Date DESC, s.Sale_ID DESC;
            """;

        const string paymentsSql = """
            SELECT Payment_ID, Sale_ID, Payment_Purpose, Amount, Payment_Date, Due_Date, Status
            FROM dbo.Payment
            ORDER BY Sale_ID, Due_Date ASC, Payment_ID ASC;
            """;

        var sales = new List<AdminSaleRow>();
        var payments = new Dictionary<int, List<AdminSalePaymentRow>>();

        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);

        await using (var cmd = new SqlCommand(salesSql, conn))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
                sales.Add(ReadSale(r));
        }

        await using (var cmd = new SqlCommand(paymentsSql, conn))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
            {
                var saleId = Int(r, "Sale_ID");
                if (!payments.TryGetValue(saleId, out var list))
                {
                    list = [];
                    payments[saleId] = list;
                }
                list.Add(new AdminSalePaymentRow(
                    Int(r, "Payment_ID"), saleId, Text(r, "Payment_Purpose"), Money(r, "Amount"),
                    NullableDate(r, "Payment_Date"), NullableDate(r, "Due_Date"), Text(r, "Status")));
            }
        }

        return (sales, payments);
    }

    private static AdminSaleRow ReadSale(SqlDataReader r) =>
        new(
            Int(r, "Sale_ID"),
            r.GetDateTime(r.GetOrdinal("Sale_Date")),
            Text(r, "Vehicle"),
            Text(r, "Chassis_Number"),
            Text(r, "CustomerName"),
            Int(r, "Agent_ID"),
            Text(r, "AgentName"),
            Money(r, "Final_Price"),
            Text(r, "Payment_Type"),
            NullableDate(r, "Reservation_Expiry"),
            Text(r, "Status"),
            Money(r, "PaidAmount"));

    // -------------------------------------------------------------------------
    // PAGE 32: Admin Profile
    // -------------------------------------------------------------------------
    public async Task<AdminProfileData?> GetProfileAsync(int adminId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.User_ID, u.Username, u.First_Name, u.Last_Name, u.Email, u.Phone, u.Account_Status,
                   a.Owner_ID, CONCAT(own.First_Name, ' ', own.Last_Name) AS OwnerName
            FROM dbo.Admin a
            JOIN dbo.Users u ON u.User_ID = a.Admin_Id
            LEFT JOIN dbo.Users own ON own.User_ID = a.Owner_ID
            WHERE a.Admin_Id = @AdminId;
            """;
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        return new AdminProfileData(
            Int(r, "User_ID"), Text(r, "Username"), Text(r, "First_Name"), Text(r, "Last_Name"),
            Text(r, "Email"), Text(r, "Phone"), Text(r, "Account_Status"),
            Int(r, "Owner_ID"), Text(r, "OwnerName").Trim());
    }

    public async Task<bool> SaveProfileAsync(int adminId, string firstName, string lastName, string email, string? phone, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        const string sql = """
            UPDATE dbo.Users
            SET First_Name = @First, Last_Name = @Last, Email = @Email, Phone = @Phone
            WHERE User_ID = @AdminId AND EXISTS (SELECT 1 FROM dbo.Admin WHERE Admin_Id = @AdminId);
            """;
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
        cmd.Parameters.Add("@First", SqlDbType.VarChar, 50).Value = firstName;
        cmd.Parameters.Add("@Last", SqlDbType.VarChar, 50).Value = lastName;
        cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email;
        cmd.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone;
        try { return await cmd.ExecuteNonQueryAsync(ct) == 1; }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return false; }
    }

    public async Task<bool> ChangePasswordAsync(int adminId, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync(ct);
        string username, currentHash;
        await using (var cmd = new SqlCommand("SELECT u.Username, u.Password FROM dbo.Users u JOIN dbo.Admin a ON a.Admin_Id = u.User_ID WHERE u.User_ID = @Id;", conn))
        {
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = adminId;
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) return false;
            username = r.GetString(0);
            currentHash = r.GetString(1);
        }

        if (!string.Equals(currentHash, DatabaseStore.HashPassword(username, currentPassword), StringComparison.OrdinalIgnoreCase))
            return false;

        await using var update = new SqlCommand("UPDATE dbo.Users SET Password = @NewHash WHERE User_ID = @Id AND Password = @OldHash;", conn);
        update.Parameters.Add("@NewHash", SqlDbType.VarChar, 255).Value = DatabaseStore.HashPassword(username, newPassword);
        update.Parameters.Add("@OldHash", SqlDbType.VarChar, 255).Value = currentHash;
        update.Parameters.Add("@Id", SqlDbType.Int).Value = adminId;
        return await update.ExecuteNonQueryAsync(ct) == 1;
    }
}
