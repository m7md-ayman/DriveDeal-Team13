using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Models;

public sealed record SaleRow(DateTime DateValue, string Car, string Customer, string Agent, decimal Price, string PaymentType, decimal Balance, string Status, int Id = 0, int CarId = 0)
{
    public string Date
    {
        get { return DateValue.ToString("dd MMM yyyy", CultureInfo.InvariantCulture); }
    }
}

public sealed record AgentOption(int Id, string Name);
public sealed record AccountRecord(int UserId, string Username, string FirstName, string LastName, string Email, string? Phone, string Status, string PasswordHash, string Role)
{
    public string FullName
    {
        get { return (FirstName + " " + LastName).Trim(); }
    }
}
public sealed record DashboardData(decimal Revenue, int CarsSold, int Reservations, decimal Outstanding, int StaffCount,
    string ChartData, IReadOnlyList<SaleRow> RecentSales, int SuspendedStaff, int OverduePayments, int ExpiringReservations,
    int InventoryCount, IReadOnlyDictionary<string, int> Inventory, decimal Collected, decimal CollectionRate,
    string BottomChartData);
public sealed record SalesReportData(IReadOnlyList<SaleRow> Sales, decimal Total, int InstallmentSales,
    decimal CollectedThisMonth, string ChartData, IReadOnlyList<AgentOption> Agents);
public sealed record LoginSummary(int CarsSold, decimal Revenue);
public sealed record RecordField(string Name, string Label, string Type = "text", bool Nullable = false, string? Options = null);
public sealed record RecordListItem(string Key, string Key2, IReadOnlyList<string> Values);
public sealed record RecordOption(string Value, string Label);

public sealed class DatabaseStore
{
    private readonly string _connectionString;

    public DatabaseStore(IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("DefaultConnection");
        if (connectionString == null)
        {
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
        }
        _connectionString = connectionString;
    }

