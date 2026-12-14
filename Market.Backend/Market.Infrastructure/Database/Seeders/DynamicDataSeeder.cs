using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Market.Domain.Entities.Baggage;
using Market.Domain.Entities.Finance;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Identity;
 
namespace Market.Infrastructure.Database.Seeders;
 
/// <summary>
/// Dynamic seeder koji se pokreće u runtime-u,
/// obično pri startu aplikacije (npr. u Program.cs).
/// Koristi se za unos demo/test podataka koji nisu dio migracije.
/// </summary>
public static class DynamicDataSeeder
{
    public static async Task SeedAsync(DatabaseContext context)
    {
        // Šema baze se ne kreira ovdje: DatabaseInitializer prije seed-a pokreće migracije
        // (SQL Server) ili EnsureCreated (InMemory baza u testovima).
 
        await SeedUsersAsync(context);
        await SeedExchangeRatesAsync(context);
        await SeedFlightsAsync(context);
        await SeedFoundBaggageAsync(context);
        await SeedLostBaggageReportsAsync(context);
    }
 
    /// <summary>
    /// Kreira demo korisnike ako ih još nema u bazi.
    /// Uloge i IsEnabled se postavljaju eksplicitno (baza nema default vrijednosti za njih).
    /// </summary>
    private static async Task SeedUsersAsync(DatabaseContext context)
    {
        // Each user is added only if its email does not exist yet, so a database seeded before issue #5
        // also gets the new users (second employee, couriers).

        var hasher = new PasswordHasher<MarketUserEntity>();
 
        var admin = new MarketUserEntity
        {
            Firstname = "Admin",
            Lastname = "Market",
            Email = "admin@market.local",
            PasswordHash = hasher.HashPassword(null!, "Admin123!"),
            Address = "Maršala Tita 1",
            City = "Sarajevo",
            IsAdmin = true,
            IsManager = false,
            IsEmployee = false,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };
 
        var manager = new MarketUserEntity
        {
            Firstname = "Manager",
            Lastname = "Market",
            Email = "manager@market.local",
            PasswordHash = hasher.HashPassword(null!, "Manager123!"),
            Address = "Ferhadija 12",
            City = "Sarajevo",
            IsAdmin = false,
            IsManager = true,
            IsEmployee = false,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };
 
        var employee = new MarketUserEntity
        {
            Firstname = "Employee",
            Lastname = "Market",
            Email = "employee@market.local",
            PasswordHash = hasher.HashPassword(null!, "Employee123!"),
            Address = "Kralja Tvrtka 5",
            City = "Zenica",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = true,
            AirportId = 1, // SJJ (StaticDataSeeder) – an employee always works at an airport (#5)
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };
 
        var dummyForSwagger = new MarketUserEntity
        {
            Firstname = "Swagger",
            Lastname = "Demo",
            Email = "string",
            PasswordHash = hasher.HashPassword(null!, "string"),
            Address = "Zmaja od Bosne 8",
            City = "Sarajevo",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = true,
            AirportId = 1, // SJJ (StaticDataSeeder) – an employee always works at an airport (#5)
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };
 
        var dummyForTests = new MarketUserEntity
        {
            Firstname = "Test",
            Lastname = "User",
            Email = "test",
            PasswordHash = hasher.HashPassword(null!, "test123"),
            Address = "Titova 3",
            City = "Tuzla",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = true,
            AirportId = 1, // SJJ (StaticDataSeeder) – an employee always works at an airport (#5)
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };
 
        // Demo customers for orders
        var customer1 = new MarketUserEntity
        {
            Firstname = "Nina",
            Lastname = "Bijedić",
            Email = "nina.bijedic@email.com",
            PasswordHash = hasher.HashPassword(null!, "Customer123!"),
            Address = "Bulevar Meše Selimovića 15",
            City = "Sarajevo",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = false,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-30)
        };
 
