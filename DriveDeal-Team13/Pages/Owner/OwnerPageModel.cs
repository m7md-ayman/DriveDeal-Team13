using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class OwnerPaymentRow
{
    public string Purpose { get; set; } = "_";
    public decimal Amount { get; set; }
    public DateTime? PaymentDate { get; set; }
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = "_";
}

public sealed class OwnerCarCard
{
    public int CarId { get; set; }
    public int Year { get; set; }
    public string Brand { get; set; } = "_";
    public string Model { get; set; } = "_";
    public string Color { get; set; } = "_";
    public string Plate { get; set; } = "_";
    public string Chassis { get; set; } = "_";
    public string Status { get; set; } = "_";
    public string Transmission { get; set; } = "_";
    public int Mileage { get; set; }
    public decimal AskingPrice { get; set; }
    public int InspectionCount { get; set; }
    public string ImagePath { get; set; } = "/images/cars/car-0.webp";
    public string Label { get { return Year + " " + Brand + " " + Model; } }
}
public sealed class OwnerPaymentSale
{
    public int SaleId { get; set; }
    public int CarId { get; set; }
    public int Year { get; set; }
    public string Brand { get; set; } = "_";
    public string Model { get; set; } = "_";
    public string Color { get; set; } = "_";
    public int Mileage { get; set; }
    public string ImagePath { get; set; } = "/images/cars/car-0.webp";
    public string Customer { get; set; } = "_";
    public string Agent { get; set; } = "_";
    public string PaymentType { get; set; } = "_";
    public decimal Price { get; set; }
    public string Status { get; set; } = "_";
    public decimal Paid { get; set; }
    public decimal Remaining { get; set; }
    public List<OwnerPaymentRow> Payments { get; set; } = new List<OwnerPaymentRow>();

    public string CarLabel
    {
        get { return Year + " " + Brand + " " + Model; }
    }
}

public abstract class OwnerPageModel : PageModel
{
    private readonly string connectionString;

    protected OwnerPageModel(IConfiguration configuration)
    {
        connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
    }

    public string OwnerName
    {
        get
        {
            string? ownerName = HttpContext.Session.GetString("UserName");
            if (ownerName == null) return "";
            return ownerName;
        }
    }

    public string AccountRole
    {
        get
        {
            string? role = HttpContext.Session.GetString("UserRole");
            if (role == null) return "Owner";
            return role;
        }
    }

    public int UserId
    {
        get
        {
            int id;
            if (int.TryParse(HttpContext.Session.GetString("UserId"), out id)) return id;
            return 0;
        }
    }

    public string? DatabaseError { get; protected set; }

    protected string GetCarImagePath(int carId, string? brand, string? model)
    {
        int imageNumber = -1;
        string brandName = (brand ?? "").Trim();
        string modelName = (model ?? "").Trim();
        if (brandName.Equals("Toyota", StringComparison.OrdinalIgnoreCase) && modelName.Equals("Corolla", StringComparison.OrdinalIgnoreCase)) imageNumber = 0;
        else if (brandName.Equals("Jeep", StringComparison.OrdinalIgnoreCase) && modelName.Equals("Compass", StringComparison.OrdinalIgnoreCase)) imageNumber = 1;
        else if (brandName.Equals("Hyundai", StringComparison.OrdinalIgnoreCase) && modelName.Equals("Elantra", StringComparison.OrdinalIgnoreCase)) imageNumber = 2;
        else if (brandName.Equals("Peugeot", StringComparison.OrdinalIgnoreCase) && modelName.Equals("301", StringComparison.OrdinalIgnoreCase)) imageNumber = 3;
        else if (brandName.Equals("Ford", StringComparison.OrdinalIgnoreCase) && modelName.Equals("Escape", StringComparison.OrdinalIgnoreCase)) imageNumber = 4;
        else if (brandName.Equals("Toyota", StringComparison.OrdinalIgnoreCase) && modelName.Equals("Yaris", StringComparison.OrdinalIgnoreCase)) imageNumber = 5;
        else imageNumber = Math.Abs(carId % 6);
        return "/images/cars/car-" + imageNumber + ".webp";
    }

