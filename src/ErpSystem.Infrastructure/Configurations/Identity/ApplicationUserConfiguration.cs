using ErpSystem.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Identity;

// Table AspNetUsers.
public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> entity)
    {
        // Identity already sets the table name, the lengths and the unique index on the user name.
        // It allows an empty user name; we don't, because people sign in with it.
        entity.Property(e => e.UserName).IsRequired();
        entity.Property(e => e.NormalizedUserName).IsRequired();

        // People can sign in with their email, so one email belongs to one login only. Identity makes this index without IsUnique.
        // The filter lets many logins have no email, such as the first admin.
        entity.HasIndex(e => e.NormalizedEmail).HasDatabaseName("EmailIndex")
            .IsUnique()
            .HasFilter("([NormalizedEmail] IS NOT NULL)");
    }
}
