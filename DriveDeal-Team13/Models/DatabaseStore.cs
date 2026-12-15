using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Models;

public sealed record StaffMember(int Id, string FirstName, string LastName, string Email, string Phone, string Status, string? Scope = null, DateTime? Joined = null)
{
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string Initials => string.Concat(FirstName.FirstOrDefault(), LastName.FirstOrDefault()).ToUpperInvariant();
}

public sealed record SaleRow(DateTime DateValue, string Car, string Customer, string Agent, decimal Price, string PaymentType, decimal Balance, string Status)
{
    public string Date => DateValue.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
}

public sealed record AgentOption(int Id, string Name);
public sealed record AccountRecord(int UserId, string Username, string FirstName, string LastName, string Email, string? Phone, string Status, string PasswordHash, string Role)
{
    public string FullName => $"{FirstName} {LastName}".Trim();
}
public sealed record DashboardData(decimal Revenue, int CarsSold, int Reservations, decimal Outstanding, int StaffCount,
    string ChartData, IReadOnlyList<SaleRow> RecentSales, int SuspendedStaff, int OverduePayments, int ExpiringReservations,
    int InventoryCount, IReadOnlyDictionary<string, int> Inventory);
public sealed record SalesReportData(IReadOnlyList<SaleRow> Sales, decimal Total, int InstallmentSales,
    decimal CollectedThisMonth, string ChartData, IReadOnlyList<AgentOption> Agents);
public sealed record LoginSummary(int CarsSold, decimal Revenue);
public sealed record RecordField(string Name, string Label, string Type = "text", bool Nullable = false, string? Options = null);
public sealed record RecordListItem(string Key, string Key2, IReadOnlyList<string> Values);
public sealed record RecordOption(string Value, string Label);

