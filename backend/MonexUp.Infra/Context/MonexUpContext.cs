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

    public virtual DbSet<OrderItem> OrderItems { get; set; }

    public virtual DbSet<ProductLink> ProductLinks { get; set; }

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
            entity.Property(e => e.ProxyPayInvoiceId).HasColumnName("proxypay_invoice_id");
            entity.Property(e => e.ReversedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("reversed_at");
            entity.Property(e => e.PaidAmountCentsAtRecord).HasColumnName("paid_amount_cents_at_record");
            entity.Property(e => e.Role).HasColumnName("role");
            entity.Property(e => e.WithdrawalDueDate)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("withdrawal_due_date");

            entity.HasIndex(e => e.ProxyPayInvoiceId)
                .HasDatabaseName("ix_monexup_invoice_fees_proxypay_invoice_id");
            entity.HasIndex(e => new { e.ProxyPayInvoiceId, e.UserId, e.Role })
                .IsUnique()
                .HasDatabaseName("ix_monexup_invoice_fees_proxypay_invoice_user_role")
                .HasFilter("proxypay_invoice_id IS NOT NULL");
            entity.HasIndex(e => e.NetworkId)
                .HasDatabaseName("ix_monexup_invoice_fees_network_unreversed")
                .HasFilter("reversed_at IS NULL");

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
            entity.Property(e => e.LofnStoreId).HasColumnName("lofn_store_id");
            entity.HasIndex(e => e.LofnStoreId).HasDatabaseName("ix_monexup_networks_lofn_store_id");
            entity.Property(e => e.ProxyPayStoreId).HasColumnName("proxypay_store_id");
            entity.Property(e => e.ProxyPayClientId)
                .HasMaxLength(64)
                .HasColumnName("proxypay_client_id");
            entity.HasIndex(e => e.ProxyPayStoreId).HasDatabaseName("ix_monexup_networks_proxypay_store_id");
        });

        modelBuilder.Entity<ProductLink>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("monexup_product_links_pkey");

            entity.ToTable("monexup_product_links");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.LofnProductId).HasColumnName("lofn_product_id");
            entity.Property(e => e.NetworkId).HasColumnName("network_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp without time zone")
                .HasDefaultValueSql("(now() at time zone 'utc')")
                .HasColumnName("created_at");

            entity.HasIndex(e => e.LofnProductId)
                .IsUnique()
                .HasDatabaseName("ix_monexup_product_links_lofn_product_id");
            entity.HasIndex(e => new { e.NetworkId, e.UserId })
                .HasDatabaseName("ix_monexup_product_links_network_user");
            entity.HasIndex(e => e.UserId)
                .HasDatabaseName("ix_monexup_product_links_user");

            entity.HasOne(d => d.Network).WithMany(p => p.ProductLinks)
                .HasForeignKey(d => d.NetworkId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("monexup_fk_product_link_network");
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
            entity.Property(e => e.CreatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.NetworkId).HasColumnName("network_id");
            entity.Property(e => e.SellerId).HasColumnName("seller_id");
            entity.Property(e => e.Status)
                .HasDefaultValue(1)
                .HasColumnName("status");
            entity.Property(e => e.UpdatedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("updated_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.ProxyPayInvoiceId).HasColumnName("proxypay_invoice_id");
            entity.HasIndex(e => e.ProxyPayInvoiceId)
                .HasDatabaseName("ix_monexup_orders_proxypay_invoice_id");

            entity.HasOne(d => d.Network).WithMany(p => p.Orders)
                .HasForeignKey(d => d.NetworkId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("monexup_fk_order_network");
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.ItemId).HasName("monexup_order_items_pkey");

            entity.ToTable("monexup_order_items");

            entity.Property(e => e.ItemId).HasColumnName("item_id");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.Quantity)
                .HasDefaultValue(1)
                .HasColumnName("quantity");
            entity.Property(e => e.Amount)
                .HasColumnType("numeric")
                .HasColumnName("amount");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderItems)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("monexup_fk_order_item");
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
