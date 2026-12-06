using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class RecordsModel(DatabaseStore store) : OwnerPageModel
{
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

    public async Task OnGetAsync(int? edit, CancellationToken cancellationToken)
    {
        if (!Entities.Contains(Entity)) Entity = "Customers";
        try
        {
            await LoadAsync(cancellationToken);
            if (edit.HasValue)
            {
                var values = await store.GetRecordAsync(Entity, edit.Value, cancellationToken);
                if (values.Count > 0) { Input = values.ToList(); RecordId = edit.Value; IsEdit = true; }
            }
        }
        catch { SetDatabaseError(); }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (!Entities.Contains(Entity)) { Entity = "Customers"; SetDatabaseError(); await LoadAsync(cancellationToken); return Page(); }
        Fields = DatabaseStore.GetRecordFields(Entity);
        var editableFields = Fields.Where(field => field.Type != "status").ToList();
        if (Input.Count != editableFields.Count) { SetDatabaseError(); await LoadAsync(cancellationToken); return Page(); }
        for (var i = 0; i < editableFields.Count; i++)
        {
            if (!editableFields[i].Nullable && string.IsNullOrWhiteSpace(Input[i]) && !(Entity == "Customers" && editableFields[i].Name == "Phone"))
                ModelState.AddModelError($"Input[{i}]", $"{editableFields[i].Label} is required.");
        }
        if (Entity == "Customers" && !IsEdit && string.IsNullOrWhiteSpace(Password)) ModelState.AddModelError(nameof(Password), "Password is required for a new customer.");
        if (!ModelState.IsValid) { await LoadAsync(cancellationToken); return Page(); }
        try
        {
            await store.SaveRecordAsync(Entity, RecordId, Input, Password, UserId, IsEdit, cancellationToken);
            TempData["Notice"] = IsEdit ? "Record updated." : "Record created.";
            return RedirectToPage(new { entity = Entity });
        }
        catch (InvalidOperationException ex) { ModelState.AddModelError(string.Empty, ex.Message); await LoadAsync(cancellationToken); return Page(); }
        catch { ModelState.AddModelError(string.Empty, "The record could not be saved. Check required fields, unique values, and related records."); await LoadAsync(cancellationToken); return Page(); }
    }

    public async Task<IActionResult> OnPostDeleteAsync(CancellationToken cancellationToken)
    {
        if (!Entities.Contains(Entity)) return RedirectToPage();
        try
        {
            await store.DeleteRecordAsync(Entity, RecordId, cancellationToken);
            TempData["Notice"] = "Record deleted.";
        }
        catch { TempData["RecordError"] = "This record cannot be deleted while another record refers to it."; }
        return RedirectToPage(new { entity = Entity });
    }

    public async Task<IActionResult> OnPostToggleCustomerStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            var changed = Entity switch
            {
                "Administrators" => await store.ToggleAdminAccountStatusAsync(RecordId, UserId, cancellationToken),
                "Sales agents" => await store.ToggleAgentAccountStatusAsync(RecordId, UserId, cancellationToken),
                "Customers" => await store.ToggleCustomerStatusAsync(RecordId, UserId, cancellationToken),
                _ => false
            };
            if (!changed) TempData["RecordError"] = "Account status was not changed.";
            else TempData["Notice"] = "Account status updated.";
        }
        catch { TempData["RecordError"] = "Account status could not be changed in Test."; }
        return RedirectToPage(new { entity = Entities.Contains(Entity) ? Entity : "Customers" });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Fields = DatabaseStore.GetRecordFields(Entity);
        var optionSources = Fields.Where(field => field.Options is not null).Select(field => field.Options!).Distinct().ToList();
        foreach (var source in optionSources) Options[source] = await store.GetRecordOptionsAsync(source, cancellationToken);
        Rows = await store.GetRecordRowsAsync(Entity, cancellationToken);
        if (Input.Count != Fields.Count(field => field.Type != "status")) Input = Enumerable.Repeat("", Fields.Count(field => field.Type != "status")).ToList();
    }
}
