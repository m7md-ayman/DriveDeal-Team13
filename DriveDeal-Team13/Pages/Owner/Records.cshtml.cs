using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class RecordsModel : OwnerPageModel
{
    private readonly DatabaseStore store;
    private readonly ILogger<RecordsModel> logger;
    private readonly string connectionString;

    public RecordsModel(DatabaseStore databaseStore, ILogger<RecordsModel> pageLogger, IConfiguration configuration) : base(configuration)
    {
        store = databaseStore;
        logger = pageLogger;
        connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
    }

    [BindProperty(SupportsGet = true)]
    public string Entity { get; set; } = "Customers";

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; } = "";
    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; } = "";
    [BindProperty(SupportsGet = true)]
    public string? BrandId { get; set; } = "";
    [BindProperty(SupportsGet = true)]
    public string? AgentId { get; set; } = "";
    [BindProperty(SupportsGet = true)]
    public string? PaymentType { get; set; } = "";
    [BindProperty(SupportsGet = true)]
    public string? Period { get; set; } = "";
    [BindProperty]
    public int RecordId { get; set; }

    [BindProperty]
    public bool IsEdit { get; set; }

    public bool OpenModal { get; private set; }
    [BindProperty]
    public int? SelectedInquiryId { get; set; }
    public bool OpenInquiryModal { get; private set; }
    public IReadOnlyList<RecordOption> StatusOptions { get; private set; } = new List<RecordOption>();

    [BindProperty]
    public List<string?> Input { get; set; } = new List<string?>();

    [BindProperty]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    public IReadOnlyList<string> Entities { get; } = DatabaseStore.GetRecordTypes();
    public IReadOnlyList<RecordField> Fields { get; private set; } = new List<RecordField>();
    public IReadOnlyList<RecordListItem> Rows { get; private set; } = new List<RecordListItem>();
    public List<OwnerCarCard> CarCards { get; private set; } = new List<OwnerCarCard>();
    public List<OwnerPaymentSale> PaymentDrawerSales { get; private set; } = new List<OwnerPaymentSale>();
    public Dictionary<string, string> InquiryEmails { get; private set; } = new Dictionary<string, string>();
    public Dictionary<string, IReadOnlyList<RecordOption>> Options { get; private set; } = new Dictionary<string, IReadOnlyList<RecordOption>>();
    public Dictionary<string, IReadOnlyList<RecordOption>> DisplayOptions { get; private set; } = new Dictionary<string, IReadOnlyList<RecordOption>>();
    public string? Message { get; private set; }
    public string? Error { get; private set; }

    public void OnGet(int? edit, int? add, int? selected, int? show)
    {
        SelectedInquiryId = show ?? selected;
        if (!Entities.Contains(Entity))
        {
            Entity = "Customers";
        }

        try
        {
            if (edit.HasValue)
            {
                IReadOnlyList<string> values = store.GetRecord(Entity, edit.Value);
                if (values.Count > 0)
                {
                    Input = new List<string?>();
                    foreach (string value in values)
                    {
                        Input.Add(value);
                    }

                    RecordId = edit.Value;
                    IsEdit = true;
                    OpenModal = true;
                }
            }
            else if (add == 1)
            {
                OpenModal = true;
            }

            Load();
            OpenInquiryModal = Entity == "Inquiries" && show.HasValue && Rows.Any(row => row.Key == show.Value.ToString());
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to load {Entity} database records.", Entity);
            SetDatabaseError();
        }
    }

    public IActionResult OnPostSave()
    {
        if (!Entities.Contains(Entity))
        {
            Entity = "Customers";
            SetDatabaseError();
            Load();
            return Page();
        }

        Fields = DatabaseStore.GetRecordFields(Entity);
        List<RecordField> editableFields = new List<RecordField>();
        foreach (RecordField field in Fields)
        {
            if (field.Type != "status")
            {
                editableFields.Add(field);
            }
        }

        if (Input == null || Input.Count != editableFields.Count)
        {
            OpenModal = true;
            ModelState.AddModelError(string.Empty, "The submitted fields did not match this record.");
            Input = new List<string?>();
            Load();
            return Page();
        }

        for (int i = 0; i < editableFields.Count; i++)
        {
            bool phoneCanBeEmpty = Entity == "Customers" && editableFields[i].Name == "Phone";
            if (!editableFields[i].Nullable && string.IsNullOrWhiteSpace(Input[i]) && !phoneCanBeEmpty)
            {
                ModelState.AddModelError("Input[" + i + "]", editableFields[i].Label + " is required.");
            }
        }

        if ((Entity == "Customers" || Entity == "Administrators" || Entity == "Sales agents") && !IsEdit && string.IsNullOrWhiteSpace(Password))
        {
            ModelState.AddModelError(nameof(Password), "Password is required when creating a new account.");
        }

        if (!ModelState.IsValid)
        {
            OpenModal = true;
            Load();
            return Page();
        }

        try
        {
            List<string> values = new List<string>();
            foreach (string? value in Input) values.Add(value ?? "");
            store.SaveRecord(Entity, RecordId, values, Password ?? "", UserId, IsEdit);
            if (IsEdit)
            {
                TempData["Notice"] = "Record updated.";
            }
            else
            {
                TempData["Notice"] = "Record created.";
            }

            return RedirectToPage(new { entity = Entity, search = Search, status = Status, brandId = BrandId, agentId = AgentId, paymentType = PaymentType, period = Period, selected = SelectedInquiryId });
        }
        catch (InvalidOperationException exception)
        {
            OpenModal = true;
            ModelState.AddModelError(string.Empty, exception.Message);
            Load();
            return Page();
        }
        catch
        {
            OpenModal = true;
            ModelState.AddModelError(string.Empty, "The record could not be saved. Check required fields, unique values, and related records.");
            Load();
            return Page();
        }
    }

    public IActionResult OnPostDelete()
    {
        if (!Entities.Contains(Entity))
        {
            return RedirectToPage();
        }

        try
        {
            store.DeleteRecord(Entity, RecordId);
            TempData["Notice"] = "Record deleted.";
        }
        catch
        {
            TempData["RecordError"] = "This record cannot be deleted while another record refers to it.";
        }

        return RedirectToPage(new { entity = Entity, search = Search, status = Status, brandId = BrandId, agentId = AgentId, paymentType = PaymentType, period = Period, selected = SelectedInquiryId });
    }

    public IActionResult OnPostToggleCustomerStatus()
    {
        bool changed = false;
        try
        {
            if (Entity == "Administrators")
            {
                changed = store.ToggleAdminAccountStatus(RecordId, UserId);
            }
            else if (Entity == "Sales agents")
            {
                changed = store.ToggleAgentAccountStatus(RecordId, UserId);
            }
            else if (Entity == "Customers")
            {
                changed = store.ToggleCustomerStatus(RecordId, UserId);
            }

            if (!changed)
            {
                TempData["RecordError"] = "Account status was not changed.";
            }
            else
            {
                TempData["Notice"] = "Account status updated.";
            }
        }
        catch
        {
            TempData["RecordError"] = "Account status could not be changed in Test.";
        }

        string redirectEntity = Entity;
        if (!Entities.Contains(Entity))
        {
            redirectEntity = "Customers";
        }

        return RedirectToPage(new { entity = redirectEntity });
    }

    private void Load()
    {
        Fields = DatabaseStore.GetRecordFields(Entity);
        StatusOptions = LoadStatusOptions();
        Options = new Dictionary<string, IReadOnlyList<RecordOption>>();
        DisplayOptions = new Dictionary<string, IReadOnlyList<RecordOption>>();
        List<string> optionSources = new List<string>();
        foreach (RecordField field in Fields)
        {
            if (field.Options != null && !optionSources.Contains(field.Options))
            {
                optionSources.Add(field.Options);
            }
        }

        if (Entity == "Cars") Options["Brands"] = store.GetRecordOptions("Brands");
        foreach (string source in optionSources)
        {
            Options[source] = store.GetRecordOptions(source);
            DisplayOptions[source] = store.GetRecordOptions(source, source == "Agents");
        }

        if (IsEdit && Options.ContainsKey("Agents") && DisplayOptions.ContainsKey("Agents"))
        {
            List<RecordOption> agentOptions = new List<RecordOption>(Options["Agents"]);
            int inputIndex = 0;
            foreach (RecordField field in Fields)
            {
                if (field.Type == "status")
                {
                    continue;
                }

                if (field.Options == "Agents" && inputIndex < Input.Count)
                {
                    string currentAgentId = Input[inputIndex] ?? "";
                    bool alreadyIncluded = false;
                    foreach (RecordOption option in agentOptions)
                    {
                        if (option.Value == currentAgentId)
                        {
                            alreadyIncluded = true;
                            break;
                        }
                    }

                    if (!alreadyIncluded)
                    {
                        foreach (RecordOption option in DisplayOptions["Agents"])
                        {
                            if (option.Value == currentAgentId)
                            {
                                agentOptions.Add(option);
                                break;
                            }
                        }
                    }
                }

                inputIndex++;
            }

            Options["Agents"] = agentOptions;
        }

        if (Entity == "Brands") Rows = GetBrandRows();
        else Rows = store.GetRecordRows(Entity);
        if (Entity == "Cars" || Entity == "Inquiries" || Entity == "Test drives" || Entity == "Sales") CarCards = LoadCarCards();
        if (!string.IsNullOrWhiteSpace(Search) || !string.IsNullOrWhiteSpace(Status) || !string.IsNullOrWhiteSpace(BrandId) || !string.IsNullOrWhiteSpace(AgentId) || !string.IsNullOrWhiteSpace(PaymentType) || !string.IsNullOrWhiteSpace(Period))
        {
            List<int> selectedIds = GetFilteredIds();
            List<RecordListItem> filteredRows = new List<RecordListItem>();
            foreach (RecordListItem row in Rows)
            {
                int rowId;
                if (int.TryParse(row.Key, out rowId) && selectedIds.Contains(rowId)) filteredRows.Add(row);
            }
            Rows = filteredRows;
        }
        if (Entity == "Cars")
        {
            List<int> rowIds = new List<int>();
            foreach (RecordListItem row in Rows) { int id; if (int.TryParse(row.Key, out id)) rowIds.Add(id); }
            List<OwnerCarCard> filteredCars = new List<OwnerCarCard>();
            foreach (OwnerCarCard car in CarCards) if (rowIds.Contains(car.CarId)) filteredCars.Add(car);
            CarCards = filteredCars;
        }
        if (Entity == "Sales")
        {
            List<int> saleIds = new List<int>();
            foreach (RecordListItem row in Rows) { int saleId; if (int.TryParse(row.Key, out saleId)) saleIds.Add(saleId); }
            PaymentDrawerSales = LoadPaymentDrawerData(saleIds);
        }
        if (Entity == "Inquiries") InquiryEmails = LoadInquiryEmails();
        int editableFieldCount = 0;
        foreach (RecordField field in Fields)
        {
            if (field.Type != "status")
            {
                editableFieldCount++;
            }
        }

        if (Input.Count != editableFieldCount)
        {
            Input = new List<string?>();
            for (int i = 0; i < editableFieldCount; i++)
            {
                Input.Add("");
            }
        }
    }

    private Dictionary<string, string> LoadInquiryEmails()
    {
        Dictionary<string, string> emails = new Dictionary<string, string>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using (var command = new SqlCommand("SELECT Guest_ID,Guest_Email FROM dbo.Guest;", connection))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read()) emails["Guest:" + reader.GetInt32(0)] = reader.IsDBNull(1) ? "_" : reader.GetString(1);
        }
        using (var command = new SqlCommand("SELECT c.Customer_ID,u.Email FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID=c.Customer_ID;", connection))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read()) emails["Customer:" + reader.GetInt32(0)] = reader.IsDBNull(1) ? "_" : reader.GetString(1);
        }
        return emails;
    }
    private IReadOnlyList<RecordOption> LoadStatusOptions()
    {
        string sql = "";
        if (Entity == "Administrators" || Entity == "Sales agents" || Entity == "Customers") sql = "SELECT DISTINCT Account_Status,Account_Status FROM dbo.Users WHERE Account_Status IS NOT NULL ORDER BY 1;";
        else if (Entity == "Cars") sql = "SELECT DISTINCT Status,Status FROM dbo.Car WHERE Status IS NOT NULL ORDER BY 1;";
        else if (Entity == "Inquiries") sql = "SELECT DISTINCT Status,Status FROM dbo.Inquiry WHERE Status IS NOT NULL ORDER BY 1;";
        else if (Entity == "Test drives") sql = "SELECT DISTINCT Status,Status FROM dbo.Test_Drive WHERE Status IS NOT NULL ORDER BY 1;";
        else if (Entity == "Sales") sql = "SELECT DISTINCT Status,Status FROM dbo.Sale WHERE Status IS NOT NULL ORDER BY 1;";
        else if (Entity == "Payments") sql = "SELECT DISTINCT Status,Status FROM dbo.Payment WHERE Status IS NOT NULL ORDER BY 1;";
        if (string.IsNullOrWhiteSpace(sql)) return new List<RecordOption>();

        List<RecordOption> options = new List<RecordOption>();
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            string value = reader.IsDBNull(0) ? "" : reader.GetString(0);
            string label = reader.IsDBNull(1) ? "" : reader.GetString(1);
            options.Add(new RecordOption(value, label));
        }
        return options;
    }

    private List<int> GetFilteredIds()
    {
        List<int> ids = new List<int>();
        string search = "%" + (Search ?? "").Trim() + "%";
        string sql = "";
        if (Entity == "Administrators") sql = "SELECT a.Admin_Id FROM dbo.Admin a JOIN dbo.Users u ON u.User_ID=a.Admin_Id WHERE (@Search='%%' OR u.Username LIKE @Search OR u.Email LIKE @Search OR u.First_Name LIKE @Search OR u.Last_Name LIKE @Search OR CONCAT(u.First_Name,' ',u.Last_Name) LIKE @Search) AND (@Status='' OR u.Account_Status=@Status);";
        else if (Entity == "Sales agents") sql = "SELECT a.Agent_ID FROM dbo.Sales_Agent a JOIN dbo.Users u ON u.User_ID=a.Agent_ID WHERE (@Search='%%' OR u.Username LIKE @Search OR u.Email LIKE @Search OR u.First_Name LIKE @Search OR u.Last_Name LIKE @Search OR CONCAT(u.First_Name,' ',u.Last_Name) LIKE @Search) AND (@Status='' OR u.Account_Status=@Status);";
        else if (Entity == "Customers") sql = "SELECT c.Customer_ID FROM dbo.Customer c JOIN dbo.Users u ON u.User_ID=c.Customer_ID LEFT JOIN dbo.Customer_Assignment ca ON ca.Customer_ID=c.Customer_ID LEFT JOIN dbo.Users a ON a.User_ID=ca.Agent_ID WHERE (@Search='%%' OR u.Username LIKE @Search OR u.Email LIKE @Search OR u.First_Name LIKE @Search OR u.Last_Name LIKE @Search OR CONCAT(u.First_Name,' ',u.Last_Name) LIKE @Search OR a.First_Name LIKE @Search OR a.Last_Name LIKE @Search) AND (@Status='' OR u.Account_Status=@Status);";
        else if (Entity == "Brands") sql = "SELECT b.Brand_ID FROM dbo.Brand b LEFT JOIN dbo.Users u ON u.User_ID=b.Added_By_User_ID WHERE (@Search='%%' OR b.Brand_Name LIKE @Search OR u.First_Name LIKE @Search OR u.Last_Name LIKE @Search OR CONCAT(u.First_Name,' ',u.Last_Name) LIKE @Search);";
        else if (Entity == "Models") sql = "SELECT m.Model_ID FROM dbo.Car_Model m LEFT JOIN dbo.Brand b ON b.Brand_ID=m.Brand_ID WHERE (@Search='%%' OR m.Model_Name LIKE @Search OR m.Body_Type LIKE @Search OR m.Fuel_Type LIKE @Search OR b.Brand_Name LIKE @Search);";
        else if (Entity == "Cars") sql = "SELECT c.Car_ID FROM dbo.Car c LEFT JOIN dbo.Car_Model m ON m.Model_ID=c.Model_ID LEFT JOIN dbo.Brand b ON b.Brand_ID=m.Brand_ID WHERE (@Search='%%' OR c.Chassis_Number LIKE @Search OR c.Plate_Number LIKE @Search OR m.Model_Name LIKE @Search OR b.Brand_Name LIKE @Search) AND (@Status='' OR c.Status=@Status) AND (@BrandId IS NULL OR b.Brand_ID=@BrandId);";
        else if (Entity == "Inquiries") sql = "SELECT i.Inquiry_ID FROM dbo.Inquiry i LEFT JOIN dbo.Guest g ON g.Guest_ID=i.Guest_ID LEFT JOIN dbo.Users u ON u.User_ID=i.Customer_ID LEFT JOIN dbo.Car c ON c.Car_ID=i.Car_ID WHERE (@Search='%%' OR i.Message LIKE @Search OR CAST(i.Inquiry_ID AS VARCHAR(20)) LIKE @Search OR g.Guest_Name LIKE @Search OR g.Guest_Email LIKE @Search OR u.First_Name LIKE @Search OR u.Last_Name LIKE @Search OR u.Email LIKE @Search OR c.Chassis_Number LIKE @Search OR c.Plate_Number LIKE @Search) AND (@Status='' OR i.Status=@Status);";
        else if (Entity == "Test drives") sql = "SELECT t.Test_Drive_ID FROM dbo.Test_Drive t LEFT JOIN dbo.Car c ON c.Car_ID=t.Car_ID LEFT JOIN dbo.Users u ON u.User_ID=t.Customer_ID LEFT JOIN dbo.Users a ON a.User_ID=t.Agent_ID WHERE (@Search='%%' OR CAST(t.Test_Drive_ID AS VARCHAR(20)) LIKE @Search OR c.Chassis_Number LIKE @Search OR c.Plate_Number LIKE @Search OR u.First_Name LIKE @Search OR u.Last_Name LIKE @Search OR u.Email LIKE @Search OR a.First_Name LIKE @Search OR a.Last_Name LIKE @Search) AND (@Status='' OR t.Status=@Status);";
        else if (Entity == "Sales") sql = "SELECT s.Sale_ID FROM dbo.Sale s LEFT JOIN dbo.Car c ON c.Car_ID=s.Car_ID LEFT JOIN dbo.Users u ON u.User_ID=s.Customer_ID LEFT JOIN dbo.Users a ON a.User_ID=s.Agent_ID WHERE (@Search='%%' OR CAST(s.Sale_ID AS VARCHAR(20)) LIKE @Search OR c.Chassis_Number LIKE @Search OR c.Plate_Number LIKE @Search OR u.First_Name LIKE @Search OR u.Last_Name LIKE @Search OR u.Email LIKE @Search OR a.First_Name LIKE @Search OR a.Last_Name LIKE @Search OR s.Payment_Type LIKE @Search) AND (@Status='' OR s.Status=@Status) AND (@AgentId IS NULL OR s.Agent_ID=@AgentId) AND (@PaymentType='' OR s.Payment_Type=@PaymentType) AND (@DateFrom IS NULL OR s.Sale_Date>=@DateFrom);";
        else if (Entity == "Payments") sql = "SELECT p.Payment_ID FROM dbo.Payment p LEFT JOIN dbo.Sale s ON s.Sale_ID=p.Sale_ID LEFT JOIN dbo.Car c ON c.Car_ID=s.Car_ID LEFT JOIN dbo.Users u ON u.User_ID=s.Customer_ID LEFT JOIN dbo.Users a ON a.User_ID=s.Agent_ID WHERE (@Search='%%' OR p.Payment_Purpose LIKE @Search OR CAST(p.Payment_ID AS VARCHAR(20)) LIKE @Search OR CAST(p.Sale_ID AS VARCHAR(20)) LIKE @Search OR c.Chassis_Number LIKE @Search OR c.Plate_Number LIKE @Search OR u.First_Name LIKE @Search OR u.Last_Name LIKE @Search OR u.Email LIKE @Search OR a.First_Name LIKE @Search OR a.Last_Name LIKE @Search) AND (@Status='' OR p.Status=@Status);";
        if (string.IsNullOrWhiteSpace(sql)) return ids;
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Search", SqlDbType.VarChar, 255).Value = search;
        command.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = Status ?? "";
        int brandId;
        object brandValue = int.TryParse(BrandId, out brandId) ? brandId : DBNull.Value;
        command.Parameters.Add("@BrandId", SqlDbType.Int).Value = brandValue;
        int agentId;
        object agentValue = int.TryParse(AgentId, out agentId) ? agentId : DBNull.Value;
        command.Parameters.Add("@AgentId", SqlDbType.Int).Value = agentValue;
        command.Parameters.Add("@PaymentType", SqlDbType.VarChar, 50).Value = PaymentType ?? "";
        DateTime? dateFrom = null;
        if (Period == "Last 30 days") dateFrom = DateTime.Today.AddDays(-30);
        else if (Period == "Last 90 days") dateFrom = DateTime.Today.AddDays(-90);
        else if (Period == "This year") dateFrom = new DateTime(DateTime.Today.Year, 1, 1);
        command.Parameters.Add("@DateFrom", SqlDbType.Date).Value = dateFrom.HasValue ? dateFrom.Value : DBNull.Value;
        using var reader = command.ExecuteReader();
        while (reader.Read()) ids.Add(reader.GetInt32(0));
        return ids;
    }
    private IReadOnlyList<RecordListItem> GetBrandRows()
    {
        const string sql = "SELECT b.Brand_ID,b.Brand_Name,COUNT(DISTINCT m.Model_ID),COUNT(DISTINCT c.Car_ID),CONCAT(u.First_Name,' ',u.Last_Name) FROM dbo.Brand b LEFT JOIN dbo.Car_Model m ON m.Brand_ID=b.Brand_ID LEFT JOIN dbo.Car c ON c.Model_ID=m.Model_ID LEFT JOIN dbo.Users u ON u.User_ID=b.Added_By_User_ID GROUP BY b.Brand_ID,b.Brand_Name,u.First_Name,u.Last_Name ORDER BY b.Brand_Name;";
        List<RecordListItem> brandRows = new List<RecordListItem>();

        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            string brandId = reader.GetInt32(0).ToString(CultureInfo.InvariantCulture);
            string brandName = reader.IsDBNull(1) ? "" : reader.GetString(1);
            string modelCount = reader.GetInt32(2).ToString(CultureInfo.InvariantCulture);
            string carCount = reader.GetInt32(3).ToString(CultureInfo.InvariantCulture);
            string addedBy = reader.IsDBNull(4) ? "" : reader.GetString(4);
            List<string> values = new List<string> { brandName, modelCount, carCount, addedBy };
            brandRows.Add(new RecordListItem(brandId, "", values));
        }

        return brandRows;
    }
}
