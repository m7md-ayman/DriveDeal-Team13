// Import ASP.NET Core MVC attributes and IActionResult types used by Razor Pages handlers
using Microsoft.AspNetCore.Mvc; // (see comment above)
// Import Razor Pages base classes and PageModel used by this page
using Microsoft.AspNetCore.Mvc.RazorPages; // (see comment above)
// Import SQL Server ADO.NET types used to query the database directly
using Microsoft.Data.SqlClient; // (see comment above)
// Import shared app models (DatabaseStore.HashPassword is reused here)
using DriveDeal_Team13.Models; // (see comment above)

// Declare the namespace for the Customer area Razor Pages
namespace DriveDeal_Team13.Pages.Customer; // (see comment above)

// Define the page model class for the Customer Profile page
public class ProfileModel : PageModel // (see comment above)
{ // Open block
    // Store the application configuration so the page can read the database connection string
    private readonly IConfiguration _configuration; // (see comment above)

    // Constructor that receives configuration through dependency injection and saves it
    public ProfileModel(IConfiguration configuration) // (see comment above)
    { // Open block
        // Save the injected configuration instance into the private field
        _configuration = configuration; // (see comment above)
    } // End block

    // Bindable property for the customer's first name (posted from the edit form)
    [BindProperty] public string FirstName { get; set; } = string.Empty; // (see comment above)
    // Bindable property for the customer's last name
    [BindProperty] public string LastName { get; set; } = string.Empty; // (see comment above)
    // Bindable property for the customer's username
    [BindProperty] public string Username { get; set; } = string.Empty; // (see comment above)
    // Bindable property for the customer's email address
    [BindProperty] public string Email { get; set; } = string.Empty; // (see comment above)
    // Bindable property for the customer's phone number (optional)
    [BindProperty] public string? Phone { get; set; } // (see comment above)
    // Bindable property for the current password (required when changing password or username)
    [BindProperty] public string? CurrentPassword { get; set; } // (see comment above)
    // Bindable property for the new password (optional; only set when changing password)
    [BindProperty] public string? NewPassword { get; set; } // (see comment above)
    // Bindable property for confirming the new password
    [BindProperty] public string? ConfirmPassword { get; set; } // (see comment above)

    // The logged-in customer's display name
    public string CustomerName { get; set; } = string.Empty; // (see comment above)
    // The logged-in customer's ID (confirmed from database)
    public int CustomerId { get; set; } // (see comment above)
    // Display name of the customer's assigned sales agent (or "Not assigned")
    public string AssignedAgentName { get; set; } = string.Empty; // (see comment above)
    // Display name of the admin who created/assigned the account (or "Not assigned")
    public string AssignedAdminName { get; set; } = string.Empty; // (see comment above)
    // Success/info message shown after a successful profile update
    public string Message { get; set; } = string.Empty; // (see comment above)

    // GET handler that loads the current customer's profile for display/editing
    public async Task<IActionResult> OnGetAsync() // (see comment above)
    { // Open block
        // Authenticate and load the profile; redirect to Login if not a valid active customer
        var auth = await LoadProfileAsync(); // (see comment above)
        // If authentication/loading returned a redirect, return it
        if (auth != null) return auth; // (see comment above)
        // Otherwise render the profile page
        return Page(); // (see comment above)
    } // End block