        var customer2 = new MarketUserEntity
        {
            Firstname = "Iris",
            Lastname = "Memić",
            Email = "iris.memic@email.com",
            PasswordHash = hasher.HashPassword(null!, "Customer123!"),
            Address = "Kneza Domagoja 22",
            City = "Mostar",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = false,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-25)
        };
 
        var customer3 = new MarketUserEntity
        {
            Firstname = "Azra",
            Lastname = "Smajić",
            Email = "azra.smajic@email.com",
            PasswordHash = hasher.HashPassword(null!, "Customer123!"),
            Address = "Trg slobode 4",
            City = "Tuzla",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = false,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-20)
        };
 
        // Issue #5: users for every role of the lost baggage system
        var employeeTuzla = new MarketUserEntity
        {
            Firstname = "Emina",
            Lastname = "Hodžić",
            Email = "employee.tzl@market.local",
            PasswordHash = hasher.HashPassword(null!, "Employee123!"),
            City = "Tuzla",
            IsEmployee = true,
            AirportId = 2, // TZL
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var courier = new MarketUserEntity
        {
            Firstname = "Kenan",
            Lastname = "Kurtović",
            Email = "courier@market.local",
            PasswordHash = hasher.HashPassword(null!, "Courier123!"),
            City = "Sarajevo",
            IsCourier = true,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var courier2 = new MarketUserEntity
        {
            Firstname = "Lejla",
            Lastname = "Begić",
            Email = "courier2@market.local",
            PasswordHash = hasher.HashPassword(null!, "Courier123!"),
            City = "Tuzla",
            IsCourier = true,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        MarketUserEntity[] users =
        [
            admin,
            manager,
            employee,
            dummyForSwagger,
            dummyForTests,
            customer1,
            customer2,
            customer3,
            employeeTuzla,
            courier,
            courier2
        ];

        var existingEmails = await context.Users.IgnoreQueryFilters().Select(x => x.Email).ToListAsync();
        var missing = users.Where(u => !existingEmails.Contains(u.Email)).ToList();
        if (missing.Count == 0)
            return;

        context.Users.AddRange(missing);
        await context.SaveChangesAsync();
        Console.WriteLine($"✅ Dynamic seed: {missing.Count} demo users added.");
    }
 
    /// <summary>
    /// Približni kursevi za USD, CHF, GBP i RSD na četiri datuma u 2026, da konverzija radi odmah nakon pokretanja.
    /// Valute i fiksni kurs EUR (1,95583) dolaze iz migracije (StaticDataSeeder).
    /// Nisu stvarni kursevi: u produkciji ih unosi administrator ili se preuzimaju preko ExchangeRates:Provider.
    /// </summary>
    private static async Task SeedExchangeRatesAsync(DatabaseContext context)
    {
        const string source = "Seed (približno)";
 
        if (await context.ExchangeRates.AnyAsync(r => r.Source == source))
            return;
 
        // KM za 1 jedinicu valute, redom za 01.01, 01.04, 01.07. i 01.10.2026.
        var approximateRates = new Dictionary<string, decimal[]>
        {
            ["USD"] = [1.6650m, 1.6800m, 1.6600m, 1.6750m],
            ["CHF"] = [2.0900m, 2.1000m, 2.0850m, 2.0950m],
            ["GBP"] = [2.2400m, 2.2550m, 2.2300m, 2.2450m],
            ["RSD"] = [0.016690m, 0.016685m, 0.016692m, 0.016688m]
        };
 
        DateTime[] validFromDates =
        [
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)
        ];
 
        var codes = approximateRates.Keys.ToList();
        var currencyIdsByCode = await context.Currencies
            .Where(c => codes.Contains(c.Code))
            .ToDictionaryAsync(c => c.Code, c => c.Id);
 
        var rates = new List<ExchangeRateEntity>();
        foreach (var (code, values) in approximateRates)
        {
            if (!currencyIdsByCode.TryGetValue(code, out var currencyId))
                continue;
 
            for (var i = 0; i < validFromDates.Length; i++)
            {
                rates.Add(new ExchangeRateEntity
                {
                    CurrencyId = currencyId,
                    RateToBase = values[i],
                    ValidFromUtc = validFromDates[i],
                    Source = source,
                    CreatedAtUtc = DateTime.UtcNow
                });
            }
        }
 
        context.ExchangeRates.AddRange(rates);
        await context.SaveChangesAsync();
 
        Console.WriteLine($"✅ Dynamic seed: {rates.Count} approximate exchange rates added.");
    }

    /// <summary>
    /// Demo flights (issue #4) between the seeded airports, from 3 days ago to 4 days ahead,
    /// so the flight list, its filters and paging have data right after the first start.
    /// Times depend on today's date, so they are not reference data and do not go into the migration.
    /// Airline and airport ids are the fixed ids from StaticDataSeeder.
    /// </summary>
    private static async Task SeedFlightsAsync(DatabaseContext context)
    {
        if (await context.Flights.AnyAsync())
            return;

        // (flight number, airline id, from airport id, to airport id, departure hour UTC, duration in minutes)
        // airports: 1 SJJ, 2 TZL, 3 OMO, 4 BNX, 5 ZAG, 6 BEG, 7 VIE, 8 FRA, 9 IST
        // airlines: 1 TK, 2 OS, 3 LH, 4 OU, 5 JU, 6 W6, 7 PC
        (string Number, int AirlineId, int FromId, int ToId, int Hour, int Minutes)[] schedule =
        [
            ("TK1022", 1, 1, 9, 9, 120),
            ("TK1021", 1, 9, 1, 6, 115),
            ("OS738", 2, 1, 7, 12, 85),
            ("OS737", 2, 7, 1, 10, 80),
            ("LH1446", 3, 1, 8, 15, 125),
            ("OU349", 4, 5, 1, 7, 55),
            ("JU112", 5, 6, 1, 13, 50),
            ("W64321", 6, 2, 8, 16, 120),
            ("PC1062", 7, 1, 9, 18, 125)
        ];

        var today = DateTime.UtcNow.Date;
        var flights = new List<FlightEntity>();

        for (var dayOffset = -3; dayOffset <= 4; dayOffset++)
        {
            foreach (var f in schedule)
            {
                var departure = today.AddDays(dayOffset).AddHours(f.Hour);
                flights.Add(new FlightEntity
                {
                    FlightNumber = f.Number,
                    AirlineId = f.AirlineId,
                    DepartureAirportId = f.FromId,
                    ArrivalAirportId = f.ToId,
                    DepartureTimeUtc = departure,
                    ArrivalTimeUtc = departure.AddMinutes(f.Minutes),
                    CreatedAtUtc = DateTime.UtcNow
                });
            }
        }

        context.Flights.AddRange(flights);
        await context.SaveChangesAsync();

        Console.WriteLine($"✅ Dynamic seed: {flights.Count} demo flights added.");
    }

    /// <summary>
    /// Demo found baggage (issue #8), recorded by the demo employee in the last few days,
    /// some with a known flight (taken from the demo flights), some without.
    /// </summary>
    private static async Task SeedFoundBaggageAsync(DatabaseContext context)
    {
        if (await context.FoundBaggage.AnyAsync())
            return;

        var employeeId = await context.Users
            .Where(u => u.Email == "employee@market.local")
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync();

        if (employeeId is null)
            return;

        var now = DateTime.UtcNow;

        // demo flights that arrived at the given airport in the last days (null if there are none)
        async Task<int?> ArrivedAtAsync(int airportId, int daysAgo) => await context.Flights
            .Where(f => f.ArrivalAirportId == airportId && f.ArrivalTimeUtc.Date == now.Date.AddDays(-daysAgo))
            .Select(f => (int?)f.Id)
            .FirstOrDefaultAsync();

        // airports: 1 SJJ, 2 TZL, 7 VIE, 8 FRA, 9 IST
        var items = new List<FoundBaggageEntity>
        {
            new() { AirportId = 1, FlightId = await ArrivedAtAsync(1, 1), TagNumber = "TK483920", BaggageType = BaggageType.Suitcase, Color = "crvena", Description = "Tvrdi kofer srednje veličine, četiri točkića, naljepnica Istanbula.", FoundAtUtc = now.Date.AddDays(-1).AddHours(9) },
            new() { AirportId = 1, FlightId = await ArrivedAtAsync(1, 1), BaggageType = BaggageType.Backpack, Color = "crna", Description = "Planinarski ranac oko 40 l, bez privjeska, unutra jakna.", FoundAtUtc = now.Date.AddDays(-1).AddHours(11) },
            new() { AirportId = 1, BaggageType = BaggageType.Bag, Color = "smeđa", Description = "Kožna putna torba s dvije ručke, oštećen patent.", FoundAtUtc = now.Date.AddDays(-2).AddHours(14) },
            new() { AirportId = 1, FlightId = await ArrivedAtAsync(1, 2), TagNumber = "0235118842", BaggageType = BaggageType.Suitcase, Color = "tamnoplava", Description = "Mekani kofer, velik, ime na privjesku nečitko.", FoundAtUtc = now.Date.AddDays(-2).AddHours(8) },
            new() { AirportId = 1, BaggageType = BaggageType.SportsEquipment, Color = "plava", Description = "Torba za skije s jednim parom skija.", FoundAtUtc = now.Date.AddDays(-3).AddHours(16) },
            new() { AirportId = 9, FlightId = await ArrivedAtAsync(9, 1), TagNumber = "PC771204", BaggageType = BaggageType.Suitcase, Color = "siva", Description = "Aluminijski kofer, kabinska veličina, ogrebotine na uglovima.", FoundAtUtc = now.Date.AddDays(-1).AddHours(19) },
            new() { AirportId = 7, BaggageType = BaggageType.Stroller, Color = "zelena", Description = "Sklopiva dječija kolica, kišna navlaka u korpi.", FoundAtUtc = now.Date.AddDays(-2).AddHours(13) },
            new() { AirportId = 8, FlightId = await ArrivedAtAsync(8, 3), BaggageType = BaggageType.Bag, Color = "bež", Description = "Platnena torba za laptop, prazna.", FoundAtUtc = now.Date.AddDays(-3).AddHours(17) },
            new() { AirportId = 2, BaggageType = BaggageType.Other, Color = "crna", Description = "Kutija za gitaru, tvrda, bez instrumenta.", FoundAtUtc = now.Date.AddDays(-4).AddHours(10) },
            new() { AirportId = 1, BaggageType = BaggageType.Suitcase, Color = "ljubičasta", Description = "Dječiji kofer s crtanim likovima, mali.", FoundAtUtc = now.AddHours(-3) }
        };

        foreach (var item in items)
        {
            item.RecordedById = employeeId.Value;
            item.CreatedAtUtc = now;
        }

        context.FoundBaggage.AddRange(items);
        await context.SaveChangesAsync();

        Console.WriteLine($"✅ Dynamic seed: {items.Count} found baggage items added.");
    }

    /// <summary>
    /// Demo lost baggage reports (issue #6) from the demo passengers. Two of them describe found baggage
    /// from SeedFoundBaggageAsync (same flight, tag or colour), so matching (#9) has something to find.
    /// </summary>
    private static async Task SeedLostBaggageReportsAsync(DatabaseContext context)
    {
        if (await context.LostBaggageReports.AnyAsync())
            return;

        var passengers = await context.Users
            .Where(u => u.Email == "azra.smajic@email.com" || u.Email == "nina.bijedic@email.com" || u.Email == "iris.memic@email.com")
            .ToDictionaryAsync(u => u.Email, u => u.Id);

        if (passengers.Count < 3)
            return;

        var now = DateTime.UtcNow;

        // demo flight that arrived at the airport the given number of days ago (null if there is none)
        async Task<int?> ArrivedAtAsync(int airportId, int daysAgo) => await context.Flights
            .Where(f => f.ArrivalAirportId == airportId && f.ArrivalTimeUtc.Date == now.Date.AddDays(-daysAgo))
            .Select(f => (int?)f.Id)
            .FirstOrDefaultAsync();

        // airports: 1 SJJ, 9 IST
        var sjjYesterday = await ArrivedAtAsync(1, 1);
        var sjjTwoDaysAgo = await ArrivedAtAsync(1, 2);
        var istYesterday = await ArrivedAtAsync(9, 1);

        if (sjjYesterday is null || sjjTwoDaysAgo is null || istYesterday is null)
            return;

        var items = new List<LostBaggageReportEntity>
        {
            // same tag and flight as the red suitcase found at SJJ yesterday
            new() { PassengerId = passengers["azra.smajic@email.com"], FlightId = sjjYesterday.Value, TagNumber = "TK483920", BaggageType = BaggageType.Suitcase, Color = "crvena", Description = "Crveni tvrdi kofer, četiri točkića, naljepnica Istanbula. Unutra odjeća i poklon kutija.", ReportedAtUtc = now.Date.AddDays(-1).AddHours(12) },
            // like the black backpack found at SJJ yesterday, but the passenger has no tag stub
            new() { PassengerId = passengers["nina.bijedic@email.com"], FlightId = sjjYesterday.Value, BaggageType = BaggageType.Backpack, Color = "crna", Description = "Crni planinarski ranac, oko 40 l, u njemu plava jakna i punjač.", ReportedAtUtc = now.Date.AddDays(-1).AddHours(13) },
            // nothing found yet
            new() { PassengerId = passengers["iris.memic@email.com"], FlightId = sjjTwoDaysAgo.Value, TagNumber = "0235990011", BaggageType = BaggageType.Bag, Color = "siva", Description = "Siva putna torba s kožnim ručkama, ime na privjesku.", ReportedAtUtc = now.Date.AddDays(-2).AddHours(10) },
            new() { PassengerId = passengers["azra.smajic@email.com"], FlightId = istYesterday.Value, BaggageType = BaggageType.SportsEquipment, Color = "plava", Description = "Plava torba s opremom za ronjenje.", ReportedAtUtc = now.Date.AddDays(-1).AddHours(21) }
        };

        foreach (var item in items)
        {
            // status Reported + first history row (#11), at the time the passenger reported it
            item.MarkReported(item.PassengerId, item.ReportedAtUtc);
            item.CreatedAtUtc = now;
        }

        // Azra's sports bag: an employee already started the search, so "My reports" shows a history with two rows
        var employeeId = await context.Users
            .Where(u => u.Email == "employee@market.local")
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync();
        items[3].ChangeStatus(LostBaggageStatus.Searching, employeeId, now.Date.AddHours(8), "Provjeravamo prtljag s leta u Istanbulu.");

        context.LostBaggageReports.AddRange(items);
        await context.SaveChangesAsync();

        Console.WriteLine($"✅ Dynamic seed: {items.Count} lost baggage reports added.");
    }
}
