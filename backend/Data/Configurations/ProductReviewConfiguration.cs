using ecommerce_platform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ecommerce_platform.Data.Configurations
{
    public class ProductReviewConfiguration
        : IEntityTypeConfiguration<ProductReview>
    {
        public void Configure(EntityTypeBuilder<ProductReview> builder)
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Rating)
                .IsRequired();

            builder.Property(x => x.Comment)
                .HasMaxLength(2000);

            builder.Property(x => x.IsHidden)
                .HasDefaultValue(false);

            builder.Property(x => x.CreatedAt)
                .IsRequired();

            // Indexes
            builder.HasIndex(x => x.OrderItemId)
                .IsUnique();

            builder.HasIndex(x => new
            {
                x.ProductId,
                x.CreatedAt
            });

            // Check Constraints
            builder.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_ProductReviews_Rating",
                    "\"Rating\" BETWEEN 1 AND 5"
                );
            });

            // Relationships
            builder.HasOne(x => x.User)
                .WithMany(x => x.ProductReviews)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Product)
                .WithMany(x => x.Reviews)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.OrderItem)
                .WithOne(x => x.Review)
                .HasForeignKey<ProductReview>(x => x.OrderItemId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}