    protected List<OwnerPaymentSale> LoadPaymentDrawerData(List<int> saleIds)
    {
        List<OwnerPaymentSale> sales = new List<OwnerPaymentSale>();
        if (saleIds.Count == 0) return sales;

        using var connection = new SqlConnection(connectionString);
        connection.Open();
        string saleParameters = AddIdParameters(saleIds, "sale", null);
        string saleSql = "SELECT Sale_ID,Car_ID,Customer_ID,Agent_ID,Final_Price,Payment_Type,Status FROM dbo.Sale WHERE Sale_ID IN (" + saleParameters + ");";
        Dictionary<int, OwnerPaymentSale> saleLookup = new Dictionary<int, OwnerPaymentSale>();
        Dictionary<int, int> customerIds = new Dictionary<int, int>();
        Dictionary<int, int> agentIds = new Dictionary<int, int>();
        Dictionary<int, int> carIds = new Dictionary<int, int>();
        using (var command = new SqlCommand(saleSql, connection))
        {
            AddIdParameters(saleIds, "sale", command);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                OwnerPaymentSale sale = new OwnerPaymentSale();
                sale.SaleId = reader.GetInt32(0);
                sale.CarId = reader.GetInt32(1);
                customerIds[sale.SaleId] = reader.GetInt32(2);
                agentIds[sale.SaleId] = reader.GetInt32(3);
                sale.Price = reader.GetDecimal(4);
                sale.PaymentType = reader.IsDBNull(5) ? "_" : reader.GetString(5);
                sale.Status = reader.IsDBNull(6) ? "_" : reader.GetString(6);
                saleLookup[sale.SaleId] = sale;
                carIds[sale.SaleId] = sale.CarId;
            }
        }

        List<int> distinctCars = new List<int>();
        foreach (int carId in carIds.Values) if (!distinctCars.Contains(carId)) distinctCars.Add(carId);
        if (distinctCars.Count > 0)
        {
            string carParameters = AddIdParameters(distinctCars, "car", null);
            string carSql = "SELECT c.Car_ID,c.Manufacturing_Year,b.Brand_Name,m.Model_Name,c.Color,c.Mileage FROM dbo.Car c LEFT JOIN dbo.Car_Model m ON m.Model_ID=c.Model_ID LEFT JOIN dbo.Brand b ON b.Brand_ID=m.Brand_ID WHERE c.Car_ID IN (" + carParameters + ");";
            using var carCommand = new SqlCommand(carSql, connection);
            AddIdParameters(distinctCars, "car", carCommand);
            using var carReader = carCommand.ExecuteReader();
            while (carReader.Read())
            {
                int carId = carReader.GetInt32(0);
                foreach (OwnerPaymentSale sale in sales) { }
                foreach (OwnerPaymentSale sale in saleLookup.Values)
                {
                    if (sale.CarId != carId) continue;
                    sale.Year = carReader.GetInt32(1);
                    sale.Brand = carReader.IsDBNull(2) || string.IsNullOrWhiteSpace(carReader.GetString(2)) ? "_" : carReader.GetString(2);
                    sale.Model = carReader.IsDBNull(3) || string.IsNullOrWhiteSpace(carReader.GetString(3)) ? "_" : carReader.GetString(3);
                    sale.Color = carReader.IsDBNull(4) || string.IsNullOrWhiteSpace(carReader.GetString(4)) ? "_" : carReader.GetString(4);
                    sale.Mileage = carReader.IsDBNull(5) ? 0 : carReader.GetInt32(5);
                    sale.ImagePath = GetCarImagePath(carId, sale.Brand, sale.Model);
                }
            }
        }

        List<int> userIds = new List<int>();
        foreach (int id in customerIds.Values) if (!userIds.Contains(id)) userIds.Add(id);
        foreach (int id in agentIds.Values) if (!userIds.Contains(id)) userIds.Add(id);
        Dictionary<int, string> userNames = new Dictionary<int, string>();
        if (userIds.Count > 0)
        {
            string userParameters = AddIdParameters(userIds, "user", null);
            using var userCommand = new SqlCommand("SELECT User_ID,First_Name,Last_Name FROM dbo.Users WHERE User_ID IN (" + userParameters + ");", connection);
            AddIdParameters(userIds, "user", userCommand);
            using var userReader = userCommand.ExecuteReader();
            while (userReader.Read())
            {
                string first = userReader.IsDBNull(1) ? "" : userReader.GetString(1);
                string last = userReader.IsDBNull(2) ? "" : userReader.GetString(2);
                userNames[userReader.GetInt32(0)] = (first + " " + last).Trim();
            }
        }

        foreach (OwnerPaymentSale sale in saleLookup.Values)
        {
            int customerId = customerIds[sale.SaleId];
            int agentId = agentIds[sale.SaleId];
            if (userNames.ContainsKey(customerId) && !string.IsNullOrWhiteSpace(userNames[customerId])) sale.Customer = userNames[customerId];
            if (userNames.ContainsKey(agentId) && !string.IsNullOrWhiteSpace(userNames[agentId])) sale.Agent = userNames[agentId];
        }

