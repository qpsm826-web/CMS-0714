namespace CMS.API.Security;

/// <summary>
/// New-password complexity policy for the self-service change-password flow: at least 8 characters
/// AND at least three of the four character classes (uppercase, lowercase, digit, symbol).
/// This is enforced only on a user-chosen password; system default / reset passwords bypass it.
/// </summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int RequiredClassCount = 3;

    /// <summary>
    /// The bilingual rejection message shown in the UI when <see cref="IsCompliant"/> fails.
    /// The backend is the authority; the Angular client mirrors this text for pre-submit feedback.
    /// </summary>
    public const string ComplexityMessage =
        "密碼長度至少需 8 碼，且內容須至少包含四種字元的其中三種：大寫英文／小寫英文／數字／符號 " +
        "(Password must be at least 8 characters and contain at least 3 of the 4 classes: " +
        "uppercase / lowercase / digit / symbol.)";

    /// <summary>True when the password meets the length and character-class requirements.</summary>
    public static bool IsCompliant(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinLength)
        {
            return false;
        }

        var hasUpper = password.Any(char.IsUpper);
        var hasLower = password.Any(char.IsLower);
        var hasDigit = password.Any(char.IsDigit);
        var hasSymbol = password.Any(c => !char.IsLetterOrDigit(c));

        var classes = (hasUpper ? 1 : 0) + (hasLower ? 1 : 0) + (hasDigit ? 1 : 0) + (hasSymbol ? 1 : 0);
        return classes >= RequiredClassCount;
    }
}
