using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace DB.Infra.Context;

public partial class MonexUpContext : DbContext
{
    public MonexUpContext()
    {
    }

    public MonexUpContext(DbContextOptions<MonexUpContext> options)
        : base(options)
    {
    }

    public virtual DbSet<InvoiceFee> InvoiceFees { get; set; }

    public virtual DbSet<Network> Networks { get; set; }

    public virtual DbSet<NetworkInvite> NetworkInvites { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<OrderPayment> OrderPayments { get; set; }

    public virtual DbSet<Product> Products { get; set; }

    public virtual DbSet<ProductCategory> ProductCategories { get; set; }

    public virtual DbSet<ProductImage> ProductImages { get; set; }

    public virtual DbSet<PaymentEvent> PaymentEvents { get; set; }

    public virtual DbSet<PaymentCustomer> PaymentCustomers { get; set; }


    public virtual DbSet<UserNetwork> UserNetworks { get; set; }

    public virtual DbSet<UserProfile> UserProfiles { get; set; }

    public virtual DbSet<Withdrawal> Withdrawals { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InvoiceFee>(entity =>
        {
            entity.HasKey(e => e.FeeId).HasName("monexup_pk_invoice_fee");

            entity.ToTable("monexup_invoice_fees");

            entity.Property(e => e.FeeId)
                .HasDefaultValueSql("nextval('monexup_invoice_commission_id_seq'::regclass)")
                .HasColumnName("fee_id");
            entity.Property(e => e.Amount).HasColumnName("amount");
            entity.Property(e => e.NetworkId).HasColumnName("network_id");
            entity.Property(e => e.PaidAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("paid_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.PaymentId).HasColumnName("payment_id");
            entity.Property(e => e.ReversedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("reversed_at");
            entity.Property(e => e.PaidAmountCentsAtRecord).HasColumnName("paid_amount_cents_at_record");
            entity.Property(e => e.Role).HasColumnName("role");
            entity.Property(e => e.WithdrawalDueDate)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("withdrawal_due_date");

            entity.HasIndex(e => e.PaymentId)
                .HasDatabaseName("ix_monexup_invoice_fees_payment_id");
            entity.HasIndex(e => new { e.PaymentId, e.UserId, e.Role })
                .IsUnique()
                .HasDatabaseName("ix_monexup_invoice_fees_payment_user_role")
                .HasFilter("payment_id IS NOT NULL");
            entity.HasIndex(e => e.NetworkId)
                .HasDatabaseName("ix_monexup_invoice_fees_network_unreversed")
                .HasFilter("reversed_at IS NULL");

            entity.HasOne(d => d.Payment).WithMany()
                .HasForeignKey(d => d.PaymentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("monexup_fk_invoice_fee_payment");

            entity.HasOne(d => d.Network).WithMany(p => p.InvoiceFees)
                .HasForeignKey(d => d.NetworkId)
                .HasConstraintName("monexup_fk_fee_network");
        });

        modelBuilder.Entity<Network>(entity =>
        {
            entity.HasKey(e => e.NetworkId).HasName("monexup_networks_pkey");

            entity.ToTable("monexup_networks");

            entity.Property(e => e.NetworkId)
                .HasDefaultValueSql("nextval('monexup_network_id_seq'::regclass)")
                .HasColumnName("network_id");
            entity.Property(e => e.Commission).HasColumnName("commission");
            entity.Property(e => e.Email)
                .HasMaxLength(180)
                .HasColumnName("email");
            entity.Property(e => e.Image)
                .HasMaxLength(110)
                .HasColumnName("image");
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(80)
                .HasColumnName("name");
            entity.Property(e => e.Plan)
                .HasDefaultValue(1)
                .HasColumnName("plan");
            entity.Property(e => e.Slug)
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnName("slug");
            entity.Property(e => e.Template)
                .HasMaxLength(20)
                .HasColumnName("template");
            entity.Property(e => e.Status)
                .HasDefaultValue(1)
                .HasColumnName("status");
            entity.Property(e => e.WithdrawalMin).HasColumnName("withdrawal_min");
            entity.Property(e => e.WithdrawalPeriod)
                .HasDefaultValue(0)
                .HasColumnName("withdrawal_period");
        });

        modelBuilder.Entity<NetworkInvite>(entity =>
        {
            entity.HasKey(e => e.InviteId).HasName("monexup_network_invites_pkey");

            entity.ToTable("monexup_network_invites");

            entity.Property(e => e.InviteId).HasColumnName("invite_id");
            entity.Property(e => e.NetworkId).HasColumnName("network_id");
            entity.Property(e => e.Email)
                .HasMaxLength(180)
                .IsRequired()
                .HasColumnName("email");
            entity.Property(e => e.InviterUserId).HasColumnName("inviter_user_id");
            entity.Property(e => e.Status)
                .HasDefaultValue(1)
                .HasColumnName("status");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp without time zone")
                .HasDefaultValueSql("(now() at time zone 'utc')")
                .HasColumnName("created_at");
            entity.Property(e => e.ConsumedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("consumed_at");
            entity.Property(e => e.ConsumedUserId).HasColumnName("consumed_user_id");

            // Partial unique index: at most one PENDING invite per (network, email).
            // The filter must use the COLUMN name — "Status" would silently produce
            // no index and allow duplicate pending invites.
            entity.HasIndex(e => new { e.NetworkId, e.Email })
                .IsUnique()
                .HasFilter("status = 1")
                .HasDatabaseName("ux_monexup_network_invites_pending");
            entity.HasIndex(e => new { e.NetworkId, e.Status })
                .HasDatabaseName("ix_monexup_network_invites_network_status");

            entity.HasOne(d => d.Network).WithMany(p => p.NetworkInvites)
                .HasForeignKey(d => d.NetworkId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("monexup_fk_network_invite_network");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("monexup_orders_pkey");

            entity.ToTable("monexup_orders");

            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.NetworkId).HasColumnName("network_id");
            entity.Property(e => e.SellerId).HasColumnName("seller_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.CustomerName).IsRequired().HasMaxLength(120).HasColumnName("customer_name");
            entity.Property(e => e.CustomerEmail).IsRequired().HasMaxLength(180).HasColumnName("customer_email");
            entity.Property(e => e.CustomerDocument).IsRequired().HasMaxLength(14).HasColumnName("customer_document");
            entity.Property(e => e.CustomerPhone).HasMaxLength(20).HasColumnName("customer_phone");
            entity.Property(e => e.Description).IsRequired().HasMaxLength(250).HasColumnName("description");
            entity.Property(e => e.Amount).HasColumnType("numeric(12,2)").HasColumnName("amount");
            entity.Property(e => e.Frequency).HasDefaultValue(0).HasColumnName("frequency");
            entity.Property(e => e.StartDate).HasColumnType("date").HasColumnName("start_date");
            entity.Property(e => e.PublicCode).IsRequired().HasMaxLength(32).HasColumnName("public_code");
            entity.Property(e => e.Status)
                .HasDefaultValue(1)
                .HasColumnName("status");
            entity.Property(e => e.PaymentMethod).HasColumnName("payment_method");
            entity.Property(e => e.GatewayCustomerId).HasMaxLength(64).HasColumnName("gateway_customer_id");
            entity.Property(e => e.GatewaySubscriptionId).HasMaxLength(64).HasColumnName("gateway_subscription_id");
            entity.Property(e => e.CardBrand).HasMaxLength(20).HasColumnName("card_brand");
            entity.Property(e => e.CardLast4).HasMaxLength(4).IsFixedLength().HasColumnName("card_last4");
            entity.Property(e => e.CanceledAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("canceled_at");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.ProductCode).HasMaxLength(30).HasColumnName("product_code");
            entity.Property(e => e.ProductName).HasMaxLength(120).HasColumnName("product_name");
            entity.Property(e => e.DeliveryAmount).HasColumnType("numeric(12,2)").HasDefaultValue(0m).HasColumnName("delivery_amount");
            entity.Property(e => e.CommissionType).HasColumnName("commission_type");
            entity.Property(e => e.CommissionValue).HasColumnType("numeric(12,2)").HasColumnName("commission_value");
            entity.Property(e => e.IsDonation).HasDefaultValue(false).HasColumnName("is_donation");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("updated_at");

            entity.HasIndex(e => e.PublicCode).IsUnique().HasDatabaseName("ux_monexup_orders_public_code");
            entity.HasIndex(e => e.GatewaySubscriptionId).IsUnique().HasDatabaseName("ux_monexup_orders_gateway_subscription");
            entity.HasIndex(e => new { e.NetworkId, e.Status }).HasDatabaseName("ix_monexup_orders_network_status");
            entity.HasIndex(e => e.UserId).HasDatabaseName("ix_monexup_orders_user");
            entity.HasIndex(e => e.ProductId).HasDatabaseName("ix_monexup_orders_product");

            entity.HasOne(d => d.Network).WithMany(p => p.Orders)
                .HasForeignKey(d => d.NetworkId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("monexup_fk_order_network");

            entity.HasOne(d => d.Product).WithMany(p => p.Orders)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("monexup_fk_order_product");
        });

        modelBuilder.Entity<ProductCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId).HasName("monexup_product_categories_pkey");

            entity.ToTable("monexup_product_categories");

            entity.Property(e => e.CategoryId).HasColumnName("category_id");
            entity.Property(e => e.NetworkId).HasColumnName("network_id");
            entity.Property(e => e.Name).IsRequired().HasMaxLength(80).HasColumnName("name");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");

            // A unicidade (network_id, lower(name)) é criada por SQL na migração (ux_monexup_product_categories_network_name).

            entity.HasOne(d => d.Network).WithMany(p => p.ProductCategories)
                .HasForeignKey(d => d.NetworkId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("monexup_fk_product_category_network");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.ProductId).HasName("monexup_products_pkey");

            entity.ToTable("monexup_products");

            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.NetworkId).HasColumnName("network_id");
            entity.Property(e => e.CategoryId).HasColumnName("category_id");
            entity.Property(e => e.Code).IsRequired().HasMaxLength(30).HasColumnName("code");
            entity.Property(e => e.Name).IsRequired().HasMaxLength(120).HasColumnName("name");
            entity.Property(e => e.Description).HasMaxLength(4000).HasColumnName("description");
            entity.Property(e => e.PriceType).HasDefaultValue(1).HasColumnName("price_type");
            entity.Property(e => e.Price).HasColumnType("numeric(12,2)").HasColumnName("price");
            entity.Property(e => e.DeliveryPrice).HasColumnType("numeric(12,2)").HasDefaultValue(0m).HasColumnName("delivery_price");
            entity.Property(e => e.CommissionType).HasColumnName("commission_type");
            entity.Property(e => e.CommissionValue).HasColumnType("numeric(12,2)").HasColumnName("commission_value");
            entity.Property(e => e.ProductType).HasDefaultValue(1).HasColumnName("product_type");
            entity.Property(e => e.Frequency).HasDefaultValue(0).HasColumnName("frequency");
            entity.Property(e => e.IsDonation).HasDefaultValue(false).HasColumnName("is_donation");
            entity.Property(e => e.Status).HasDefaultValue(1).HasColumnName("status");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("updated_at");

            entity.HasIndex(e => e.NetworkId).HasDatabaseName("ix_monexup_products_network");
            // A unicidade (network_id, lower(code)) é criada por SQL na migração (ux_monexup_products_network_code).

            entity.HasOne(d => d.Network).WithMany(p => p.Products)
                .HasForeignKey(d => d.NetworkId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("monexup_fk_product_network");

            entity.HasOne(d => d.Category).WithMany(p => p.Products)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("monexup_fk_product_category");
        });

        modelBuilder.Entity<ProductImage>(entity =>
        {
            entity.HasKey(e => e.ImageId).HasName("monexup_product_images_pkey");

            entity.ToTable("monexup_product_images");

            entity.Property(e => e.ImageId).HasColumnName("image_id");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.ImageKey).IsRequired().HasMaxLength(260).HasColumnName("image_key");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");
            entity.Property(e => e.IsMain).HasColumnName("is_main");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");

            entity.HasIndex(e => e.ProductId).HasDatabaseName("ix_monexup_product_images_product");

            entity.HasOne(d => d.Product).WithMany(p => p.Images)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("monexup_fk_product_image_product");
        });

        modelBuilder.Entity<OrderPayment>(entity =>
        {
            entity.HasKey(e => e.PaymentId).HasName("monexup_order_payments_pkey");

            entity.ToTable("monexup_order_payments");

            entity.Property(e => e.PaymentId).HasColumnName("payment_id");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.GatewayPaymentId).IsRequired().HasMaxLength(64).HasColumnName("gateway_payment_id");
            entity.Property(e => e.Method).HasColumnName("method");
            entity.Property(e => e.Amount).HasColumnType("numeric(12,2)").HasColumnName("amount");
            entity.Property(e => e.PaidAmount).HasColumnType("numeric(12,2)").HasColumnName("paid_amount");
            entity.Property(e => e.DueDate).HasColumnType("date").HasColumnName("due_date");
            entity.Property(e => e.Status).HasDefaultValue(1).HasColumnName("status");
            entity.Property(e => e.PixCopyPaste).HasColumnType("text").HasColumnName("pix_copy_paste");
            entity.Property(e => e.PixExpiresAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("pix_expires_at");
            entity.Property(e => e.BoletoLine).HasMaxLength(60).HasColumnName("boleto_line");
            entity.Property(e => e.CardBrand).HasMaxLength(20).HasColumnName("card_brand");
            entity.Property(e => e.CardLast4).HasMaxLength(4).IsFixedLength().HasColumnName("card_last4");
            entity.Property(e => e.PaidAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("paid_at");
            entity.Property(e => e.AppliedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("applied_at");
            entity.Property(e => e.ReversedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("reversed_at");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("updated_at");

            entity.HasIndex(e => e.GatewayPaymentId).IsUnique().HasDatabaseName("ux_order_payments_gateway");
            entity.HasIndex(e => e.OrderId).HasDatabaseName("ix_order_payments_order");
            entity.HasIndex(e => e.OrderId)
                .IsUnique()
                .HasDatabaseName("ux_order_payments_open_single")
                .HasFilter("status = 1 AND method <> 3");

            entity.HasOne(d => d.Order).WithMany(p => p.Payments)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("monexup_fk_order_payment_order");
        });

        modelBuilder.Entity<PaymentEvent>(entity =>
        {
            entity.HasKey(e => e.EventId).HasName("monexup_payment_events_pkey");

            entity.ToTable("monexup_payment_events");

            entity.Property(e => e.EventId).HasColumnName("event_id");
            entity.Property(e => e.GatewayEventId).IsRequired().HasMaxLength(80).HasColumnName("gateway_event_id");
            entity.Property(e => e.EventType).IsRequired().HasMaxLength(60).HasColumnName("event_type");
            entity.Property(e => e.GatewayPaymentId).HasMaxLength(64).HasColumnName("gateway_payment_id");
            entity.Property(e => e.ReceivedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("received_at");
            entity.Property(e => e.ProcessedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("processed_at");
            entity.Property(e => e.Error).HasMaxLength(250).HasColumnName("error");

            entity.HasIndex(e => e.GatewayEventId).IsUnique().HasDatabaseName("ux_payment_events_gateway_event");
        });

        modelBuilder.Entity<PaymentCustomer>(entity =>
        {
            entity.HasKey(e => e.CustomerId).HasName("monexup_payment_customers_pkey");

            entity.ToTable("monexup_payment_customers");

            entity.Property(e => e.CustomerId).HasColumnName("customer_id");
            entity.Property(e => e.Document).IsRequired().HasMaxLength(14).HasColumnName("document");
            entity.Property(e => e.GatewayCustomerId).IsRequired().HasMaxLength(64).HasColumnName("gateway_customer_id");
            entity.Property(e => e.Name).HasMaxLength(120).HasColumnName("name");
            entity.Property(e => e.Email).HasMaxLength(180).HasColumnName("email");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("updated_at");

            entity.HasIndex(e => e.Document).IsUnique().HasDatabaseName("ux_payment_customers_document");
        });

        modelBuilder.Entity<UserNetwork>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.NetworkId }).HasName("monexup_pk_user_network");

            entity.ToTable("monexup_user_networks");

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.NetworkId).HasColumnName("network_id");
            entity.Property(e => e.ProfileId).HasColumnName("profile_id");
            entity.Property(e => e.ReferrerId).HasColumnName("referrer_id");
            entity.Property(e => e.Role)
                .HasDefaultValue(0)
                .HasColumnName("role");
            entity.Property(e => e.Status)
                .HasDefaultValue(1)
                .HasColumnName("status");
            entity.Property(e => e.InvitedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("invited_at");

            entity.HasOne(d => d.Network).WithMany(p => p.UserNetworks)
                .HasForeignKey(d => d.NetworkId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("monexup_fk_user_network_network");

            entity.HasOne(d => d.Profile).WithMany(p => p.UserNetworks)
                .HasForeignKey(d => d.ProfileId)
                .HasConstraintName("monexup_fk_user_network_profile");
        });

        modelBuilder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(e => e.ProfileId).HasName("monexup_user_profiles_pkey");

            entity.ToTable("monexup_user_profiles");

            entity.Property(e => e.ProfileId)
                .HasDefaultValueSql("nextval('monexup_profile_id_seq'::regclass)")
                .HasColumnName("profile_id");
            entity.Property(e => e.Commission).HasColumnName("commission");
            entity.Property(e => e.Level)
                .HasDefaultValue(1)
                .HasColumnName("level");
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(80)
                .HasColumnName("name");
            entity.Property(e => e.NetworkId).HasColumnName("network_id");

            entity.HasOne(d => d.Network).WithMany(p => p.UserProfiles)
                .HasForeignKey(d => d.NetworkId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("monexup_fk_user_profile_network");
        });

        modelBuilder.Entity<Withdrawal>(entity =>
        {
            entity.HasKey(e => e.WithdrawalId).HasName("monexup_withdrawals_pkey");

            entity.ToTable("monexup_withdrawals");

            entity.Property(e => e.WithdrawalId).HasColumnName("withdrawal_id");
            entity.Property(e => e.Duedate)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("duedate");
            entity.Property(e => e.NetworkId).HasColumnName("network_id");
            entity.Property(e => e.Status)
                .HasDefaultValue(1)
                .HasColumnName("status");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Network).WithMany(p => p.Withdrawals)
                .HasForeignKey(d => d.NetworkId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("monexup_fk_withdrawal_network");
        });
        modelBuilder.HasSequence("monexup_network_id_seq");
        modelBuilder.HasSequence("monexup_profile_id_seq");
        modelBuilder.HasSequence("monexup_invoice_commission_id_seq");

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("monexup_users_pkey");

            entity.ToTable("monexup_users");

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.Name)
                .HasMaxLength(120)
                .IsRequired()
                .HasColumnName("name");
            entity.Property(e => e.Slug)
                .HasMaxLength(60)
                .IsRequired()
                .HasColumnName("slug");
            entity.Property(e => e.Email)
                .HasMaxLength(180)
                .IsRequired()
                .HasColumnName("email");
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .IsRequired()
                .HasColumnName("phone");
            entity.Property(e => e.IdDocument)
                .HasMaxLength(18)
                .IsRequired()
                .HasColumnName("id_document");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(260)
                .HasColumnName("password_hash");
            entity.Property(e => e.IsAdmin)
                .HasDefaultValue(false)
                .HasColumnName("is_admin");
            entity.Property(e => e.FailedLoginCount)
                .HasDefaultValue(0)
                .HasColumnName("failed_login_count");
            entity.Property(e => e.LockoutUntil)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("lockout_until");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp without time zone")
                .HasDefaultValueSql("(now() at time zone 'utc')")
                .HasColumnName("created_at");
            entity.Property(e => e.UpdatedAt)
                .HasColumnType("timestamp without time zone")
                .HasDefaultValueSql("(now() at time zone 'utc')")
                .HasColumnName("updated_at");

            entity.HasIndex(e => e.Email)
                .IsUnique()
                .HasDatabaseName("ux_monexup_users_email");
            entity.HasIndex(e => e.Slug)
                .IsUnique()
                .HasDatabaseName("ux_monexup_users_slug");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
