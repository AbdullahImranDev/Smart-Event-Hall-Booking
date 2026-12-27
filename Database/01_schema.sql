/* =====================================================================
   Smart Event Hall Booking and Management System
   CSC-103 Object Oriented Programming Lab - UET Lahore
   File    : 01_schema.sql
   Purpose : Creates the 8 tables, constraints, indexes, one trigger and
             one view inside the EXISTING database EventHallBookingDB.
   Safe    : Does NOT create, drop or alter the database itself.
             Every object is created only if it does not already exist,
             so running this script twice will not damage anything.
   Tables  : CUSTOMER, ADMIN, HALL, MENU, EXTRA_SERVICE,
             BOOKING, BOOKING_EXTRA, PAYMENT
   ===================================================================== */

USE EventHallBookingDB;
GO

/* ---------------------------------------------------------------------
   SAFETY GUARD
   If the USE statement above failed (for example a typo in the database
   name), SSMS would keep running the script in the wrong database
   (usually "master"). This guard stops every following batch in that case.
   --------------------------------------------------------------------- */
IF DB_NAME() <> N'EventHallBookingDB'
BEGIN
    RAISERROR(N'STOP: current database is not EventHallBookingDB. Nothing was created.', 16, 1);
    SET NOEXEC ON;   -- skip (do not execute) everything below
END
GO

/* These two options must be ON for filtered indexes and persisted computed
   columns. They are ON by default in SSMS and in the .NET SqlClient driver. */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO


/* =====================================================================
   TABLE 1: CUSTOMER
   People who register on the website and request bookings.
   ===================================================================== */
