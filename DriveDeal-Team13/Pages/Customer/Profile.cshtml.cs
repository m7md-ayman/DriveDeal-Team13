using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using DriveDeal_Team13.Models;

namespace DriveDeal_Team13.Pages.Customer;

public class ProfileModel : PageModel
{
    private readonly IConfiguration _configuration;

    public ProfileModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [BindProperty] public string FirstName { get; set; } = string.Empty;
    [BindProperty] public string LastName { get; set; } = string.Empty;
    [BindProperty] public string Username { get; set; } = string.Empty;
    [BindProperty] public string Email { get; set; } = string.Empty;
    [BindProperty] public string? Phone { get; set; }
    [BindProperty] public string? CurrentPassword { get; set; }
    [BindProperty] public string? NewPassword { get; set; }
    [BindProperty] public string? ConfirmPassword { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string AssignedAgentName { get; set; } = string.Empty;
    public string AssignedAdminName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        var auth = await LoadProfileAsync();
        if (auth != null) return auth;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (role != "Customer" || !int.TryParse(HttpContext.Session.GetString("UserId"), out var userId))
        {
            return RedirectToPage("/Login");
        }

        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName) ||
            string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Email))
        {
            ModelState.AddModelError("", "First name, last name, username, and email are required.");
            await LoadProfileAsync(userId);
            return Page();
        }

        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await conn.OpenAsync();

        string currentUsername;
        string currentStoredHash;
        const string currentUserSql = "SELECT Username, Password FROM dbo.Users WHERE User_ID = @UserId AND Account_Status = 'Active'";
        await using (var currentUserCmd = new SqlCommand(currentUserSql, conn))
        {
            currentUserCmd.Parameters.AddWithValue("@UserId", userId);
            await using var reader = await currentUserCmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return RedirectToPage("/Login");
            }
            currentUsername = reader.GetString(0);
            currentStoredHash = reader.GetString(1);
        }

        var usernameChanged = !string.Equals(currentUsername, Username.Trim(), StringComparison.Ordinal);

        if (!string.IsNullOrWhiteSpace(NewPassword))
        {
            if (NewPassword != ConfirmPassword)
            {
                ModelState.AddModelError("", "New password and confirmation password do not match.");
                await LoadProfileAsync(userId);
                return Page();
            }

            if (string.IsNullOrWhiteSpace(CurrentPassword))
            {
                ModelState.AddModelError("", "Current password is required to change password.");
                await LoadProfileAsync(userId);
                return Page();
            }
        }

        if (usernameChanged && string.IsNullOrWhiteSpace(CurrentPassword))
        {
            ModelState.AddModelError("", "Current password is required to change username.");
            await LoadProfileAsync(userId);
            return Page();
        }

        if (!string.IsNullOrWhiteSpace(CurrentPassword))
        {
            var currentHash = DatabaseStore.HashPassword(currentUsername, CurrentPassword);
            if (!string.Equals(currentHash, currentStoredHash, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("", "Current password is incorrect.");
                await LoadProfileAsync(userId);
                return Page();
            }
        }

        try
        {
            var passwordToStore = currentStoredHash;
            if (!string.IsNullOrWhiteSpace(NewPassword))
            {
                passwordToStore = DatabaseStore.HashPassword(Username.Trim(), NewPassword!);
            }
            else if (usernameChanged && !string.IsNullOrWhiteSpace(CurrentPassword))
            {
                passwordToStore = DatabaseStore.HashPassword(Username.Trim(), CurrentPassword!);
            }

            const string updateUserSql = @"
                UPDATE dbo.Users
                SET First_Name = @FirstName, Last_Name = @LastName, Username = @Username, Email = @Email, Phone = @Phone, Password = @Password
                WHERE User_ID = @UserId AND Account_Status = 'Active'";

            await using (var updateUserCommand = new SqlCommand(updateUserSql, conn))
            {
                updateUserCommand.Parameters.AddWithValue("@UserId", userId);
                updateUserCommand.Parameters.AddWithValue("@FirstName", FirstName.Trim());
                updateUserCommand.Parameters.AddWithValue("@LastName", LastName.Trim());
                updateUserCommand.Parameters.AddWithValue("@Username", Username.Trim());
                updateUserCommand.Parameters.AddWithValue("@Email", Email.Trim());
                updateUserCommand.Parameters.AddWithValue("@Phone", (object?)Phone?.Trim() ?? DBNull.Value);
                updateUserCommand.Parameters.AddWithValue("@Password", passwordToStore);
                await updateUserCommand.ExecuteNonQueryAsync();
            }

            HttpContext.Session.SetString("UserName", $"{FirstName.Trim()} {LastName.Trim()}".Trim());
            HttpContext.Session.SetString("Username", Username.Trim());
            Message = "Profile updated successfully!";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            ModelState.AddModelError("", "That username or email is already in use.");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error updating profile: {ex.Message}");
        }

        await LoadProfileAsync(userId);
        return Page();
    }

    private async Task<IActionResult?> LoadProfileAsync(int? knownUserId = null)
    {
        int userId;
        if (knownUserId.HasValue)
        {
            userId = knownUserId.Value;
        }
        else
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role != "Customer" || !int.TryParse(HttpContext.Session.GetString("UserId"), out userId))
            {
                return RedirectToPage("/Login");
            }
        }

        await using var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        await connection.OpenAsync();

        const string profileSql = @"
            SELECT c.Customer_ID, u.First_Name, u.Last_Name, u.Username, u.Email, u.Phone,
                   sa.First_Name AS Agent_First, sa.Last_Name AS Agent_Last,
                   adm.First_Name AS Admin_First, adm.Last_Name AS Admin_Last
            FROM dbo.Customer c
            JOIN dbo.Users u ON u.User_ID = c.Customer_ID
            LEFT JOIN dbo.Customer_Assignment ca ON ca.Customer_ID = c.Customer_ID
            LEFT JOIN dbo.Users sa ON sa.User_ID = ca.Agent_ID
            LEFT JOIN dbo.Users adm ON adm.User_ID = c.Created_By_User_ID
            WHERE c.Customer_ID = @CustomerId AND u.Account_Status = 'Active'";

        await using var profileCommand = new SqlCommand(profileSql, connection);
        profileCommand.Parameters.AddWithValue("@CustomerId", userId);

        await using var profileReader = await profileCommand.ExecuteReaderAsync();
        if (!await profileReader.ReadAsync())
        {
            return RedirectToPage("/Login");
        }

        CustomerId = profileReader.GetInt32(0);
        FirstName = profileReader.GetString(1);
        LastName = profileReader.GetString(2);
        Username = profileReader.GetString(3);
        Email = profileReader.GetString(4);
        Phone = profileReader.IsDBNull(5) ? null : profileReader.GetString(5);
        AssignedAgentName = profileReader.IsDBNull(6) ? "Not assigned" : $"{profileReader.GetString(6)} {profileReader.GetString(7)}";
        AssignedAdminName = profileReader.IsDBNull(8) ? "Not assigned" : $"Created by: {profileReader.GetString(8)} {profileReader.GetString(9)}";
        CustomerName = $"{FirstName} {LastName}";
        return null;
    }
}
