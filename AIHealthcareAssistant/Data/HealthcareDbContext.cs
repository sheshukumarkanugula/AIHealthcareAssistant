
using AIHealthcareAssistant.Models;
using Microsoft.EntityFrameworkCore;

namespace AIHealthcareAssistant.Data
{
    public class HealthcareDbContext : DbContext
    {
        public HealthcareDbContext(
            DbContextOptions<HealthcareDbContext> options)
            : base(options)
        {
        }

        public DbSet<Member> Members { get; set; }
        public DbSet<Claim> Claims { get; set; }
        public DbSet<Conversation> Conversations { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Member>().ToTable("Members");
            modelBuilder.Entity<Member>().HasKey(m => m.MemberId);

            modelBuilder.Entity<Claim>().ToTable("Claims");
            modelBuilder.Entity<Claim>().HasKey(c => c.ClaimId);

            modelBuilder.Entity<Conversation>().ToTable("Conversations");

            modelBuilder.Entity<Conversation>()
                .HasKey(c => c.ConversationId);

            modelBuilder.Entity<Conversation>()
                .Property(c => c.ConversationId)
                .HasMaxLength(100)
                .IsRequired();

            modelBuilder.Entity<Conversation>()
                .Property(c => c.Title)
                .HasMaxLength(200)
                .IsRequired();

            // UserId will initially be nullable for migration
            modelBuilder.Entity<Conversation>()
                .Property(c => c.UserId)
                .IsRequired(false);

            // Identity user navigation is managed by IdentityDbContext
            modelBuilder.Entity<Conversation>()
    .Property(c => c.UserId)
    .HasMaxLength(450)
    .IsRequired();

            modelBuilder.Entity<ChatMessage>().ToTable("ChatMessages");

            modelBuilder.Entity<ChatMessage>()
                .HasKey(m => m.MessageId);

            modelBuilder.Entity<ChatMessage>()
                .Property(m => m.ConversationId)
                .HasMaxLength(100)
                .IsRequired();

            modelBuilder.Entity<ChatMessage>()
                .Property(m => m.Sender)
                .HasMaxLength(20)
                .IsRequired();

            modelBuilder.Entity<Conversation>()
                .HasMany(c => c.Messages)
                .WithOne(m => m.Conversation)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            base.OnModelCreating(modelBuilder);
        }
    }
}
