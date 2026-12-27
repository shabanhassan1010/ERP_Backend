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
    }
}