        string paymentParameters = AddIdParameters(saleIds, "paymentSale", null);
        using (var paymentCommand = new SqlCommand("SELECT Sale_ID,Payment_Purpose,Amount,Payment_Date,Due_Date,Status FROM dbo.Payment WHERE Sale_ID IN (" + paymentParameters + ") ORDER BY Sale_ID,Due_Date,Payment_ID;", connection))
        {
            AddIdParameters(saleIds, "paymentSale", paymentCommand);
            using var paymentReader = paymentCommand.ExecuteReader();
            while (paymentReader.Read())
            {
                int saleId = paymentReader.GetInt32(0);
                if (!saleLookup.ContainsKey(saleId)) continue;
                OwnerPaymentRow payment = new OwnerPaymentRow();
                payment.Purpose = paymentReader.IsDBNull(1) || string.IsNullOrWhiteSpace(paymentReader.GetString(1)) ? "_" : paymentReader.GetString(1);
                payment.Amount = paymentReader.GetDecimal(2);
                if (!paymentReader.IsDBNull(3)) payment.PaymentDate = paymentReader.GetDateTime(3);
                if (!paymentReader.IsDBNull(4)) payment.DueDate = paymentReader.GetDateTime(4);
                payment.Status = paymentReader.IsDBNull(5) || string.IsNullOrWhiteSpace(paymentReader.GetString(5)) ? "_" : paymentReader.GetString(5);
                OwnerPaymentSale sale = saleLookup[saleId];
                sale.Payments.Add(payment);
                if (payment.Status == "Paid") sale.Paid += payment.Amount;
            }
        }

        foreach (OwnerPaymentSale sale in saleLookup.Values)
        {
            sale.Remaining = sale.Price - sale.Paid;
            if (sale.Remaining < 0) sale.Remaining = 0;
            sales.Add(sale);
        }
        return sales;
    }

    private static string AddIdParameters(List<int> ids, string prefix, SqlCommand? command)
    {
        List<string> names = new List<string>();
        for (int i = 0; i < ids.Count; i++)
        {
            string name = "@" + prefix + i;
            names.Add(name);
            if (command != null) command.Parameters.Add(name, SqlDbType.Int).Value = ids[i];
        }
        return string.Join(",", names);
    }

    protected List<OwnerCarCard> LoadCarCards()
    {
        List<OwnerCarCard> cars = new List<OwnerCarCard>();
        Dictionary<int, int> checks = new Dictionary<int, int>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        const string carSql = "SELECT c.Car_ID,c.Manufacturing_Year,b.Brand_Name,m.Model_Name,c.Color,c.Plate_Number,c.Chassis_Number,c.Status,c.Transmission,c.Mileage,c.Asking_Price FROM dbo.Car c LEFT JOIN dbo.Car_Model m ON m.Model_ID=c.Model_ID LEFT JOIN dbo.Brand b ON b.Brand_ID=m.Brand_ID ORDER BY c.Car_ID;";
        using (var command = new SqlCommand(carSql, connection))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                OwnerCarCard car = new OwnerCarCard();
                car.CarId = reader.GetInt32(0);
                car.Year = reader.GetInt32(1);
                car.Brand = reader.IsDBNull(2) || string.IsNullOrWhiteSpace(reader.GetString(2)) ? "_" : reader.GetString(2);
                car.Model = reader.IsDBNull(3) || string.IsNullOrWhiteSpace(reader.GetString(3)) ? "_" : reader.GetString(3);
                car.Color = reader.IsDBNull(4) || string.IsNullOrWhiteSpace(reader.GetString(4)) ? "_" : reader.GetString(4);
                car.Plate = reader.IsDBNull(5) || string.IsNullOrWhiteSpace(reader.GetString(5)) ? "_" : reader.GetString(5);
                car.Chassis = reader.IsDBNull(6) || string.IsNullOrWhiteSpace(reader.GetString(6)) ? "_" : reader.GetString(6);
                car.Status = reader.IsDBNull(7) || string.IsNullOrWhiteSpace(reader.GetString(7)) ? "_" : reader.GetString(7);
                car.Transmission = reader.IsDBNull(8) || string.IsNullOrWhiteSpace(reader.GetString(8)) ? "_" : reader.GetString(8);
                car.Mileage = reader.IsDBNull(9) ? 0 : reader.GetInt32(9);
                car.AskingPrice = reader.IsDBNull(10) ? 0 : reader.GetDecimal(10);
                car.ImagePath = GetCarImagePath(car.CarId, car.Brand, car.Model);
                cars.Add(car);
            }
        }
        const string inspectionSql = "SELECT Car_ID,COUNT(*) FROM dbo.Inspection_Item GROUP BY Car_ID;";
        using (var command = new SqlCommand(inspectionSql, connection))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read()) checks[reader.GetInt32(0)] = reader.GetInt32(1);
        }
        foreach (OwnerCarCard car in cars) if (checks.ContainsKey(car.CarId)) car.InspectionCount = checks[car.CarId];
        return cars;
    }
    protected void SetDatabaseError()
    {
        DatabaseError = "DriveDeal could not read or save data in the Test database. Check that SQL Server is running and the connection settings are correct, then try again.";
    }

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (context.HttpContext.Session.GetString("UserRole") != "Owner" || UserId <= 0) context.Result = new RedirectToPageResult("/Login");
        base.OnPageHandlerExecuting(context);
    }
}
