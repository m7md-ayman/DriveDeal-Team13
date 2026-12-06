using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Models;

public sealed record AgentInquiry(int Id, string Sender, string Message, string? Reply, DateTime Date, string Status, string Car);
public sealed record AgentDrive(int Id, string Customer, string Car, DateTime Date, TimeSpan Time, string Status);
public sealed record AgentSale(int Id, DateTime Date, string Customer, string Car, decimal Price, string PaymentType, string Status, decimal Paid)
{
    public decimal Balance => Math.Max(0, Price - Paid);
}
public sealed record AgentChoice(int Id, string Label, decimal Price = 0);
public sealed record AgentDue(int Id, int SaleId, string Purpose, decimal Amount, DateTime? DueDate);

// Queries used by the sales agent pages. All lists are limited to the logged-in agent.
public sealed class AgentStore(IConfiguration config)
{
    private readonly string connectionString = config.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Missing DefaultConnection in appsettings.");

    private async Task<List<T>> ReadAsync<T>(string sql, Func<SqlDataReader, T> makeRow, params (string Key, object? Value)[] values)
    {
        var rows = new List<T>();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var value in values) command.Parameters.AddWithValue(value.Key, value.Value ?? DBNull.Value);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) rows.Add(makeRow(reader));
        return rows;
    }

    private static string Text(SqlDataReader r, string column) => r[column] == DBNull.Value ? "" : Convert.ToString(r[column], CultureInfo.InvariantCulture) ?? "";
    private static int Number(SqlDataReader r, string column) => Convert.ToInt32(r[column], CultureInfo.InvariantCulture);
    private static decimal Money(SqlDataReader r, string column) => Convert.ToDecimal(r[column], CultureInfo.InvariantCulture);

    public async Task<decimal> CommissionRateAsync(int agentId)
    {
        var result = await ReadAsync("SELECT Commision_Rate FROM dbo.Sales_Agent WHERE Agent_ID=@Agent", r => Money(r, "Commision_Rate"), ("@Agent", agentId));
        return result.FirstOrDefault();
    }

    public Task<List<AgentInquiry>> InquiriesAsync(int agentId) => ReadAsync("""
        SELECT i.Inquiry_ID, COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(u.First_Name,' ',u.Last_Name))),''), g.Guest_Name, 'Guest') AS Sender,
               CONVERT(VARCHAR(MAX),i.Message) AS Message, CONVERT(VARCHAR(MAX),i.Reply) AS Reply,
               i.Date_Sent, i.Status, CASE WHEN c.Car_ID IS NULL THEN 'General inquiry' ELSE CONCAT(cm.Model_Name,' #',c.Car_ID) END AS Car
        FROM dbo.Inquiry i
        LEFT JOIN dbo.Guest g ON g.Guest_ID=i.Guest_ID
        LEFT JOIN dbo.Users u ON u.User_ID=i.Customer_ID
        LEFT JOIN dbo.Car c ON c.Car_ID=i.Car_ID
        LEFT JOIN dbo.Car_Model cm ON cm.Model_ID=c.Model_ID
        WHERE i.Agent_ID=@Agent
        ORDER BY CASE WHEN i.Status='Assigned' THEN 0 ELSE 1 END, i.Date_Sent DESC, i.Inquiry_ID DESC
        """, r => new AgentInquiry(Number(r,"Inquiry_ID"),Text(r,"Sender"),Text(r,"Message"),Text(r,"Reply"),
              r.GetDateTime(r.GetOrdinal("Date_Sent")),Text(r,"Status"),Text(r,"Car")), ("@Agent",agentId));

    public Task<List<AgentDrive>> DrivesAsync(int agentId) => ReadAsync("""
        SELECT t.Test_Drive_ID, CONCAT(u.First_Name,' ',u.Last_Name) AS Customer,
               CONCAT(c.Manufacturing_Year,' ',m.Model_Name) AS Car, t.Test_Date, t.Test_Time,t.Status
        FROM dbo.Test_Drive t
        JOIN dbo.Users u ON u.User_ID=t.Customer_ID
        JOIN dbo.Car c ON c.Car_ID=t.Car_ID
        JOIN dbo.Car_Model m ON m.Model_ID=c.Model_ID
        WHERE t.Agent_ID=@Agent ORDER BY t.Test_Date DESC,t.Test_Time DESC
        """, r => new AgentDrive(Number(r,"Test_Drive_ID"),Text(r,"Customer"),Text(r,"Car"),
              r.GetDateTime(r.GetOrdinal("Test_Date")),r.GetTimeSpan(r.GetOrdinal("Test_Time")),Text(r,"Status")), ("@Agent",agentId));

    public Task<List<AgentSale>> SalesAsync(int agentId) => ReadAsync("""
        SELECT s.Sale_ID, s.Sale_Date, CONCAT(u.First_Name,' ',u.Last_Name) AS Customer,
               CONCAT(c.Manufacturing_Year,' ',m.Model_Name) AS Car, s.Final_Price,s.Payment_Type,s.Status,
               COALESCE((SELECT SUM(p.Amount) FROM dbo.Payment p WHERE p.Sale_ID=s.Sale_ID AND p.Status='Paid'),0) AS Paid
        FROM dbo.Sale s
        JOIN dbo.Users u ON u.User_ID=s.Customer_ID
        JOIN dbo.Car c ON c.Car_ID=s.Car_ID
        JOIN dbo.Car_Model m ON m.Model_ID=c.Model_ID
        WHERE s.Agent_ID=@Agent ORDER BY s.Sale_Date DESC,s.Sale_ID DESC
        """, r => new AgentSale(Number(r,"Sale_ID"),r.GetDateTime(r.GetOrdinal("Sale_Date")),Text(r,"Customer"),Text(r,"Car"),
              Money(r,"Final_Price"),Text(r,"Payment_Type"),Text(r,"Status"),Money(r,"Paid")), ("@Agent",agentId));

    public Task<List<AgentChoice>> CustomersAsync(int agentId) => ReadAsync("""
        SELECT c.Customer_ID,CONCAT(u.First_Name,' ',u.Last_Name) AS Name
        FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID=c.Customer_ID
        WHERE c.Assigned_Agent_ID=@Agent AND u.Account_Status='Active' ORDER BY u.First_Name,u.Last_Name
        """, r => new AgentChoice(Number(r,"Customer_ID"),Text(r,"Name")), ("@Agent",agentId));

    public Task<List<AgentChoice>> CarsAsync(int agentId) => ReadAsync("""
        SELECT c.Car_ID, CONCAT(c.Manufacturing_Year,' ',m.Model_Name,' - ',c.Color,' (',c.Status,')') AS Name,c.Asking_Price
        FROM dbo.Car c JOIN dbo.Car_Model m ON m.Model_ID=c.Model_ID
        WHERE c.Status='Available' OR
          (c.Status='Reserved' AND EXISTS (SELECT 1 FROM dbo.Sale s WHERE s.Car_ID=c.Car_ID AND s.Status='Reserved' AND s.Agent_ID=@Agent))
        ORDER BY c.Car_ID
        """,r=>new AgentChoice(Number(r,"Car_ID"),Text(r,"Name"),Money(r,"Asking_Price")),("@Agent",agentId));

    public Task<List<AgentDue>> DuesAsync(int agentId) => ReadAsync("""
        SELECT p.Payment_ID,p.Sale_ID,p.Payment_Purpose,p.Amount,p.Due_Date
        FROM dbo.Payment p JOIN dbo.Sale s ON s.Sale_ID=p.Sale_ID
        WHERE s.Agent_ID=@Agent AND p.Status IN ('Upcoming','Pending','Overdue')
        ORDER BY p.Due_Date,p.Payment_ID
        """,r=>new AgentDue(Number(r,"Payment_ID"),Number(r,"Sale_ID"),Text(r,"Payment_Purpose"),Money(r,"Amount"),
            r["Due_Date"]==DBNull.Value ? null : r.GetDateTime(r.GetOrdinal("Due_Date"))),("@Agent",agentId));

    public async Task<bool> ReplyAsync(int agentId,int inquiryId,string reply)
    {
        await using var conn = new SqlConnection(connectionString);await conn.OpenAsync();
        await using var cmd = new SqlCommand("UPDATE dbo.Inquiry SET Reply=@Reply,Status='Replied' WHERE Inquiry_ID=@Inquiry AND Agent_ID=@Agent AND Status='Assigned'",conn);
        cmd.Parameters.Add("@Reply",SqlDbType.VarChar,-1).Value=reply;
        cmd.Parameters.AddWithValue("@Inquiry",inquiryId);cmd.Parameters.AddWithValue("@Agent",agentId);
        return await cmd.ExecuteNonQueryAsync()==1;
    }

    public async Task<bool> SetDriveStatusAsync(int agentId,int driveId,string status)
    {
        if (status is not ("Confirmed" or "Declined")) return false;
        await using var conn=new SqlConnection(connectionString);await conn.OpenAsync();
        await using var cmd=new SqlCommand("UPDATE dbo.Test_Drive SET Status=@Status WHERE Test_Drive_ID=@Drive AND Agent_ID=@Agent AND Status='Pending'",conn);
        cmd.Parameters.AddWithValue("@Status",status);cmd.Parameters.AddWithValue("@Drive",driveId);cmd.Parameters.AddWithValue("@Agent",agentId);
        return await cmd.ExecuteNonQueryAsync()==1;
    }

    private static async Task<int> NextIdAsync(SqlConnection conn,SqlTransaction trans,string table,string key)
    {
        // table/key are fixed names provided by this class, never user input.
        await using var cmd=new SqlCommand($"SELECT ISNULL(MAX({key}),0)+1 FROM dbo.{table} WITH (UPDLOCK,HOLDLOCK)",conn,trans);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(),CultureInfo.InvariantCulture);
    }

    public async Task RecordSaleAsync(int agentId,int customerId,int carId,decimal finalPrice,string paymentType,
        decimal downPayment,int installments,DateTime? firstDueDate)
    {
        if (customerId<=0 || carId<=0 || finalPrice<=0 || (paymentType is not ("Cash" or "Installment")))
            throw new InvalidOperationException("Choose a customer, car, final price, and payment type.");
        if (paymentType=="Installment" && (installments<1 || installments>36 || !firstDueDate.HasValue))
            throw new InvalidOperationException("Choose 1 to 36 installments and a first due date.");
        if (paymentType=="Installment" && firstDueDate!.Value.Date<DateTime.Today)
            throw new InvalidOperationException("The first installment due date cannot be in the past.");
        if (downPayment<0) throw new InvalidOperationException("Down payment cannot be negative.");
        await using var conn=new SqlConnection(connectionString);await conn.OpenAsync();
        await using var trans=(SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            await using (var check=new SqlCommand("SELECT COUNT(*) FROM dbo.Customer WHERE Customer_ID=@Customer AND Assigned_Agent_ID=@Agent",conn,trans))
            {
                check.Parameters.AddWithValue("@Customer",customerId);check.Parameters.AddWithValue("@Agent",agentId);
                if (Convert.ToInt32(await check.ExecuteScalarAsync())!=1) throw new InvalidOperationException("Select one of your assigned customers.");
            }
            string carStatus;
            await using (var carCmd=new SqlCommand("SELECT Status FROM dbo.Car WITH (UPDLOCK,HOLDLOCK) WHERE Car_ID=@Car",conn,trans))
            {
                carCmd.Parameters.AddWithValue("@Car",carId);carStatus=(string?)await carCmd.ExecuteScalarAsync()??"";
            }
            if (carStatus is not ("Available" or "Reserved")) throw new InvalidOperationException("This car is not available for sale.");
            int saleId=0;
            int reservedAgent=0,reservedCustomer=0;
            string saleStatus="";
            await using (var existing=new SqlCommand("SELECT Sale_ID,Agent_ID,Customer_ID,Status FROM dbo.Sale WITH (UPDLOCK,HOLDLOCK) WHERE Car_ID=@Car",conn,trans))
            {
                existing.Parameters.AddWithValue("@Car",carId);
                await using var reader=await existing.ExecuteReaderAsync();
                if (await reader.ReadAsync()) { saleId=reader.GetInt32(0);reservedAgent=reader.GetInt32(1);reservedCustomer=reader.GetInt32(2);saleStatus=reader.GetString(3); }
                if (await reader.ReadAsync()) throw new InvalidOperationException("More than one sale exists for this car. Ask an admin to check the records.");
            }
            if (saleId!=0 && (saleStatus!="Reserved" || reservedAgent!=agentId || reservedCustomer!=customerId))
                throw new InvalidOperationException("This car already belongs to a sale or another reservation.");
            if (saleId==0 && carStatus!="Available") throw new InvalidOperationException("The car has no matching reservation.");
            decimal alreadyPaid=0;
            if (saleId!=0)
            {
                await using var totalCmd=new SqlCommand("SELECT ISNULL(SUM(Amount),0) FROM dbo.Payment WHERE Sale_ID=@Sale AND Status='Paid'",conn,trans);
                totalCmd.Parameters.AddWithValue("@Sale",saleId);
                alreadyPaid=Convert.ToDecimal(await totalCmd.ExecuteScalarAsync(),CultureInfo.InvariantCulture);
            }
            if (downPayment+alreadyPaid>finalPrice) throw new InvalidOperationException("The down payment plus earlier deposits exceeds the final price.");
            var newStatus=paymentType=="Cash"?"Completed":"Active";
            if (saleId==0)
            {
                saleId=await NextIdAsync(conn,trans,"Sale","Sale_ID");
                await using var insert=new SqlCommand("INSERT INTO dbo.Sale(Sale_ID,Sale_Date,Final_Price,Payment_Type,Reservation_Expiry,Status,Agent_ID,Customer_ID,Car_ID) VALUES(@Id,@Date,@Price,@Type,NULL,@Status,@Agent,@Customer,@Car)",conn,trans);
                insert.Parameters.AddWithValue("@Id",saleId);insert.Parameters.AddWithValue("@Date",DateTime.Today);
                insert.Parameters.AddWithValue("@Price",finalPrice);insert.Parameters.AddWithValue("@Type",paymentType);insert.Parameters.AddWithValue("@Status",newStatus);
                insert.Parameters.AddWithValue("@Agent",agentId);insert.Parameters.AddWithValue("@Customer",customerId);insert.Parameters.AddWithValue("@Car",carId);
                await insert.ExecuteNonQueryAsync();
            }
            else
            {
                await using var update=new SqlCommand("UPDATE dbo.Sale SET Sale_Date=@Date,Final_Price=@Price,Payment_Type=@Type,Status=@Status,Reservation_Expiry=NULL WHERE Sale_ID=@Id",conn,trans);
                update.Parameters.AddWithValue("@Id",saleId);update.Parameters.AddWithValue("@Date",DateTime.Today);
                update.Parameters.AddWithValue("@Price",finalPrice);update.Parameters.AddWithValue("@Type",paymentType);update.Parameters.AddWithValue("@Status",newStatus);
                await update.ExecuteNonQueryAsync();
            }
            await using (var updateCar=new SqlCommand("UPDATE dbo.Car SET Status='Sold' WHERE Car_ID=@Car",conn,trans))
            { updateCar.Parameters.AddWithValue("@Car",carId);await updateCar.ExecuteNonQueryAsync(); }

            int nextPayment=await NextIdAsync(conn,trans,"Payment","Payment_ID");
            if (paymentType=="Cash")
            {
                var remainder=finalPrice-alreadyPaid;
                if(remainder>0) await AddPaymentAsync(conn,trans,nextPayment++,saleId,"Full payment",remainder,DateTime.Today,DateTime.Today,"Paid");
            }
            else
            {
                if (downPayment>0) await AddPaymentAsync(conn,trans,nextPayment++,saleId,"Down payment",downPayment,DateTime.Today,DateTime.Today,"Paid");
                var balance=finalPrice-alreadyPaid-downPayment;
                var monthly=Math.Round(balance/installments,2,MidpointRounding.AwayFromZero);
                for (int n=0;n<installments;n++)
                {
                    var amount=n==installments-1 ? balance-monthly*(installments-1) : monthly;
                    if (amount<=0) continue;
                    await AddPaymentAsync(conn,trans,nextPayment++,saleId,$"Installment {n+1} of {installments}",amount,null,firstDueDate!.Value.AddMonths(n),"Upcoming");
                }
                if(balance==0)
                {
                    await using var paid=new SqlCommand("UPDATE dbo.Sale SET Status='Completed' WHERE Sale_ID=@Id",conn,trans);
                    paid.Parameters.AddWithValue("@Id",saleId);await paid.ExecuteNonQueryAsync();
                }
            }
            await trans.CommitAsync();
        }
        catch { await trans.RollbackAsync();throw; }
    }

    private static async Task AddPaymentAsync(SqlConnection conn,SqlTransaction trans,int id,int saleId,string purpose,
        decimal amount,DateTime? date,DateTime? due,string status)
    {
        await using var cmd=new SqlCommand("INSERT INTO dbo.Payment(Payment_ID,Payment_Purpose,Amount,Payment_Date,Due_Date,Status,Sale_ID) VALUES(@Id,@Purpose,@Amount,@Date,@Due,@Status,@Sale)",conn,trans);
        cmd.Parameters.AddWithValue("@Id",id);cmd.Parameters.AddWithValue("@Purpose",purpose);cmd.Parameters.AddWithValue("@Amount",amount);
        cmd.Parameters.AddWithValue("@Date",(object?)date??DBNull.Value);cmd.Parameters.AddWithValue("@Due",(object?)due??DBNull.Value);
        cmd.Parameters.AddWithValue("@Status",status);cmd.Parameters.AddWithValue("@Sale",saleId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task RecordPaymentAsync(int agentId,int saleId,int pendingId,decimal amount,string purpose,DateTime paymentDate)
    {
        if(paymentDate.Date>DateTime.Today) throw new InvalidOperationException("Payment date cannot be in the future.");
        await using var conn=new SqlConnection(connectionString);await conn.OpenAsync();
        await using var trans=(SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            decimal price;
            string saleStatus;
            await using(var cmd=new SqlCommand("SELECT Final_Price,Status FROM dbo.Sale WITH (UPDLOCK,HOLDLOCK) WHERE Sale_ID=@Sale AND Agent_ID=@Agent",conn,trans))
            {
                cmd.Parameters.AddWithValue("@Sale",saleId);cmd.Parameters.AddWithValue("@Agent",agentId);
                await using var r=await cmd.ExecuteReaderAsync();
                if(!await r.ReadAsync()) throw new InvalidOperationException("Sale not found for this agent.");
                price=r.GetDecimal(0); saleStatus=r.GetString(1);
            }
            if(saleStatus=="Reserved") throw new InvalidOperationException("Finalize the reservation before recording regular payments.");
            decimal alreadyPaid;
            await using(var cmd=new SqlCommand("SELECT ISNULL(SUM(Amount),0) FROM dbo.Payment WITH (UPDLOCK,HOLDLOCK) WHERE Sale_ID=@Sale AND Status='Paid'",conn,trans))
            {cmd.Parameters.AddWithValue("@Sale",saleId);alreadyPaid=Convert.ToDecimal(await cmd.ExecuteScalarAsync(),CultureInfo.InvariantCulture);}
            if (pendingId>0)
            {
                decimal due;
                await using(var pending=new SqlCommand("SELECT Amount FROM dbo.Payment WITH (UPDLOCK,HOLDLOCK) WHERE Payment_ID=@Id AND Sale_ID=@Sale AND Status IN ('Upcoming','Pending','Overdue')",conn,trans))
                {pending.Parameters.AddWithValue("@Id",pendingId);pending.Parameters.AddWithValue("@Sale",saleId);
                 var result=await pending.ExecuteScalarAsync();
                 if(result is null) throw new InvalidOperationException("That pending payment is no longer available.");
                 due=Convert.ToDecimal(result,CultureInfo.InvariantCulture);}
                if(due>price-alreadyPaid+0.01m) throw new InvalidOperationException("That payment exceeds the remaining balance.");
                await using var update=new SqlCommand("UPDATE dbo.Payment SET Status='Paid',Payment_Date=@Date WHERE Payment_ID=@Id AND Sale_ID=@Sale",conn,trans);
                update.Parameters.AddWithValue("@Date",paymentDate);update.Parameters.AddWithValue("@Id",pendingId);update.Parameters.AddWithValue("@Sale",saleId);
                await update.ExecuteNonQueryAsync();
            }
            else
            {
                if (purpose=="Installment")
                {
                    await using var scheduled=new SqlCommand("SELECT COUNT(*) FROM dbo.Payment WHERE Sale_ID=@Sale AND Status IN ('Upcoming','Pending','Overdue')",conn,trans);
                    scheduled.Parameters.AddWithValue("@Sale",saleId);
                    if (Convert.ToInt32(await scheduled.ExecuteScalarAsync())>0)
                        throw new InvalidOperationException("Please select the scheduled installment instead of creating a duplicate.");
                }
                if(amount<=0 || amount>price-alreadyPaid+0.01m) throw new InvalidOperationException("Enter an amount within the remaining balance.");
                if(string.IsNullOrWhiteSpace(purpose) || purpose.Length>50) throw new InvalidOperationException("Choose a valid payment purpose.");
                var id=await NextIdAsync(conn,trans,"Payment","Payment_ID");
                await AddPaymentAsync(conn,trans,id,saleId,purpose,amount,paymentDate,paymentDate,"Paid");
            }
            await using(var done=new SqlCommand("""
                UPDATE dbo.Sale SET Status='Completed'
                WHERE Sale_ID=@Sale AND Status='Active'
                AND (SELECT ISNULL(SUM(Amount),0) FROM dbo.Payment WHERE Sale_ID=@Sale AND Status='Paid')>=Final_Price
                AND NOT EXISTS (SELECT 1 FROM dbo.Payment WHERE Sale_ID=@Sale AND Status IN ('Upcoming','Pending','Overdue'))
                """,conn,trans))
            { done.Parameters.AddWithValue("@Sale",saleId);await done.ExecuteNonQueryAsync(); }
            await trans.CommitAsync();
        }
        catch { await trans.RollbackAsync();throw; }
    }


    public async Task<(string First, string Last, string Email, string Phone)?> GetAgentProfileAsync(int agentId)
    {
        var rows = await ReadAsync("""
            SELECT u.First_Name, u.Last_Name, u.Email, u.Phone
            FROM dbo.Users u JOIN dbo.Sales_Agent a ON u.User_ID = a.Agent_ID
            WHERE a.Agent_ID=@Agent
            """, r => (Text(r,"First_Name"), Text(r,"Last_Name"), Text(r,"Email"), Text(r,"Phone")), ("@Agent",agentId));
        return rows.Count > 0 ? rows[0] : null;
    }

    public async Task<bool> SaveAgentProfileAsync(int agentId, string first, string last, string email, string phone)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            UPDATE dbo.Users SET First_Name=@First, Last_Name=@Last, Email=@Email, Phone=@Phone
            WHERE User_ID=@Agent AND EXISTS (SELECT 1 FROM dbo.Sales_Agent WHERE Agent_ID=@Agent)
            """, conn);
        cmd.Parameters.AddWithValue("@Agent",agentId);
        cmd.Parameters.AddWithValue("@First",first);
        cmd.Parameters.AddWithValue("@Last",last);
        cmd.Parameters.AddWithValue("@Email",email);
        cmd.Parameters.AddWithValue("@Phone",string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone);
        try { return await cmd.ExecuteNonQueryAsync() == 1; }
        catch (SqlException e) when (e.Number is 2601 or 2627) { return false; }
    }

    public async Task<bool> ChangePasswordAsync(int userId,string currentPassword,string newPassword)
    {
        await using var conn=new SqlConnection(connectionString);await conn.OpenAsync();
        await using var cmd=new SqlCommand("SELECT Username,Password FROM dbo.Users WHERE User_ID=@Id",conn);
        cmd.Parameters.AddWithValue("@Id",userId);
        string username,hash;
        await using (var reader=await cmd.ExecuteReaderAsync())
        {
            if(!await reader.ReadAsync())return false;
            username=reader.GetString(0);hash=reader.GetString(1);
        }
        if(!string.Equals(hash,DatabaseStore.HashPassword(username,currentPassword),StringComparison.OrdinalIgnoreCase))return false;
        await using var save=new SqlCommand("UPDATE dbo.Users SET Password=@Password WHERE User_ID=@Id AND Password=@Old",conn);
        save.Parameters.AddWithValue("@Password",DatabaseStore.HashPassword(username,newPassword));
        save.Parameters.AddWithValue("@Old",hash);save.Parameters.AddWithValue("@Id",userId);
        return await save.ExecuteNonQueryAsync()==1;
    }
}
