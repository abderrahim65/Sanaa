using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SANAA.Api.Domain;

namespace SANAA.Api.Infrastructure;

public sealed class SanaaDbContext(
    DbContextOptions<SanaaDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Product> Products => Set<Product>();

    public DbSet<CustomRequest> CustomRequests => Set<CustomRequest>();

    public DbSet<RequestMessage> RequestMessages => Set<RequestMessage>();

    public DbSet<Quote> Quotes => Set<Quote>();

    public DbSet<QuoteLine> QuoteLines => Set<QuoteLine>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();

    public DbSet<SearchQueryLog> SearchQueryLogs => Set<SearchQueryLog>();

    public DbSet<SearchFeedback> SearchFeedback => Set<SearchFeedback>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        if (Database.IsNpgsql())
        {
            builder.HasSequence<long>("RequestReferenceSequence");
            builder.HasSequence<long>("QuoteReferenceSequence");
            builder.HasSequence<long>("OrderReferenceSequence");
        }

        builder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(product => product.Id);
            entity.HasIndex(product => product.Slug).IsUnique();
            entity.HasIndex(product => new { product.IsPublished, product.IsArchived });
            entity.Property(product => product.Name).IsRequired();
            entity.Property(product => product.Slug).IsRequired();
            entity.Property(product => product.Category).IsRequired();
            entity.Property(product => product.Description).IsRequired();
            entity.Property(product => product.ShortDescription).IsRequired();
            entity.Property(product => product.Material).IsRequired();
            entity.Property(product => product.Finish).IsRequired();
            entity.Property(product => product.SearchText).IsRequired();
        });

        builder.Entity<AppUser>(entity =>
        {
            entity.Property(user => user.DisplayName).HasMaxLength(120).IsRequired();
            entity.Property(user => user.IsActive).IsRequired();
            entity.Property(user => user.CreatedAt).IsRequired();
        });

        builder.Entity<CustomRequest>(entity =>
        {
            entity.ToTable("CustomRequests");
            entity.HasKey(request => request.Id);
            entity.HasIndex(request => request.Reference).IsUnique();
            entity.HasIndex(request => new { request.ClientId, request.CreatedAt });
            entity.Property(request => request.Reference).HasMaxLength(32).IsRequired();
            entity.Property(request => request.Category).HasMaxLength(40).IsRequired();
            entity.Property(request => request.Material).HasMaxLength(100).IsRequired();
            entity.Property(request => request.Finish).HasMaxLength(100).IsRequired();
            entity.Property(request => request.Description).HasMaxLength(2000).IsRequired();
            entity.Property(request => request.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasOne(request => request.Client)
                .WithMany()
                .HasForeignKey(request => request.ClientId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(request => request.Product)
                .WithMany()
                .HasForeignKey(request => request.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(request => request.Order)
                .WithOne(order => order.Request)
                .HasForeignKey<Order>(order => order.RequestId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RequestMessage>(entity =>
        {
            entity.ToTable("RequestMessages");
            entity.HasKey(message => message.Id);
            entity.HasIndex(message => new { message.RequestId, message.CreatedAt });
            entity.Property(message => message.AuthorRole).HasMaxLength(20).IsRequired();
            entity.Property(message => message.Body).HasMaxLength(4000).IsRequired();
            entity.HasOne(message => message.Request)
                .WithMany(request => request.Messages)
                .HasForeignKey(message => message.RequestId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(message => message.Author)
                .WithMany()
                .HasForeignKey(message => message.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Quote>(entity =>
        {
            entity.ToTable("Quotes", table =>
                table.HasCheckConstraint("CK_Quotes_Version", "\"Version\" >= 1"));
            entity.HasKey(quote => quote.Id);
            entity.HasIndex(quote => quote.Number).IsUnique();
            entity.HasIndex(quote => new { quote.RequestId, quote.Version }).IsUnique();
            entity.HasIndex(quote => quote.RequestId)
                .IsUnique()
                .HasFilter("\"Status\" = 'Accepted'");
            entity.Property(quote => quote.Number).HasMaxLength(32).IsRequired();
            entity.Property(quote => quote.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(quote => quote.TotalAmount).HasPrecision(12, 2);
            entity.Property(quote => quote.Currency).HasMaxLength(3).IsRequired();
            entity.Property(quote => quote.ValidUntil).HasColumnType("date");
            entity.HasOne(quote => quote.Request)
                .WithMany(request => request.Quotes)
                .HasForeignKey(quote => quote.RequestId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(quote => quote.CreatedByUser)
                .WithMany()
                .HasForeignKey(quote => quote.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<QuoteLine>(entity =>
        {
            entity.ToTable("QuoteLines", table =>
                table.HasCheckConstraint("CK_QuoteLines_Quantity", "\"Quantity\" > 0"));
            entity.HasKey(line => line.Id);
            entity.HasIndex(line => new { line.QuoteId, line.Position }).IsUnique();
            entity.Property(line => line.Designation).HasMaxLength(200).IsRequired();
            entity.Property(line => line.UnitPrice).HasPrecision(12, 2);
            entity.Property(line => line.LineTotal).HasPrecision(12, 2);
            entity.HasOne(line => line.Quote)
                .WithMany(quote => quote.Lines)
                .HasForeignKey(line => line.QuoteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(order => order.Id);
            entity.HasIndex(order => order.Reference).IsUnique();
            entity.HasIndex(order => order.RequestId).IsUnique();
            entity.HasIndex(order => order.QuoteId).IsUnique();
            entity.Property(order => order.Reference).HasMaxLength(32).IsRequired();
            entity.Property(order => order.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(order => order.TargetDate).HasColumnType("date");
            entity.HasOne(order => order.Quote)
                .WithOne(quote => quote.Order)
                .HasForeignKey<Order>(order => order.QuoteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<OrderStatusHistory>(entity =>
        {
            entity.ToTable("OrderStatusHistory");
            entity.HasKey(history => history.Id);
            entity.HasIndex(history => new { history.OrderId, history.ChangedAt });
            entity.Property(history => history.FromStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(history => history.ToStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(history => history.Note).HasMaxLength(500);
            entity.HasOne(history => history.Order)
                .WithMany(order => order.History)
                .HasForeignKey(history => history.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(history => history.Author)
                .WithMany()
                .HasForeignKey(history => history.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SearchQueryLog>(entity =>
        {
            entity.ToTable("SearchQueryLogs");
            entity.HasKey(log => log.Id);
            entity.HasIndex(log => log.CreatedAt);
            entity.Property(log => log.TextHash).HasMaxLength(64).IsRequired();
            entity.Property(log => log.ModelVersion).HasMaxLength(120).IsRequired();
            entity.Property(log => log.IndexVersion).HasMaxLength(80).IsRequired();
            entity.Property(log => log.Mode).HasMaxLength(20).IsRequired();
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(log => log.ClientId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<SearchFeedback>(entity =>
        {
            entity.ToTable("SearchFeedback");
            entity.HasKey(feedback => feedback.Id);
            entity.HasIndex(feedback => new { feedback.SearchQueryLogId, feedback.ClientId }).IsUnique();
            entity.HasIndex(feedback => feedback.CreatedAt);
            entity.Property(feedback => feedback.ModelVersion).HasMaxLength(120).IsRequired();
            entity.Property(feedback => feedback.IndexVersion).HasMaxLength(80).IsRequired();
            entity.HasOne(feedback => feedback.SearchQueryLog)
                .WithMany()
                .HasForeignKey(feedback => feedback.SearchQueryLogId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(feedback => feedback.Product)
                .WithMany()
                .HasForeignKey(feedback => feedback.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(feedback => feedback.ClientId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        if (Database.IsSqlite())
        {
            var utcTicksConverter = new ValueConverter<DateTimeOffset, long>(
                value => value.UtcTicks,
                ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
            foreach (var property in builder.Model.GetEntityTypes()
                         .SelectMany(entity => entity.GetProperties())
                         .Where(property =>
                             property.ClrType == typeof(DateTimeOffset)
                             || Nullable.GetUnderlyingType(property.ClrType) == typeof(DateTimeOffset)))
            {
                property.SetValueConverter(utcTicksConverter);
            }
        }
    }
}
