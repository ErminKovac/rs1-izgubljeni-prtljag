namespace Market.Infrastructure.Database.Configurations.Identity;

public sealed class UserEntityConfiguration : IEntityTypeConfiguration<MarketUserEntity>
{
    public void Configure(EntityTypeBuilder<MarketUserEntity> b)
    {
        // Issue #5: an employee always has an airport, and only an employee has one.
        // Employee and courier are two different jobs, so one user cannot have both roles.
        b.ToTable("Users", t =>
        {
            t.HasCheckConstraint("CK_Users_EmployeeAirport",
                "([IsEmployee] = 1 AND [AirportId] IS NOT NULL) OR ([IsEmployee] = 0 AND [AirportId] IS NULL)");
            t.HasCheckConstraint("CK_Users_EmployeeOrCourier",
                "NOT ([IsEmployee] = 1 AND [IsCourier] = 1)");
        });

        b.HasKey(x => x.Id);

        // RegisterCommandHandler checks the email first and returns 409; this index is the last guard.
        // Unique only among non-deleted users: a soft-deleted user keeps its row,
        // and without the filter its email could never be registered again.
        b.HasIndex(x => x.Email)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        b.Property(x => x.Firstname)
            .IsRequired()
            .HasMaxLength(MarketUserEntity.Constraints.FirstnameMaxLength);

        b.Property(x => x.Lastname)
            .IsRequired()
            .HasMaxLength(MarketUserEntity.Constraints.LastnameMaxLength);

        b.Property(x => x.Email)
            .IsRequired()
            .HasMaxLength(MarketUserEntity.Constraints.EmailMaxLength);

        b.Property(x => x.PasswordHash)
            .IsRequired();

        b.Property(x => x.Address)
            .HasMaxLength(MarketUserEntity.Constraints.AddressMaxLength);

        b.Property(x => x.City)
            .HasMaxLength(MarketUserEntity.Constraints.CityMaxLength);

        // Roles
        b.Property(x => x.IsAdmin)
            .HasDefaultValue(false);

        b.Property(x => x.IsManager)
            .HasDefaultValue(false);

        // No HasDefaultValue(true) for IsEmployee/IsEnabled: EF Core does not send a bool that has the
        // CLR default (false) when the column has a database default, so "false" could never be saved -
        // the database would silently store "true". Defaults belong in the entity (IsEnabled = true).

        b.Property(x => x.TokenVersion)
            .HasDefaultValue(0);

        // An airport with employees cannot be deleted (checked in DeleteAirportCommandHandler; soft delete is an UPDATE).
        b.HasOne(x => x.Airport)
            .WithMany()
            .HasForeignKey(x => x.AirportId)
            .OnDelete(DeleteBehavior.Restrict);

        // Navigation
        b.HasMany(x => x.RefreshTokens)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId);
    }
}
