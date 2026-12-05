using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using UrbanHazardMap.Models;

namespace UrbanHazardMap.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<IssueReport> IssueReportsq { get; set; }
        public DbSet<VolunteerEvent> VolunteerEvents { get; set; }
    }

}
