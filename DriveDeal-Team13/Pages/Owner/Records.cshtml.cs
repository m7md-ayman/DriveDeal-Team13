using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class RecordsModel : OwnerPageModel
{
    private readonly DatabaseStore store;
    private readonly ILogger<RecordsModel> logger;

    public RecordsModel(DatabaseStore databaseStore, ILogger<RecordsModel> pageLogger)
    {
        store = databaseStore;
        logger = pageLogger;
    }

    [BindProperty(SupportsGet = true)]
    public string Entity { get; set; } = "Customers";

    [BindProperty]
    public int RecordId { get; set; }

    [BindProperty]
    public bool IsEdit { get; set; }

    [BindProperty]
    public List<string> Input { get; set; } = new List<string>();

    [BindProperty]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public IReadOnlyList<string> Entities { get; } = DatabaseStore.GetRecordTypes();
    public IReadOnlyList<RecordField> Fields { get; private set; } = new List<RecordField>();
    public IReadOnlyList<RecordListItem> Rows { get; private set; } = new List<RecordListItem>();
    public Dictionary<string, IReadOnlyList<RecordOption>> Options { get; private set; } = new Dictionary<string, IReadOnlyList<RecordOption>>();
    public string? Message { get; private set; }
    public string? Error { get; private set; }

    public void OnGet(int? edit)
    {
        if (!Entities.Contains(Entity))
        {
            Entity = "Customers";
        }

        try
        {
            Load();
            if (edit.HasValue)
            {
                IReadOnlyList<string> values = store.GetRecord(Entity, edit.Value);
                if (values.Count > 0)
                {
                    Input = new List<string>();
                    foreach (string value in values)
                    {
                        Input.Add(value);
                    }

                    RecordId = edit.Value;
                    IsEdit = true;
                }
            }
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

        if (Input.Count != editableFields.Count)
        {
            SetDatabaseError();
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

        if (Entity == "Customers" && !IsEdit && string.IsNullOrWhiteSpace(Password))
        {
            ModelState.AddModelError(nameof(Password), "Password is required for a new customer.");
        }

        if (!ModelState.IsValid)
        {
            Load();
            return Page();
        }

        try
        {
            store.SaveRecord(Entity, RecordId, Input, Password, UserId, IsEdit);
            if (IsEdit)
            {
                TempData["Notice"] = "Record updated.";
            }
            else
            {
                TempData["Notice"] = "Record created.";
            }

            return RedirectToPage(new { entity = Entity });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            Load();
            return Page();
        }
        catch
        {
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

        return RedirectToPage(new { entity = Entity });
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
        List<string> optionSources = new List<string>();
        foreach (RecordField field in Fields)
        {
            if (field.Options != null && !optionSources.Contains(field.Options))
            {
                optionSources.Add(field.Options);
            }
        }

        foreach (string source in optionSources)
        {
            Options[source] = store.GetRecordOptions(source);
        }

        Rows = store.GetRecordRows(Entity);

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
            Input = new List<string>();
            for (int i = 0; i < editableFieldCount; i++)
            {
                Input.Add("");
            }
        }
    }
}