namespace DriveDeal_Team13.Models;

public static class CarMedia
{
    public static string Slug(string? bodyType)
    {
        var t = (bodyType ?? "").Trim().ToLowerInvariant();
        if (t.Contains("suv")) return "suv";
        if (t.Contains("coupe")) return "coupe";
        if (t.Contains("hatch")) return "hatchback";
        if (t.Contains("pickup") || t.Contains("truck")) return "pickup";
        if (t.Contains("van")) return "suv";
        if (t.Contains("sedan")) return "sedan";
        return "sedan";
    }

    public static string Front(string? bodyType) => $"/images/cars/{Slug(bodyType)}-front.svg";
    public static string Side(string? bodyType) => $"/images/cars/{Slug(bodyType)}-side.svg";
    public static string Rear(string? bodyType) => $"/images/cars/{Slug(bodyType)}-rear.svg";
    public static string Interior(string? bodyType) => $"/images/cars/{Slug(bodyType)}-interior.svg";
}