public sealed class DatabaseStore(IConfiguration configuration)
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");

    private SqlConnection CreateConnection() => new(_connectionString);

    public static string HashPassword(string username, string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{username}:{password}"));
        return Convert.ToHexStringLower(bytes);
    }

    public async Task<AccountRecord?> FindAccountAsync(string username, CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT User_ID,Username,First_Name,Last_Name,Email,Phone,Account_Status,Password FROM dbo.Users WHERE Username=@Username OR Email=@Username;";
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Username", SqlDbType.VarChar, 255).Value = username;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        var userId = reader.GetInt32(0);
        var user = new AccountRecord(userId, reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.IsDBNull(5) ? null : reader.GetString(5), reader.GetString(6), reader.GetString(7), "");
        await reader.CloseAsync();
        const string ownerSql = "SELECT COUNT(*) FROM dbo.Owner WHERE Owner_ID=@UserId;";
        await using var roleCommand = new SqlCommand(ownerSql, connection); roleCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        if (Convert.ToInt32(await roleCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0) return user with { Role = "Owner" };
        const string adminSql = "SELECT COUNT(*) FROM dbo.Admin WHERE Admin_Id=@UserId;";
        await using var adminCommand = new SqlCommand(adminSql, connection); adminCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        if (Convert.ToInt32(await adminCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0) return user with { Role = "Admin" };
        const string agentSql = "SELECT COUNT(*) FROM dbo.Sales_Agent WHERE Agent_ID=@UserId;";
        await using var agentCommand = new SqlCommand(agentSql, connection); agentCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        if (Convert.ToInt32(await agentCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0) return user with { Role = "Sales_Agent" };
        const string customerSql = "SELECT COUNT(*) FROM dbo.Customer WHERE Customer_ID=@UserId;";
        await using var customerCommand = new SqlCommand(customerSql, connection); customerCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        if (Convert.ToInt32(await customerCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) > 0) return user with { Role = "Customer" };
        return user;
    }

    public async Task<LoginSummary> GetLoginSummaryAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT COUNT(*), COALESCE(SUM(Final_Price), 0) FROM dbo.Sale WHERE Status='Completed';";
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new LoginSummary(reader.GetInt32(0), reader.GetDecimal(1));
    }

    public async Task<string?> GetActiveAccountNameAsync(int userId, string role, CancellationToken cancellationToken = default)
    {
        var roleSql = role switch
        {
            "Customer" => "SELECT COUNT(*) FROM dbo.Customer WHERE Customer_ID=@UserId;",
            "Admin" => "SELECT COUNT(*) FROM dbo.Admin WHERE Admin_Id=@UserId;",
            "Sales_Agent" => "SELECT COUNT(*) FROM dbo.Sales_Agent WHERE Agent_ID=@UserId;",
            _ => "SELECT 0;"
        };
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using (var roleCommand = new SqlCommand(roleSql, connection))
        {
            roleCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            if (Convert.ToInt32(await roleCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) != 1) return null;
        }
        const string nameSql = "SELECT CONCAT(First_Name,' ',Last_Name) FROM dbo.Users WHERE User_ID=@UserId AND Account_Status='Active';";
        await using var nameCommand = new SqlCommand(nameSql, connection); nameCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        return (string?)await nameCommand.ExecuteScalarAsync(cancellationToken);
    }

    public async Task<(bool Success, bool Conflict, bool NoAssignment)> AddCustomerAsync(string first, string last, string username, string email,
        string? phone, string password, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = CreateConnection();
            await connection.OpenAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var userId = await NextIdAsync("Users", connection, transaction, cancellationToken);
            int? adminId = null;
            int? agentId = null;
            const string adminSql = "SELECT TOP (1) a.Admin_Id FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id WHERE u.Account_Status='Active' ORDER BY a.Admin_Id;";
            await using (var command = new SqlCommand(adminSql, connection, transaction))
            {
                var result = await command.ExecuteScalarAsync(cancellationToken);
                if (result is not null && result != DBNull.Value) adminId = Convert.ToInt32(result, CultureInfo.InvariantCulture);
            }
            const string agentSql = "SELECT TOP (1) a.Agent_ID FROM dbo.Sales_Agent a JOIN dbo.Users u ON u.User_ID=a.Agent_ID WHERE u.Account_Status='Active' ORDER BY a.Agent_ID;";
            await using (var command = new SqlCommand(agentSql, connection, transaction))
            {
                var result = await command.ExecuteScalarAsync(cancellationToken);
                if (result is not null && result != DBNull.Value) agentId = Convert.ToInt32(result, CultureInfo.InvariantCulture);
            }
            if (!adminId.HasValue || !agentId.HasValue) return (false, false, true);
            await using (var command = new SqlCommand("INSERT dbo.Users(User_ID,Username,Email,Password,First_Name,Last_Name,Phone,Account_Status) VALUES(@UserId,@Username,@Email,@Password,@FirstName,@LastName,@Phone,'Active');", connection, transaction))
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                AddUserParameters(command, first, last, username, email, phone, HashPassword(username, password));
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            await using (var command = new SqlCommand("INSERT dbo.Customer(Customer_ID,Assigned_Admin_ID,Assigned_Agent_ID) VALUES(@UserId,@AdminId,@AgentId);", connection, transaction))
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                command.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId.Value;
                command.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId.Value;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
            return (true, false, false);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return (false, true, false); }
    }

    private static void AddUserParameters(SqlCommand command, string first, string last, string username, string email, string? phone, string hash)
    {
        command.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = username;
        command.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email;
        command.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = hash;
        command.Parameters.Add("@FirstName", SqlDbType.VarChar, 50).Value = first;
        command.Parameters.Add("@LastName", SqlDbType.VarChar, 50).Value = last;
        command.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone;
    }

    public async Task<IReadOnlyList<StaffMember>> GetAdminsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT u.User_ID, u.First_Name, u.Last_Name, u.Email, u.Phone, u.Account_Status
            FROM dbo.Admin AS a JOIN dbo.Users AS u ON u.User_ID = a.Admin_Id
            ORDER BY u.Last_Name, u.First_Name, u.User_ID;
            """;
        var rows = new List<StaffMember>();
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) rows.Add(ReadStaff(reader, null, null));
        return rows;
    }

    public Task<bool> ToggleAdminStatusAsync(int adminId, int ownerId, CancellationToken cancellationToken = default) =>
        ToggleStaffStatusAsync(adminId, ownerId, true, cancellationToken);

    public Task<bool> ToggleAgentStatusAsync(int agentId, int ownerId, CancellationToken cancellationToken = default) =>
        ToggleStaffStatusAsync(agentId, ownerId, false, cancellationToken);

    private async Task<bool> ToggleStaffStatusAsync(int staffId, int ownerId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (staffId == ownerId) return false;
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var roleSql = isAdmin ? "SELECT COUNT(*) FROM dbo.Admin WHERE Admin_Id=@StaffId;" : "SELECT COUNT(*) FROM dbo.Sales_Agent WHERE Agent_ID=@StaffId;";
        await using (var roleCommand = new SqlCommand(roleSql, connection, (SqlTransaction)transaction))
        {
            roleCommand.Parameters.Add("@StaffId", SqlDbType.Int).Value = staffId;
            if (Convert.ToInt32(await roleCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) != 1) return false;
        }
        const string updateSql = "UPDATE dbo.Users SET Account_Status=CASE Account_Status WHEN 'Active' THEN 'Suspended' WHEN 'Suspended' THEN 'Active' ELSE Account_Status END WHERE User_ID=@StaffId AND Account_Status IN ('Active','Suspended');";
        await using var updateCommand = new SqlCommand(updateSql, connection, (SqlTransaction)transaction);
        updateCommand.Parameters.Add("@StaffId", SqlDbType.Int).Value = staffId;
        var changed = await updateCommand.ExecuteNonQueryAsync(cancellationToken) == 1;
        await transaction.CommitAsync(cancellationToken);
        return changed;
    }

    public async Task<IReadOnlyList<StaffMember>> GetAgentsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT u.User_ID, u.First_Name, u.Last_Name, u.Email, u.Phone, u.Account_Status, sa.Hire_Date,
                   COUNT(s.Sale_ID) AS SaleCount
            FROM dbo.Sales_Agent AS sa JOIN dbo.Users AS u ON u.User_ID = sa.Agent_ID
            LEFT JOIN dbo.Sale AS s ON s.Agent_ID = sa.Agent_ID
            GROUP BY u.User_ID, u.First_Name, u.Last_Name, u.Email, u.Phone, u.Account_Status, sa.Hire_Date
            ORDER BY u.Last_Name, u.First_Name, u.User_ID;
            """;
        var rows = new List<StaffMember>();
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var row = ReadStaff(reader, reader.GetDateTime(6), null);
            rows.Add(row with { Scope = $"{reader.GetInt32(7)} sale{(reader.GetInt32(7) == 1 ? "" : "s")}" });
        }
        return rows;
    }

    private static StaffMember ReadStaff(SqlDataReader reader, DateTime? joined, string? scope) =>
        new(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.IsDBNull(4) ? "—" : reader.GetString(4), reader.GetString(5), scope, joined);

    public async Task<DashboardData> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var months = Enumerable.Range(0, 6).Select(i => start.AddMonths(i)).ToArray();
        var revenue = months.ToDictionary(d => d, _ => 0m);
        var collected = months.ToDictionary(d => d, _ => 0m);
        var outstanding = months.ToDictionary(d => d, _ => 0m);
        var inventory = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var recent = new List<SaleRow>();
        var agentNames = new List<string>();
        var agentValues = new List<decimal>();
        decimal total;
        decimal due;
        int sold, reservations, staff, suspended, overdue, expiring, inventoryCount;
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        total = await GetDecimalAsync(connection, "SELECT COALESCE(SUM(Final_Price),0) FROM dbo.Sale;", cancellationToken);
        sold = await GetIntAsync(connection, "SELECT COUNT(*) FROM dbo.Sale WHERE Status='Completed';", cancellationToken);
        reservations = await GetIntAsync(connection, "SELECT COUNT(*) FROM dbo.Sale WHERE Status='Reserved';", cancellationToken);
        due = await GetDecimalAsync(connection, "SELECT COALESCE(SUM(Amount),0) FROM dbo.Payment WHERE Status<>'Paid';", cancellationToken);
        overdue = await GetIntAsync(connection, "SELECT COUNT(*) FROM dbo.Payment WHERE Status='Overdue';", cancellationToken);
        inventoryCount = await GetIntAsync(connection, "SELECT COUNT(*) FROM dbo.Car;", cancellationToken);
        expiring = await GetIntAsync(connection, "SELECT COUNT(*) FROM dbo.Sale WHERE Status='Reserved' AND Reservation_Expiry>=@Today AND Reservation_Expiry<@NextWeek;", cancellationToken, ("@Today", DateTime.Today), ("@NextWeek", DateTime.Today.AddDays(7)));
        var activeAdmins = await GetIntAsync(connection, "SELECT COUNT(*) FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id WHERE u.Account_Status='Active';", cancellationToken);
        var activeAgents = await GetIntAsync(connection, "SELECT COUNT(*) FROM dbo.Sales_Agent a JOIN dbo.Users u ON u.User_ID=a.Agent_ID WHERE u.Account_Status='Active';", cancellationToken);
        var suspendedAdmins = await GetIntAsync(connection, "SELECT COUNT(*) FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id WHERE u.Account_Status='Suspended';", cancellationToken);
        var suspendedAgents = await GetIntAsync(connection, "SELECT COUNT(*) FROM dbo.Sales_Agent a JOIN dbo.Users u ON u.User_ID=a.Agent_ID WHERE u.Account_Status='Suspended';", cancellationToken);
        staff = activeAdmins + activeAgents;
        suspended = suspendedAdmins + suspendedAgents;

        const string inventorySql = "SELECT Status,COUNT(*) FROM dbo.Car GROUP BY Status;";
        await using (var command = new SqlCommand(inventorySql, connection))
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) inventory[reader.GetString(0)] = reader.GetInt32(1);
        }
        var users = await GetUserNamesAsync(connection, cancellationToken);
        var models = await GetModelNamesAsync(connection, cancellationToken);

        const string recentSql = "SELECT TOP (3) s.Sale_Date,s.Customer_ID,s.Agent_ID,c.Manufacturing_Year,c.Model_ID,s.Final_Price,s.Payment_Type,s.Status FROM dbo.Sale s JOIN dbo.Car c ON c.Car_ID=s.Car_ID ORDER BY s.Sale_Date DESC,s.Sale_ID DESC;";
        await using (var command = new SqlCommand(recentSql, connection))
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var customer = users.GetValueOrDefault(reader.GetInt32(1), "");
                var agent = users.GetValueOrDefault(reader.GetInt32(2), "");
                var car = $"{reader.GetInt32(3)} {models.GetValueOrDefault(reader.GetInt32(4), "")}".Trim();
                recent.Add(new SaleRow(reader.GetDateTime(0), car, customer, agent, reader.GetDecimal(5), reader.GetString(6), 0, reader.GetString(7)));
            }
        }

        const string monthSql = "SELECT YEAR(Sale_Date),MONTH(Sale_Date),SUM(Final_Price) FROM dbo.Sale WHERE Sale_Date>=@StartDate GROUP BY YEAR(Sale_Date),MONTH(Sale_Date);";
        await using (var command = new SqlCommand(monthSql, connection))
        {
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) { var key = new DateTime(reader.GetInt32(0), reader.GetInt32(1), 1); if (revenue.ContainsKey(key)) revenue[key] = reader.GetDecimal(2); }
        }

        const string agentSql = "SELECT u.First_Name,u.Last_Name,SUM(s.Final_Price) FROM dbo.Sale s JOIN dbo.Sales_Agent a ON a.Agent_ID=s.Agent_ID JOIN dbo.Users u ON u.User_ID=a.Agent_ID GROUP BY a.Agent_ID,u.First_Name,u.Last_Name ORDER BY SUM(s.Final_Price) DESC;";
        await using (var command = new SqlCommand(agentSql, connection))
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken) && agentNames.Count < 4) { agentNames.Add(reader.GetString(0) + " " + reader.GetString(1)); agentValues.Add(reader.GetDecimal(2)); }
        }

        const string paymentSql = "SELECT Payment_Date,Due_Date,Amount,Status FROM dbo.Payment WHERE Payment_Date>=@StartDate OR Due_Date>=@StartDate;";
        await using (var command = new SqlCommand(paymentSql, connection))
        {
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var paymentDate = reader.IsDBNull(0) ? (reader.IsDBNull(1) ? (DateTime?)null : reader.GetDateTime(1)) : reader.GetDateTime(0);
                if (!paymentDate.HasValue) continue;
                var key = new DateTime(paymentDate.Value.Year, paymentDate.Value.Month, 1);
                if (!collected.ContainsKey(key)) continue;
                if (reader.GetString(3) == "Paid") collected[key] += reader.GetDecimal(2);
                else outstanding[key] += reader.GetDecimal(2);
            }
        }

        var chart = new { months = months.Select(d => d.ToString("MMM", CultureInfo.InvariantCulture)).ToArray(), revenue = months.Select(d => revenue[d]).ToArray(), agentNames, agentRevenue = agentValues, inventory = new[] { inventory.GetValueOrDefault("Available"), inventory.GetValueOrDefault("Reserved"), inventory.GetValueOrDefault("Sold") }, paymentsCollected = months.Select(d => collected[d]).ToArray(), paymentsOutstanding = months.Select(d => outstanding[d]).ToArray() };
        return new DashboardData(total, sold, reservations, due, staff, System.Text.Json.JsonSerializer.Serialize(chart), recent, suspended, overdue, expiring, inventoryCount, inventory);
    }

    public async Task<SalesReportData> GetSalesReportAsync(string period, int? agentId, string paymentType, CancellationToken cancellationToken = default)
    {
        var dateFrom = period switch { "Last 30 days" => DateTime.Today.AddDays(-30), "Last 90 days" => DateTime.Today.AddDays(-90), "Year to date" => new DateTime(DateTime.Today.Year, 1, 1), _ => (DateTime?)null };
        const string salesSql = "SELECT Sale_ID,Sale_Date,Customer_ID,Agent_ID,Car_ID,Final_Price,Payment_Type,Status FROM dbo.Sale WHERE (@DateFrom IS NULL OR Sale_Date>=@DateFrom) AND (@AgentId IS NULL OR Agent_ID=@AgentId) AND (@PaymentType='' OR Payment_Type=@PaymentType) ORDER BY Sale_Date DESC,Sale_ID DESC;";
        var selectedPaymentType = paymentType == "All payment types" ? "" : paymentType;
        var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var months = Enumerable.Range(0, 6).Select(i => start.AddMonths(i)).ToArray();
        var revenue = months.ToDictionary(d => d, _ => 0m);
        var average = months.ToDictionary(d => d, _ => 0m);
        var rawSales = new List<(int Id, DateTime Date, int CustomerId, int AgentId, int CarId, decimal Price, string PaymentType, string Status)>();
        var rows = new List<SaleRow>();
        var options = new List<AgentOption>();
        var agentNames = new List<string>();
        var agentValues = new List<decimal>();
        var types = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        decimal collected = 0;
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(salesSql, connection);
        AddSalesReportFilters(command, dateFrom, agentId, selectedPaymentType);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) rawSales.Add((reader.GetInt32(0), reader.GetDateTime(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4), reader.GetDecimal(5), reader.GetString(6), reader.GetString(7)));
        await reader.CloseAsync();

        var users = await GetUserNamesAsync(connection, cancellationToken);
        var modelNames = await GetModelNamesAsync(connection, cancellationToken);
        var carData = new Dictionary<int, (int Year, int ModelId)>();
        const string carSql = "SELECT Car_ID,Manufacturing_Year,Model_ID FROM dbo.Car;";
        await using (var carCommand = new SqlCommand(carSql, connection))
        {
            await using var carReader = await carCommand.ExecuteReaderAsync(cancellationToken);
            while (await carReader.ReadAsync(cancellationToken)) carData[carReader.GetInt32(0)] = (carReader.GetInt32(1), carReader.GetInt32(2));
        }
        var openBalances = new Dictionary<int, decimal>();
        const string paymentRowsSql = "SELECT Sale_ID,Amount,Status FROM dbo.Payment;";
        await using (var paymentCommand = new SqlCommand(paymentRowsSql, connection))
        {
            await using var paymentReader = await paymentCommand.ExecuteReaderAsync(cancellationToken);
            while (await paymentReader.ReadAsync(cancellationToken))
            {
                if (paymentReader.GetString(2) == "Paid") continue;
                var saleId = paymentReader.GetInt32(0);
                openBalances[saleId] = openBalances.GetValueOrDefault(saleId) + paymentReader.GetDecimal(1);
            }
        }
        foreach (var sale in rawSales)
        {
            var car = "";
            if (carData.TryGetValue(sale.CarId, out var carInfo)) car = $"{carInfo.Year} {modelNames.GetValueOrDefault(carInfo.ModelId, "")}".Trim();
            rows.Add(new SaleRow(sale.Date, car, users.GetValueOrDefault(sale.CustomerId, ""), users.GetValueOrDefault(sale.AgentId, ""), sale.Price, sale.PaymentType, openBalances.GetValueOrDefault(sale.Id), sale.Status));
        }

        var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        const string collectedSql = "SELECT COALESCE(SUM(Amount),0) FROM dbo.Payment WHERE Status='Paid' AND Payment_Date>=@StartDate AND Payment_Date<@NextMonth;";
        await using (var collectedCommand = new SqlCommand(collectedSql, connection))
        {
            collectedCommand.Parameters.Add("@StartDate", SqlDbType.Date).Value = thisMonth;
            collectedCommand.Parameters.Add("@NextMonth", SqlDbType.Date).Value = thisMonth.AddMonths(1);
            collected = Convert.ToDecimal(await collectedCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
        }
        const string agentOptionsSql = "SELECT s.Agent_ID,u.First_Name,u.Last_Name FROM dbo.Sales_Agent s JOIN dbo.Users u ON u.User_ID=s.Agent_ID ORDER BY u.Last_Name,u.First_Name;";
        await using (var optionsCommand = new SqlCommand(agentOptionsSql, connection))
        {
            await using var optionsReader = await optionsCommand.ExecuteReaderAsync(cancellationToken);
            while (await optionsReader.ReadAsync(cancellationToken)) options.Add(new AgentOption(optionsReader.GetInt32(0), optionsReader.GetString(1) + " " + optionsReader.GetString(2)));
        }
        const string monthSql = "SELECT YEAR(Sale_Date),MONTH(Sale_Date),SUM(Final_Price),AVG(Final_Price) FROM dbo.Sale WHERE Sale_Date>=@StartDate AND (@DateFrom IS NULL OR Sale_Date>=@DateFrom) AND (@AgentId IS NULL OR Agent_ID=@AgentId) AND (@PaymentType='' OR Payment_Type=@PaymentType) GROUP BY YEAR(Sale_Date),MONTH(Sale_Date);";
        await using (var monthCommand = new SqlCommand(monthSql, connection))
        {
            monthCommand.Parameters.Add("@StartDate", SqlDbType.Date).Value = start;
            AddSalesReportFilters(monthCommand, dateFrom, agentId, selectedPaymentType);
            await using var monthReader = await monthCommand.ExecuteReaderAsync(cancellationToken);
            while (await monthReader.ReadAsync(cancellationToken)) { var key = new DateTime(monthReader.GetInt32(0), monthReader.GetInt32(1), 1); if (revenue.ContainsKey(key)) { revenue[key] = monthReader.GetDecimal(2); average[key] = monthReader.GetDecimal(3); } }
        }
        const string agentSalesSql = "SELECT u.First_Name,u.Last_Name,SUM(s.Final_Price) FROM dbo.Sale s JOIN dbo.Sales_Agent a ON a.Agent_ID=s.Agent_ID JOIN dbo.Users u ON u.User_ID=a.Agent_ID WHERE (@DateFrom IS NULL OR s.Sale_Date>=@DateFrom) AND (@AgentId IS NULL OR s.Agent_ID=@AgentId) AND (@PaymentType='' OR s.Payment_Type=@PaymentType) GROUP BY a.Agent_ID,u.First_Name,u.Last_Name ORDER BY SUM(s.Final_Price) DESC;";
        await using (var agentCommand = new SqlCommand(agentSalesSql, connection))
        {
            AddSalesReportFilters(agentCommand, dateFrom, agentId, selectedPaymentType);
            await using var agentReader = await agentCommand.ExecuteReaderAsync(cancellationToken);
            while (await agentReader.ReadAsync(cancellationToken)) { agentNames.Add(agentReader.GetString(0) + " " + agentReader.GetString(1)); agentValues.Add(agentReader.GetDecimal(2)); }
        }
        const string typeSql = "SELECT Payment_Type,COUNT(*) FROM dbo.Sale WHERE (@DateFrom IS NULL OR Sale_Date>=@DateFrom) AND (@AgentId IS NULL OR Agent_ID=@AgentId) AND (@PaymentType='' OR Payment_Type=@PaymentType) GROUP BY Payment_Type;";
        await using (var typeCommand = new SqlCommand(typeSql, connection))
        {
            AddSalesReportFilters(typeCommand, dateFrom, agentId, selectedPaymentType);
            await using var typeReader = await typeCommand.ExecuteReaderAsync(cancellationToken);
            while (await typeReader.ReadAsync(cancellationToken)) types[typeReader.GetString(0)] = typeReader.GetInt32(1);
        }
        var installments = rawSales.Count(sale => sale.PaymentType == "Installment");
        var chart = new { months = months.Select(d => d.ToString("MMM", CultureInfo.InvariantCulture)).ToArray(), revenue = months.Select(d => revenue[d]).ToArray(), averagePrice = months.Select(d => average[d]).ToArray(), agentNames, agentRevenue = agentValues, cashSales = types.GetValueOrDefault("Cash"), installmentSales = types.GetValueOrDefault("Installment") };
        return new SalesReportData(rows, rows.Sum(s => s.Price), installments, collected, System.Text.Json.JsonSerializer.Serialize(chart), options);
    }

    private static void AddSalesReportFilters(SqlCommand command, DateTime? dateFrom, int? agentId, string paymentType)
    {
        command.Parameters.Add("@DateFrom", SqlDbType.Date).Value = dateFrom.HasValue ? dateFrom.Value : DBNull.Value;
        command.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId.HasValue ? agentId.Value : DBNull.Value;
        command.Parameters.Add("@PaymentType", SqlDbType.VarChar, 50).Value = paymentType;
    }

    public async Task<(int Id, string First, string Last, string Email, string? Phone, string Status)?> GetProfileAsync(int userId, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using (var ownerCommand = new SqlCommand("SELECT COUNT(*) FROM dbo.Owner WHERE Owner_ID=@UserId;", connection))
        {
            ownerCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            if (Convert.ToInt32(await ownerCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) == 0) return null;
        }
        const string sql = "SELECT User_ID,First_Name,Last_Name,Email,Phone,Account_Status FROM dbo.Users WHERE User_ID=@UserId;";
        await using var command = new SqlCommand(sql, connection); command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return (reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4), reader.GetString(5));
    }

    public async Task<bool> UpdateProfileAsync(int userId, string first, string last, string email, string? phone, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
            await using (var ownerCommand = new SqlCommand("SELECT COUNT(*) FROM dbo.Owner WHERE Owner_ID=@UserId;", connection))
            {
                ownerCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                if (Convert.ToInt32(await ownerCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) == 0) return false;
            }
            const string sql = "UPDATE dbo.Users SET First_Name=@FirstName,Last_Name=@LastName,Email=@Email,Phone=@Phone WHERE User_ID=@UserId;";
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            command.Parameters.Add("@FirstName", SqlDbType.VarChar, 50).Value = first;
            command.Parameters.Add("@LastName", SqlDbType.VarChar, 50).Value = last;
            command.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email;
            command.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone;
            return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return false; }
    }

    private static async Task<int> GetIntAsync(SqlConnection connection, string sql, CancellationToken cancellationToken, params (string Name, object Value)[] values)
    {
        await using var command = new SqlCommand(sql, connection);
        foreach (var value in values) command.Parameters.Add(value.Name, SqlDbType.Date).Value = value.Value;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static async Task<decimal> GetDecimalAsync(SqlConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection);
        return Convert.ToDecimal(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static async Task<Dictionary<int, string>> GetUserNamesAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = "SELECT User_ID,First_Name,Last_Name FROM dbo.Users;";
        var names = new Dictionary<int, string>();
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) names[reader.GetInt32(0)] = reader.GetString(1) + " " + reader.GetString(2);
        return names;
    }

    private static async Task<Dictionary<int, string>> GetModelNamesAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = "SELECT m.Model_ID,m.Model_Name,b.Brand_Name FROM dbo.Car_Model m JOIN dbo.Brand b ON b.Brand_ID=m.Brand_ID;";
        var names = new Dictionary<int, string>();
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) names[reader.GetInt32(0)] = reader.GetString(2) + " " + reader.GetString(1);
        return names;
    }

    public static IReadOnlyList<string> GetRecordTypes() => ["Administrators", "Sales agents", "Customers", "Brands", "Models", "Cars", "Inquiries", "Test drives", "Sales", "Payments"];

    public static IReadOnlyList<RecordField> GetRecordFields(string entity)
    {
        return entity switch
        {
            "Administrators" => [new("Username", "Username"), new("Email", "Email"), new("First_Name", "First name"), new("Last_Name", "Last name"), new("Phone", "Phone", Nullable: true), new("Account_Status", "Account status", "status")],
            "Sales agents" => [new("Username", "Username"), new("Email", "Email"), new("First_Name", "First name"), new("Last_Name", "Last name"), new("Phone", "Phone", Nullable: true), new("Account_Status", "Account status", "status"), new("Hire_Date", "Hire date", "date"), new("Commision_Rate", "Commission rate", "number")],
            "Customers" => [new("Username", "Username"), new("Email", "Email"), new("First_Name", "First name"), new("Last_Name", "Last name"), new("Phone", "Phone", Nullable: true), new("Account_Status", "Account status", "status"), new("Assigned_Admin_ID", "Administrator", "select", Options: "Admins"), new("Assigned_Agent_ID", "Sales agent", "select", Options: "Agents")],
            "Brands" => [new("Brand_Name", "Brand name"), new("Admin_Id", "Administrator", "select", Options: "Admins")],
            "Models" => [new("Model_Name", "Model name"), new("Body_Type", "Body type"), new("Fuel_Type", "Fuel type"), new("Brand_ID", "Brand", "select", Options: "Brands"), new("Admin_Id", "Administrator", "select", Options: "Admins")],
            "Cars" => [new("Chassis_Number", "Chassis number"), new("Plate_Number", "Plate number", Nullable: true), new("Manufacturing_Year", "Manufacturing year", "integer"), new("Transmission", "Transmission"), new("Status", "Status", "select", Options: "CarStatus"), new("Color", "Color"), new("Asking_Price", "Asking price", "number"), new("Mileage", "Mileage", "integer"), new("Admin_Id", "Administrator", "select", Options: "Admins"), new("Model_ID", "Model", "select", Options: "Models")],
            "Inquiries" => [new("Message", "Message", "textarea"), new("Reply", "Reply", "textarea", true), new("Date_Sent", "Date sent", "date"), new("Status", "Status", "select", Options: "InquiryStatus"), new("Guest_ID", "Guest", "select", true, "Guests"), new("Agent_ID", "Sales agent", "select", true, "Agents"), new("Admin_Id", "Administrator", "select", true, "Admins"), new("Customer_ID", "Customer", "select", true, "Customers"), new("Car_ID", "Car", "select", true, "Cars")],
            "Test drives" => [new("Test_Date", "Test date", "date"), new("Test_Time", "Test time", "time"), new("Status", "Status", "select", Options: "TestDriveStatus"), new("Agent_ID", "Sales agent", "select", true, "Agents"), new("Customer_ID", "Customer", "select", Options: "Customers"), new("Car_ID", "Car", "select", Options: "Cars")],
            "Sales" => [new("Sale_Date", "Sale date", "date"), new("Final_Price", "Final price", "number"), new("Payment_Type", "Payment type", "select", Options: "PaymentType"), new("Reservation_Expiry", "Reservation expiry", "date", true), new("Status", "Status", "select", Options: "SaleStatus"), new("Agent_ID", "Sales agent", "select", Options: "Agents"), new("Customer_ID", "Customer", "select", Options: "Customers"), new("Car_ID", "Car", "select", Options: "Cars")],
            "Payments" => [new("Payment_Purpose", "Payment purpose"), new("Amount", "Amount", "number"), new("Payment_Date", "Payment date", "date", true), new("Due_Date", "Due date", "date", true), new("Status", "Status", "select", Options: "PaymentStatus"), new("Sale_ID", "Sale", "select", Options: "Sales")],
            _ => []
        };
    }

    public async Task<IReadOnlyList<RecordListItem>> GetRecordRowsAsync(string entity, CancellationToken cancellationToken = default)
    {
        var sql = entity switch
        {
            "Administrators" => "SELECT u.User_ID,u.Username,u.Email,u.First_Name,u.Last_Name,u.Phone,u.Account_Status FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id ORDER BY u.Last_Name,u.First_Name;",
            "Sales agents" => "SELECT u.User_ID,u.Username,u.Email,u.First_Name,u.Last_Name,u.Phone,u.Account_Status,s.Hire_Date,s.Commision_Rate FROM dbo.Sales_Agent s JOIN dbo.Users u ON u.User_ID=s.Agent_ID ORDER BY u.Last_Name,u.First_Name;",
            "Customers" => "SELECT u.User_ID,u.Username,u.Email,u.First_Name,u.Last_Name,u.Phone,u.Account_Status,c.Assigned_Admin_ID,c.Assigned_Agent_ID FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID=c.Customer_ID ORDER BY u.Last_Name,u.First_Name;",
            "Brands" => "SELECT Brand_ID,Brand_Name,Admin_Id FROM dbo.Brand ORDER BY Brand_Name;",
            "Models" => "SELECT Model_ID,Model_Name,Body_Type,Fuel_Type,Brand_ID,Admin_Id FROM dbo.Car_Model ORDER BY Model_Name;",
            "Cars" => "SELECT Car_ID,Chassis_Number,Plate_Number,Manufacturing_Year,Transmission,Status,Color,Asking_Price,Mileage,Admin_Id,Model_ID FROM dbo.Car ORDER BY Car_ID;",
            "Inquiries" => "SELECT Inquiry_ID,Message,Reply,Date_Sent,Status,Guest_ID,Agent_ID,Admin_Id,Customer_ID,Car_ID FROM dbo.Inquiry ORDER BY Date_Sent DESC;",
            "Test drives" => "SELECT Test_Drive_ID,Test_Date,Test_Time,Status,Agent_ID,Customer_ID,Car_ID FROM dbo.Test_Drive ORDER BY Test_Date DESC,Test_Time DESC;",
            "Sales" => "SELECT Sale_ID,Sale_Date,Final_Price,Payment_Type,Reservation_Expiry,Status,Agent_ID,Customer_ID,Car_ID FROM dbo.Sale ORDER BY Sale_Date DESC;",
            "Payments" => "SELECT Payment_ID,Payment_Purpose,Amount,Payment_Date,Due_Date,Status,Sale_ID FROM dbo.Payment ORDER BY Payment_ID DESC;",
            _ => throw new ArgumentOutOfRangeException(nameof(entity))
        };
        var results = new List<RecordListItem>();
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var keyCount = 1;
        while (await reader.ReadAsync(cancellationToken))
        {
            var key = Value(reader, 0);
            var values = new List<string>();
            for (var i = keyCount; i < reader.FieldCount; i++) values.Add(Value(reader, i));
            results.Add(new RecordListItem(key, "", values));
        }
        return results;
    }

    public async Task<IReadOnlyList<RecordOption>> GetRecordOptionsAsync(string source, CancellationToken cancellationToken = default)
    {
        var sql = source switch
        {
            "Admins" => "SELECT a.Admin_Id,CONCAT(u.First_Name,' ',u.Last_Name) FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id ORDER BY u.Last_Name,u.First_Name;",
            "Agents" => "SELECT a.Agent_ID,CONCAT(u.First_Name,' ',u.Last_Name) FROM dbo.Sales_Agent a JOIN dbo.Users u ON u.User_ID=a.Agent_ID ORDER BY u.Last_Name,u.First_Name;",
            "Brands" => "SELECT Brand_ID,Brand_Name FROM dbo.Brand ORDER BY Brand_Name;",
            "Models" => "SELECT Model_ID,Model_Name FROM dbo.Car_Model ORDER BY Model_Name;",
            "Customers" => "SELECT c.Customer_ID,CONCAT(u.First_Name,' ',u.Last_Name) FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID=c.Customer_ID ORDER BY u.Last_Name,u.First_Name;",
            "Cars" => "SELECT Car_ID,Chassis_Number FROM dbo.Car ORDER BY Car_ID;",
            "Guests" => "SELECT Guest_ID,Guest_Name FROM dbo.Guest ORDER BY Guest_Name;",
            "Sales" => "SELECT Sale_ID,CONCAT('Sale ',Sale_ID) FROM dbo.Sale ORDER BY Sale_ID DESC;",
            "CarStatus" => "SELECT DISTINCT Status,Status FROM dbo.Car ORDER BY Status;",
            "InquiryStatus" => "SELECT DISTINCT Status,Status FROM dbo.Inquiry ORDER BY Status;",
            "TestDriveStatus" => "SELECT DISTINCT Status,Status FROM dbo.Test_Drive ORDER BY Status;",
            "SaleStatus" => "SELECT DISTINCT Status,Status FROM dbo.Sale ORDER BY Status;",
            "PaymentStatus" => "SELECT DISTINCT Status,Status FROM dbo.Payment ORDER BY Status;",
            "PaymentType" => "SELECT DISTINCT Payment_Type,Payment_Type FROM dbo.Sale ORDER BY Payment_Type;",
            _ => throw new ArgumentOutOfRangeException(nameof(source))
        };
        var results = new List<RecordOption>();
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) results.Add(new RecordOption(Value(reader, 0), Value(reader, 1)));
        return results;
    }

    public async Task<IReadOnlyList<string>> GetRecordAsync(string entity, int id, CancellationToken cancellationToken = default)
    {
        var sql = entity switch
        {
            "Administrators" => "SELECT u.Username,u.Email,u.First_Name,u.Last_Name,u.Phone FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id WHERE a.Admin_Id=@Id;",
            "Sales agents" => "SELECT u.Username,u.Email,u.First_Name,u.Last_Name,u.Phone,s.Hire_Date,s.Commision_Rate FROM dbo.Sales_Agent s JOIN dbo.Users u ON u.User_ID=s.Agent_ID WHERE s.Agent_ID=@Id;",
            "Customers" => "SELECT u.Username,u.Email,u.First_Name,u.Last_Name,u.Phone,c.Assigned_Admin_ID,c.Assigned_Agent_ID FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID=c.Customer_ID WHERE c.Customer_ID=@Id;",
            "Brands" => "SELECT Brand_Name,Admin_Id FROM dbo.Brand WHERE Brand_ID=@Id;",
            "Models" => "SELECT Model_Name,Body_Type,Fuel_Type,Brand_ID,Admin_Id FROM dbo.Car_Model WHERE Model_ID=@Id;",
            "Cars" => "SELECT Chassis_Number,Plate_Number,Manufacturing_Year,Transmission,Status,Color,Asking_Price,Mileage,Admin_Id,Model_ID FROM dbo.Car WHERE Car_ID=@Id;",
            "Inquiries" => "SELECT Message,Reply,Date_Sent,Status,Guest_ID,Agent_ID,Admin_Id,Customer_ID,Car_ID FROM dbo.Inquiry WHERE Inquiry_ID=@Id;",
            "Test drives" => "SELECT Test_Date,Test_Time,Status,Agent_ID,Customer_ID,Car_ID FROM dbo.Test_Drive WHERE Test_Drive_ID=@Id;",
            "Sales" => "SELECT Sale_Date,Final_Price,Payment_Type,Reservation_Expiry,Status,Agent_ID,Customer_ID,Car_ID FROM dbo.Sale WHERE Sale_ID=@Id;",
            "Payments" => "SELECT Payment_Purpose,Amount,Payment_Date,Due_Date,Status,Sale_ID FROM dbo.Payment WHERE Payment_ID=@Id;",
            _ => throw new ArgumentOutOfRangeException(nameof(entity))
        };
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection); command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var values = new List<string>();
        if (await reader.ReadAsync(cancellationToken)) for (var i = 0; i < reader.FieldCount; i++) values.Add(Value(reader, i));
        return values;
    }

    public async Task SaveRecordAsync(string entity, int id, IReadOnlyList<string> values, string password, int ownerId, bool isEdit, CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (entity is "Customers" or "Administrators" or "Sales agents")
        {
            if (entity is "Administrators" or "Sales agents")
            {
                await SaveAccountRoleAsync(entity, id, values, password, ownerId, isEdit, connection, (SqlTransaction)transaction, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return;
            }
            if (isEdit)
            {
                await CheckUsernamePasswordAsync(connection, (SqlTransaction)transaction, id, values[0], password, cancellationToken);
                var updateUser = new SqlCommand("UPDATE dbo.Users SET Username=@Username,Email=@Email,First_Name=@First_Name,Last_Name=@Last_Name,Phone=@Phone WHERE User_ID=@Id;", connection, (SqlTransaction)transaction);
                AddCustomerParameters(updateUser, values, id);
                await updateUser.ExecuteNonQueryAsync(cancellationToken);
                if (!string.IsNullOrWhiteSpace(password))
                {
                    await using var passwordCommand = new SqlCommand("UPDATE dbo.Users SET Password=@Password WHERE User_ID=@Id;", connection, (SqlTransaction)transaction);
                    passwordCommand.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = HashPassword(values[0], password);
                    passwordCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    await passwordCommand.ExecuteNonQueryAsync(cancellationToken);
                }
                await using var updateCustomer = new SqlCommand("UPDATE dbo.Customer SET Assigned_Admin_ID=@AdminId,Assigned_Agent_ID=@AgentId WHERE Customer_ID=@Id;", connection, (SqlTransaction)transaction);
                updateCustomer.Parameters.Add("@AdminId", SqlDbType.Int).Value = Int(values[5]); updateCustomer.Parameters.Add("@AgentId", SqlDbType.Int).Value = Int(values[6]); updateCustomer.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                await updateCustomer.ExecuteNonQueryAsync(cancellationToken);
            }
            else
            {
                var userId = await NextIdAsync("Users", connection, (SqlTransaction)transaction, cancellationToken);
                if (string.IsNullOrWhiteSpace(password)) throw new InvalidOperationException("Enter a password for the new customer account.");
                await using var insertUser = new SqlCommand("INSERT dbo.Users(User_ID,Username,Email,Password,First_Name,Last_Name,Phone,Account_Status) VALUES(@Id,@Username,@Email,@Password,@First_Name,@Last_Name,@Phone,'Active');", connection, (SqlTransaction)transaction);
                AddCustomerParameters(insertUser, values, userId);
                insertUser.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = HashPassword(values[0], password);
                await insertUser.ExecuteNonQueryAsync(cancellationToken);
                await using var insertCustomer = new SqlCommand("INSERT dbo.Customer(Customer_ID,Assigned_Admin_ID,Assigned_Agent_ID) VALUES(@Id,@AdminId,@AgentId);", connection, (SqlTransaction)transaction);
                insertCustomer.Parameters.Add("@Id", SqlDbType.Int).Value = userId; insertCustomer.Parameters.Add("@AdminId", SqlDbType.Int).Value = Int(values[5]); insertCustomer.Parameters.Add("@AgentId", SqlDbType.Int).Value = Int(values[6]);
                await insertCustomer.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        else
        {
            var key = id;
            if (!isEdit) key = await NextIdAsync(entity, connection, (SqlTransaction)transaction, cancellationToken);
            var sql = GetWriteSql(entity, isEdit);
            await using var command = new SqlCommand(sql, connection, (SqlTransaction)transaction);
            command.Parameters.Add("@Id", SqlDbType.Int).Value = key;
            AddRecordParameters(command, entity, values);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task SaveAccountRoleAsync(string entity, int id, IReadOnlyList<string> values, string password, int ownerId, bool isEdit, SqlConnection connection, SqlTransaction transaction, CancellationToken cancellationToken)
    {
        var username = values[0];
        if (!isEdit && string.IsNullOrWhiteSpace(password)) throw new InvalidOperationException("Enter a password for this account.");
        if (isEdit) await CheckUsernamePasswordAsync(connection, transaction, id, username, password, cancellationToken);
        if (!isEdit) id = await NextIdAsync("Users", connection, transaction, cancellationToken);
        await using (var userCommand = new SqlCommand(isEdit
            ? "UPDATE dbo.Users SET Username=@Username,Email=@Email,First_Name=@FirstName,Last_Name=@LastName,Phone=@Phone WHERE User_ID=@Id;"
            : "INSERT dbo.Users(User_ID,Username,Email,Password,First_Name,Last_Name,Phone,Account_Status) VALUES(@Id,@Username,@Email,@Password,@FirstName,@LastName,@Phone,'Active');", connection, transaction))
        {
            AddAccountUserParameters(userCommand, values, id);
            if (!isEdit) userCommand.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = HashPassword(username, password);
            await userCommand.ExecuteNonQueryAsync(cancellationToken);
        }
        if (isEdit && !string.IsNullOrWhiteSpace(password))
        {
            await using var passwordCommand = new SqlCommand("UPDATE dbo.Users SET Password=@Password WHERE User_ID=@Id;", connection, transaction);
            passwordCommand.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = HashPassword(username, password);
            passwordCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            await passwordCommand.ExecuteNonQueryAsync(cancellationToken);
        }
        if (entity == "Administrators" && !isEdit)
        {
            await using var roleCommand = new SqlCommand("INSERT dbo.Admin(Admin_Id,Owner_ID) VALUES(@Id,@OwnerId);", connection, transaction);
            roleCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id; roleCommand.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
            await roleCommand.ExecuteNonQueryAsync(cancellationToken);
        }
        if (entity == "Sales agents")
        {
            if (isEdit)
            {
                await using var roleCommand = new SqlCommand("UPDATE dbo.Sales_Agent SET Hire_Date=@HireDate,Commision_Rate=@Rate WHERE Agent_ID=@Id;", connection, transaction);
                roleCommand.Parameters.Add("@HireDate", SqlDbType.Date).Value = DateTime.Parse(values[5], CultureInfo.InvariantCulture).Date;
                roleCommand.Parameters.Add("@Rate", SqlDbType.Decimal).Value = decimal.Parse(values[6], CultureInfo.InvariantCulture);
                roleCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                await roleCommand.ExecuteNonQueryAsync(cancellationToken);
            }
            else
            {
                await using var roleCommand = new SqlCommand("INSERT dbo.Sales_Agent(Agent_ID,Hire_Date,Commision_Rate,Created_By_Owner_ID,Created_By_Admin_ID) VALUES(@Id,@HireDate,@Rate,@OwnerId,NULL);", connection, transaction);
                roleCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id; roleCommand.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
                roleCommand.Parameters.Add("@HireDate", SqlDbType.Date).Value = DateTime.Parse(values[5], CultureInfo.InvariantCulture).Date;
                roleCommand.Parameters.Add("@Rate", SqlDbType.Decimal).Value = decimal.Parse(values[6], CultureInfo.InvariantCulture);
                await roleCommand.ExecuteNonQueryAsync(cancellationToken);
            }
        }
    }

    private static async Task CheckUsernamePasswordAsync(SqlConnection connection, SqlTransaction transaction, int id, string username, string password, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(password)) return;
        await using var command = new SqlCommand("SELECT Username FROM dbo.Users WHERE User_ID=@Id;", connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        var oldUsername = Convert.ToString(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) ?? "";
        if (!string.Equals(oldUsername, username, StringComparison.Ordinal)) throw new InvalidOperationException("Enter a new password when changing the username.");
    }

    private static void AddAccountUserParameters(SqlCommand command, IReadOnlyList<string> values, int id)
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = values[0];
        command.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = values[1];
        command.Parameters.Add("@FirstName", SqlDbType.VarChar, 50).Value = values[2];
        command.Parameters.Add("@LastName", SqlDbType.VarChar, 50).Value = values[3];
        command.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(values[4]) ? DBNull.Value : values[4];
    }

    private static string GetWriteSql(string entity, bool edit)
    {
        return entity switch
        {
            "Brands" when edit => "UPDATE dbo.Brand SET Brand_Name=@p0,Admin_Id=@p1 WHERE Brand_ID=@Id;",
            "Brands" => "INSERT dbo.Brand(Brand_ID,Brand_Name,Admin_Id) VALUES(@Id,@p0,@p1);",
            "Models" when edit => "UPDATE dbo.Car_Model SET Model_Name=@p0,Body_Type=@p1,Fuel_Type=@p2,Brand_ID=@p3,Admin_Id=@p4 WHERE Model_ID=@Id;",
            "Models" => "INSERT dbo.Car_Model(Model_ID,Model_Name,Body_Type,Fuel_Type,Brand_ID,Admin_Id) VALUES(@Id,@p0,@p1,@p2,@p3,@p4);",
            "Cars" when edit => "UPDATE dbo.Car SET Chassis_Number=@p0,Plate_Number=@p1,Manufacturing_Year=@p2,Transmission=@p3,Status=@p4,Color=@p5,Asking_Price=@p6,Mileage=@p7,Admin_Id=@p8,Model_ID=@p9 WHERE Car_ID=@Id;",
            "Cars" => "INSERT dbo.Car(Car_ID,Chassis_Number,Plate_Number,Manufacturing_Year,Transmission,Status,Color,Asking_Price,Mileage,Admin_Id,Model_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9);",
            "Inquiries" when edit => "UPDATE dbo.Inquiry SET Message=@p0,Reply=@p1,Date_Sent=@p2,Status=@p3,Guest_ID=@p4,Agent_ID=@p5,Admin_Id=@p6,Customer_ID=@p7,Car_ID=@p8 WHERE Inquiry_ID=@Id;",
            "Inquiries" => "INSERT dbo.Inquiry(Inquiry_ID,Message,Reply,Date_Sent,Status,Guest_ID,Agent_ID,Admin_Id,Customer_ID,Car_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8);",
            "Test drives" when edit => "UPDATE dbo.Test_Drive SET Test_Date=@p0,Test_Time=@p1,Status=@p2,Agent_ID=@p3,Customer_ID=@p4,Car_ID=@p5 WHERE Test_Drive_ID=@Id;",
            "Test drives" => "INSERT dbo.Test_Drive(Test_Drive_ID,Test_Date,Test_Time,Status,Agent_ID,Customer_ID,Car_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@p4,@p5);",
            "Sales" when edit => "UPDATE dbo.Sale SET Sale_Date=@p0,Final_Price=@p1,Payment_Type=@p2,Reservation_Expiry=@p3,Status=@p4,Agent_ID=@p5,Customer_ID=@p6,Car_ID=@p7 WHERE Sale_ID=@Id;",
            "Sales" => "INSERT dbo.Sale(Sale_ID,Sale_Date,Final_Price,Payment_Type,Reservation_Expiry,Status,Agent_ID,Customer_ID,Car_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7);",
            "Payments" when edit => "UPDATE dbo.Payment SET Payment_Purpose=@p0,Amount=@p1,Payment_Date=@p2,Due_Date=@p3,Status=@p4,Sale_ID=@p5 WHERE Payment_ID=@Id;",
            "Payments" => "INSERT dbo.Payment(Payment_ID,Payment_Purpose,Amount,Payment_Date,Due_Date,Status,Sale_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@p4,@p5);",
            _ => throw new ArgumentOutOfRangeException(nameof(entity))
        };
    }

    private static void AddRecordParameters(SqlCommand command, string entity, IReadOnlyList<string> values)
    {
        var fields = GetRecordFields(entity);
        for (var i = 0; i < fields.Count; i++)
        {
            object value = string.IsNullOrWhiteSpace(values[i]) && fields[i].Nullable ? DBNull.Value : values[i];
            if (value != DBNull.Value && fields[i].Type is "number" or "integer" or "select")
            {
                if (fields[i].Type == "number" && decimal.TryParse(values[i], CultureInfo.InvariantCulture, out var number)) value = number;
                else if (fields[i].Type == "integer" && int.TryParse(values[i], CultureInfo.InvariantCulture, out var integer)) value = integer;
                else if (fields[i].Type == "select" && int.TryParse(values[i], out var id)) value = id;
                else if (fields[i].Type == "select" && fields[i].Options is "CarStatus" or "InquiryStatus" or "TestDriveStatus" or "SaleStatus" or "PaymentStatus" or "PaymentType") value = values[i];
            }
            if (value != DBNull.Value && fields[i].Type == "date") value = DateTime.Parse(values[i], CultureInfo.InvariantCulture).Date;
            if (value != DBNull.Value && fields[i].Type == "time") value = TimeSpan.Parse(values[i], CultureInfo.InvariantCulture);
            var parameterType = value switch { int => SqlDbType.Int, decimal => SqlDbType.Decimal, DateTime => SqlDbType.Date, TimeSpan => SqlDbType.Time, _ => SqlDbType.VarChar };
            if (fields[i].Type == "text") parameterType = SqlDbType.Text;
            var parameter = new SqlParameter("@p" + i, parameterType);
            if (value is string && parameterType != SqlDbType.Text) parameter.Size = 255;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }
    }

    private static void AddCustomerParameters(SqlCommand command, IReadOnlyList<string> values, int id)
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = values[0];
        command.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = values[1];
        command.Parameters.Add("@First_Name", SqlDbType.VarChar, 50).Value = values[2];
        command.Parameters.Add("@Last_Name", SqlDbType.VarChar, 50).Value = values[3];
        command.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(values[4]) ? DBNull.Value : values[4];
    }

    private static async Task<int> NextIdAsync(string entity, SqlConnection connection, SqlTransaction transaction, CancellationToken cancellationToken)
    {
        var sql = entity switch
        {
            "Users" => "SELECT ISNULL(MAX(User_ID),0)+1 FROM dbo.Users WITH(UPDLOCK,HOLDLOCK);",
            "Brands" => "SELECT ISNULL(MAX(Brand_ID),0)+1 FROM dbo.Brand WITH(UPDLOCK,HOLDLOCK);",
            "Models" => "SELECT ISNULL(MAX(Model_ID),0)+1 FROM dbo.Car_Model WITH(UPDLOCK,HOLDLOCK);",
            "Cars" => "SELECT ISNULL(MAX(Car_ID),0)+1 FROM dbo.Car WITH(UPDLOCK,HOLDLOCK);",
            "Inquiries" => "SELECT ISNULL(MAX(Inquiry_ID),0)+1 FROM dbo.Inquiry WITH(UPDLOCK,HOLDLOCK);",
            "Test drives" => "SELECT ISNULL(MAX(Test_Drive_ID),0)+1 FROM dbo.Test_Drive WITH(UPDLOCK,HOLDLOCK);",
            "Sales" => "SELECT ISNULL(MAX(Sale_ID),0)+1 FROM dbo.Sale WITH(UPDLOCK,HOLDLOCK);",
            "Payments" => "SELECT ISNULL(MAX(Payment_ID),0)+1 FROM dbo.Payment WITH(UPDLOCK,HOLDLOCK);",
            _ => throw new ArgumentOutOfRangeException(nameof(entity))
        };
        await using var command = new SqlCommand(sql, connection, transaction);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    public async Task DeleteRecordAsync(string entity, int id, CancellationToken cancellationToken = default)
    {
        var sql = entity switch
        {
            "Administrators" or "Sales agents" => "SELECT 1;",
            "Customers" => "DELETE FROM dbo.Customer WHERE Customer_ID=@Id; DELETE FROM dbo.Users WHERE User_ID=@Id;",
            "Brands" => "DELETE FROM dbo.Brand WHERE Brand_ID=@Id;",
            "Models" => "DELETE FROM dbo.Car_Model WHERE Model_ID=@Id;",
            "Cars" => "DELETE FROM dbo.Car WHERE Car_ID=@Id;",
            "Inquiries" => "DELETE FROM dbo.Inquiry WHERE Inquiry_ID=@Id;",
            "Test drives" => "DELETE FROM dbo.Test_Drive WHERE Test_Drive_ID=@Id;",
            "Sales" => "DELETE FROM dbo.Sale WHERE Sale_ID=@Id;",
            "Payments" => "DELETE FROM dbo.Payment WHERE Payment_ID=@Id;",
            _ => throw new ArgumentOutOfRangeException(nameof(entity))
        };
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection, (SqlTransaction)transaction); command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        await command.ExecuteNonQueryAsync(cancellationToken);
        if (entity is "Administrators" or "Sales agents")
        {
            var roleDelete = entity == "Administrators" ? "DELETE dbo.Admin WHERE Admin_Id=@Id;" : "DELETE dbo.Sales_Agent WHERE Agent_ID=@Id;";
            await using var roleCommand = new SqlCommand(roleDelete, connection, (SqlTransaction)transaction);
            roleCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            await roleCommand.ExecuteNonQueryAsync(cancellationToken);
            await using var userCommand = new SqlCommand("DELETE dbo.Users WHERE User_ID=@Id;", connection, (SqlTransaction)transaction);
            userCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            await userCommand.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public Task<bool> ToggleCustomerStatusAsync(int customerId, int ownerId, CancellationToken cancellationToken = default) =>
        ToggleOtherStatusAsync(customerId, ownerId, "SELECT COUNT(*) FROM dbo.Customer WHERE Customer_ID=@Id;", cancellationToken);

    public Task<bool> ToggleAdminAccountStatusAsync(int adminId, int ownerId, CancellationToken cancellationToken = default) =>
        ToggleOtherStatusAsync(adminId, ownerId, "SELECT COUNT(*) FROM dbo.Admin WHERE Admin_Id=@Id;", cancellationToken);

    public Task<bool> ToggleAgentAccountStatusAsync(int agentId, int ownerId, CancellationToken cancellationToken = default) =>
        ToggleOtherStatusAsync(agentId, ownerId, "SELECT COUNT(*) FROM dbo.Sales_Agent WHERE Agent_ID=@Id;", cancellationToken);

    private async Task<bool> ToggleOtherStatusAsync(int accountId, int ownerId, string roleSql, CancellationToken cancellationToken)
    {
        if (accountId == ownerId) return false;
        await using var connection = CreateConnection(); await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var roleCommand = new SqlCommand(roleSql, connection, (SqlTransaction)transaction);
        roleCommand.Parameters.Add("@Id", SqlDbType.Int).Value = accountId;
        if (Convert.ToInt32(await roleCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) != 1) return false;
        const string sql = "UPDATE dbo.Users SET Account_Status=CASE Account_Status WHEN 'Active' THEN 'Suspended' WHEN 'Suspended' THEN 'Active' ELSE Account_Status END WHERE User_ID=@Id AND Account_Status IN ('Active','Suspended');";
        await using var update = new SqlCommand(sql, connection, (SqlTransaction)transaction);
        update.Parameters.Add("@Id", SqlDbType.Int).Value = accountId;
        var updated = await update.ExecuteNonQueryAsync(cancellationToken) == 1;
        await transaction.CommitAsync(cancellationToken);
        return updated;
    }

    private static string Value(SqlDataReader reader, int index)
    {
        if (reader.IsDBNull(index)) return "";
        var value = reader.GetValue(index);
        if (value is DateTime date) return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (value is TimeSpan time) return time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    }
    private static int Int(string value) => int.TryParse(value, CultureInfo.InvariantCulture, out var id) ? id : 0;
}