IF OBJECT_ID(N'dbo.CUSTOMER', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CUSTOMER
    (
        customer_id    INT IDENTITY(1,1) NOT NULL,           -- auto-numbered primary key
        full_name      NVARCHAR(100)     NOT NULL,           -- NVARCHAR supports Urdu / any language
        phone          VARCHAR(20)       NOT NULL,
        email          NVARCHAR(150)     NOT NULL,           -- used to log in, so must be unique
        password_hash  VARCHAR(255)      NOT NULL,           -- NEVER the real password, only a hash
        created_at     DATETIME2(0)      NOT NULL
            CONSTRAINT DF_CUSTOMER_created_at DEFAULT SYSDATETIME(),

        CONSTRAINT PK_CUSTOMER       PRIMARY KEY CLUSTERED (customer_id),
        CONSTRAINT UQ_CUSTOMER_email UNIQUE (email),
        CONSTRAINT CK_CUSTOMER_name  CHECK (LEN(LTRIM(RTRIM(full_name))) >= 2),
        -- phone: at least 10 characters, only digits, +, space and -
        CONSTRAINT CK_CUSTOMER_phone CHECK (LEN(phone) >= 10 AND phone NOT LIKE '%[^0-9+ -]%'),
        -- very simple email shape check: something@something.something
        CONSTRAINT CK_CUSTOMER_email CHECK (email LIKE '%_@_%._%')
    );
END
GO


/* =====================================================================
   TABLE 2: ADMIN
   Hall managers who review bookings and manage halls.
   ===================================================================== */
IF OBJECT_ID(N'dbo.ADMIN', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ADMIN
    (
        admin_id       INT IDENTITY(1,1) NOT NULL,
        username       VARCHAR(50)       NOT NULL,
        password_hash  VARCHAR(255)      NOT NULL,
        created_at     DATETIME2(0)      NOT NULL
            CONSTRAINT DF_ADMIN_created_at DEFAULT SYSDATETIME(),

        CONSTRAINT PK_ADMIN          PRIMARY KEY CLUSTERED (admin_id),
        CONSTRAINT UQ_ADMIN_username UNIQUE (username),
        CONSTRAINT CK_ADMIN_username CHECK (LEN(LTRIM(RTRIM(username))) >= 3)
    );
END
GO


/* =====================================================================
   TABLE 3: HALL
   An event hall / marquee that customers can book.
   base_price is the fixed hall RENT for one event.
   ===================================================================== */
IF OBJECT_ID(N'dbo.HALL', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HALL
    (
        hall_id      INT IDENTITY(1,1) NOT NULL,
        hall_name    NVARCHAR(120)     NOT NULL,
        address      NVARCHAR(250)     NOT NULL,
        city         NVARCHAR(60)      NOT NULL,
        capacity     INT               NOT NULL,              -- maximum number of guests
        base_price   DECIMAL(12,2)     NOT NULL,              -- hall rent in PKR
        description  NVARCHAR(1000)    NULL,
        image_path   NVARCHAR(260)     NULL,                  -- main picture, e.g. /images/halls/x.jpg
        is_active    BIT               NOT NULL
            CONSTRAINT DF_HALL_is_active DEFAULT 1,           -- 0 = hidden ("soft delete")

        CONSTRAINT PK_HALL            PRIMARY KEY CLUSTERED (hall_id),
        CONSTRAINT UQ_HALL_name_city  UNIQUE (hall_name, city),
        CONSTRAINT CK_HALL_capacity   CHECK (capacity > 0),
        CONSTRAINT CK_HALL_base_price CHECK (base_price >= 0)
    );
END
GO


/* =====================================================================
   TABLE 4: MENU
   Every menu belongs to ONE hall. menu_type tells the C# code which
   class to create (StandardMenu, PremiumMenu or BuffetMenu).
   ===================================================================== */
IF OBJECT_ID(N'dbo.MENU', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MENU
    (
        menu_id          INT IDENTITY(1,1) NOT NULL,
        hall_id          INT               NOT NULL,
        menu_name        NVARCHAR(100)     NOT NULL,
        menu_type        VARCHAR(20)       NOT NULL,
        price_per_person DECIMAL(10,2)     NOT NULL,          -- PKR per guest
        description      NVARCHAR(500)     NULL,
        is_active        BIT               NOT NULL
            CONSTRAINT DF_MENU_is_active DEFAULT 1,

        CONSTRAINT PK_MENU            PRIMARY KEY CLUSTERED (menu_id),
        CONSTRAINT FK_MENU_HALL       FOREIGN KEY (hall_id) REFERENCES dbo.HALL (hall_id),
        CONSTRAINT UQ_MENU_hall_name  UNIQUE (hall_id, menu_name),
        -- Extra unique pair. It looks redundant (menu_id is already unique) but it lets
        -- BOOKING point at (menu_id, hall_id) so a booking can NEVER use another hall's menu.
        CONSTRAINT UQ_MENU_id_hall    UNIQUE (menu_id, hall_id),
        CONSTRAINT CK_MENU_type       CHECK (menu_type IN ('Standard', 'Premium', 'Buffet')),
        CONSTRAINT CK_MENU_price      CHECK (price_per_person > 0)
    );
END
GO


/* =====================================================================
   TABLE 5: EXTRA_SERVICE
   Optional add-ons offered by a hall (decoration, DJ, photography ...).
   price is the price of ONE unit; the booking stores the quantity.
   ===================================================================== */
IF OBJECT_ID(N'dbo.EXTRA_SERVICE', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EXTRA_SERVICE
    (
        extra_id    INT IDENTITY(1,1) NOT NULL,
        hall_id     INT               NOT NULL,
        item_name   NVARCHAR(100)     NOT NULL,
        price       DECIMAL(10,2)     NOT NULL,               -- PKR per unit
        is_active   BIT               NOT NULL
            CONSTRAINT DF_EXTRA_is_active DEFAULT 1,

        CONSTRAINT PK_EXTRA_SERVICE      PRIMARY KEY CLUSTERED (extra_id),
        CONSTRAINT FK_EXTRA_HALL         FOREIGN KEY (hall_id) REFERENCES dbo.HALL (hall_id),
        CONSTRAINT UQ_EXTRA_hall_item    UNIQUE (hall_id, item_name),
        CONSTRAINT CK_EXTRA_price        CHECK (price >= 0)
    );
END
GO


/* =====================================================================
   TABLE 6: BOOKING
   One reservation request. The money columns are a SNAPSHOT of the prices
   on the day of booking, so later price changes never alter old bookings.

   total_cost, advance_amount and balance_amount are COMPUTED columns:
   SQL Server calculates them automatically, so they can never disagree
   with hall_rent / menu_total / extras_total.

       total   = hall_rent + menu_total + extras_total
       advance = total x advance_percent / 100  (rounded to whole rupees)
       balance = total - advance
   ===================================================================== */
IF OBJECT_ID(N'dbo.BOOKING', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BOOKING
    (
        booking_id       INT IDENTITY(1,1) NOT NULL,
        customer_id      INT               NOT NULL,
        hall_id          INT               NOT NULL,
        menu_id          INT               NOT NULL,
        admin_id         INT               NULL,              -- NULL until an admin reviews it
        event_type       NVARCHAR(50)      NOT NULL,          -- Wedding, Mehndi, Walima ...
        event_date       DATE              NOT NULL,
        time_slot        VARCHAR(10)       NOT NULL,
        guest_count      INT               NOT NULL,

        hall_rent        DECIMAL(12,2)     NOT NULL,          -- copied from HALL.base_price
        menu_total       DECIMAL(12,2)     NOT NULL,          -- price_per_person x guest_count
        extras_total     DECIMAL(12,2)     NOT NULL
            CONSTRAINT DF_BOOKING_extras_total DEFAULT 0,     -- sum of BOOKING_EXTRA rows
        advance_percent  DECIMAL(5,2)      NOT NULL
            CONSTRAINT DF_BOOKING_advance_percent DEFAULT 30, -- default 30%, admin can change

        total_cost       AS (hall_rent + menu_total + extras_total) PERSISTED,
        advance_amount   AS (ROUND((hall_rent + menu_total + extras_total) * advance_percent / 100.0, 0)) PERSISTED,
        balance_amount   AS ((hall_rent + menu_total + extras_total)
                             - ROUND((hall_rent + menu_total + extras_total) * advance_percent / 100.0, 0)) PERSISTED,

        status           VARCHAR(10)       NOT NULL
            CONSTRAINT DF_BOOKING_status DEFAULT 'Pending',
        admin_remarks    NVARCHAR(500)     NULL,
        created_at       DATETIME2(0)      NOT NULL
            CONSTRAINT DF_BOOKING_created_at DEFAULT SYSDATETIME(),

        CONSTRAINT PK_BOOKING          PRIMARY KEY CLUSTERED (booking_id),
        CONSTRAINT FK_BOOKING_CUSTOMER FOREIGN KEY (customer_id) REFERENCES dbo.CUSTOMER (customer_id),
        CONSTRAINT FK_BOOKING_HALL     FOREIGN KEY (hall_id)     REFERENCES dbo.HALL (hall_id),
        -- Composite foreign key: the menu must exist AND belong to the same hall.
        CONSTRAINT FK_BOOKING_MENU     FOREIGN KEY (menu_id, hall_id) REFERENCES dbo.MENU (menu_id, hall_id),
        CONSTRAINT FK_BOOKING_ADMIN    FOREIGN KEY (admin_id)    REFERENCES dbo.ADMIN (admin_id),

        CONSTRAINT CK_BOOKING_slot     CHECK (time_slot IN ('Morning', 'Afternoon', 'Evening')),
        CONSTRAINT CK_BOOKING_status   CHECK (status IN ('Pending', 'Approved', 'Rejected', 'Cancelled')),
        CONSTRAINT CK_BOOKING_guests   CHECK (guest_count > 0),
        CONSTRAINT CK_BOOKING_money    CHECK (hall_rent >= 0 AND menu_total >= 0 AND extras_total >= 0),
        CONSTRAINT CK_BOOKING_percent  CHECK (advance_percent BETWEEN 0 AND 100),
        CONSTRAINT CK_BOOKING_event    CHECK (LEN(LTRIM(RTRIM(event_type))) >= 2),
        -- Approved / Rejected bookings must say WHICH admin decided.
        CONSTRAINT CK_BOOKING_reviewer CHECK (status IN ('Pending', 'Cancelled') OR admin_id IS NOT NULL)
    );
END
GO


/* =====================================================================
   TABLE 7: BOOKING_EXTRA
   Link table between BOOKING and EXTRA_SERVICE (many-to-many).
   One booking can have many extras; one extra can be in many bookings.
   The primary key is made of TWO columns (composite key), so the same
   extra cannot be listed twice in the same booking.
   ===================================================================== */
IF OBJECT_ID(N'dbo.BOOKING_EXTRA', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BOOKING_EXTRA
    (
        booking_id  INT           NOT NULL,
        extra_id    INT           NOT NULL,
        quantity    INT           NOT NULL,
        unit_price  DECIMAL(10,2) NOT NULL,                   -- price at the time of booking

        CONSTRAINT PK_BOOKING_EXTRA          PRIMARY KEY CLUSTERED (booking_id, extra_id),
        -- Extras are "part of" a booking: deleting a booking deletes its extras (composition).
        CONSTRAINT FK_BOOKING_EXTRA_BOOKING  FOREIGN KEY (booking_id) REFERENCES dbo.BOOKING (booking_id)
            ON DELETE CASCADE,
        CONSTRAINT FK_BOOKING_EXTRA_EXTRA    FOREIGN KEY (extra_id)   REFERENCES dbo.EXTRA_SERVICE (extra_id),
        CONSTRAINT CK_BOOKING_EXTRA_qty      CHECK (quantity > 0),
        CONSTRAINT CK_BOOKING_EXTRA_price    CHECK (unit_price >= 0)
    );
END
GO


/* =====================================================================
   TABLE 8: PAYMENT
   Manual payment records entered by the admin (cash, bank transfer ...).
   Many payments can belong to one booking (advance, instalments, final).
   ===================================================================== */
IF OBJECT_ID(N'dbo.PAYMENT', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PAYMENT
    (
        payment_id  INT IDENTITY(1,1) NOT NULL,
        booking_id  INT               NOT NULL,
        amount      DECIMAL(12,2)     NOT NULL,
        pay_type    VARCHAR(10)       NOT NULL,
        paid_on     DATETIME2(0)      NOT NULL
            CONSTRAINT DF_PAYMENT_paid_on DEFAULT SYSDATETIME(),
        notes       NVARCHAR(250)     NULL,

        CONSTRAINT PK_PAYMENT          PRIMARY KEY CLUSTERED (payment_id),
        -- No cascade: financial records must never disappear silently.
        CONSTRAINT FK_PAYMENT_BOOKING  FOREIGN KEY (booking_id) REFERENCES dbo.BOOKING (booking_id),
        CONSTRAINT CK_PAYMENT_amount   CHECK (amount > 0),
        CONSTRAINT CK_PAYMENT_type     CHECK (pay_type IN ('Advance', 'Partial', 'Final'))
    );
END
GO


/* =====================================================================
   INDEXES
   A foreign key does NOT automatically get an index in SQL Server, so we
   add them ourselves where the website will search or join a lot.
   ===================================================================== */

/* ---- DOUBLE-BOOKING PREVENTION (the most important index) -------------
   A UNIQUE index on (hall, date, slot) that only "sees" rows whose status
   is Pending or Approved (a FILTERED index).
     - Two active bookings for the same hall + date + slot  -> rejected by SQL Server
     - Rejected or Cancelled bookings are ignored            -> the slot becomes free again
   -------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_BOOKING_active_slot' AND object_id = OBJECT_ID(N'dbo.BOOKING'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_BOOKING_active_slot
        ON dbo.BOOKING (hall_id, event_date, time_slot)
        WHERE status IN ('Pending', 'Approved');
GO

-- "My bookings" page for a customer
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BOOKING_customer' AND object_id = OBJECT_ID(N'dbo.BOOKING'))
    CREATE NONCLUSTERED INDEX IX_BOOKING_customer ON dbo.BOOKING (customer_id, event_date);
GO

-- Admin screens: "all pending requests", "events this month"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BOOKING_status_date' AND object_id = OBJECT_ID(N'dbo.BOOKING'))
    CREATE NONCLUSTERED INDEX IX_BOOKING_status_date ON dbo.BOOKING (status, event_date);
GO

-- Hall calendar / availability look-ups (all statuses)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BOOKING_hall_date' AND object_id = OBJECT_ID(N'dbo.BOOKING'))
    CREATE NONCLUSTERED INDEX IX_BOOKING_hall_date ON dbo.BOOKING (hall_id, event_date);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BOOKING_admin' AND object_id = OBJECT_ID(N'dbo.BOOKING'))
    CREATE NONCLUSTERED INDEX IX_BOOKING_admin ON dbo.BOOKING (admin_id);
GO

-- Hall search page: filter by city and capacity, show name and rent without extra look-ups
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HALL_search' AND object_id = OBJECT_ID(N'dbo.HALL'))
    CREATE NONCLUSTERED INDEX IX_HALL_search ON dbo.HALL (city, capacity) INCLUDE (hall_name, base_price, is_active);
GO

-- Payments of one booking
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PAYMENT_booking' AND object_id = OBJECT_ID(N'dbo.PAYMENT'))
    CREATE NONCLUSTERED INDEX IX_PAYMENT_booking ON dbo.PAYMENT (booking_id) INCLUDE (amount, paid_on);
GO

-- "Which bookings use this extra?"
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BOOKING_EXTRA_extra' AND object_id = OBJECT_ID(N'dbo.BOOKING_EXTRA'))
    CREATE NONCLUSTERED INDEX IX_BOOKING_EXTRA_extra ON dbo.BOOKING_EXTRA (extra_id);
GO
-- (MENU and EXTRA_SERVICE already get an index on hall_id from their UNIQUE (hall_id, name) constraints.)


/* =====================================================================
   TRIGGER: an extra service must belong to the SAME hall as the booking.
   A CHECK constraint cannot look into other tables and a foreign key
   cannot compare two tables here, so a trigger is used.
   (The menu rule is handled by the composite foreign key above.)
   ===================================================================== */
CREATE OR ALTER TRIGGER dbo.trg_BOOKING_EXTRA_same_hall
ON dbo.BOOKING_EXTRA
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1
               FROM inserted AS i                                  -- "inserted" = the new rows
               JOIN dbo.BOOKING       AS b ON b.booking_id = i.booking_id
               JOIN dbo.EXTRA_SERVICE AS e ON e.extra_id   = i.extra_id
               WHERE e.hall_id <> b.hall_id)
    BEGIN
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;                   -- undo the bad insert
        THROW 50001, 'Extra service does not belong to the hall of this booking.', 1;
    END
END
GO


/* =====================================================================
   VIEW: vw_BookingSummary
   A saved SELECT that joins the tables so the website (and you in SSMS)
   can read one readable row per booking, including how much was paid.
   ===================================================================== */
CREATE OR ALTER VIEW dbo.vw_BookingSummary
AS
SELECT  b.booking_id,
        c.full_name        AS customer_name,
        c.phone            AS customer_phone,
        h.hall_name,
        h.city,
        m.menu_name,
        m.menu_type,
        b.event_type,
        b.event_date,
        b.time_slot,
        b.guest_count,
        b.hall_rent,
        b.menu_total,
        b.extras_total,
        b.total_cost,
        b.advance_percent,
        b.advance_amount,
        b.balance_amount,
        pay.paid_amount,
        b.total_cost - pay.paid_amount AS outstanding_amount,      -- still to be collected
        b.status,
        a.username         AS reviewed_by,
        b.admin_remarks,
        b.created_at
FROM        dbo.BOOKING  AS b
JOIN        dbo.CUSTOMER AS c ON c.customer_id = b.customer_id
JOIN        dbo.HALL     AS h ON h.hall_id     = b.hall_id
JOIN        dbo.MENU     AS m ON m.menu_id     = b.menu_id
LEFT JOIN   dbo.ADMIN    AS a ON a.admin_id    = b.admin_id         -- LEFT: admin may be NULL
OUTER APPLY (SELECT COALESCE(SUM(p.amount), 0) AS paid_amount
             FROM dbo.PAYMENT AS p
             WHERE p.booking_id = b.booking_id) AS pay;
GO


/* Turn execution back on (also needed if the safety guard switched it off). */
SET NOEXEC OFF;
GO
PRINT N'01_schema.sql finished. Run the checks in 03_verify_tests.sql, or continue with 02_seed.sql.';
GO


/* =====================================================================
   OPTIONAL DEVELOPER RESET  (kept in comments on purpose!)
   Removes ONLY the 8 tables + view, never the database. It deletes all
   data in them. Select the lines you need, remove the comment marks and
   run only if you really want to start over.

   DROP VIEW  IF EXISTS dbo.vw_BookingSummary;
   DROP TABLE IF EXISTS dbo.PAYMENT;
   DROP TABLE IF EXISTS dbo.BOOKING_EXTRA;
   DROP TABLE IF EXISTS dbo.BOOKING;
   DROP TABLE IF EXISTS dbo.EXTRA_SERVICE;
   DROP TABLE IF EXISTS dbo.MENU;
   DROP TABLE IF EXISTS dbo.HALL;
   DROP TABLE IF EXISTS dbo.ADMIN;
   DROP TABLE IF EXISTS dbo.CUSTOMER;
   ===================================================================== */
