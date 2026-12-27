using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Identity;

// Table AspNetRoles: the login roles (SystemAdmin, HrAdmin, Employee).
public class RoleConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> entity)
    {
        entity.Property(e => e.Name).IsRequired();
        entity.Property(e => e.NormalizedName).IsRequired();

        // Fixed rows. They go into the migration, so every database has them.
        // Id and ConcurrencyStamp are written here, not made new each time, or EF Core would ask for a new migration at every run.
        entity.HasData(
            new IdentityRole<Guid> { Id = new Guid("b59c3926-d7ae-4dc3-a27d-2c6e68908af1"), Name = "SystemAdmin", NormalizedName = "SYSTEMADMIN", ConcurrencyStamp = "role-1" },
            new IdentityRole<Guid> { Id = new Guid("a6f849b0-52f1-452f-8575-1def8b71286d"), Name = "HrAdmin", NormalizedName = "HRADMIN", ConcurrencyStamp = "role-2" },
            new IdentityRole<Guid> { Id = new Guid("2078ed8a-95a1-4d8b-a96b-742a35ca13fe"), Name = "Employee", NormalizedName = "EMPLOYEE", ConcurrencyStamp = "role-3" });
    }
}
