-- ============================================================
-- MonexUp Database Schema
-- PostgreSQL
-- Migration AsaasPayments (2026-12-14, spec 021): ProxyPay/AbacatePay history wiped; DROPPED
--   monexup_order_items, orders.proxypay_invoice_id, networks.proxypay_*; invoice_fees.proxypay_invoice_id
--   -> payment_id; orders reshaped (cobranca); NEW monexup_order_payments, monexup_payment_events,
--   monexup_payment_customers. Older notes below are historical.
-- Generated: 2026-04-03
-- Last updated: 2026-12-14 (feature 021 Asaas payments — migration AsaasPayments)
-- Prefix: monexup_
--
-- Feature 005 changes:
--   * monexup_networks: + proxypay_store_id, proxypay_client_id (lazy 1:1 store)
--   * monexup_orders:
--       - + proxypay_invoice_id  -> link to ProxyPay invoice issued at PIX QR creation
--   * monexup_invoice_fees:
--       - DROPPED column invoice_id and FK monexup_fk_fee_invoice
--         (MonexUp Invoice entity removed; ProxyPay InvoiceInfo is the canonical
--          invoice. Fees are keyed by proxypay_invoice_id only.)
--       - + proxypay_invoice_id, reversed_at, paid_amount_cents_at_record, role
--       - + withdrawal_due_date  (snapshot of paid_at + Network.WithdrawalPeriod
--          taken at fee creation; eliminates joins to Invoice/Order/Network for
--          available-balance computation)
--       - UNIQUE (proxypay_invoice_id, user_id, role) WHERE proxypay_invoice_id
--         IS NOT NULL  -> idempotent upsert from completion-redirect + poller
--       - partial index on (network_id) WHERE reversed_at IS NULL  -> fast
--         per-network commission balance
--   * monexup_invoices: DROPPED  (canonical invoice now lives in ProxyPay)
--
-- Feature 009 (referrer-invite):
--   * monexup_user_networks: + referrer_id  -> who referred this member into the
--     network (nullable; drives the hierarchy tree in feature 010).
--
-- Feature 012 (invite visibility on /admin/teams):
--   * monexup_network_invites: NEW  -> invites sent to e-mails with no NAuth
--     account. They cannot live in monexup_user_networks (PK needs a user id),
--     so they get their own table and stay visible until sign-up or cancel.
--   * monexup_user_networks: + invited_at  -> non-null when the membership came
--     from an invite; null for self-service RequestAccess. This is the only
--     discriminator between the two (referrer_id is set by both paths).
--
-- Feature 011 (commission ledger): no schema change — reuses monexup_invoice_fees
--   (reversed_at / withdrawal_due_date power the balance + statement). Commission
--   is generated on paid PIX and never written with amount = 0.
--
-- Migration AddOrderItemAmount (2026-07-07):
--   * monexup_order_items: + amount NUMERIC NULL  -> per-item charged amount
--     (authoritative commission base).
--   * monexup_networks:    + template VARCHAR(20) NULL.
-- ============================================================

-- Sequences
CREATE SEQUENCE IF NOT EXISTS monexup_network_id_seq;
CREATE SEQUENCE IF NOT EXISTS monexup_profile_id_seq;
CREATE SEQUENCE IF NOT EXISTS monexup_invoice_commission_id_seq;

-- ============================================================
-- Table: monexup_networks
-- ============================================================
CREATE TABLE monexup_networks (
    network_id BIGINT NOT NULL DEFAULT nextval('monexup_network_id_seq'::regclass),
    name VARCHAR(80) NOT NULL,
    email VARCHAR(180),
    commission DOUBLE PRECISION NOT NULL DEFAULT 0,
    withdrawal_min DOUBLE PRECISION NOT NULL DEFAULT 0,
    withdrawal_period INTEGER NOT NULL DEFAULT 0,
    status INTEGER NOT NULL DEFAULT 1,
    slug VARCHAR(100) NOT NULL,
    template VARCHAR(20) NULL,
    plan INTEGER NOT NULL DEFAULT 1,
    image VARCHAR(110),
    CONSTRAINT monexup_networks_pkey PRIMARY KEY (network_id)
);

