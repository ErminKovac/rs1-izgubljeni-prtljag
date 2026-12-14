using Market.Application.Abstractions;
using Market.Domain.Entities.Baggage;
using Market.Domain.Entities.Finance;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Locations;

namespace Market.Infrastructure.Database;

public partial class DatabaseContext : DbContext, IAppDbContext
{
    public DbSet<MarketUserEntity> Users => Set<MarketUserEntity>();
    public DbSet<RefreshTokenEntity> RefreshTokens => Set<RefreshTokenEntity>();
    public DbSet<PasswordResetTokenEntity> PasswordResetTokens => Set<PasswordResetTokenEntity>();

    public DbSet<CurrencyEntity> Currencies => Set<CurrencyEntity>();
    public DbSet<ExchangeRateEntity> ExchangeRates => Set<ExchangeRateEntity>();

    public DbSet<CountryEntity> Countries => Set<CountryEntity>();
    public DbSet<CityEntity> Cities => Set<CityEntity>();
    public DbSet<AirportEntity> Airports => Set<AirportEntity>();

    public DbSet<AirlineEntity> Airlines => Set<AirlineEntity>();
    public DbSet<FlightEntity> Flights => Set<FlightEntity>();

    public DbSet<FoundBaggageEntity> FoundBaggage => Set<FoundBaggageEntity>();
    public DbSet<LostBaggageReportEntity> LostBaggageReports => Set<LostBaggageReportEntity>();
    public DbSet<LostBaggageStatusHistoryEntity> LostBaggageStatusHistory => Set<LostBaggageStatusHistoryEntity>();
    public DbSet<BaggageMatchEntity> BaggageMatches => Set<BaggageMatchEntity>();

    private readonly TimeProvider _clock;
    public DatabaseContext(DbContextOptions<DatabaseContext> options, TimeProvider clock) : base(options)
    {
        _clock = clock;
    }
}