    private SqlConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }

    public static string HashPassword(string username, string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{username}:{password}"));
        return Convert.ToHexStringLower(bytes);
    }

    public AccountRecord? FindAccount(string username)
    {
        const string sql = "SELECT User_ID,Username,First_Name,Last_Name,Email,Phone,Account_Status,Password FROM dbo.Users WHERE Username=@Username;";
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = username;
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }
        int userId = reader.GetInt32(0);
        string accountUsername = reader.GetString(1);
        string firstName = reader.GetString(2);
        string lastName = reader.GetString(3);
        string email = reader.GetString(4);
        string? phone = null;
        if (!reader.IsDBNull(5))
        {
            phone = reader.GetString(5);
        }
        string status = reader.GetString(6);
        string passwordHash = reader.GetString(7);
        reader.Close();

        string role = "";
        const string ownerSql = "SELECT COUNT(*) FROM dbo.Owner WHERE Owner_ID=@UserId;";
        using (var roleCommand = new SqlCommand(ownerSql, connection))
        {
            roleCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            if (Convert.ToInt32(roleCommand.ExecuteScalar(), CultureInfo.InvariantCulture) > 0)
            {
                role = "Owner";
            }
        }

        if (role == "")
        {
            const string adminSql = "SELECT COUNT(*) FROM dbo.Admin WHERE Admin_Id=@UserId;";
            using (var adminCommand = new SqlCommand(adminSql, connection))
            {
                adminCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                if (Convert.ToInt32(adminCommand.ExecuteScalar(), CultureInfo.InvariantCulture) > 0)
                {
                    role = "Admin";
                }
            }
        }

        if (role == "")
        {
            const string agentSql = "SELECT COUNT(*) FROM dbo.Sales_Agent WHERE Agent_ID=@UserId;";
            using (var agentCommand = new SqlCommand(agentSql, connection))
            {
                agentCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                if (Convert.ToInt32(agentCommand.ExecuteScalar(), CultureInfo.InvariantCulture) > 0)
                {
                    role = "Sales_Agent";
                }
            }
        }

        if (role == "")
        {
            const string customerSql = "SELECT COUNT(*) FROM dbo.Customer WHERE Customer_ID=@UserId;";
            using (var customerCommand = new SqlCommand(customerSql, connection))
            {
                customerCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                if (Convert.ToInt32(customerCommand.ExecuteScalar(), CultureInfo.InvariantCulture) > 0)
                {
                    role = "Customer";
                }
            }
        }

        return new AccountRecord(userId, accountUsername, firstName, lastName, email, phone, status, passwordHash, role);
    }
    public LoginSummary GetLoginSummary()
    {
        const string sql = "SELECT COUNT(*), COALESCE(SUM(Final_Price), 0) FROM dbo.Sale WHERE Status='Completed';";
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        reader.Read();
        int carsSold = reader.GetInt32(0);
        decimal revenue = reader.GetDecimal(1);
        return new LoginSummary(carsSold, revenue);
    }
    public string? GetActiveAccountName(int userId, string role)
    {
        var roleSql = role switch
        {
            "Customer" => "SELECT COUNT(*) FROM dbo.Customer WHERE Customer_ID=@UserId;",
            "Admin" => "SELECT COUNT(*) FROM dbo.Admin WHERE Admin_Id=@UserId;",
            "Sales_Agent" => "SELECT COUNT(*) FROM dbo.Sales_Agent WHERE Agent_ID=@UserId;",
            _ => "SELECT 0;"
        };
        using var connection = CreateConnection(); connection.Open();
        using (var roleCommand = new SqlCommand(roleSql, connection))
        {
            roleCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            if (Convert.ToInt32(roleCommand.ExecuteScalar(), CultureInfo.InvariantCulture) != 1)
            {
                return null;
            }
        }
        const string nameSql = "SELECT CONCAT(First_Name,' ',Last_Name) FROM dbo.Users WHERE User_ID=@UserId AND Account_Status='Active';";
        using var nameCommand = new SqlCommand(nameSql, connection); nameCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        return (string?)nameCommand.ExecuteScalar();
    }

    public (bool Success, bool Conflict) AddCustomer(string first, string last, string username, string email,
        string? phone, string password)
    {
        try
        {
            using var connection = CreateConnection();
            connection.Open();
            using var transaction = (SqlTransaction)connection.BeginTransaction(IsolationLevel.Serializable);
            int userId = NextId("Users", connection, transaction);

            const string userSql = "INSERT dbo.Users(User_ID,Username,Email,Password,First_Name,Last_Name,Phone,Account_Status) VALUES(@UserId,@Username,@Email,@Password,@FirstName,@LastName,@Phone,'Active');";
            using (var command = new SqlCommand(userSql, connection, transaction))
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                AddUserParameters(command, first, last, username, email, phone, HashPassword(username, password));
                command.ExecuteNonQuery();
            }

            const string customerSql = "INSERT dbo.Customer(Customer_ID,Created_By_User_ID) VALUES(@UserId,@UserId);";
            using (var command = new SqlCommand(customerSql, connection, transaction))
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                command.ExecuteNonQuery();
            }

            transaction.Commit();
            return (true, false);
        }
        catch (SqlException exception)
        {
            if (exception.Number == 2601 || exception.Number == 2627)
            {
                return (false, true);
            }

            throw;
        }
    }
    private static void AddUserParameters(SqlCommand command, string first, string last, string username, string email, string? phone, string hash)
    {
        command.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = username;
        command.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email;
        command.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = hash;
        command.Parameters.Add("@FirstName", SqlDbType.VarChar, 50).Value = first;
        command.Parameters.Add("@LastName", SqlDbType.VarChar, 50).Value = last;
        object phoneValue = DBNull.Value;
        if (!string.IsNullOrWhiteSpace(phone))
        {
            phoneValue = phone;
        }
        command.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = phoneValue;
    }

    public DashboardData GetDashboard()
    {
        DateTime firstDayOfThisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        DateTime start = firstDayOfThisMonth.AddMonths(-5);
        DateTime[] months = new DateTime[6];
        Dictionary<DateTime, decimal> revenue = new Dictionary<DateTime, decimal>();
        Dictionary<DateTime, decimal> collected = new Dictionary<DateTime, decimal>();
        Dictionary<DateTime, decimal> outstandingByMonth = new Dictionary<DateTime, decimal>();
        for (int i = 0; i < months.Length; i++)
        {
            DateTime month = start.AddMonths(i);
            months[i] = month;
            revenue[month] = 0;
            collected[month] = 0;
            outstandingByMonth[month] = 0;
        }

        var inventory = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var recent = new List<SaleRow>();
        var agentNames = new List<string>();
        var agentValues = new List<decimal>();
        decimal total;
        decimal due;
        decimal collectedTotal;
        int sold;
        int reservations;
        int staff;
        int suspended;
        int overdue;
        int expiring;
        int inventoryCount;

        using var connection = CreateConnection();
        connection.Open();
        total = GetDecimal(connection, "SELECT COALESCE(SUM(Final_Price),0) FROM dbo.Sale WHERE Status='Completed';");
        sold = GetInt(connection, "SELECT COUNT(*) FROM dbo.Sale WHERE Status='Completed';");
        reservations = GetInt(connection, "SELECT COUNT(*) FROM dbo.Sale WHERE Status='Reserved';");
        due = GetDecimal(connection, "SELECT COALESCE(SUM(Amount),0) FROM dbo.Payment WHERE Status IN ('Upcoming','Overdue');");
        collectedTotal = GetDecimal(connection, "SELECT COALESCE(SUM(Amount),0) FROM dbo.Payment WHERE Status='Paid';");
        overdue = GetInt(connection, "SELECT COUNT(*) FROM dbo.Payment WHERE Status='Overdue';");
        inventoryCount = GetInt(connection, "SELECT COUNT(*) FROM dbo.Car;");

        const string expiringSql = "SELECT COUNT(*) FROM dbo.Sale WHERE Status='Reserved' AND Reservation_Expiry>=@Today AND Reservation_Expiry<@NextWeek;";
        using (var expiringCommand = new SqlCommand(expiringSql, connection))
        {
            expiringCommand.Parameters.Add("@Today", SqlDbType.Date).Value = DateTime.Today;
            expiringCommand.Parameters.Add("@NextWeek", SqlDbType.Date).Value = DateTime.Today.AddDays(7);
            expiring = Convert.ToInt32(expiringCommand.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        int activeAdmins = GetInt(connection, "SELECT COUNT(*) FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id WHERE u.Account_Status='Active';");
        int activeAgents = GetInt(connection, "SELECT COUNT(*) FROM dbo.Sales_Agent a JOIN dbo.Users u ON u.User_ID=a.Agent_ID WHERE u.Account_Status='Active';");
        int suspendedAdmins = GetInt(connection, "SELECT COUNT(*) FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id WHERE u.Account_Status='Suspended';");
        int suspendedAgents = GetInt(connection, "SELECT COUNT(*) FROM dbo.Sales_Agent a JOIN dbo.Users u ON u.User_ID=a.Agent_ID WHERE u.Account_Status='Suspended';");
        staff = activeAdmins + activeAgents;
        suspended = suspendedAdmins + suspendedAgents;

        const string inventorySql = "SELECT Status,COUNT(*) FROM dbo.Car GROUP BY Status;";
        using (var command = new SqlCommand(inventorySql, connection))
        {
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                inventory[reader.GetString(0)] = reader.GetInt32(1);
            }
        }

        Dictionary<int, string> users = GetUserNames(connection);
        Dictionary<int, string> models = GetModelNames(connection);
        const string recentSql = "SELECT TOP (5) s.Sale_ID,s.Car_ID,s.Sale_Date,s.Customer_ID,s.Agent_ID,c.Manufacturing_Year,c.Model_ID,s.Final_Price,s.Payment_Type,s.Status FROM dbo.Sale s JOIN dbo.Car c ON c.Car_ID=s.Car_ID ORDER BY s.Sale_Date DESC,s.Sale_ID DESC;";
        using (var command = new SqlCommand(recentSql, connection))
        {
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                string customer = "";
                string agent = "";
                string model = "";
                string? customerName;
                if (users.TryGetValue(reader.GetInt32(3), out customerName) && customerName != null)
                {
                    customer = customerName;
                }
                string? agentName;
                if (users.TryGetValue(reader.GetInt32(4), out agentName) && agentName != null)
                {
                    agent = agentName;
                }
                string? modelName;
                if (models.TryGetValue(reader.GetInt32(6), out modelName) && modelName != null)
                {
                    model = modelName;
                }
                string car = (reader.GetInt32(5) + " " + model).Trim();
                recent.Add(new SaleRow(reader.GetDateTime(2), car, customer, agent, reader.GetDecimal(7), reader.GetString(8), 0, reader.GetString(9), reader.GetInt32(0), reader.GetInt32(1)));
            }
        }

        const string monthSql = "SELECT YEAR(Sale_Date),MONTH(Sale_Date),SUM(Final_Price) FROM dbo.Sale WHERE Status='Completed' AND Sale_Date>=@StartDate GROUP BY YEAR(Sale_Date),MONTH(Sale_Date);";
        using (var command = new SqlCommand(monthSql, connection))
        {
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                DateTime month = new DateTime(reader.GetInt32(0), reader.GetInt32(1), 1);
                if (revenue.ContainsKey(month))
                {
                    revenue[month] = reader.GetDecimal(2);
                }
            }
        }

        const string agentSql = "SELECT u.First_Name,u.Last_Name,COUNT(s.Sale_ID),SUM(s.Final_Price) FROM dbo.Sales_Agent a JOIN dbo.Users u ON a.Agent_ID=u.User_ID LEFT JOIN dbo.Sale s ON a.Agent_ID=s.Agent_ID AND s.Status='Completed' GROUP BY a.Agent_ID,u.First_Name,u.Last_Name ORDER BY SUM(s.Final_Price) DESC;";
        using (var command = new SqlCommand(agentSql, connection))
        {
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (agentNames.Count >= 4)
                {
                    break;
                }

                agentNames.Add(reader.GetString(0) + " " + reader.GetString(1));
                if (reader.IsDBNull(3))
                {
                    agentValues.Add(0);
                }
                else
                {
                    agentValues.Add(reader.GetDecimal(3));
                }
            }
        }

        const string paymentSql = "SELECT Payment_Date,Due_Date,Amount,Status FROM dbo.Payment WHERE Payment_Date>=@StartDate OR Due_Date>=@StartDate;";
        using (var command = new SqlCommand(paymentSql, connection))
        {
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = start;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                DateTime? paymentDate = null;
                if (!reader.IsDBNull(0))
                {
                    paymentDate = reader.GetDateTime(0);
                }
                else if (!reader.IsDBNull(1))
                {
                    paymentDate = reader.GetDateTime(1);
                }

                if (!paymentDate.HasValue)
                {
                    continue;
                }

                DateTime month = new DateTime(paymentDate.Value.Year, paymentDate.Value.Month, 1);
                if (!collected.ContainsKey(month))
                {
                    continue;
                }

                if (reader.GetString(3) == "Paid")
                {
                    collected[month] += reader.GetDecimal(2);
                }
                else
                {
                    outstandingByMonth[month] += reader.GetDecimal(2);
                }
            }
        }

        string[] monthLabels = new string[months.Length];
        decimal[] revenueValues = new decimal[months.Length];
        decimal[] collectedValues = new decimal[months.Length];
        decimal[] outstandingValues = new decimal[months.Length];
        for (int i = 0; i < months.Length; i++)
        {
            DateTime month = months[i];
            monthLabels[i] = month.ToString("MMM", CultureInfo.InvariantCulture);
            revenueValues[i] = revenue[month];
            collectedValues[i] = collected[month];
            outstandingValues[i] = outstandingByMonth[month];
        }

        int availableCars = 0;
        int reservedCars = 0;
        int soldCars = 0;
        inventory.TryGetValue("Available", out availableCars);
        inventory.TryGetValue("Reserved", out reservedCars);
        inventory.TryGetValue("Sold", out soldCars);

        int cashSales = 0;
        int installmentSales = 0;
        const string saleTypesSql = "SELECT Payment_Type,COUNT(*) FROM dbo.Sale WHERE Status='Completed' GROUP BY Payment_Type;";
        using (var command = new SqlCommand(saleTypesSql, connection))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                string paymentType = reader.IsDBNull(0) ? "" : reader.GetString(0);
                int saleCount = reader.GetInt32(1);
                if (paymentType == "Cash")
                {
                    cashSales = saleCount;
                }
                else if (paymentType == "Installment")
                {
                    installmentSales = saleCount;
                }
            }
        }

        var chart = new
        {
            months = monthLabels,
            revenue = revenueValues,
            agentNames = agentNames,
            agentRevenue = agentValues,
            inventory = new[] { availableCars, reservedCars, soldCars },
            paymentsCollected = collectedValues,
            paymentsOutstanding = outstandingValues,
            cashSales = cashSales,
            installmentSales = installmentSales
        };
        string chartData = System.Text.Json.JsonSerializer.Serialize(chart);
        decimal bottomTotal = collectedTotal + due;
        decimal collectionRate = bottomTotal > 0 ? collectedTotal * 100 / bottomTotal : 0;
        string bottomChartData = System.Text.Json.JsonSerializer.Serialize(new { collected = collectedTotal, outstanding = due });
        return new DashboardData(total, sold, reservations, due, staff, chartData, recent, suspended, overdue, expiring, inventoryCount, inventory,
            collectedTotal, collectionRate, bottomChartData);
    }

    private sealed class ReportSale
    {
        public int Id;
        public DateTime Date;
        public int CustomerId;
        public int AgentId;
        public int CarId;
        public decimal Price;
        public string PaymentType = "";
        public string Status = "";
    }
    public SalesReportData GetSalesReport(string period, int? agentId, string? paymentType, string? saleStatus = "")
    {
        DateTime? dateFrom = null;
        if (period == "Last 30 days")
        {
            dateFrom = DateTime.Today.AddDays(-30);
        }
        else if (period == "Last 90 days")
        {
            dateFrom = DateTime.Today.AddDays(-90);
        }
        else if (period == "Year to date")
        {
            dateFrom = new DateTime(DateTime.Today.Year, 1, 1);
        }

        const string salesSql = "SELECT Sale_ID,Sale_Date,Customer_ID,Agent_ID,Car_ID,Final_Price,Payment_Type,Status FROM dbo.Sale WHERE (@DateFrom IS NULL OR Sale_Date>=@DateFrom) AND (@AgentId IS NULL OR Agent_ID=@AgentId) AND (@PaymentType IS NULL OR Payment_Type=@PaymentType) AND (@SaleStatus IS NULL OR Status=@SaleStatus) ORDER BY Sale_Date DESC,Sale_ID DESC;";
        string? selectedPaymentType = paymentType;
        if (string.IsNullOrWhiteSpace(selectedPaymentType) || selectedPaymentType == "All payment types") selectedPaymentType = null;
        if (string.IsNullOrWhiteSpace(saleStatus)) saleStatus = null;

        DateTime firstDayOfThisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        DateTime start = firstDayOfThisMonth.AddMonths(-5);
        DateTime[] months = new DateTime[6];
        Dictionary<DateTime, decimal> revenue = new Dictionary<DateTime, decimal>();
        Dictionary<DateTime, decimal> average = new Dictionary<DateTime, decimal>();
        for (int i = 0; i < months.Length; i++)
        {
            DateTime month = start.AddMonths(i);
            months[i] = month;
            revenue[month] = 0;
            average[month] = 0;
        }

        List<ReportSale> rawSales = new List<ReportSale>();
        List<SaleRow> rows = new List<SaleRow>();
        List<AgentOption> options = new List<AgentOption>();
        List<string> agentNames = new List<string>();
        List<decimal> agentValues = new List<decimal>();
        Dictionary<string, int> types = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        decimal collected = 0;

        using var connection = CreateConnection();
        connection.Open();
        using (var command = new SqlCommand(salesSql, connection))
        {
            AddSalesReportFilters(command, dateFrom, agentId, selectedPaymentType, saleStatus);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                ReportSale sale = new ReportSale();
                sale.Id = reader.GetInt32(0);
                sale.Date = reader.GetDateTime(1);
                sale.CustomerId = reader.GetInt32(2);
                sale.AgentId = reader.GetInt32(3);
                sale.CarId = reader.GetInt32(4);
                sale.Price = reader.GetDecimal(5);
                sale.PaymentType = reader.GetString(6);
                sale.Status = reader.GetString(7);
                rawSales.Add(sale);
            }
        }

        Dictionary<int, string> users = GetUserNames(connection);
        Dictionary<int, string> modelNames = GetModelNames(connection);
        Dictionary<int, int> carYears = new Dictionary<int, int>();
        Dictionary<int, int> carModelIds = new Dictionary<int, int>();
        const string carSql = "SELECT Car_ID,Manufacturing_Year,Model_ID FROM dbo.Car;";
        using (var carCommand = new SqlCommand(carSql, connection))
        {
            using var carReader = carCommand.ExecuteReader();
            while (carReader.Read())
            {
                int carId = carReader.GetInt32(0);
                carYears[carId] = carReader.GetInt32(1);
                carModelIds[carId] = carReader.GetInt32(2);
            }
        }

        Dictionary<int, decimal> paidAmounts = new Dictionary<int, decimal>();
        const string paymentRowsSql = "SELECT Sale_ID,Amount,Status FROM dbo.Payment;";
        using (var paymentCommand = new SqlCommand(paymentRowsSql, connection))
        {
            using var paymentReader = paymentCommand.ExecuteReader();
            while (paymentReader.Read())
            {
                if (paymentReader.IsDBNull(2) || paymentReader.GetString(2) != "Paid") continue;
                int saleId = paymentReader.GetInt32(0);
                decimal oldPaid = 0;
                paidAmounts.TryGetValue(saleId, out oldPaid);
                paidAmounts[saleId] = oldPaid + paymentReader.GetDecimal(1);
            }
        }

        foreach (ReportSale sale in rawSales)
        {
            string car = "";
            int year;
            int modelId;
            if (carYears.TryGetValue(sale.CarId, out year) && carModelIds.TryGetValue(sale.CarId, out modelId))
            {
                string modelName = "";
                if (modelNames.TryGetValue(modelId, out string? savedModelName) && savedModelName != null)
                {
                    modelName = savedModelName;
                }
                car = (year + " " + modelName).Trim();
            }

            string customerName = "";
            string agentName = "";
            decimal balance = 0;
            string? savedCustomerName;
            if (users.TryGetValue(sale.CustomerId, out savedCustomerName) && savedCustomerName != null)
            {
                customerName = savedCustomerName;
            }
            string? savedAgentName;
            if (users.TryGetValue(sale.AgentId, out savedAgentName) && savedAgentName != null)
            {
                agentName = savedAgentName;
            }
            paidAmounts.TryGetValue(sale.Id, out decimal paid);
            balance = sale.Price - paid;
            if (balance < 0) balance = 0;
            rows.Add(new SaleRow(sale.Date, car, customerName, agentName, sale.Price, sale.PaymentType, balance, sale.Status, sale.Id, sale.CarId));
        }

        DateTime thisMonth = firstDayOfThisMonth;
        const string collectedSql = "SELECT COALESCE(SUM(Amount),0) FROM dbo.Payment WHERE Status='Paid' AND Payment_Date>=@StartDate AND Payment_Date<@NextMonth;";
        using (var collectedCommand = new SqlCommand(collectedSql, connection))
        {
            collectedCommand.Parameters.Add("@StartDate", SqlDbType.Date).Value = thisMonth;
            collectedCommand.Parameters.Add("@NextMonth", SqlDbType.Date).Value = thisMonth.AddMonths(1);
            collected = Convert.ToDecimal(collectedCommand.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        const string agentOptionsSql = "SELECT s.Agent_ID,u.First_Name,u.Last_Name FROM dbo.Sales_Agent s JOIN dbo.Users u ON u.User_ID=s.Agent_ID ORDER BY u.Last_Name,u.First_Name;";
        using (var optionsCommand = new SqlCommand(agentOptionsSql, connection))
        {
            using var optionsReader = optionsCommand.ExecuteReader();
            while (optionsReader.Read())
            {
                options.Add(new AgentOption(optionsReader.GetInt32(0), optionsReader.GetString(1) + " " + optionsReader.GetString(2)));
            }
        }

        const string monthSql = "SELECT YEAR(Sale_Date),MONTH(Sale_Date),SUM(Final_Price),AVG(Final_Price) FROM dbo.Sale WHERE Status='Completed' AND Sale_Date>=@StartDate AND (@DateFrom IS NULL OR Sale_Date>=@DateFrom) AND (@AgentId IS NULL OR Agent_ID=@AgentId) AND (@PaymentType IS NULL OR Payment_Type=@PaymentType) AND (@SaleStatus IS NULL OR Status=@SaleStatus) GROUP BY YEAR(Sale_Date),MONTH(Sale_Date);";
        using (var monthCommand = new SqlCommand(monthSql, connection))
        {
            monthCommand.Parameters.Add("@StartDate", SqlDbType.Date).Value = start;
            AddSalesReportFilters(monthCommand, dateFrom, agentId, selectedPaymentType, saleStatus);
            using var monthReader = monthCommand.ExecuteReader();
            while (monthReader.Read())
            {
                DateTime month = new DateTime(monthReader.GetInt32(0), monthReader.GetInt32(1), 1);
                if (revenue.ContainsKey(month))
                {
                    revenue[month] = monthReader.GetDecimal(2);
                    average[month] = monthReader.GetDecimal(3);
                }
            }
        }

        const string agentSalesSql = "SELECT u.First_Name,u.Last_Name,SUM(s.Final_Price) FROM dbo.Sale s JOIN dbo.Sales_Agent a ON a.Agent_ID=s.Agent_ID JOIN dbo.Users u ON u.User_ID=a.Agent_ID WHERE s.Status='Completed' AND (@DateFrom IS NULL OR s.Sale_Date>=@DateFrom) AND (@AgentId IS NULL OR s.Agent_ID=@AgentId) AND (@PaymentType IS NULL OR s.Payment_Type=@PaymentType) AND (@SaleStatus IS NULL OR s.Status=@SaleStatus) GROUP BY a.Agent_ID,u.First_Name,u.Last_Name ORDER BY SUM(s.Final_Price) DESC;";
        using (var agentCommand = new SqlCommand(agentSalesSql, connection))
        {
            AddSalesReportFilters(agentCommand, dateFrom, agentId, selectedPaymentType, saleStatus);
            using var agentReader = agentCommand.ExecuteReader();
            while (agentReader.Read())
            {
                agentNames.Add(agentReader.GetString(0) + " " + agentReader.GetString(1));
                agentValues.Add(agentReader.GetDecimal(2));
            }
        }

        const string typeSql = "SELECT Payment_Type,COUNT(*) FROM dbo.Sale WHERE Status='Completed' AND (@DateFrom IS NULL OR Sale_Date>=@DateFrom) AND (@AgentId IS NULL OR Agent_ID=@AgentId) AND (@PaymentType IS NULL OR Payment_Type=@PaymentType) AND (@SaleStatus IS NULL OR Status=@SaleStatus) GROUP BY Payment_Type;";
        using (var typeCommand = new SqlCommand(typeSql, connection))
        {
            AddSalesReportFilters(typeCommand, dateFrom, agentId, selectedPaymentType, saleStatus);
            using var typeReader = typeCommand.ExecuteReader();
            while (typeReader.Read())
            {
                types[typeReader.GetString(0)] = typeReader.GetInt32(1);
            }
        }

        int installments = 0;
        foreach (ReportSale sale in rawSales)
        {
            if (sale.Status == "Completed" && sale.PaymentType == "Installment")
            {
                installments++;
            }
        }

        string[] monthLabels = new string[months.Length];
        decimal[] revenueValues = new decimal[months.Length];
        decimal[] averageValues = new decimal[months.Length];
        for (int i = 0; i < months.Length; i++)
        {
            DateTime month = months[i];
            monthLabels[i] = month.ToString("MMM", CultureInfo.InvariantCulture);
            revenueValues[i] = revenue[month];
            averageValues[i] = average[month];
        }

        int cashSales = 0;
        int installmentSales = 0;
        types.TryGetValue("Cash", out cashSales);
        types.TryGetValue("Installment", out installmentSales);
        var chart = new
        {
            months = monthLabels,
            revenue = revenueValues,
            averagePrice = averageValues,
            agentNames = agentNames,
            agentRevenue = agentValues,
            cashSales = cashSales,
            installmentSales = installmentSales
        };

        decimal completedSalesTotal = 0;
        foreach (SaleRow sale in rows)
        {
            if (sale.Status == "Completed")
            {
                completedSalesTotal += sale.Price;
            }
        }

        string chartData = System.Text.Json.JsonSerializer.Serialize(chart);
        return new SalesReportData(rows, completedSalesTotal, installments, collected, chartData, options);
    }
    private static void AddSalesReportFilters(SqlCommand command, DateTime? dateFrom, int? agentId, string? paymentType, string? saleStatus)
    {
        command.Parameters.Add("@DateFrom", SqlDbType.Date).Value = (object?)dateFrom ?? DBNull.Value;
        command.Parameters.Add("@AgentId", SqlDbType.Int).Value = (object?)agentId ?? DBNull.Value;
        command.Parameters.Add("@PaymentType", SqlDbType.VarChar, 50).Value = (object?)paymentType ?? DBNull.Value;
        command.Parameters.Add("@SaleStatus", SqlDbType.VarChar, 50).Value = (object?)saleStatus ?? DBNull.Value;
    }
    public (int Id, string First, string Last, string Email, string? Phone, string Status)? GetProfile(int userId)
    {
        using var connection = CreateConnection();
        connection.Open();
        using (var ownerCommand = new SqlCommand("SELECT COUNT(*) FROM dbo.Owner WHERE Owner_ID=@UserId;", connection))
        {
            ownerCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            int ownerCount = Convert.ToInt32(ownerCommand.ExecuteScalar(), CultureInfo.InvariantCulture);
            if (ownerCount == 0)
            {
                return null;
            }
        }

        const string sql = "SELECT User_ID,First_Name,Last_Name,Email,Phone,Account_Status FROM dbo.Users WHERE User_ID=@UserId;";
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        string? phone = null;
        if (!reader.IsDBNull(4))
        {
            phone = reader.GetString(4);
        }

        return (reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), phone, reader.GetString(5));
    }
    public bool UpdateProfile(int userId, string first, string last, string email, string? phone)
    {
        try
        {
            using var connection = CreateConnection();
            connection.Open();
            using (var ownerCommand = new SqlCommand("SELECT COUNT(*) FROM dbo.Owner WHERE Owner_ID=@UserId;", connection))
            {
                ownerCommand.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                int ownerCount = Convert.ToInt32(ownerCommand.ExecuteScalar(), CultureInfo.InvariantCulture);
                if (ownerCount == 0)
                {
                    return false;
                }
            }

            const string sql = "UPDATE dbo.Users SET First_Name=@FirstName,Last_Name=@LastName,Email=@Email,Phone=@Phone WHERE User_ID=@UserId;";
            using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            command.Parameters.Add("@FirstName", SqlDbType.VarChar, 50).Value = first;
            command.Parameters.Add("@LastName", SqlDbType.VarChar, 50).Value = last;
            command.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email;
            object phoneValue = DBNull.Value;
            if (!string.IsNullOrWhiteSpace(phone))
            {
                phoneValue = phone;
            }
            command.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = phoneValue;
            return command.ExecuteNonQuery() == 1;
        }
        catch (SqlException exception)
        {
            if (exception.Number == 2601 || exception.Number == 2627)
            {
                return false;
            }

            throw;
        }
    }
    private static int GetInt(SqlConnection connection, string sql)
    {
        using var command = new SqlCommand(sql, connection);
        object result = command.ExecuteScalar();
        return Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }
    private static decimal GetDecimal(SqlConnection connection, string sql)
    {
        using var command = new SqlCommand(sql, connection);
        object result = command.ExecuteScalar();
        return Convert.ToDecimal(result, CultureInfo.InvariantCulture);
    }
    private static Dictionary<int, string> GetUserNames(SqlConnection connection)
    {
        const string sql = "SELECT User_ID,First_Name,Last_Name FROM dbo.Users;";
        Dictionary<int, string> names = new Dictionary<int, string>();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            names[reader.GetInt32(0)] = reader.GetString(1) + " " + reader.GetString(2);
        }
        return names;
    }
    private static Dictionary<int, string> GetModelNames(SqlConnection connection)
    {
        const string sql = "SELECT m.Model_ID,m.Model_Name,b.Brand_Name FROM dbo.Car_Model m JOIN dbo.Brand b ON b.Brand_ID=m.Brand_ID;";
        Dictionary<int, string> names = new Dictionary<int, string>();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            names[reader.GetInt32(0)] = reader.GetString(2) + " " + reader.GetString(1);
        }
        return names;
    }
    public static IReadOnlyList<string> GetRecordTypes()
    {
        return new List<string>
        {
            "Administrators", "Sales agents", "Customers", "Brands", "Models",
            "Cars", "Inquiries", "Test drives", "Sales", "Payments"
        };
    }

    public static IReadOnlyList<RecordField> GetRecordFields(string entity)
    {
        switch (entity)
        {
            case "Administrators":
                return new List<RecordField>
                {
                    new RecordField("Username", "Username"),
                    new RecordField("Email", "Email"),
                    new RecordField("First_Name", "First name"),
                    new RecordField("Last_Name", "Last name"),
                    new RecordField("Account_Status", "Account status", "status")
                };
            case "Sales agents":
                return new List<RecordField>
                {
                    new RecordField("Username", "Username"),
                    new RecordField("Email", "Email"),
                    new RecordField("First_Name", "First name"),
                    new RecordField("Last_Name", "Last name"),
                    new RecordField("Account_Status", "Account status", "status"),
                    new RecordField("Hire_Date", "Hire date", "date"),
                    new RecordField("Commision_Rate", "Commission rate", "number")
                };
            case "Customers":
                return new List<RecordField>
                {
                    new RecordField("Username", "Username"),
                    new RecordField("Email", "Email"),
                    new RecordField("First_Name", "First name"),
                    new RecordField("Last_Name", "Last name"),
                    new RecordField("Account_Status", "Account status", "status"),
                    new RecordField("Agent_ID", "Sales agent", "select", true, "Agents")
                };
            case "Brands":
                return new List<RecordField>
                {
                    new RecordField("Brand_Name", "Brand name")
                };
            case "Models":
                return new List<RecordField>
                {
                    new RecordField("Model_Name", "Model name"),
                    new RecordField("Body_Type", "Body type"),
                    new RecordField("Fuel_Type", "Fuel type"),
                    new RecordField("Brand_ID", "Brand", "select", false, "Brands")
                };
            case "Cars":
                return new List<RecordField>
                {
                    new RecordField("Chassis_Number", "Chassis number"),
                    new RecordField("Plate_Number", "Plate number", "text", true),
                    new RecordField("Manufacturing_Year", "Manufacturing year", "integer"),
                    new RecordField("Transmission", "Transmission"),
                    new RecordField("Status", "Status", "select", false, "CarStatus"),
                    new RecordField("Color", "Color"),
                    new RecordField("Asking_Price", "Asking price", "number"),
                    new RecordField("Mileage", "Mileage", "integer"),
                    new RecordField("Model_ID", "Model", "select", false, "Models")
                };
            case "Inquiries":
                return new List<RecordField>
                {
                    new RecordField("Message", "Message", "textarea"),
                    new RecordField("Reply", "Reply", "textarea", true),
                    new RecordField("Date_Sent", "Date sent", "date"),
                    new RecordField("Status", "Status", "select", false, "InquiryStatus"),
                    new RecordField("Guest_ID", "Guest", "select", true, "Guests"),
                    new RecordField("Agent_ID", "Sales agent", "select", true, "Agents"),
                    new RecordField("Admin_Id", "Administrator", "select", true, "Admins"),
                    new RecordField("Customer_ID", "Customer", "select", true, "Customers"),
                    new RecordField("Car_ID", "Car", "select", true, "Cars")
                };
            case "Test drives":
                return new List<RecordField>
                {
                    new RecordField("Test_Date", "Test date", "date"),
                    new RecordField("Test_Time", "Test time", "time"),
                    new RecordField("Status", "Status", "select", false, "TestDriveStatus"),
                    new RecordField("Agent_ID", "Sales agent", "select", true, "Agents"),
                    new RecordField("Customer_ID", "Customer", "select", false, "Customers"),
                    new RecordField("Car_ID", "Car", "select", false, "Cars")
                };
            case "Sales":
                return new List<RecordField>
                {
                    new RecordField("Sale_Date", "Sale date", "date"),
                    new RecordField("Final_Price", "Final price", "number"),
                    new RecordField("Payment_Type", "Payment type", "select", false, "PaymentType"),
                    new RecordField("Reservation_Expiry", "Reservation expiry", "date", true),
                    new RecordField("Status", "Status", "select", false, "SaleStatus"),
                    new RecordField("Agent_ID", "Sales agent", "select", false, "Agents"),
                    new RecordField("Customer_ID", "Customer", "select", false, "Customers"),
                    new RecordField("Car_ID", "Car", "select", false, "Cars")
                };
            case "Payments":
                return new List<RecordField>
                {
                    new RecordField("Payment_Purpose", "Payment purpose"),
                    new RecordField("Amount", "Amount", "number"),
                    new RecordField("Payment_Date", "Payment date", "date", true),
                    new RecordField("Due_Date", "Due date", "date", true),
                    new RecordField("Status", "Status", "select", false, "PaymentStatus"),
                    new RecordField("Sale_ID", "Sale", "select", false, "Sales")
                };
            default:
                return new List<RecordField>();
        }
    }
    public IReadOnlyList<RecordListItem> GetRecordRows(string entity)
    {
        if (entity == "Inquiries")
        {
            return GetInquiryRows();
        }

        string sql;
        switch (entity)
        {
            case "Administrators":
                sql = "SELECT u.User_ID,u.Username,u.Email,u.First_Name,u.Last_Name,u.Account_Status FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id ORDER BY u.Last_Name,u.First_Name;";
                break;
            case "Sales agents":
                sql = "SELECT u.User_ID,u.Username,u.Email,u.First_Name,u.Last_Name,u.Account_Status,s.Hire_Date,s.Commision_Rate FROM dbo.Sales_Agent s JOIN dbo.Users u ON u.User_ID=s.Agent_ID ORDER BY u.Last_Name,u.First_Name;";
                break;
            case "Customers":
                sql = "SELECT u.User_ID,u.Username,u.Email,u.First_Name,u.Last_Name,u.Account_Status,ca.Agent_ID FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID=c.Customer_ID LEFT JOIN dbo.Customer_Assignment ca ON ca.Customer_ID=c.Customer_ID ORDER BY u.Last_Name,u.First_Name;";
                break;
            case "Brands":
                sql = "SELECT Brand_ID,Brand_Name FROM dbo.Brand ORDER BY Brand_Name;";
                break;
            case "Models":
                sql = "SELECT Model_ID,Model_Name,Body_Type,Fuel_Type,Brand_ID FROM dbo.Car_Model ORDER BY Model_Name;";
                break;
            case "Cars":
                sql = "SELECT Car_ID,Chassis_Number,Plate_Number,Manufacturing_Year,Transmission,Status,Color,Asking_Price,Mileage,Model_ID FROM dbo.Car ORDER BY Car_ID;";
                break;
            case "Inquiries":
                sql = "SELECT Inquiry_ID,Message,Date_Sent,Status,Guest_ID,Customer_ID,Car_ID FROM dbo.Inquiry ORDER BY Date_Sent DESC;";
                break;
            case "Test drives":
                sql = "SELECT Test_Drive_ID,Test_Date,Test_Time,Status,Agent_ID,Customer_ID,Car_ID FROM dbo.Test_Drive ORDER BY Test_Date DESC,Test_Time DESC;";
                break;
            case "Sales":
                sql = "SELECT Sale_ID,Sale_Date,Final_Price,Payment_Type,Reservation_Expiry,Status,Agent_ID,Customer_ID,Car_ID FROM dbo.Sale ORDER BY Sale_Date DESC;";
                break;
            case "Payments":
                sql = "SELECT Payment_ID,Payment_Purpose,Amount,Payment_Date,Due_Date,Status,Sale_ID FROM dbo.Payment ORDER BY Payment_ID DESC;";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(entity));
        }

        List<RecordListItem> results = new List<RecordListItem>();
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        int keyCount = 1;
        while (reader.Read())
        {
            string key = Value(reader, 0);
            List<string> values = new List<string>();
            for (int i = keyCount; i < reader.FieldCount; i++)
            {
                values.Add(Value(reader, i));
            }

            results.Add(new RecordListItem(key, "", values));
        }

        return results;
    }
    private sealed class InquiryRow
    {
        public int Id;
        public string Message = "";
        public string Date = "";
        public string Status = "";
        public string Guest = "";
        public string Customer = "";
        public string Car = "";
    }

    private sealed class InquiryAssignment
    {
        public string Agent = "";
        public string Admin = "";
    }

    private IReadOnlyList<RecordListItem> GetInquiryRows()
    {
        List<InquiryRow> rows = new List<InquiryRow>();
        Dictionary<int, InquiryAssignment> assignments = new Dictionary<int, InquiryAssignment>();
        Dictionary<int, string> replies = new Dictionary<int, string>();
        using var connection = CreateConnection();
        connection.Open();

        using (var command = new SqlCommand("SELECT Inquiry_ID,Message,Date_Sent,Status,Guest_ID,Customer_ID,Car_ID FROM dbo.Inquiry ORDER BY Date_Sent DESC;", connection))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                InquiryRow row = new InquiryRow();
                row.Id = reader.GetInt32(0);
                row.Message = Value(reader, 1);
                row.Date = Value(reader, 2);
                row.Status = Value(reader, 3);
                row.Guest = Value(reader, 4);
                row.Customer = Value(reader, 5);
                row.Car = Value(reader, 6);
                rows.Add(row);
            }
        }

        const string assignmentSql = "SELECT Inquiry_ID,Agent_ID,Admin_Id FROM dbo.Inquiry_Assignment;";
        using (var command = new SqlCommand(assignmentSql, connection))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                InquiryAssignment assignment = new InquiryAssignment();
                assignment.Agent = Value(reader, 1);
                assignment.Admin = Value(reader, 2);
                assignments[reader.GetInt32(0)] = assignment;
            }
        }

        const string replySql = "SELECT Inquiry_ID,Reply FROM dbo.Inquiry_Reply;";
        using (var command = new SqlCommand(replySql, connection))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                replies[reader.GetInt32(0)] = Value(reader, 1);
            }
        }

        List<RecordListItem> result = new List<RecordListItem>();
        foreach (InquiryRow row in rows)
        {
            InquiryAssignment assignment = new InquiryAssignment();
            InquiryAssignment? savedAssignment;
            if (assignments.TryGetValue(row.Id, out savedAssignment) && savedAssignment != null)
            {
                assignment = savedAssignment;
            }

            string reply = "";
            string? savedReply;
            if (replies.TryGetValue(row.Id, out savedReply) && savedReply != null)
            {
                reply = savedReply;
            }

            List<string> values = new List<string>
            {
                row.Message,
                reply,
                row.Date,
                row.Status,
                row.Guest,
                assignment.Agent,
                assignment.Admin,
                row.Customer,
                row.Car
            };
            result.Add(new RecordListItem(row.Id.ToString(CultureInfo.InvariantCulture), "", values));
        }

        return result;
    }
    public IReadOnlyList<RecordOption> GetRecordOptions(string source)
    {
        return GetRecordOptions(source, false);
    }

    public IReadOnlyList<RecordOption> GetRecordOptions(string source, bool includeSuspendedAgents)
    {
        string sql;
        switch (source)
        {
            case "Admins":
                sql = "SELECT a.Admin_Id,CONCAT(u.First_Name,' ',u.Last_Name) FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id ORDER BY u.Last_Name,u.First_Name;";
                break;
            case "Agents":
                if (includeSuspendedAgents)
                {
                    sql = "SELECT a.Agent_ID,CONCAT(u.First_Name,' ',u.Last_Name,CASE WHEN u.Account_Status='Suspended' THEN ' (Suspended)' ELSE '' END) FROM dbo.Sales_Agent a JOIN dbo.Users u ON u.User_ID=a.Agent_ID ORDER BY u.Last_Name,u.First_Name;";
                }
                else
                {
                    sql = "SELECT a.Agent_ID,CONCAT(u.First_Name,' ',u.Last_Name) FROM dbo.Sales_Agent a JOIN dbo.Users u ON u.User_ID=a.Agent_ID WHERE u.Account_Status='Active' ORDER BY u.Last_Name,u.First_Name;";
                }
                break;
            case "Brands":
                sql = "SELECT Brand_ID,Brand_Name FROM dbo.Brand ORDER BY Brand_Name;";
                break;
            case "Models":
                sql = "SELECT Model_ID,Model_Name FROM dbo.Car_Model ORDER BY Model_Name;";
                break;
            case "Customers":
                sql = "SELECT c.Customer_ID,CONCAT(u.First_Name,' ',u.Last_Name) FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID=c.Customer_ID ORDER BY u.Last_Name,u.First_Name;";
                break;
            case "Cars":
                sql = "SELECT c.Car_ID,CONCAT(b.Brand_Name,' ',m.Model_Name,' ',c.Manufacturing_Year,' ') FROM dbo.Car c LEFT JOIN dbo.Car_Model m ON m.Model_ID=c.Model_ID LEFT JOIN dbo.Brand b ON b.Brand_ID=m.Brand_ID ORDER BY b.Brand_Name,m.Model_Name,c.Manufacturing_Year,c.Chassis_Number;";
                break;
            case "Guests":
                sql = "SELECT Guest_ID,Guest_Name FROM dbo.Guest ORDER BY Guest_Name;";
                break;
            case "Sales":
                sql = "SELECT Sale_ID,CONCAT('Sale ',Sale_ID) FROM dbo.Sale ORDER BY Sale_ID DESC;";
                break;
            case "CarStatus":
                sql = "SELECT DISTINCT Status,Status FROM dbo.Car ORDER BY 1;";
                break;
            case "InquiryStatus":
                sql = "SELECT DISTINCT Status,Status FROM dbo.Inquiry ORDER BY 1;";
                break;
            case "TestDriveStatus":
                sql = "SELECT DISTINCT Status,Status FROM dbo.Test_Drive ORDER BY 1;";
                break;
            case "SaleStatus":
                sql = "SELECT DISTINCT Status,Status FROM dbo.Sale ORDER BY 1;";
                break;
            case "PaymentStatus":
                sql = "SELECT DISTINCT Status,Status FROM dbo.Payment ORDER BY 1;";
                break;
            case "PaymentType":
                sql = "SELECT DISTINCT Payment_Type,Payment_Type FROM dbo.Sale ORDER BY 1;";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(source));
        }

        List<RecordOption> results = new List<RecordOption>();
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new RecordOption(Value(reader, 0), Value(reader, 1)));
        }

        return results;
    }
    public IReadOnlyList<string> GetRecord(string entity, int id)
    {
        if (entity == "Inquiries")
        {
            return GetInquiry(id);
        }

        string sql;
        switch (entity)
        {
            case "Administrators":
                sql = "SELECT u.Username,u.Email,u.First_Name,u.Last_Name FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id WHERE a.Admin_Id=@Id;";
                break;
            case "Sales agents":
                sql = "SELECT u.Username,u.Email,u.First_Name,u.Last_Name,s.Hire_Date,s.Commision_Rate FROM dbo.Sales_Agent s JOIN dbo.Users u ON u.User_ID=s.Agent_ID WHERE s.Agent_ID=@Id;";
                break;
            case "Customers":
                sql = "SELECT u.Username,u.Email,u.First_Name,u.Last_Name,ca.Agent_ID FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID=c.Customer_ID LEFT JOIN dbo.Customer_Assignment ca ON ca.Customer_ID=c.Customer_ID WHERE c.Customer_ID=@Id;";
                break;
            case "Brands":
                sql = "SELECT Brand_Name FROM dbo.Brand WHERE Brand_ID=@Id;";
                break;
            case "Models":
                sql = "SELECT Model_Name,Body_Type,Fuel_Type,Brand_ID FROM dbo.Car_Model WHERE Model_ID=@Id;";
                break;
            case "Cars":
                sql = "SELECT Chassis_Number,Plate_Number,Manufacturing_Year,Transmission,Status,Color,Asking_Price,Mileage,Model_ID FROM dbo.Car WHERE Car_ID=@Id;";
                break;
            case "Inquiries":
                sql = "SELECT Message,Date_Sent,Status,Guest_ID,Customer_ID,Car_ID FROM dbo.Inquiry WHERE Inquiry_ID=@Id;";
                break;
            case "Test drives":
                sql = "SELECT Test_Date,Test_Time,Status,Agent_ID,Customer_ID,Car_ID FROM dbo.Test_Drive WHERE Test_Drive_ID=@Id;";
                break;
            case "Sales":
                sql = "SELECT Sale_Date,Final_Price,Payment_Type,Reservation_Expiry,Status,Agent_ID,Customer_ID,Car_ID FROM dbo.Sale WHERE Sale_ID=@Id;";
                break;
            case "Payments":
                sql = "SELECT Payment_Purpose,Amount,Payment_Date,Due_Date,Status,Sale_ID FROM dbo.Payment WHERE Payment_ID=@Id;";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(entity));
        }

        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        using var reader = command.ExecuteReader();
        List<string> values = new List<string>();
        if (reader.Read())
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                values.Add(Value(reader, i));
            }
        }

        return values;
    }
    private IReadOnlyList<string> GetInquiry(int id)
    {
        using var connection = CreateConnection();
        connection.Open();
        List<string> values = new List<string>();

        using (var command = new SqlCommand("SELECT Message,Date_Sent,Status,Guest_ID,Customer_ID,Car_ID FROM dbo.Inquiry WHERE Inquiry_ID=@Id;", connection))
        {
            command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            using var reader = command.ExecuteReader();
            if (!reader.Read())
            {
                return values;
            }

            values.Add(Value(reader, 0));
            values.Add("");
            values.Add(Value(reader, 1));
            values.Add(Value(reader, 2));
            values.Add(Value(reader, 3));
            values.Add("");
            values.Add("");
            values.Add(Value(reader, 4));
            values.Add(Value(reader, 5));
        }

        using (var assignmentCommand = new SqlCommand("SELECT Agent_ID,Admin_Id FROM dbo.Inquiry_Assignment WHERE Inquiry_ID=@Id;", connection))
        {
            assignmentCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            using var reader = assignmentCommand.ExecuteReader();
            if (reader.Read())
            {
                values[5] = Value(reader, 0);
                values[6] = Value(reader, 1);
            }
        }

        using (var replyCommand = new SqlCommand("SELECT Reply FROM dbo.Inquiry_Reply WHERE Inquiry_ID=@Id;", connection))
        {
            replyCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            object reply = replyCommand.ExecuteScalar();
            if (reply != null && reply != DBNull.Value)
            {
                string? replyText = Convert.ToString(reply, CultureInfo.InvariantCulture);
                if (replyText == null)
                {
                    values[1] = "";
                }
                else
                {
                    values[1] = replyText;
                }
            }
        }

        return values;
    }
    public void SaveRecord(string entity, int id, IReadOnlyList<string> values, string password, int ownerId, bool isEdit)
    {
        using var connection = CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        SqlTransaction sqlTransaction = (SqlTransaction)transaction;

        if (entity == "Customers" || entity == "Administrators" || entity == "Sales agents")
        {
            if (entity == "Administrators" || entity == "Sales agents")
            {
                SaveAccountRole(entity, id, values, password, ownerId, isEdit, connection, sqlTransaction);
                transaction.Commit();
                return;
            }

            if (isEdit)
            {
                CheckUsernamePassword(connection, sqlTransaction, id, values[0], password);
                const string updateSql = "UPDATE dbo.Users SET Username=@Username,Email=@Email,First_Name=@First_Name,Last_Name=@Last_Name WHERE User_ID=@Id;";
                using (var updateUser = new SqlCommand(updateSql, connection, sqlTransaction))
                {
                    AddCustomerParameters(updateUser, values, id, false);
                    updateUser.ExecuteNonQuery();
                }

                if (!string.IsNullOrWhiteSpace(password))
                {
                    const string passwordSql = "UPDATE dbo.Users SET Password=@Password WHERE User_ID=@Id;";
                    using var passwordCommand = new SqlCommand(passwordSql, connection, sqlTransaction);
                    passwordCommand.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = HashPassword(values[0], password);
                    passwordCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    passwordCommand.ExecuteNonQuery();
                }

                SaveCustomerAssignment(connection, sqlTransaction, id, Int(values[4]));
            }
            else
            {
                int userId = NextId("Users", connection, sqlTransaction);
                if (string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException("Enter a password for the new customer account.");
                }

                const string insertUserSql = "INSERT dbo.Users(User_ID,Username,Email,Password,First_Name,Last_Name,Phone,Account_Status) VALUES(@Id,@Username,@Email,@Password,@First_Name,@Last_Name,@Phone,'Active');";
                using (var insertUser = new SqlCommand(insertUserSql, connection, sqlTransaction))
                {
                    AddCustomerParameters(insertUser, values, userId, true);
                    insertUser.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = HashPassword(values[0], password);
                    insertUser.ExecuteNonQuery();
                }

                const string insertCustomerSql = "INSERT dbo.Customer(Customer_ID,Created_By_User_ID) VALUES(@Id,@CreatorId);";
                using (var insertCustomer = new SqlCommand(insertCustomerSql, connection, sqlTransaction))
                {
                    insertCustomer.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                    insertCustomer.Parameters.Add("@CreatorId", SqlDbType.Int).Value = ownerId;
                    insertCustomer.ExecuteNonQuery();
                }

                SaveCustomerAssignment(connection, sqlTransaction, userId, Int(values[4]));
            }
        }
        else
        {
            int key = id;
            if (!isEdit)
            {
                key = NextId(entity, connection, sqlTransaction);
            }

            string sql = GetWriteSql(entity, isEdit);
            using var command = new SqlCommand(sql, connection, sqlTransaction);
            command.Parameters.Add("@Id", SqlDbType.Int).Value = key;
            if (!isEdit && (entity == "Brands" || entity == "Models" || entity == "Cars"))
            {
                command.Parameters.Add("@CreatorId", SqlDbType.Int).Value = ownerId;
            }

            if (entity == "Inquiries")
            {
                AddInquiryParameters(command, values);
            }
            else
            {
                AddRecordParameters(command, entity, values);
            }

            command.ExecuteNonQuery();
            if (entity == "Inquiries")
            {
                SaveInquiryDetails(connection, sqlTransaction, key, values);
            }
        }

        transaction.Commit();
    }
    private void SaveAccountRole(string entity, int id, IReadOnlyList<string> values, string password, int ownerId, bool isEdit, SqlConnection connection, SqlTransaction transaction)
    {
        string username = values[0];
        if (!isEdit && string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Enter a password for this account.");
        }
        if (isEdit)
        {
            CheckUsernamePassword(connection, transaction, id, username, password);
        }
        if (!isEdit)
        {
            id = NextId("Users", connection, transaction);
        }

        string userSql;
        if (isEdit)
        {
            userSql = "UPDATE dbo.Users SET Username=@Username,Email=@Email,First_Name=@FirstName,Last_Name=@LastName WHERE User_ID=@Id;";
        }
        else
        {
            userSql = "INSERT dbo.Users(User_ID,Username,Email,Password,First_Name,Last_Name,Phone,Account_Status) VALUES(@Id,@Username,@Email,@Password,@FirstName,@LastName,@Phone,'Active');";
        }

        using (var userCommand = new SqlCommand(userSql, connection, transaction))
        {
            AddAccountUserParameters(userCommand, values, id, !isEdit);
            if (!isEdit)
            {
                userCommand.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = HashPassword(username, password);
            }
            userCommand.ExecuteNonQuery();
        }

        if (isEdit && !string.IsNullOrWhiteSpace(password))
        {
            using var passwordCommand = new SqlCommand("UPDATE dbo.Users SET Password=@Password WHERE User_ID=@Id;", connection, transaction);
            passwordCommand.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = HashPassword(username, password);
            passwordCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            passwordCommand.ExecuteNonQuery();
        }

        if (entity == "Administrators" && !isEdit)
        {
            using var roleCommand = new SqlCommand("INSERT dbo.Admin(Admin_Id,Owner_ID) VALUES(@Id,@OwnerId);", connection, transaction);
            roleCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            roleCommand.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
            roleCommand.ExecuteNonQuery();
        }

        if (entity == "Sales agents")
        {
            if (isEdit)
            {
                using var roleCommand = new SqlCommand("UPDATE dbo.Sales_Agent SET Hire_Date=@HireDate,Commision_Rate=@Rate WHERE Agent_ID=@Id;", connection, transaction);
                roleCommand.Parameters.Add("@HireDate", SqlDbType.Date).Value = DateTime.Parse(values[4], CultureInfo.InvariantCulture).Date;
                roleCommand.Parameters.Add("@Rate", SqlDbType.Decimal).Value = decimal.Parse(values[5], CultureInfo.InvariantCulture);
                roleCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                roleCommand.ExecuteNonQuery();
            }
            else
            {
                using var roleCommand = new SqlCommand("INSERT dbo.Sales_Agent(Hire_Date,Commision_Rate,Agent_ID,Created_By_User_ID) VALUES(@HireDate,@Rate,@Id,@CreatorId);", connection, transaction);
                roleCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                roleCommand.Parameters.Add("@CreatorId", SqlDbType.Int).Value = ownerId;
                roleCommand.Parameters.Add("@HireDate", SqlDbType.Date).Value = DateTime.Parse(values[4], CultureInfo.InvariantCulture).Date;
                roleCommand.Parameters.Add("@Rate", SqlDbType.Decimal).Value = decimal.Parse(values[5], CultureInfo.InvariantCulture);
                roleCommand.ExecuteNonQuery();
            }
        }
    }
    private static void CheckUsernamePassword(SqlConnection connection, SqlTransaction transaction, int id, string username, string password)
    {
        if (!string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        using var command = new SqlCommand("SELECT Username FROM dbo.Users WHERE User_ID=@Id;", connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        string? savedUsername = Convert.ToString(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        string oldUsername = "";
        if (savedUsername != null)
        {
            oldUsername = savedUsername;
        }
        if (!string.Equals(oldUsername, username, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Enter a new password when changing the username.");
        }
    }
    private static void AddAccountUserParameters(SqlCommand command, IReadOnlyList<string> values, int id, bool includePhone)
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = values[0];
        command.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = values[1];
        command.Parameters.Add("@FirstName", SqlDbType.VarChar, 50).Value = values[2];
        command.Parameters.Add("@LastName", SqlDbType.VarChar, 50).Value = values[3];
        if (includePhone)
        {
            command.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = DBNull.Value;
        }
    }

    private static string GetWriteSql(string entity, bool edit)
    {
        switch (entity)
        {
            case "Brands":
                if (edit)
                {
                    return "UPDATE dbo.Brand SET Brand_Name=@p0 WHERE Brand_ID=@Id;";
                }
                return "INSERT dbo.Brand(Brand_ID,Brand_Name,Added_By_User_ID) VALUES(@Id,@p0,@CreatorId);";
            case "Models":
                if (edit)
                {
                    return "UPDATE dbo.Car_Model SET Model_Name=@p0,Body_Type=@p1,Fuel_Type=@p2,Brand_ID=@p3 WHERE Model_ID=@Id;";
                }
                return "INSERT dbo.Car_Model(Model_ID,Model_Name,Body_Type,Fuel_Type,Brand_ID,Added_By_User_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@CreatorId);";
            case "Cars":
                if (edit)
                {
                    return "UPDATE dbo.Car SET Chassis_Number=@p0,Plate_Number=@p1,Manufacturing_Year=@p2,Transmission=@p3,Status=@p4,Color=@p5,Asking_Price=@p6,Mileage=@p7,Model_ID=@p8 WHERE Car_ID=@Id;";
                }
                return "INSERT dbo.Car(Car_ID,Chassis_Number,Plate_Number,Manufacturing_Year,Transmission,Status,Color,Asking_Price,Mileage,Added_By_User_ID,Model_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@CreatorId,@p8);";
            case "Inquiries":
                if (edit)
                {
                    return "UPDATE dbo.Inquiry SET Message=@p0,Date_Sent=@p1,Status=@p2,Guest_ID=@p3,Customer_ID=@p4,Car_ID=@p5 WHERE Inquiry_ID=@Id;";
                }
                return "INSERT dbo.Inquiry(Inquiry_ID,Message,Date_Sent,Status,Guest_ID,Customer_ID,Car_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@p4,@p5);";
            case "Test drives":
                if (edit)
                {
                    return "UPDATE dbo.Test_Drive SET Test_Date=@p0,Test_Time=@p1,Status=@p2,Agent_ID=@p3,Customer_ID=@p4,Car_ID=@p5 WHERE Test_Drive_ID=@Id;";
                }
                return "INSERT dbo.Test_Drive(Test_Drive_ID,Test_Date,Test_Time,Status,Agent_ID,Customer_ID,Car_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@p4,@p5);";
            case "Sales":
                if (edit)
                {
                    return "UPDATE dbo.Sale SET Sale_Date=@p0,Final_Price=@p1,Payment_Type=@p2,Reservation_Expiry=@p3,Status=@p4,Agent_ID=@p5,Customer_ID=@p6,Car_ID=@p7 WHERE Sale_ID=@Id;";
                }
                return "INSERT dbo.Sale(Sale_ID,Sale_Date,Final_Price,Payment_Type,Reservation_Expiry,Status,Agent_ID,Customer_ID,Car_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7);";
            case "Payments":
                if (edit)
                {
                    return "UPDATE dbo.Payment SET Payment_Purpose=@p0,Amount=@p1,Payment_Date=@p2,Due_Date=@p3,Status=@p4,Sale_ID=@p5 WHERE Payment_ID=@Id;";
                }
                return "INSERT dbo.Payment(Payment_ID,Payment_Purpose,Amount,Payment_Date,Due_Date,Status,Sale_ID) VALUES(@Id,@p0,@p1,@p2,@p3,@p4,@p5);";
            default:
                throw new ArgumentOutOfRangeException(nameof(entity));
        }
    }
    private static void AddRecordParameters(SqlCommand command, string entity, IReadOnlyList<string> values)
    {
        IReadOnlyList<RecordField> fields = GetRecordFields(entity);
        for (int i = 0; i < fields.Count; i++)
        {
            object value;
            if (string.IsNullOrWhiteSpace(values[i]) && fields[i].Nullable)
            {
                value = DBNull.Value;
            }
            else
            {
                value = values[i];
            }

            if (value != DBNull.Value)
            {
                if (fields[i].Type == "number")
                {
                    decimal number;
                    if (decimal.TryParse(values[i], CultureInfo.InvariantCulture, out number))
                    {
                        value = number;
                    }
                }
                else if (fields[i].Type == "integer")
                {
                    int integer;
                    if (int.TryParse(values[i], CultureInfo.InvariantCulture, out integer))
                    {
                        value = integer;
                    }
                }
                else if (fields[i].Type == "select")
                {
                    int id;
                    if (int.TryParse(values[i], out id))
                    {
                        value = id;
                    }
                    else if (fields[i].Options == "CarStatus" || fields[i].Options == "InquiryStatus" || fields[i].Options == "TestDriveStatus" || fields[i].Options == "SaleStatus" || fields[i].Options == "PaymentStatus" || fields[i].Options == "PaymentType")
                    {
                        value = values[i];
                    }
                }
            }

            if (value != DBNull.Value && fields[i].Type == "date")
            {
                value = DateTime.Parse(values[i], CultureInfo.InvariantCulture).Date;
            }
            else if (value != DBNull.Value && fields[i].Type == "time")
            {
                value = TimeSpan.Parse(values[i], CultureInfo.InvariantCulture);
            }

            SqlDbType parameterType = SqlDbType.VarChar;
            if (value is int)
            {
                parameterType = SqlDbType.Int;
            }
            else if (value is decimal)
            {
                parameterType = SqlDbType.Decimal;
            }
            else if (value is DateTime)
            {
                parameterType = SqlDbType.Date;
            }
            else if (value is TimeSpan)
            {
                parameterType = SqlDbType.Time;
            }

            if (fields[i].Type == "text")
            {
                parameterType = SqlDbType.Text;
            }

            SqlParameter parameter = new SqlParameter("@p" + i, parameterType);
            if (value is string && parameterType != SqlDbType.Text)
            {
                parameter.Size = 255;
            }

            parameter.Value = value;
            command.Parameters.Add(parameter);
        }
    }
    private static void AddInquiryParameters(SqlCommand command, IReadOnlyList<string> values)
    {
        command.Parameters.Add("@p0", SqlDbType.Text).Value = values[0];
        command.Parameters.Add("@p1", SqlDbType.Date).Value = DateTime.Parse(values[2], CultureInfo.InvariantCulture).Date;
        command.Parameters.Add("@p2", SqlDbType.VarChar, 50).Value = values[3];

        object guestId = DBNull.Value;
        if (!string.IsNullOrWhiteSpace(values[4]))
        {
            guestId = Int(values[4]);
        }
        command.Parameters.Add("@p3", SqlDbType.Int).Value = guestId;

        object customerId = DBNull.Value;
        if (!string.IsNullOrWhiteSpace(values[7]))
        {
            customerId = Int(values[7]);
        }
        command.Parameters.Add("@p4", SqlDbType.Int).Value = customerId;

        object carId = DBNull.Value;
        if (!string.IsNullOrWhiteSpace(values[8]))
        {
            carId = Int(values[8]);
        }
        command.Parameters.Add("@p5", SqlDbType.Int).Value = carId;
    }
    private static void SaveInquiryDetails(SqlConnection connection, SqlTransaction transaction, int inquiryId, IReadOnlyList<string> values)
    {
        var agentId = Int(values[5]);
        var adminId = Int(values[6]);
        if ((agentId == 0 && adminId != 0) || (agentId != 0 && adminId == 0))
        {
            throw new InvalidOperationException("Choose both a sales agent and an administrator for an assigned inquiry.");
        }
        var hasAssignment = agentId > 0;
        var reply = values[1].Trim();

        if (hasAssignment)
        {
            const string updateAssignmentSql = "UPDATE dbo.Inquiry_Assignment SET Agent_ID=@AgentId,Admin_Id=@AdminId WHERE Inquiry_ID=@InquiryId;";
            using var updateAssignment = new SqlCommand(updateAssignmentSql, connection, transaction);
            updateAssignment.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId;
            updateAssignment.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
            updateAssignment.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
            if (updateAssignment.ExecuteNonQuery() == 0)
            {
                using var insertAssignment = new SqlCommand("INSERT dbo.Inquiry_Assignment(Inquiry_ID,Agent_ID,Admin_Id) VALUES(@InquiryId,@AgentId,@AdminId);", connection, transaction);
                insertAssignment.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
                insertAssignment.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId;
                insertAssignment.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
                insertAssignment.ExecuteNonQuery();
            }
        }
        else
        {
            if (!string.IsNullOrEmpty(reply))
            {
                throw new InvalidOperationException("Assign the inquiry to an agent and administrator before adding a reply.");
            }
            using var deleteReply = new SqlCommand("DELETE dbo.Inquiry_Reply WHERE Inquiry_ID=@InquiryId;", connection, transaction);
            deleteReply.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
            deleteReply.ExecuteNonQuery();
            using var deleteAssignment = new SqlCommand("DELETE dbo.Inquiry_Assignment WHERE Inquiry_ID=@InquiryId;", connection, transaction);
            deleteAssignment.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
            deleteAssignment.ExecuteNonQuery();
            return;
        }

        if (string.IsNullOrEmpty(reply))
        {
            using var deleteReply = new SqlCommand("DELETE dbo.Inquiry_Reply WHERE Inquiry_ID=@InquiryId;", connection, transaction);
            deleteReply.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
            deleteReply.ExecuteNonQuery();
            return;
        }
        using (var updateReply = new SqlCommand("UPDATE dbo.Inquiry_Reply SET Reply=@Reply WHERE Inquiry_ID=@InquiryId;", connection, transaction))
        {
            updateReply.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
            updateReply.Parameters.Add("@Reply", SqlDbType.Text).Value = reply;
            if (updateReply.ExecuteNonQuery() > 0)
            {
                return;
            }
        }
        using var insertReply = new SqlCommand("INSERT dbo.Inquiry_Reply(Inquiry_ID,Reply) VALUES(@InquiryId,@Reply);", connection, transaction);
        insertReply.Parameters.Add("@InquiryId", SqlDbType.Int).Value = inquiryId;
        insertReply.Parameters.Add("@Reply", SqlDbType.Text).Value = reply;
        insertReply.ExecuteNonQuery();
    }

    private static void SaveCustomerAssignment(SqlConnection connection, SqlTransaction transaction, int customerId, int agentId)
    {
        if (agentId == 0)
        {
            using var delete = new SqlCommand("DELETE dbo.Customer_Assignment WHERE Customer_ID=@CustomerId;", connection, transaction);
            delete.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
            delete.ExecuteNonQuery();
            return;
        }
        const string activeAgentSql = "SELECT COUNT(*) FROM dbo.Sales_Agent sa JOIN dbo.Users u ON sa.Agent_ID=u.User_ID WHERE sa.Agent_ID=@AgentId AND u.Account_Status='Active';";
        using (var check = new SqlCommand(activeAgentSql, connection, transaction))
        {
            check.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId;
            if (Convert.ToInt32(check.ExecuteScalar(), CultureInfo.InvariantCulture) != 1)
                throw new InvalidOperationException("Choose an active sales agent for this customer.");
        }
        using (var update = new SqlCommand("UPDATE dbo.Customer_Assignment SET Agent_ID=@AgentId WHERE Customer_ID=@CustomerId;", connection, transaction))
        {
            update.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
            update.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId;
            if (update.ExecuteNonQuery() > 0)
            {
                return;
            }
        }
        using var insert = new SqlCommand("INSERT dbo.Customer_Assignment(Customer_ID,Agent_ID) VALUES(@CustomerId,@AgentId);", connection, transaction);
        insert.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
        insert.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentId;
        insert.ExecuteNonQuery();
    }

    private static void AddCustomerParameters(SqlCommand command, IReadOnlyList<string> values, int id, bool includePhone)
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = values[0];
        command.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = values[1];
        command.Parameters.Add("@First_Name", SqlDbType.VarChar, 50).Value = values[2];
        command.Parameters.Add("@Last_Name", SqlDbType.VarChar, 50).Value = values[3];
        if (includePhone)
        {
            command.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = DBNull.Value;
        }
    }

    private static int NextId(string entity, SqlConnection connection, SqlTransaction transaction)
    {
        string sql;
        switch (entity)
        {
            case "Users":
                sql = "SELECT ISNULL(MAX(User_ID),0)+1 FROM dbo.Users WITH(UPDLOCK,HOLDLOCK);";
                break;
            case "Brands":
                sql = "SELECT ISNULL(MAX(Brand_ID),0)+1 FROM dbo.Brand WITH(UPDLOCK,HOLDLOCK);";
                break;
            case "Models":
                sql = "SELECT ISNULL(MAX(Model_ID),0)+1 FROM dbo.Car_Model WITH(UPDLOCK,HOLDLOCK);";
                break;
            case "Cars":
                sql = "SELECT ISNULL(MAX(Car_ID),0)+1 FROM dbo.Car WITH(UPDLOCK,HOLDLOCK);";
                break;
            case "Inquiries":
                sql = "SELECT ISNULL(MAX(Inquiry_ID),0)+1 FROM dbo.Inquiry WITH(UPDLOCK,HOLDLOCK);";
                break;
            case "Test drives":
                sql = "SELECT ISNULL(MAX(Test_Drive_ID),0)+1 FROM dbo.Test_Drive WITH(UPDLOCK,HOLDLOCK);";
                break;
            case "Sales":
                sql = "SELECT ISNULL(MAX(Sale_ID),0)+1 FROM dbo.Sale WITH(UPDLOCK,HOLDLOCK);";
                break;
            case "Payments":
                sql = "SELECT ISNULL(MAX(Payment_ID),0)+1 FROM dbo.Payment WITH(UPDLOCK,HOLDLOCK);";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(entity));
        }

        using var command = new SqlCommand(sql, connection, transaction);
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }
    public void DeleteRecord(string entity, int id)
    {
        string sql;
        switch (entity)
        {
            case "Administrators":
            case "Sales agents":
                sql = "SELECT 1;";
                break;
            case "Customers":
                sql = "DELETE FROM dbo.Customer_Assignment WHERE Customer_ID=@Id; DELETE FROM dbo.Customer WHERE Customer_ID=@Id; DELETE FROM dbo.Users WHERE User_ID=@Id;";
                break;
            case "Brands":
                sql = "DELETE FROM dbo.Brand WHERE Brand_ID=@Id;";
                break;
            case "Models":
                sql = "DELETE FROM dbo.Car_Model WHERE Model_ID=@Id;";
                break;
            case "Cars":
                sql = "DELETE FROM dbo.Car WHERE Car_ID=@Id;";
                break;
            case "Inquiries":
                sql = "DELETE FROM dbo.Inquiry_Reply WHERE Inquiry_ID=@Id; DELETE FROM dbo.Inquiry_Assignment WHERE Inquiry_ID=@Id; DELETE FROM dbo.Inquiry WHERE Inquiry_ID=@Id;";
                break;
            case "Test drives":
                sql = "DELETE FROM dbo.Test_Drive WHERE Test_Drive_ID=@Id;";
                break;
            case "Sales":
                sql = "DELETE FROM dbo.Sale WHERE Sale_ID=@Id;";
                break;
            case "Payments":
                sql = "DELETE FROM dbo.Payment WHERE Payment_ID=@Id;";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(entity));
        }

        using var connection = CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, (SqlTransaction)transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.ExecuteNonQuery();

        if (entity == "Administrators" || entity == "Sales agents")
        {
            string roleDelete;
            if (entity == "Administrators")
            {
                roleDelete = "DELETE dbo.Admin WHERE Admin_Id=@Id AND NOT EXISTS (SELECT 1 FROM dbo.Inquiry_Assignment WHERE Admin_Id=@Id);";
            }
            else
            {
                roleDelete = "DELETE dbo.Customer_Assignment WHERE Agent_ID=@Id; DELETE dbo.Sales_Agent WHERE Agent_ID=@Id AND NOT EXISTS (SELECT 1 FROM dbo.Sale WHERE Agent_ID=@Id) AND NOT EXISTS (SELECT 1 FROM dbo.Test_Drive WHERE Agent_ID=@Id) AND NOT EXISTS (SELECT 1 FROM dbo.Inquiry_Assignment WHERE Agent_ID=@Id);";
            }

            using (var roleCommand = new SqlCommand(roleDelete, connection, (SqlTransaction)transaction))
            {
                roleCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                roleCommand.ExecuteNonQuery();
            }

            using (var userCommand = new SqlCommand("DELETE dbo.Users WHERE User_ID=@Id;", connection, (SqlTransaction)transaction))
            {
                userCommand.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                userCommand.ExecuteNonQuery();
            }
        }

        transaction.Commit();
    }
    public bool ToggleCustomerStatus(int customerId, int ownerId)
    {
        return ToggleOtherStatus(customerId, ownerId, "SELECT COUNT(*) FROM dbo.Customer WHERE Customer_ID=@Id;");
    }

    public bool ToggleAdminAccountStatus(int adminId, int ownerId)
    {
        return ToggleOtherStatus(adminId, ownerId, "SELECT COUNT(*) FROM dbo.Admin WHERE Admin_Id=@Id;");
    }

    public bool ToggleAgentAccountStatus(int agentId, int ownerId)
    {
        return ToggleOtherStatus(agentId, ownerId, "SELECT COUNT(*) FROM dbo.Sales_Agent WHERE Agent_ID=@Id;");
    }
    private bool ToggleOtherStatus(int accountId, int ownerId, string roleSql)
    {
        if (accountId == ownerId)
        {
            return false;
        }

        using var connection = CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var roleCommand = new SqlCommand(roleSql, connection, (SqlTransaction)transaction);
        roleCommand.Parameters.Add("@Id", SqlDbType.Int).Value = accountId;
        int roleCount = Convert.ToInt32(roleCommand.ExecuteScalar(), CultureInfo.InvariantCulture);
        if (roleCount != 1)
        {
            return false;
        }

        const string sql = "UPDATE dbo.Users SET Account_Status=CASE Account_Status WHEN 'Active' THEN 'Suspended' WHEN 'Suspended' THEN 'Active' ELSE Account_Status END WHERE User_ID=@Id AND Account_Status IN ('Active','Suspended');";
        using var update = new SqlCommand(sql, connection, (SqlTransaction)transaction);
        update.Parameters.Add("@Id", SqlDbType.Int).Value = accountId;
        bool updated = update.ExecuteNonQuery() == 1;
        transaction.Commit();
        return updated;
    }
    private static string Value(SqlDataReader reader, int index)
    {
        if (reader.IsDBNull(index))
        {
            return "";
        }

        object value = reader.GetValue(index);
        if (value is DateTime)
        {
            DateTime date = (DateTime)value;
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        else if (value is TimeSpan)
        {
            TimeSpan time = (TimeSpan)value;
            return time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
        }

        string? textValue = Convert.ToString(value, CultureInfo.InvariantCulture);
        if (textValue == null)
        {
            return "";
        }
        return textValue;
    }

    private static int Int(string value)
    {
        int id;
        if (int.TryParse(value, CultureInfo.InvariantCulture, out id))
        {
            return id;
        }

        return 0;
    }
}
