using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Models;

public sealed record AgentInquiry(int Id, string Sender, string Message, string? Reply, DateTime Date, string Status, string Car, string AdminName);
public sealed record AgentDrive(int Id, string Customer, string Car, DateTime Date, TimeSpan Time, string Status);
public sealed record AgentSale(int Id, DateTime Date, string Customer, string Car, decimal Price, string PaymentType, string Status, decimal Paid, DateTime? ReservationExpiry = null)
{
    public decimal Balance => Math.Max(0, Price - Paid);
}
public sealed record AgentChoice(int Id, string Label, decimal Price = 0);
public sealed record AgentDue(int Id, int SaleId, string Purpose, decimal Amount, DateTime? DueDate);

// Queries used by the sales agent pages. All lists are limited to the logged-in agent.
public sealed class AgentStore
{
    private readonly string connectionString;

    public AgentStore(IConfiguration configuration)
    {
        string? value = configuration.GetConnectionString("DefaultConnection");
        if (value == null)
        {
            throw new InvalidOperationException("Missing DefaultConnection in appsettings.");
        }
        connectionString = value;
    }

    private SqlConnection CreateConnection()
    {
        return new SqlConnection(connectionString);
    }

    public decimal CommissionRate(int agentId)
    {
        const string sql = "SELECT Commision_Rate FROM dbo.Sales_Agent WHERE Agent_ID=@Agent";
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Agent", agentId);
        return Convert.ToDecimal(command.ExecuteScalar());
    }