-- ============================================================
-- Table: monexup_user_profiles
-- ============================================================
CREATE TABLE monexup_user_profiles (
    profile_id BIGINT NOT NULL DEFAULT nextval('monexup_profile_id_seq'::regclass),
    network_id BIGINT NOT NULL,
    name VARCHAR(80) NOT NULL,
    commission DOUBLE PRECISION NOT NULL DEFAULT 0,
    level INTEGER NOT NULL DEFAULT 1,
    CONSTRAINT monexup_user_profiles_pkey PRIMARY KEY (profile_id),
    CONSTRAINT monexup_fk_user_profile_network FOREIGN KEY (network_id)
        REFERENCES monexup_networks (network_id) ON DELETE SET NULL
);

CREATE INDEX idx_monexup_user_profiles_network_id ON monexup_user_profiles (network_id);

-- ============================================================
-- Table: monexup_user_networks
-- ============================================================
CREATE TABLE monexup_user_networks (
    user_id BIGINT NOT NULL,
    network_id BIGINT NOT NULL,
    profile_id BIGINT,
    referrer_id BIGINT,
    role INTEGER NOT NULL DEFAULT 0,
    status INTEGER NOT NULL DEFAULT 1,
    invited_at TIMESTAMP WITHOUT TIME ZONE,
    CONSTRAINT monexup_pk_user_network PRIMARY KEY (user_id, network_id),
    CONSTRAINT monexup_fk_user_network_network FOREIGN KEY (network_id)
        REFERENCES monexup_networks (network_id) ON DELETE SET NULL,
    CONSTRAINT monexup_fk_user_network_profile FOREIGN KEY (profile_id)
        REFERENCES monexup_user_profiles (profile_id)
);

CREATE INDEX idx_monexup_user_networks_network_id ON monexup_user_networks (network_id);
CREATE INDEX idx_monexup_user_networks_profile_id ON monexup_user_networks (profile_id);

-- ============================================================
-- Table: monexup_orders (cobranca; feature 021)
-- Provider ids live only in gateway_* columns and never leave the API.
-- ============================================================
CREATE TABLE monexup_orders (
    order_id BIGINT GENERATED BY DEFAULT AS IDENTITY,
    network_id BIGINT NOT NULL,
    seller_id BIGINT NULL,
    user_id BIGINT NULL,
    customer_name VARCHAR(120) NOT NULL,
    customer_email VARCHAR(180) NOT NULL,
    customer_document VARCHAR(14) NOT NULL,
    customer_phone VARCHAR(20) NULL,
    description VARCHAR(250) NOT NULL,
    amount NUMERIC(12,2) NOT NULL,
    frequency INTEGER NOT NULL DEFAULT 0,
    start_date DATE NOT NULL,
    public_code VARCHAR(32) NOT NULL,
    status INTEGER NOT NULL DEFAULT 1,
    payment_method INTEGER NULL,
    gateway_customer_id VARCHAR(64) NULL,
    gateway_subscription_id VARCHAR(64) NULL,
    card_brand VARCHAR(20) NULL,
    card_last4 CHAR(4) NULL,
    canceled_at TIMESTAMP WITHOUT TIME ZONE NULL,
    created_at TIMESTAMP WITHOUT TIME ZONE NOT NULL,
    updated_at TIMESTAMP WITHOUT TIME ZONE NOT NULL,
    CONSTRAINT monexup_orders_pkey PRIMARY KEY (order_id),
    CONSTRAINT monexup_fk_order_network FOREIGN KEY (network_id)
        REFERENCES monexup_networks (network_id)
);

CREATE UNIQUE INDEX ux_monexup_orders_public_code ON monexup_orders (public_code);
CREATE UNIQUE INDEX ux_monexup_orders_gateway_subscription ON monexup_orders (gateway_subscription_id);
CREATE INDEX ix_monexup_orders_network_status ON monexup_orders (network_id, status);
CREATE INDEX ix_monexup_orders_user ON monexup_orders (user_id);

