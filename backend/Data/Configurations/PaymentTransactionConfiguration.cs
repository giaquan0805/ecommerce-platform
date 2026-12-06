using ecommerce_platform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ecommerce_platform.Data.Configurations
{
    public class PaymentTransactionConfiguration
        : IEntityTypeConfiguration<PaymentTransaction>
    {
        public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
        {
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Provider)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            builder.Property(x => x.OrderCode)
                .IsRequired();

            builder.Property(x => x.PaymentLinkId)
                .HasMaxLength(150);

            builder.Property(x => x.TransactionReference)
                .HasMaxLength(150);

            builder.Property(x => x.CheckoutUrl)
                .HasColumnType("text");

            builder.Property(x => x.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .IsRequired();

            // Indexes
            builder.HasIndex(x => x.OrderCode)
                .IsUnique();

            builder.HasIndex(x => x.PaymentLinkId)
                .IsUnique()
                .HasFilter("\"PaymentLinkId\" IS NOT NULL");

            builder.HasIndex(x => x.TransactionReference)
                .IsUnique()
                .HasFilter("\"TransactionReference\" IS NOT NULL");

            builder.HasIndex(x => x.CheckoutId)
                .IsUnique()
                .HasFilter(
                    "\"CheckoutId\" IS NOT NULL AND \"Status\" = 'Pending'"
                );

            builder.HasIndex(x => x.AIPackagePaymentId)
                .IsUnique()
                .HasFilter(
                    "\"AIPackagePaymentId\" IS NOT NULL AND \"Status\" = 'Pending'"
                );

            // Check Constraints
            builder.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_PaymentTransactions_Amount",
                    "\"Amount\" > 0"
                );

                t.HasCheckConstraint(
                    "CK_PaymentTransactions_OrderCode",
                    "\"OrderCode\" > 0"
                );

                t.HasCheckConstraint(
                    "CK_PaymentTransactions_PaymentTarget",
                    """
                    (
                        "CheckoutId" IS NOT NULL
                        AND "AIPackagePaymentId" IS NULL
                    )
                    OR
                    (
                        "CheckoutId" IS NULL
                        AND "AIPackagePaymentId" IS NOT NULL
                    )
                    """
                );

                t.HasCheckConstraint(
                    "CK_PaymentTransactions_StatusPaidAt",
                    """
                    (
                        "Status" = 'Paid'
                        AND "PaidAt" IS NOT NULL
                    )
                    OR
                    (
                        "Status" IN ('Pending', 'Failed', 'Cancelled', 'Expired')
                        AND "PaidAt" IS NULL
                    )
                    """
                );
            });

            // Relationships
            builder.HasOne(x => x.Checkout)
                .WithMany(x => x.PaymentTransactions)
                .HasForeignKey(x => x.CheckoutId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.AIPackagePayment)
                .WithMany(x => x.PaymentTransactions)
                .HasForeignKey(x => x.AIPackagePaymentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}