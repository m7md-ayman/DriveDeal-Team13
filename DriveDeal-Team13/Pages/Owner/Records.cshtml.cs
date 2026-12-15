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

    [BindProperty(SupportsGet = true)] public string Entity { get; set; } = "Customers";
    [BindProperty] public int RecordId { get; set; }
    [BindProperty] public bool IsEdit { get; set; }
    [BindProperty] public List<string> Input { get; set; } = [];
    [BindProperty, DataType(DataType.Password)] public string Password { get; set; } = "";
    public IReadOnlyList<string> Entities { get; } = DatabaseStore.GetRecordTypes();
    public IReadOnlyList<RecordField> Fields { get; private set; } = [];
    public IReadOnlyList<RecordListItem> Rows { get; private set; } = [];
    public Dictionary<string, IReadOnlyList<RecordOption>> Options { get; private set; } = [];
    public string? Message { get; private set; }
    public string? Error { get; private set; }

    public void OnGet(int? edit)
    {
        if (!Entities.Contains(Entity)) Entity = "Customers";
        try
        {
            Load();
            if (edit.HasValue)
            {
                var values = store.GetRecord(Entity, edit.Value);
                if (values.Count > 0) { Input = values.ToList(); RecordId = edit.Value; IsEdit = true; }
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
        if (!Entities.Contains(Entity)) { Entity = "Customers"; SetDatabaseError(); Load(); return Page(); }
        Fields = DatabaseStore.GetRecordFields(Entity);
        var editableFields = Fields.Where(field => field.Type != "status").ToList();
        if (Input.Count != editableFields.Count) { SetDatabaseError(); Load(); return Page(); }
        for (var i = 0; i < editableFields.Count; i++)
        {
            if (!editableFields[i].Nullable && string.IsNullOrWhiteSpace(Input[i]) && !(Entity == "Customers" && editableFields[i].Name == "Phone"))
                ModelState.AddModelError($"Input[{i}]", $"{editableFields[i].Label} is required.");
        }
        if (Entity == "Customers" && !IsEdit && string.IsNullOrWhiteSpace(Password)) ModelState.AddModelError(nameof(Password), "Password is required for a new customer.");
        if (!ModelState.IsValid) { Load(); return Page(); }
        try
        {
            store.SaveRecord(Entity, RecordId, Input, Password, UserId, IsEdit);
            TempData["Notice"] = IsEdit ? "Record updated." : "Record created.";
            return RedirectToPage(new { entity = Entity });
        }
        catch (InvalidOperationException ex) { ModelState.AddModelError(string.Empty, ex.Message); Load(); return Page(); }
        catch { ModelState.AddModelError(string.Empty, "The record could not be saved. Check required fields, unique values, and related records."); Load(); return Page(); }
    }

    public IActionResult OnPostDelete()
    {
        if (!Entities.Contains(Entity)) return RedirectToPage();
        try
        {
            store.DeleteRecord(Entity, RecordId);
            TempData["Notice"] = "Record deleted.";
        }
        catch { TempData["RecordError"] = "This record cannot be deleted while another record refers to it."; }
        return RedirectToPage(new { entity = Entity });
    }

    public IActionResult OnPostToggleCustomerStatus()
    {
        try
        {
            var changed = Entity switch
            {
                "Administrators" => store.ToggleAdminAccountStatus(RecordId, UserId),
                "Sales agents" => store.ToggleAgentAccountStatus(RecordId, UserId),
                "Customers" => store.ToggleCustomerStatus(RecordId, UserId),
                _ => false
            };
            if (!changed) TempData["RecordError"] = "Account status was not changed.";
            else TempData["Notice"] = "Account status updated.";
        }
        catch { TempData["RecordError"] = "Account status could not be changed in Test."; }
        return RedirectToPage(new { entity = Entities.Contains(Entity) ? Entity : "Customers" });
    }

    private void Load()
    {
        Fields = DatabaseStore.GetRecordFields(Entity);
        var optionSources = Fields.Where(field => field.Options is not null).Select(field => field.Options!).Distinct().ToList();
        foreach (var source in optionSources) Options[source] = store.GetRecordOptions(source);
        Rows = store.GetRecordRows(Entity);
        if (Input.Count != Fields.Count(field => field.Type != "status")) Input = Enumerable.Repeat("", Fields.Count(field => field.Type != "status")).ToList();
    }
}
