using Microsoft.EntityFrameworkCore;

namespace CS331_FinalProject;

public class DatabaseConnection(DbContextOptions<DatabaseConnection> options) : DbContext(options)
{
    public DbSet<UserInfo> Users { get; set; }
    public DbSet<GameProgress> GameProgress { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GameProgress>()
            .HasOne<UserInfo>().WithOne()
            .HasForeignKey<GameProgress>(game => game.Username)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Initialize()
    {
        Database.EnsureCreated();
        // EnsureCreated does not add tables to an existing database. This additive
        // upgrade preserves accounts created before the clicker game was added.
        Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS "GameProgress" (
                "Username" TEXT NOT NULL CONSTRAINT "PK_GameProgress" PRIMARY KEY,
                "Score" REAL NOT NULL,
                "AutoClickers" INTEGER NOT NULL,
                "GodClicks" INTEGER NOT NULL,
                "UpdatedAt" INTEGER NOT NULL,
                FOREIGN KEY ("Username") REFERENCES "Users" ("Username") ON DELETE CASCADE
            );
            """);
    }
}
