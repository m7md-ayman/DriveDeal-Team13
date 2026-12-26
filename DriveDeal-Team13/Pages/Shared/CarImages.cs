namespace DriveDeal_Team13.Pages.Shared;

public static class CarImages
{
    public static string GetPath(int carId, string? brand, string? model)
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
}
