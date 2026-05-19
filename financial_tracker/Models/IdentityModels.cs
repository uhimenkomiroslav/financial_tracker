using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;

namespace financial_tracker.Models
{
    public class CustomUserRole : IdentityUserRole<int> { }
    public class CustomUserLogin : IdentityUserLogin<int> { }
    public class CustomUserClaim : IdentityUserClaim<int> { }

    public class CustomRole : IdentityRole<int, CustomUserRole>
    {
        public CustomRole() { }
        public CustomRole(string name) { Name = name; }
    }

    public class ApplicationUser : IdentityUser<int, CustomUserLogin, CustomUserRole, CustomUserClaim>
    {
        public decimal Balance { get; set; }
        public int TotalPoints { get; set; }
        public string Currency { get; set; }
        public string Language { get; set; }
        public string ProfileImagePath { get; set; }
        public DateTime RegistrationDate { get; set; }
        public bool IsHiddenInRating { get; set; }

        public async Task<ClaimsIdentity> GenerateUserIdentityAsync(UserManager<ApplicationUser, int> manager)
        {
            return await manager.CreateIdentityAsync(this, DefaultAuthenticationTypes.ApplicationCookie);
        }
    }

    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, CustomRole, int, CustomUserLogin, CustomUserRole, CustomUserClaim>
    {
        public ApplicationDbContext() : base("DefaultConnection")
        {
            Database.SetInitializer<ApplicationDbContext>(null);
        }

        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Quest> Quests { get; set; }
        // Додано для збереження виконаних квестів
        public DbSet<CompletedQuest> CompletedQuests { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ApplicationUser>().ToTable("Users");
            modelBuilder.Entity<CustomRole>().ToTable("Roles");
            modelBuilder.Entity<CustomUserRole>().ToTable("UserRoles");
            modelBuilder.Entity<CustomUserLogin>().ToTable("UserLogins");
            modelBuilder.Entity<CustomUserClaim>().ToTable("UserClaims");

            modelBuilder.Entity<Transaction>().ToTable("Transactions");
            modelBuilder.Entity<Category>().ToTable("Categories");
            modelBuilder.Entity<Quest>().ToTable("Quests");
            // Прив'язка нової таблиці
            modelBuilder.Entity<CompletedQuest>().ToTable("CompletedQuests");

            modelBuilder.Entity<Transaction>()
                .HasRequired(t => t.CategoryObject)
                .WithMany(c => c.Transactions)
                .HasForeignKey(t => t.Category_Id);
        }

        public static ApplicationDbContext Create() => new ApplicationDbContext();
    }
}