    public List<AgentInquiry> Inquiries(int agentId)
    {
        const string sql = """
            SELECT i.Inquiry_ID, COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(u.First_Name,' ',u.Last_Name))),''), g.Guest_Name, 'Guest') AS Sender,
                   CONVERT(VARCHAR(MAX),i.Message) AS Message, CONVERT(VARCHAR(MAX),ir.Reply) AS Reply,
                   i.Date_Sent, i.Status, CASE WHEN c.Car_ID IS NULL THEN 'General inquiry' ELSE CONCAT(cm.Model_Name,' #',c.Car_ID) END AS Car,
                   CONCAT(a.First_Name,' ',a.Last_Name) AS AdminName
            FROM dbo.Inquiry i
            JOIN dbo.Inquiry_Assignment ia ON ia.Inquiry_ID=i.Inquiry_ID
            JOIN dbo.Users a ON a.User_ID=ia.Admin_Id
            LEFT JOIN dbo.Inquiry_Reply ir ON ir.Inquiry_ID=i.Inquiry_ID
            LEFT JOIN dbo.Guest g ON g.Guest_ID=i.Guest_ID
            LEFT JOIN dbo.Users u ON u.User_ID=i.Customer_ID
            LEFT JOIN dbo.Car c ON c.Car_ID=i.Car_ID
            LEFT JOIN dbo.Car_Model cm ON cm.Model_ID=c.Model_ID
            WHERE ia.Agent_ID=@Agent
            ORDER BY CASE WHEN i.Status='Assigned' THEN 0 ELSE 1 END, i.Date_Sent DESC, i.Inquiry_ID DESC
            """;
        var rows = new List<AgentInquiry>();
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Agent", agentId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new AgentInquiry(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? "" : reader.GetString(3), reader.GetDateTime(4), reader.GetString(5), reader.GetString(6), reader.GetString(7)));
        }
        return rows;
    }

    public List<AgentDrive> Drives(int agentId)
    {
        const string sql = """
            SELECT t.Test_Drive_ID, CONCAT(u.First_Name,' ',u.Last_Name) AS Customer,
                   CONCAT(c.Manufacturing_Year,' ',m.Model_Name) AS Car, t.Test_Date, t.Test_Time,t.Status
            FROM dbo.Test_Drive t
            JOIN dbo.Users u ON u.User_ID=t.Customer_ID
            JOIN dbo.Car c ON c.Car_ID=t.Car_ID
            JOIN dbo.Car_Model m ON m.Model_ID=c.Model_ID
            WHERE t.Agent_ID=@Agent ORDER BY t.Test_Date DESC,t.Test_Time DESC
            """;
        var rows = new List<AgentDrive>();
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Agent", agentId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new AgentDrive(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetDateTime(3), reader.GetTimeSpan(4), reader.GetString(5)));
        }
        return rows;
    }

    public List<AgentSale> Sales(int agentId)
    {
        const string sql = """
            SELECT s.Sale_ID, s.Sale_Date, CONCAT(u.First_Name,' ',u.Last_Name) AS Customer,
                   CONCAT(c.Manufacturing_Year,' ',m.Model_Name) AS Car, s.Final_Price,s.Payment_Type,s.Status,
                   COALESCE((SELECT SUM(p.Amount) FROM dbo.Payment p WHERE p.Sale_ID=s.Sale_ID AND p.Status='Paid'),0) AS Paid,
                   s.Reservation_Expiry
            FROM dbo.Sale s
            JOIN dbo.Users u ON u.User_ID=s.Customer_ID
            JOIN dbo.Car c ON c.Car_ID=s.Car_ID
            JOIN dbo.Car_Model m ON m.Model_ID=c.Model_ID
            WHERE s.Agent_ID=@Agent ORDER BY s.Sale_Date DESC,s.Sale_ID DESC
            """;
        var rows = new List<AgentSale>();
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Agent", agentId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new AgentSale(reader.GetInt32(0), reader.GetDateTime(1), reader.GetString(2), reader.GetString(3), reader.GetDecimal(4), reader.GetString(5), reader.GetString(6), reader.GetDecimal(7), reader.IsDBNull(8) ? null : reader.GetDateTime(8)));
        }
        return rows;
    }

    public List<AgentChoice> Customers(int agentId)
    {
        const string sql = """
            SELECT c.Customer_ID,CONCAT(u.First_Name,' ',u.Last_Name) AS Name
            FROM dbo.Customer_Assignment ca JOIN dbo.Customer c ON c.Customer_ID=ca.Customer_ID
            JOIN dbo.Users u ON u.User_ID=c.Customer_ID
            WHERE ca.Agent_ID=@Agent AND u.Account_Status='Active' ORDER BY u.First_Name,u.Last_Name
            """;
        var rows = new List<AgentChoice>();
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Agent", agentId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new AgentChoice(reader.GetInt32(0), reader.GetString(1)));
        }
        return rows;
    }

    public List<AgentChoice> Cars(int agentId)
    {
        const string sql = """
            SELECT c.Car_ID, CONCAT(c.Manufacturing_Year,' ',m.Model_Name,' - ',c.Color,' (',c.Status,')') AS Name,c.Asking_Price
            FROM dbo.Car c JOIN dbo.Car_Model m ON m.Model_ID=c.Model_ID
            WHERE c.Status='Available' OR
              (c.Status='Reserved' AND EXISTS (SELECT 1 FROM dbo.Sale s WHERE s.Car_ID=c.Car_ID AND s.Status='Reserved' AND s.Agent_ID=@Agent))
            ORDER BY c.Car_ID
            """;
        var rows = new List<AgentChoice>();
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Agent", agentId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new AgentChoice(reader.GetInt32(0), reader.GetString(1), reader.GetDecimal(2)));
        }
        return rows;
    }

    public List<AgentDue> Dues(int agentId)
    {
        const string sql = """
            SELECT p.Payment_ID,p.Sale_ID,p.Payment_Purpose,p.Amount,p.Due_Date
            FROM dbo.Payment p JOIN dbo.Sale s ON s.Sale_ID=p.Sale_ID
            WHERE s.Agent_ID=@Agent AND p.Status IN ('Upcoming','Pending','Overdue')
            ORDER BY p.Due_Date,p.Payment_ID
            """;
        var rows = new List<AgentDue>();
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Agent", agentId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new AgentDue(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2), reader.GetDecimal(3), reader.IsDBNull(4) ? null : reader.GetDateTime(4)));
        }
        return rows;
    }

    public bool Reply(int agentId, int inquiryId, string reply)
    {
        using var connection = CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            const string sql = """
                UPDATE dbo.Inquiry SET Status='Replied'
                WHERE Inquiry_ID=@Inquiry AND Status='Assigned'
                AND EXISTS (SELECT 1 FROM dbo.Inquiry_Assignment
                            WHERE Inquiry_ID=@Inquiry AND Agent_ID=@Agent)
                """;
            using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@Inquiry", inquiryId);
            command.Parameters.AddWithValue("@Agent", agentId);
            if (command.ExecuteNonQuery() != 1)
            {
                transaction.Rollback();
                return false;
            }

            using var insert = new SqlCommand("INSERT INTO dbo.Inquiry_Reply (Inquiry_ID, Reply) VALUES (@Inquiry, @Reply)", connection, transaction);
            insert.Parameters.AddWithValue("@Inquiry", inquiryId);
            insert.Parameters.Add("@Reply", SqlDbType.VarChar, -1).Value = reply;
            insert.ExecuteNonQuery();
            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public bool SetDriveStatus(int agentId, int driveId, string status)
    {
        if (status != "Confirmed" && status != "Declined")
        {
            return false;
        }
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("UPDATE dbo.Test_Drive SET Status=@Status WHERE Test_Drive_ID=@Drive AND Agent_ID=@Agent AND Status='Pending'", conn);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@Drive", driveId);
        cmd.Parameters.AddWithValue("@Agent", agentId);
        return cmd.ExecuteNonQuery() == 1;
    }

    private static int NextId(SqlConnection conn, SqlTransaction trans, string table, string key)
    {
        // table/key are fixed names provided by this class, never user input.
        using var cmd = new SqlCommand($"SELECT ISNULL(MAX({key}),0)+1 FROM dbo.{table} WITH (UPDLOCK,HOLDLOCK)", conn, trans);
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public void RecordSale(int agentId, int customerId, int carId, decimal finalPrice, string paymentType,
        decimal downPayment, int installments, DateTime? firstDueDate)
    {
        if (customerId <= 0 || carId <= 0 || finalPrice <= 0 || (paymentType != "Cash" && paymentType != "Installment"))
        {
            throw new InvalidOperationException("Choose a customer, car, final price, and payment type.");
        }
        if (paymentType == "Installment" && (installments < 1 || installments > 36 || !firstDueDate.HasValue))
        {
            throw new InvalidOperationException("Choose 1 to 36 installments and a first due date.");
        }
        if (paymentType == "Installment" && firstDueDate!.Value.Date < DateTime.Today)
        {
            throw new InvalidOperationException("The first installment due date cannot be in the past.");
        }
        if (downPayment < 0)
        {
            throw new InvalidOperationException("Down payment cannot be negative.");
        }
        using var conn = CreateConnection();
        conn.Open();
        using var trans = conn.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            using (var check = new SqlCommand("SELECT COUNT(*) FROM dbo.Customer_Assignment ca JOIN dbo.Users u ON u.User_ID=ca.Customer_ID WHERE ca.Customer_ID=@Customer AND ca.Agent_ID=@Agent AND u.Account_Status='Active'", conn, trans))
            {
                check.Parameters.AddWithValue("@Customer", customerId);
                check.Parameters.AddWithValue("@Agent", agentId);
                if (Convert.ToInt32(check.ExecuteScalar()) != 1)
                {
                    throw new InvalidOperationException("Select one of your assigned customers.");
                }
            }
            string carStatus;
            using (var carCmd = new SqlCommand("SELECT Status FROM dbo.Car WITH (UPDLOCK,HOLDLOCK) WHERE Car_ID=@Car", conn, trans))
            {
                carCmd.Parameters.AddWithValue("@Car", carId);
                carStatus = (string?)carCmd.ExecuteScalar() ?? "";
            }

            if (carStatus != "Available" && carStatus != "Reserved")
            {
                throw new InvalidOperationException("This car is not available for sale.");
            }
            int saleId = 0;
            int reservedAgent = 0, reservedCustomer = 0;
            string saleStatus = "";
            using (var existing = new SqlCommand("SELECT Sale_ID,Agent_ID,Customer_ID,Status FROM dbo.Sale WITH (UPDLOCK,HOLDLOCK) WHERE Car_ID=@Car", conn, trans))
            {
                existing.Parameters.AddWithValue("@Car", carId);
                using var reader = existing.ExecuteReader();
                if (reader.Read())
                {
                    saleId = reader.GetInt32(0);
                    reservedAgent = reader.GetInt32(1);
                    reservedCustomer = reader.GetInt32(2);
                    saleStatus = reader.GetString(3);
                }

                if (reader.Read())
                {
                    throw new InvalidOperationException("More than one sale exists for this car. Ask an admin to check the records.");
                }
            }

            if (saleId != 0 && (saleStatus != "Reserved" || reservedAgent != agentId || reservedCustomer != customerId))
            {
                throw new InvalidOperationException("This car already belongs to a sale or another reservation.");
            }
            if (saleId == 0 && carStatus != "Available")
            {
                throw new InvalidOperationException("The car has no matching reservation.");
            }
            decimal alreadyPaid = 0;
            if (saleId != 0)
            {
                using var totalCmd = new SqlCommand("SELECT ISNULL(SUM(Amount),0) FROM dbo.Payment WHERE Sale_ID=@Sale AND Status='Paid'", conn, trans);
                totalCmd.Parameters.AddWithValue("@Sale", saleId);
                alreadyPaid = Convert.ToDecimal(totalCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }

            if (downPayment + alreadyPaid > finalPrice)
            {
                throw new InvalidOperationException("The down payment plus earlier deposits exceeds the final price.");
            }
            var newStatus = paymentType == "Cash"?"Completed":"Active";
            if (saleId == 0)
            {
                saleId = NextId(conn, trans, "Sale", "Sale_ID");
                using var insert = new SqlCommand("INSERT INTO dbo.Sale(Sale_ID,Sale_Date,Final_Price,Payment_Type,Reservation_Expiry,Status,Agent_ID,Customer_ID,Car_ID) VALUES(@Id,@Date,@Price,@Type,NULL,@Status,@Agent,@Customer,@Car)", conn, trans);
                insert.Parameters.AddWithValue("@Id", saleId);
                insert.Parameters.AddWithValue("@Date", DateTime.Today);
                insert.Parameters.AddWithValue("@Price", finalPrice);
                insert.Parameters.AddWithValue("@Type", paymentType);
                insert.Parameters.AddWithValue("@Status", newStatus);
                insert.Parameters.AddWithValue("@Agent", agentId);
                insert.Parameters.AddWithValue("@Customer", customerId);
                insert.Parameters.AddWithValue("@Car", carId);
                insert.ExecuteNonQuery();
            }
            else
            {
                using var update = new SqlCommand("UPDATE dbo.Sale SET Sale_Date=@Date,Final_Price=@Price,Payment_Type=@Type,Status=@Status,Reservation_Expiry=NULL WHERE Sale_ID=@Id", conn, trans);
                update.Parameters.AddWithValue("@Id", saleId);
                update.Parameters.AddWithValue("@Date", DateTime.Today);
                update.Parameters.AddWithValue("@Price", finalPrice);
                update.Parameters.AddWithValue("@Type", paymentType);
                update.Parameters.AddWithValue("@Status", newStatus);
                update.ExecuteNonQuery();
            }
            using (var updateCar = new SqlCommand("UPDATE dbo.Car SET Status='Sold' WHERE Car_ID=@Car", conn, trans))
            {
                updateCar.Parameters.AddWithValue("@Car", carId);
                updateCar.ExecuteNonQuery();
            }

            int nextPayment = NextId(conn, trans, "Payment", "Payment_ID");
            if (paymentType == "Cash")
            {
                var remainder = finalPrice - alreadyPaid;
                if (remainder > 0)
                {
                    AddPayment(conn, trans, nextPayment++, saleId, "Full payment", remainder, DateTime.Today, DateTime.Today, "Paid");
                }
            }
            else
            {
                if (downPayment > 0)
                {
                    AddPayment(conn, trans, nextPayment++, saleId, "Down payment", downPayment, DateTime.Today, DateTime.Today, "Paid");
                }
                var balance = finalPrice - alreadyPaid - downPayment;
                var monthly = Math.Round(balance / installments, 2, MidpointRounding.AwayFromZero);
                for (int n = 0; n < installments; n++)
                {
                    var amount = n == installments - 1 ? balance - monthly * (installments - 1) : monthly;
                    if (amount <= 0)
                    {
                        continue;
                    }
                    AddPayment(conn, trans, nextPayment++, saleId, $"Installment {n+1} of {installments}", amount, null, firstDueDate!.Value.AddMonths(n), "Upcoming");
                }

                if (balance == 0)
                {
                    using var paid = new SqlCommand("UPDATE dbo.Sale SET Status='Completed' WHERE Sale_ID=@Id", conn, trans);
                    paid.Parameters.AddWithValue("@Id", saleId);
                    paid.ExecuteNonQuery();
                }

            }

            trans.Commit();
        }
        catch
        {
            trans.Rollback();
            throw;
        }

    }

    private static void AddPayment(SqlConnection conn, SqlTransaction trans, int id, int saleId, string purpose,
        decimal amount, DateTime? date, DateTime? due, string status)
    {
        using var cmd = new SqlCommand("INSERT INTO dbo.Payment(Payment_ID,Payment_Purpose,Amount,Payment_Date,Due_Date,Status,Sale_ID) VALUES(@Id,@Purpose,@Amount,@Date,@Due,@Status,@Sale)", conn, trans);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Purpose", purpose);
        cmd.Parameters.AddWithValue("@Amount", amount);
        cmd.Parameters.AddWithValue("@Date", (object?)date ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Due", (object?)due ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@Sale", saleId);
        cmd.ExecuteNonQuery();
    }

    public void RecordPayment(int agentId, int saleId, int pendingId, decimal amount, string purpose, DateTime paymentDate)
    {
        if (paymentDate.Date > DateTime.Today)
        {
            throw new InvalidOperationException("Payment date cannot be in the future.");
        }
        using var conn = CreateConnection();
        conn.Open();
        using var trans = conn.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            decimal price;
            string saleStatus;
            using (var cmd = new SqlCommand("SELECT Final_Price,Status FROM dbo.Sale WITH (UPDLOCK,HOLDLOCK) WHERE Sale_ID=@Sale AND Agent_ID=@Agent", conn, trans))
            {
                cmd.Parameters.AddWithValue("@Sale", saleId);
                cmd.Parameters.AddWithValue("@Agent", agentId);
                using var r = cmd.ExecuteReader();
                if (!r.Read())
                {
                    throw new InvalidOperationException("Sale not found for this agent.");
                }
                price = r.GetDecimal(0);
                saleStatus = r.GetString(1);
            }

            if (saleStatus == "Reserved")
            {
                throw new InvalidOperationException("Finalize the reservation before recording regular payments.");
            }
            decimal alreadyPaid;
            using (var cmd = new SqlCommand("SELECT ISNULL(SUM(Amount),0) FROM dbo.Payment WITH (UPDLOCK,HOLDLOCK) WHERE Sale_ID=@Sale AND Status='Paid'", conn, trans))
            {
                cmd.Parameters.AddWithValue("@Sale", saleId);
                alreadyPaid = Convert.ToDecimal(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }

            if (pendingId > 0)
            {
                decimal due;
                using (var pending = new SqlCommand("SELECT Amount FROM dbo.Payment WITH (UPDLOCK,HOLDLOCK) WHERE Payment_ID=@Id AND Sale_ID=@Sale AND Status IN ('Upcoming','Pending','Overdue')", conn, trans))
                {
                    pending.Parameters.AddWithValue("@Id", pendingId);
                    pending.Parameters.AddWithValue("@Sale", saleId);
                    var result = pending.ExecuteScalar();
                    if (result is null)
                    {
                        throw new InvalidOperationException("That pending payment is no longer available.");
                    }
                    due = Convert.ToDecimal(result, CultureInfo.InvariantCulture);
                }

                if (due > price - alreadyPaid + 0.01m)
                {
                    throw new InvalidOperationException("That payment exceeds the remaining balance.");
                }
                using var update = new SqlCommand("UPDATE dbo.Payment SET Status='Paid',Payment_Date=@Date WHERE Payment_ID=@Id AND Sale_ID=@Sale", conn, trans);
                update.Parameters.AddWithValue("@Date", paymentDate);
                update.Parameters.AddWithValue("@Id", pendingId);
                update.Parameters.AddWithValue("@Sale", saleId);
                update.ExecuteNonQuery();
            }
            else
            {
                if (purpose == "Installment")
                {
                    using var scheduled = new SqlCommand("SELECT COUNT(*) FROM dbo.Payment WHERE Sale_ID=@Sale AND Status IN ('Upcoming','Pending','Overdue')", conn, trans);
                    scheduled.Parameters.AddWithValue("@Sale", saleId);
                    if (Convert.ToInt32(scheduled.ExecuteScalar()) > 0)
                    {
                        throw new InvalidOperationException("Please select the scheduled installment instead of creating a duplicate.");
                    }
                }

                if (amount <= 0 || amount > price - alreadyPaid + 0.01m)
                {
                    throw new InvalidOperationException("Enter an amount within the remaining balance.");
                }
                if (string.IsNullOrWhiteSpace(purpose) || purpose.Length > 50)
                {
                    throw new InvalidOperationException("Choose a valid payment purpose.");
                }
                var id = NextId(conn, trans, "Payment", "Payment_ID");
                AddPayment(conn, trans, id, saleId, purpose, amount, paymentDate, paymentDate, "Paid");
            }
            using (var done = new SqlCommand("""
                UPDATE dbo.Sale SET Status='Completed'
                WHERE Sale_ID=@Sale AND Status='Active'
                AND (SELECT ISNULL(SUM(Amount),0) FROM dbo.Payment WHERE Sale_ID=@Sale AND Status='Paid')>=Final_Price
                AND NOT EXISTS (SELECT 1 FROM dbo.Payment WHERE Sale_ID=@Sale AND Status IN ('Upcoming','Pending','Overdue'))
                """, conn, trans))
            {
                done.Parameters.AddWithValue("@Sale", saleId);
                done.ExecuteNonQuery();
            }

            trans.Commit();
        }
        catch
        {
            trans.Rollback();
            throw;
        }

    }

    public (string First, string Last, string Email, string Phone)? GetAgentProfile(int agentId)
    {
        const string sql = """
            SELECT u.First_Name, u.Last_Name, u.Email, u.Phone
            FROM dbo.Users u JOIN dbo.Sales_Agent a ON u.User_ID = a.Agent_ID
            WHERE a.Agent_ID=@Agent
            """;
        using var connection = CreateConnection();
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Agent", agentId);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return (reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? "" : reader.GetString(3));
    }

    public bool SaveAgentProfile(int agentId, string first, string last, string email, string phone)
    {
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("""
            UPDATE dbo.Users SET First_Name=@First, Last_Name=@Last, Email=@Email, Phone=@Phone
            WHERE User_ID=@Agent AND EXISTS (SELECT 1 FROM dbo.Sales_Agent WHERE Agent_ID=@Agent)
            """, conn);
        cmd.Parameters.AddWithValue("@Agent", agentId);
        cmd.Parameters.AddWithValue("@First", first);
        cmd.Parameters.AddWithValue("@Last", last);
        cmd.Parameters.AddWithValue("@Email", email);
        cmd.Parameters.AddWithValue("@Phone", string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone);
        try
        {
            return cmd.ExecuteNonQuery() == 1;
        }
        catch (SqlException e) when (e.Number is 2601 or 2627)
        {
            return false;
        }

    }

    public bool ChangePassword(int userId, string currentPassword, string newPassword)
    {
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("SELECT Username,Password FROM dbo.Users WHERE User_ID=@Id", conn);
        cmd.Parameters.AddWithValue("@Id", userId);
        string username, hash;
        using (var reader = cmd.ExecuteReader())
        {
            if (!reader.Read())
            {
                return false;
            }
            username = reader.GetString(0);
            hash = reader.GetString(1);
        }

        if (!string.Equals(hash, DatabaseStore.HashPassword(username, currentPassword), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        using var save = new SqlCommand("UPDATE dbo.Users SET Password=@Password WHERE User_ID=@Id AND Password=@Old", conn);
        save.Parameters.AddWithValue("@Password", DatabaseStore.HashPassword(username, newPassword));
        save.Parameters.AddWithValue("@Old", hash);
        save.Parameters.AddWithValue("@Id", userId);
        return save.ExecuteNonQuery() == 1;
    }

}
