using Microsoft.EntityFrameworkCore;

namespace CS331_FinalProject
{
    public class DatabaseConnection : DbContext
    {
        public DbSet<UserInfo> Users { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite("Data Source=users.db");
        }
    }
}