    // POST handler that updates the customer's profile (and optionally password)
    public async Task<IActionResult> OnPostAsync() // (see comment above)
    { // Open block
        // Read the logged-in user's role from session to enforce customer-only access
        var role = HttpContext.Session.GetString("UserRole"); // (see comment above)
        // If not a customer or the session user id is missing/invalid, redirect to Login
        if (role != "Customer" || !int.TryParse(HttpContext.Session.GetString("UserId"), out var userId)) // (see comment above)
        { // Open block
            // Redirect unauthenticated/invalid sessions to the login page
            return RedirectToPage("/Login"); // (see comment above)
        } // End block

        // Validate that required fields are not empty
        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName) || // (see comment above)
            string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Email)) // (see comment above)
        { // Open block
            // Add a model-level error describing the required fields
            ModelState.AddModelError("", "First name, last name, username, and email are required."); // (see comment above)
            // Reload the profile data so the page can re-render with the error
            await LoadProfileAsync(userId); // (see comment above)
            // Return the page with validation errors
            return Page(); // (see comment above)
        } // End block

        // Create a SQL connection using the configured DefaultConnection connection string
        await using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously
        await conn.OpenAsync(); // (see comment above)

        // Variables to hold the current username and stored password hash from the database
        string currentUsername; // (see comment above)
        string currentStoredHash; // (see comment above)
        // SQL to fetch the current username and password hash for the active user
        const string currentUserSql = "SELECT Username, Password FROM dbo.Users WHERE User_ID = @UserId AND Account_Status = 'Active'"; // (see comment above)
        // Execute the lookup in its own command/reader scope
        await using (var currentUserCmd = new SqlCommand(currentUserSql, conn)) // (see comment above)
        { // Open block
            // Bind the session user id parameter
            currentUserCmd.Parameters.AddWithValue("@UserId", userId); // (see comment above)
            // Execute the query and get a reader
            await using var reader = await currentUserCmd.ExecuteReaderAsync(); // (see comment above)
            // If no active user row is found, the session is invalid
            if (!await reader.ReadAsync()) // (see comment above)
            { // Open block
                // Redirect to login when the user record is missing/inactive
                return RedirectToPage("/Login"); // (see comment above)
            } // End block
            // Read the current username (column 0)
            currentUsername = reader.GetString(0); // (see comment above)
            // Read the current stored password hash (column 1)
            currentStoredHash = reader.GetString(1); // (see comment above)
        } // End block

        // Determine whether the username is being changed (case-sensitive comparison)
        var usernameChanged = !string.Equals(currentUsername, Username.Trim(), StringComparison.Ordinal); // (see comment above)

        // If the user is trying to set a new password, validate the password-change rules
        if (!string.IsNullOrWhiteSpace(NewPassword)) // (see comment above)
        { // Open block
            // New password and confirmation must match
            if (NewPassword != ConfirmPassword) // (see comment above)
            { // Open block
                // Add a model-level error for the mismatch
                ModelState.AddModelError("", "New password and confirmation password do not match."); // (see comment above)
                // Reload profile data and re-render the page
                await LoadProfileAsync(userId); // (see comment above)
                return Page(); // (see comment above)
            } // End block

            // Changing the password requires the current password to be provided
            if (string.IsNullOrWhiteSpace(CurrentPassword)) // (see comment above)
            { // Open block
                // Add a model-level error asking for the current password
                ModelState.AddModelError("", "Current password is required to change password."); // (see comment above)
                // Reload profile data and re-render the page
                await LoadProfileAsync(userId); // (see comment above)
                return Page(); // (see comment above)
            } // End block
        } // End block

        // Changing the username also requires the current password (to re-hash correctly)
        if (usernameChanged && string.IsNullOrWhiteSpace(CurrentPassword)) // (see comment above)
        { // Open block
            // Add a model-level error asking for the current password
            ModelState.AddModelError("", "Current password is required to change username."); // (see comment above)
            // Reload profile data and re-render the page
            await LoadProfileAsync(userId); // (see comment above)
            return Page(); // (see comment above)
        } // End block

        // If the current password was provided, verify it against the stored hash
        if (!string.IsNullOrWhiteSpace(CurrentPassword)) // (see comment above)
        { // Open block
            // Compute the hash of the entered current password using the same scheme as login
            var currentHash = DatabaseStore.HashPassword(currentUsername, CurrentPassword); // (see comment above)
            // Compare the computed hash to the stored hash (case-insensitive for hex)
            if (!string.Equals(currentHash, currentStoredHash, StringComparison.OrdinalIgnoreCase)) // (see comment above)
            { // Open block
                // Add a model-level error when the current password is wrong
                ModelState.AddModelError("", "Current password is incorrect."); // (see comment above)
                // Reload profile data and re-render the page
                await LoadProfileAsync(userId); // (see comment above)
                return Page(); // (see comment above)
            } // End block
        } // End block

        // Attempt to persist the profile changes to the database
        try // (see comment above)
        { // Open block
            // Start with the existing stored hash as the password to keep
            var passwordToStore = currentStoredHash; // (see comment above)
            // If a new password was provided, hash it against the (possibly new) username
            if (!string.IsNullOrWhiteSpace(NewPassword)) // (see comment above)
            { // Open block
                // Compute and store the new password hash
                passwordToStore = DatabaseStore.HashPassword(Username.Trim(), NewPassword!); // (see comment above)
            } // End block
            // If only the username changed (no new password), re-hash the current password with the new username
            else if (usernameChanged && !string.IsNullOrWhiteSpace(CurrentPassword)) // (see comment above)
            { // Open block
                // Recompute the hash so it matches the new username+password combination
                passwordToStore = DatabaseStore.HashPassword(Username.Trim(), CurrentPassword!); // (see comment above)
            } // End block

            // SQL to update the user's profile fields (only for an active account)
            const string updateUserSql = @"
                UPDATE dbo.Users
                SET First_Name = @FirstName, Last_Name = @LastName, Username = @Username, Email = @Email, Phone = @Phone, Password = @Password
                WHERE User_ID = @UserId AND Account_Status = 'Active'";

            // Execute the update command in its own scope
            await using (var updateUserCommand = new SqlCommand(updateUserSql, conn)) // (see comment above)
            { // Open block
                // Bind the user id parameter
                updateUserCommand.Parameters.AddWithValue("@UserId", userId); // (see comment above)
                // Bind the trimmed first name
                updateUserCommand.Parameters.AddWithValue("@FirstName", FirstName.Trim()); // (see comment above)
                // Bind the trimmed last name
                updateUserCommand.Parameters.AddWithValue("@LastName", LastName.Trim()); // (see comment above)
                // Bind the trimmed username
                updateUserCommand.Parameters.AddWithValue("@Username", Username.Trim()); // (see comment above)
                // Bind the trimmed email
                updateUserCommand.Parameters.AddWithValue("@Email", Email.Trim()); // (see comment above)
                // Bind the trimmed phone, or DBNull if it was not provided
                updateUserCommand.Parameters.AddWithValue("@Phone", (object?)Phone?.Trim() ?? DBNull.Value); // (see comment above)
                // Bind the password hash to store (unchanged, re-hashed, or new)
                updateUserCommand.Parameters.AddWithValue("@Password", passwordToStore); // (see comment above)
                // Execute the update (no result set expected)
                await updateUserCommand.ExecuteNonQueryAsync(); // (see comment above)
            } // End block

            // Refresh the session display name so the sidebar/header reflects the new name immediately
            HttpContext.Session.SetString("UserName", $"{FirstName.Trim()} {LastName.Trim()}".Trim()); // (see comment above)
            // Refresh the session username so it stays in sync with the database
            HttpContext.Session.SetString("Username", Username.Trim()); // (see comment above)
            // Set a success message to show on the page
            Message = "Profile updated successfully!"; // (see comment above)
        } // End block
        // Catch unique-constraint violations (duplicate username/email/phone) and show a friendly message
        catch (SqlException ex) when (ex.Number is 2601 or 2627) // (see comment above)
        { // Open block
            // Add a model-level error for the duplicate value
            ModelState.AddModelError("", "That username or email is already in use."); // (see comment above)
        } // End block
        // Catch any other unexpected errors and surface a friendly message
        catch (Exception ex) // (see comment above)
        { // Open block
            // Add a model-level error including the exception detail
            ModelState.AddModelError("", $"Error updating profile: {ex.Message}"); // (see comment above)
        } // End block

        // Reload the profile from the database so the page shows the latest saved values
        await LoadProfileAsync(userId); // (see comment above)
        // Render the page with the result message or errors
        return Page(); // (see comment above)
    } // End block

    // Helper that loads the current customer's profile from the database; returns a redirect on failure
    private async Task<IActionResult?> LoadProfileAsync(int? knownUserId = null) // (see comment above)
    { // Open block
        // Variable to hold the resolved user id
        int userId; // (see comment above)
        // If a known user id was passed (e.g., from POST), use it directly
        if (knownUserId.HasValue) // (see comment above)
        { // Open block
            // Use the provided user id
            userId = knownUserId.Value; // (see comment above)
        } // End block
        else // (see comment above)
        { // Open block
            // Otherwise read role and user id from session
            var role = HttpContext.Session.GetString("UserRole"); // (see comment above)
            // If not a customer or the session user id is missing/invalid, signal a redirect to Login
            if (role != "Customer" || !int.TryParse(HttpContext.Session.GetString("UserId"), out userId)) // (see comment above)
            { // Open block
                // Return a redirect result to the login page
                return RedirectToPage("/Login"); // (see comment above)
            } // End block
        } // End block

        // Create a SQL connection using the configured DefaultConnection connection string
        await using var connection = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")); // (see comment above)
        // Open the database connection asynchronously
        await connection.OpenAsync(); // (see comment above)

        // SQL to load the customer's profile and the names of their assigned agent/admin (LEFT JOINs because assignment is optional)
        const string profileSql = @"
            SELECT c.Customer_ID, u.First_Name, u.Last_Name, u.Username, u.Email, u.Phone,
                   sa.First_Name AS Agent_First, sa.Last_Name AS Agent_Last,
                   adm.First_Name AS Admin_First, adm.Last_Name AS Admin_Last
            FROM dbo.Customer c
            JOIN dbo.Users u ON u.User_ID = c.Customer_ID
            LEFT JOIN dbo.Users sa ON sa.User_ID = c.Assigned_Agent_ID
            LEFT JOIN dbo.Users adm ON adm.User_ID = c.Assigned_Admin_ID
            WHERE c.Customer_ID = @CustomerId AND u.Account_Status = 'Active'";

        // Create a command for the profile query
        await using var profileCommand = new SqlCommand(profileSql, connection); // (see comment above)
        // Bind the user id parameter
        profileCommand.Parameters.AddWithValue("@CustomerId", userId); // (see comment above)

        // Execute the query and get a reader for the result
        await using var profileReader = await profileCommand.ExecuteReaderAsync(); // (see comment above)
        // If no active customer row is found, the session is invalid
        if (!await profileReader.ReadAsync()) // (see comment above)
        { // Open block
            // Return a redirect result to the login page
            return RedirectToPage("/Login"); // (see comment above)
        } // End block

        // Read the customer id (column 0)
        CustomerId = profileReader.GetInt32(0); // (see comment above)
        // Read the first name (column 1)
        FirstName = profileReader.GetString(1); // (see comment above)
        // Read the last name (column 2)
        LastName = profileReader.GetString(2); // (see comment above)
        // Read the username (column 3)
        Username = profileReader.GetString(3); // (see comment above)
        // Read the email (column 4)
        Email = profileReader.GetString(4); // (see comment above)
        // Read the phone (column 5) or null if not set
        Phone = profileReader.IsDBNull(5) ? null : profileReader.GetString(5); // (see comment above)
        // Read the assigned agent's name or fall back to "Not assigned" when no agent is linked
        AssignedAgentName = profileReader.IsDBNull(6) ? "Not assigned" : $"{profileReader.GetString(6)} {profileReader.GetString(7)}"; // (see comment above)
        // Read the assigned admin's name or fall back to "Not assigned" when no admin is linked
        AssignedAdminName = profileReader.IsDBNull(8) ? "Not assigned" : $"{profileReader.GetString(8)} {profileReader.GetString(9)}"; // (see comment above)
        // Compose the full display name
        CustomerName = $"{FirstName} {LastName}"; // (see comment above)
        // Return null to indicate the profile was loaded successfully
        return null; // (see comment above)
    } // End block
} // End block
