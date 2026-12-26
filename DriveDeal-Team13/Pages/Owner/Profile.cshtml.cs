using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Cryptography;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class ProfileModel : OwnerPageModel
{
    private readonly DatabaseStore store;
    private readonly string connectionString;

    public ProfileModel(DatabaseStore databaseStore, IConfiguration configuration) : base(configuration)
    {
        store = databaseStore;
        connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
    }

    [BindProperty, Required, StringLength(50)]
    public string FirstName { get; set; } = "";

    [BindProperty, Required, StringLength(50)]
    public string LastName { get; set; } = "";

    [BindProperty, Required, EmailAddress, StringLength(255)]
    public string Email { get; set; } = "";

    [BindProperty, Phone, StringLength(20)]
    public string Phone { get; set; } = "";

    [BindProperty, DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [BindProperty, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = "";

    [BindProperty, DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    public string AccountStatus { get; private set; } = "";

    public void OnGet()
    {
        Load();
    }

    public IActionResult OnPostSave()
    {
        return OnPostUpdateProfile();
    }

    public IActionResult OnPostUpdateProfile()
    {
        ModelState.Remove(nameof(CurrentPassword));
        ModelState.Remove(nameof(NewPassword));
        ModelState.Remove(nameof(ConfirmPassword));
        if (!ModelState.IsValid)
        {
            LoadStatus();
            return Page();
        }
        try
        {
            bool saved = store.UpdateProfile(UserId, FirstName.Trim(), LastName.Trim(), Email.Trim(), Phone);
            if (!saved)
            {
                ModelState.AddModelError(nameof(Email), "That email address is already assigned to an account.");
                LoadStatus();
                return Page();
            }
            HttpContext.Session.SetString("UserName", FirstName.Trim() + " " + LastName.Trim());
            TempData["Notice"] = "Your profile details have been saved.";
            return RedirectToPage();
        }
        catch
        {
            SetDatabaseError();
            LoadStatus();
            return Page();
        }
    }

    public IActionResult OnPostChangePassword()
    {
        ModelState.Remove(nameof(FirstName));
        ModelState.Remove(nameof(LastName));
        ModelState.Remove(nameof(Email));
        ModelState.Remove(nameof(Phone));
        bool valid = true;
        if (string.IsNullOrWhiteSpace(CurrentPassword))
        {
            ModelState.AddModelError(nameof(CurrentPassword), "Enter your current password.");
            valid = false;
        }
        if (string.IsNullOrWhiteSpace(NewPassword) || NewPassword.Length < 8)
        {
            ModelState.AddModelError(nameof(NewPassword), "Use at least 8 characters for the new password.");
            valid = false;
        }
        if (NewPassword != ConfirmPassword)
        {
            ModelState.AddModelError(nameof(ConfirmPassword), "The passwords do not match.");
            valid = false;
        }
        if (!valid)
        {
            LoadContactFields();
            return Page();
        }
        try
        {
            string username = "";
            string storedPassword = "";
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (var command = new SqlCommand("SELECT Username,Password FROM dbo.Users WHERE User_ID=@UserId;", connection))
                {
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = UserId;
                    using var reader = command.ExecuteReader();
                    if (!reader.Read())
                    {
                        SetDatabaseError();
                        LoadContactFields();
                        return Page();
                    }
                    username = reader.GetString(0);
                    storedPassword = reader.GetString(1);
                }
                bool passwordMatches = false;
                try
                {
                    byte[] entered = Convert.FromHexString(DatabaseStore.HashPassword(username, CurrentPassword));
                    byte[] saved = Convert.FromHexString(storedPassword);
                    passwordMatches = CryptographicOperations.FixedTimeEquals(entered, saved);
                }
                catch (FormatException)
                {
                    passwordMatches = false;
                }
                if (!passwordMatches)
                {
                    ModelState.AddModelError(nameof(CurrentPassword), "The current password is incorrect.");
                    LoadContactFields();
                    return Page();
                }
                using var update = new SqlCommand("UPDATE dbo.Users SET Password=@Password WHERE User_ID=@UserId;", connection);
                update.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value = DatabaseStore.HashPassword(username, NewPassword);
                update.Parameters.Add("@UserId", SqlDbType.Int).Value = UserId;
                update.ExecuteNonQuery();
            }
            TempData["Notice"] = "Your password has been updated.";
            return RedirectToPage();
        }
        catch
        {
            SetDatabaseError();
            LoadContactFields();
            return Page();
        }
    }

    private void Load()
    {
        LoadContactFields();
        LoadStatus();
    }

    private void LoadContactFields()
    {
        try
        {
            var profile = store.GetProfile(UserId);
            if (profile == null)
            {
                SetDatabaseError();
                return;
            }
            FirstName = profile.Value.First;
            LastName = profile.Value.Last;
            Email = profile.Value.Email;
            Phone = profile.Value.Phone ?? "";
            AccountStatus = profile.Value.Status;
        }
        catch
        {
            SetDatabaseError();
        }
    }

    private void LoadStatus()
    {
        try
        {
            var profile = store.GetProfile(UserId);
            AccountStatus = profile == null ? "" : profile.Value.Status;
        }
        catch
        {
            SetDatabaseError();
        }
    }
}