-- ============================================================
-- Table: monexup_order_payments (parcela)
-- ============================================================
CREATE TABLE monexup_order_payments (
    payment_id BIGINT GENERATED BY DEFAULT AS IDENTITY,
    order_id BIGINT NOT NULL,
    gateway_payment_id VARCHAR(64) NOT NULL,
    method INTEGER NOT NULL,
    amount NUMERIC(12,2) NOT NULL,
    paid_amount NUMERIC(12,2) NULL,
    due_date DATE NOT NULL,
    status INTEGER NOT NULL DEFAULT 1,
    pix_copy_paste TEXT NULL,
    pix_expires_at TIMESTAMP WITHOUT TIME ZONE NULL,
    boleto_line VARCHAR(60) NULL,
    card_brand VARCHAR(20) NULL,
    card_last4 CHAR(4) NULL,
    paid_at TIMESTAMP WITHOUT TIME ZONE NULL,
    applied_at TIMESTAMP WITHOUT TIME ZONE NULL,
    reversed_at TIMESTAMP WITHOUT TIME ZONE NULL,
    created_at TIMESTAMP WITHOUT TIME ZONE NOT NULL,
    updated_at TIMESTAMP WITHOUT TIME ZONE NOT NULL,
    CONSTRAINT monexup_order_payments_pkey PRIMARY KEY (payment_id),
    CONSTRAINT monexup_fk_order_payment_order FOREIGN KEY (order_id)
        REFERENCES monexup_orders (order_id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX ux_order_payments_gateway ON monexup_order_payments (gateway_payment_id);
CREATE INDEX ix_order_payments_order ON monexup_order_payments (order_id);
-- At most one open PIX/boleto payment per order (blocks double click).
CREATE UNIQUE INDEX ux_order_payments_open_single
    ON monexup_order_payments (order_id) WHERE status = 1 AND method <> 3;

-- ============================================================
-- Table: monexup_payment_events (idempotency of provider notices; body is never stored)
-- ============================================================
CREATE TABLE monexup_payment_events (
    event_id BIGINT GENERATED BY DEFAULT AS IDENTITY,
    gateway_event_id VARCHAR(80) NOT NULL,
    event_type VARCHAR(60) NOT NULL,
    gateway_payment_id VARCHAR(64) NULL,
    received_at TIMESTAMP WITHOUT TIME ZONE NOT NULL,
    processed_at TIMESTAMP WITHOUT TIME ZONE NULL,
    error VARCHAR(250) NULL,
    CONSTRAINT monexup_payment_events_pkey PRIMARY KEY (event_id)
);

CREATE UNIQUE INDEX ux_payment_events_gateway_event ON monexup_payment_events (gateway_event_id);

-- ============================================================
-- Table: monexup_payment_customers (one payer per CPF/CNPJ)
-- ============================================================
CREATE TABLE monexup_payment_customers (
    customer_id BIGINT GENERATED BY DEFAULT AS IDENTITY,
    document VARCHAR(14) NOT NULL,
    gateway_customer_id VARCHAR(64) NOT NULL,
    name VARCHAR(120) NULL,
    email VARCHAR(180) NULL,
    created_at TIMESTAMP WITHOUT TIME ZONE NOT NULL,
    updated_at TIMESTAMP WITHOUT TIME ZONE NOT NULL,
    CONSTRAINT monexup_payment_customers_pkey PRIMARY KEY (customer_id)
);

CREATE UNIQUE INDEX ux_payment_customers_document ON monexup_payment_customers (document);

-- ============================================================
-- Table: monexup_invoice_fees
-- Keyed by payment_id (monexup_order_payments).
-- ============================================================
CREATE TABLE monexup_invoice_fees (
    fee_id BIGINT NOT NULL DEFAULT nextval('monexup_invoice_commission_id_seq'::regclass),
    network_id BIGINT,
    user_id BIGINT,
    amount DOUBLE PRECISION NOT NULL DEFAULT 0,
    paid_at TIMESTAMP WITHOUT TIME ZONE,
    payment_id BIGINT NULL,
    reversed_at TIMESTAMP WITHOUT TIME ZONE NULL,
    paid_amount_cents_at_record BIGINT NULL,
    role INTEGER NULL,
    withdrawal_due_date TIMESTAMP WITHOUT TIME ZONE NULL,
    CONSTRAINT monexup_pk_invoice_fee PRIMARY KEY (fee_id),
    CONSTRAINT monexup_fk_fee_network FOREIGN KEY (network_id)
        REFERENCES monexup_networks (network_id),
    CONSTRAINT monexup_fk_invoice_fee_payment FOREIGN KEY (payment_id)
        REFERENCES monexup_order_payments (payment_id)
);

CREATE INDEX ix_monexup_invoice_fees_payment_id ON monexup_invoice_fees (payment_id);
CREATE UNIQUE INDEX ix_monexup_invoice_fees_payment_user_role
    ON monexup_invoice_fees (payment_id, user_id, role)
    WHERE payment_id IS NOT NULL;
CREATE INDEX ix_monexup_invoice_fees_network_unreversed
    ON monexup_invoice_fees (network_id) WHERE reversed_at IS NULL;

-- ============================================================
-- Table: monexup_withdrawals
-- ============================================================
CREATE TABLE monexup_withdrawals (
    withdrawal_id BIGINT GENERATED BY DEFAULT AS IDENTITY,
    network_id BIGINT NOT NULL,
    user_id BIGINT NOT NULL,
    duedate TIMESTAMP WITHOUT TIME ZONE NOT NULL,
    status INTEGER NOT NULL DEFAULT 1,
    CONSTRAINT monexup_withdrawals_pkey PRIMARY KEY (withdrawal_id),
    CONSTRAINT monexup_fk_withdrawal_network FOREIGN KEY (network_id)
        REFERENCES monexup_networks (network_id) ON DELETE SET NULL
);

CREATE INDEX idx_monexup_withdrawals_network_id ON monexup_withdrawals (network_id);


-- ============================================================
-- Table: monexup_network_invites  (feature 012 invite visibility)
-- Invites sent to e-mails that have NO NAuth account yet. Invites to existing
-- accounts are NOT stored here — those become a WaitForApproval row in
-- monexup_user_networks right away.
-- status: 1 = Pending, 2 = Accepted, 3 = Cancelled.
-- The invite token is NOT persisted: it is a deterministic HMAC over
-- (network_id, inviter_user_id, 0, false, invite_id), re-signed on read.
-- network_id      FK ON DELETE CASCADE -> invites die with their network.
-- inviter_user_id FK NOT enforced at DB level (users live in NAuth schema).
-- ============================================================
CREATE TABLE monexup_network_invites (
    invite_id BIGINT GENERATED BY DEFAULT AS IDENTITY,
    network_id BIGINT NOT NULL,
    email VARCHAR(180) NOT NULL,
    inviter_user_id BIGINT NOT NULL,
    status INTEGER NOT NULL DEFAULT 1,
    created_at TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    consumed_at TIMESTAMP WITHOUT TIME ZONE,
    consumed_user_id BIGINT,
    CONSTRAINT monexup_network_invites_pkey PRIMARY KEY (invite_id),
    CONSTRAINT monexup_fk_network_invite_network FOREIGN KEY (network_id)
        REFERENCES monexup_networks (network_id) ON DELETE CASCADE
);

-- At most one PENDING invite per (network, e-mail); consumed/cancelled rows are
-- kept as history and excluded by the partial filter.
CREATE UNIQUE INDEX ux_monexup_network_invites_pending
    ON monexup_network_invites (network_id, email) WHERE status = 1;
CREATE INDEX ix_monexup_network_invites_network_status
    ON monexup_network_invites (network_id, status);
