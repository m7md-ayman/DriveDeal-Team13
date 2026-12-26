using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace DriveDeal_Team13.Pages;

public class IndexModel : PageModel
{
    private readonly IConfiguration _configuration;

    public IndexModel(IConfiguration configuration) => _configuration = configuration;

    public List<FeaturedCar> FeaturedCars { get; private set; } = new();
    public List<string> Brands { get; private set; } = new();
    public List<string> BodyTypes { get; private set; } = new();
    public string? Brand { get; private set; }
    public string? BodyType { get; private set; }
    public decimal? MaxPrice { get; private set; }
    public string? DatabaseError { get; private set; }
    public bool HasFilters => !string.IsNullOrWhiteSpace(Brand)
        || !string.IsNullOrWhiteSpace(BodyType) || MaxPrice.HasValue;

    public async Task OnGetAsync(string? brand, string? bodyType, decimal? maxPrice)
    {
        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        Response.Headers.Pragma = "no-cache";
        Response.Headers.Expires = "0";

        Brand = brand;
        BodyType = bodyType;
        MaxPrice = maxPrice;

        try
        {
            await using var connection = new SqlConnection(
                _configuration.GetConnectionString("DefaultConnection"));
            await connection.OpenAsync();

            const string sql = @"
                SELECT c.Car_ID, c.Manufacturing_Year, b.Brand_Name, m.Model_Name,
                       m.Body_Type, m.Fuel_Type, c.Transmission, c.Color,
                       c.Mileage, c.Asking_Price, c.Status
                FROM dbo.Car c
                INNER JOIN dbo.Car_Model m ON m.Model_ID = c.Model_ID
                INNER JOIN dbo.Brand b ON b.Brand_ID = m.Brand_ID
                WHERE c.Status = 'Available'
                ORDER BY c.Car_ID DESC";

            await using var command = new SqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();
            var inventory = new List<FeaturedCar>();
            while (await reader.ReadAsync())
            {
                inventory.Add(new FeaturedCar
                {
                    CarId = reader.GetInt32(0),
                    Year = reader.GetInt32(1),
                    Brand = reader.GetString(2),
                    ModelName = reader.GetString(3),
                    BodyType = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    FuelType = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    Transmission = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    Color = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    Mileage = reader.IsDBNull(8) ? 0 : reader.GetInt32(8),
                    Price = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9),
                    Status = reader.IsDBNull(10) ? "Available" : reader.GetString(10)
                });
            }

            Brands = inventory.Select(car => car.Brand)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(value => value).ToList();
            BodyTypes = inventory.Select(car => car.BodyType)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(value => value).ToList();

            IEnumerable<FeaturedCar> filtered = inventory;
            if (!string.IsNullOrWhiteSpace(Brand))
                filtered = filtered.Where(car => string.Equals(car.Brand, Brand, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(BodyType))
                filtered = filtered.Where(car => string.Equals(car.BodyType, BodyType, StringComparison.OrdinalIgnoreCase));
            if (MaxPrice.HasValue)
                filtered = filtered.Where(car => car.Price <= MaxPrice.Value);

            FeaturedCars = filtered.Take(3).ToList();
        }
        catch
        {
            DatabaseError = "The showroom inventory is temporarily unavailable. Please try again in a moment.";
        }
    }

    public string GetCarImage(string? modelName)
    {
        var model = (modelName ?? "").ToLowerInvariant();
        if (model.Contains("corolla")) return "/images/cars/car-0.webp";
        if (model.Contains("compass")) return "/images/cars/car-1.webp";
        if (model.Contains("elantra")) return "/images/cars/car-2.webp";
        if (model.Contains("301") || model.Contains("peugeot")) return "/images/cars/car-3.webp";
        if (model.Contains("escape")) return "/images/cars/car-4.webp";
        if (model.Contains("yaris")) return "/images/cars/car-5.webp";
        if (model.Contains("rav4")) return "/images/cars/toyota-rav4.webp";
        if (model.Contains("civic")) return "/images/cars/honda-civic.webp";
        if (model.Contains("cr-v") || model.Contains("crv")) return "/images/cars/honda-cr-v.webp";
        if (model.Contains("focus")) return "/images/cars/ford-focus.webp";
        if (model.Contains("ranger")) return "/images/cars/ford-ranger.webp";
        if (model.Contains("cx-5") || model.Contains("cx5")) return "/images/cars/mazda-cx5.webp";
        if (model.Contains("mazda3")) return "/images/cars/mazda3.webp";
        if (model.Contains("tucson")) return "/images/cars/hyundai-tucson.webp";
        if (model.Contains("sentra")) return "/images/cars/nissan-sentra.webp";
        if (model.Contains("qashqai")) return "/images/cars/nissan-qashqai.webp";
        if (model.Contains("320i")) return "/images/cars/bmw-320i.webp";
        if (model.Contains("c200")) return "/images/cars/mercedes-c200.webp";
        if (model.Contains("cerato")) return "/images/cars/kia-cerato.webp";
        if (model.Contains("sportage")) return "/images/cars/kia-sportage.webp";
        if (model.Contains("picanto")) return "/images/cars/kia-picanto.webp";
        if (model.Contains("cruze")) return "/images/cars/chevrolet-cruze.webp";
        if (model.Contains("golf")) return "https://s1.cdn.autoevolution.com/images/news/gallery/photo-comparison-volkswagen-golf-is-the-8th-gen-identical-to-the-old-one_59.jpg";
        if (model.Contains("tiguan")) return "https://platform.cstatic-images.com/in/v2/stock_photos/cd32fe5d-9d41-4f5b-91cf-4f6b157a6317/25f37c76-273b-47c5-8f4f-4564b222bffb.png";
        if (model.Contains("a4")) return "https://carimages.d2cmedia.ca/newcarimages/en/cb69848694a5028/Audi/A4/2020/640/411733-UFJPR1JFU1NJVg/white/front45.png";
        if (model.Contains("duster")) return "https://ymimg1.b8cdn.com/uploads/car_model/5319/pictures/4814856/2019_Renault_Duster.jpg";
        if (model.Contains("swift")) return "https://247.checkoutstore.co.uk/cars.checkoutstore.co.uk/variants/653/44.webp";
        if (model.Contains("octavia")) return "https://www.autocar.co.uk/sites/autocar.co.uk/files/styles/gallery_slide/public/images/car-reviews/first-drives/legacy/93-skoda-octavia-hatch-2020-studio-front.jpg?itok=aJqTVSsm";
        if (model.Contains("outlander")) return "https://platform.cstatic-images.com/in/v2/stock_photos/9e8f6e45-b2bd-4db7-b983-4713b5239cc8/4d6d811d-b394-452c-878d-a287c86b7adc.png";
        if (model.Contains("tipo")) return "https://ymimg1.b8cdn.com/resized/car_model/5796/logo/spotlight_web_fiat-tipo-sedan.png";
        return "/images/cars/car-0.webp";
    }

    public sealed class FeaturedCar
    {
        public int CarId { get; set; }
        public int Year { get; set; }
        public string Brand { get; set; } = "";
        public string ModelName { get; set; } = "";
        public string BodyType { get; set; } = "";
        public string FuelType { get; set; } = "";
        public string Transmission { get; set; } = "";
        public string Color { get; set; } = "";
        public int Mileage { get; set; }
        public decimal Price { get; set; }
        public string Status { get; set; } = "Available";
    }
}
