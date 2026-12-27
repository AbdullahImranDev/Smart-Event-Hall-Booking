/* =====================================================================
   Smart Event Hall Booking and Management System
   CSC-103 Object Oriented Programming Lab - UET Lahore
   File    : 02_seed.sql
   Purpose : Inserts realistic SAMPLE data (all prices in Pakistani Rupees).
   Run     : AFTER 01_schema.sql, inside the existing EventHallBookingDB.
   Safe    : - Does not create, drop or alter the database.
             - Runs as ONE transaction: either everything is inserted or
               nothing is (a half-filled database is never left behind).
             - If the tables already contain data the script stops and
               inserts nothing, so running it twice cannot create duplicates.

   NOTE    : All hall names, people, e-mails and phone numbers are FICTIONAL.

   TEST LOGINS (hashes below were generated with PBKDF2-SHA256):
       Admin    : admin    / Admin@123        (also: manager / Admin@123)
       Customer : ahmed.raza@example.com / Customer@123   (all 6 customers use this)
   Hash format  : PBKDF2$SHA256$<iterations>$<salt-base64>$<hash-base64>
   The C# PasswordHasher we write later MUST use exactly this format.
   ===================================================================== */

USE EventHallBookingDB;
GO

IF DB_NAME() <> N'EventHallBookingDB'
BEGIN
    RAISERROR(N'STOP: current database is not EventHallBookingDB. Nothing was inserted.', 16, 1);
    SET NOEXEC ON;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

SET XACT_ABORT ON;   -- any run-time error automatically rolls the whole transaction back
GO

BEGIN TRY

    /* ---- Pre-checks ------------------------------------------------ */
    IF OBJECT_ID(N'dbo.PAYMENT', N'U') IS NULL OR OBJECT_ID(N'dbo.CUSTOMER', N'U') IS NULL
    BEGIN
        PRINT N'Tables not found. Run 01_schema.sql first. Nothing was inserted.';
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.CUSTOMER)
       OR EXISTS (SELECT 1 FROM dbo.ADMIN)
       OR EXISTS (SELECT 1 FROM dbo.HALL)
    BEGIN
        PRINT N'Tables already contain data. Seed skipped to avoid duplicates.';
        RETURN;
    END

    BEGIN TRANSACTION;

    /* =================================================================
       1) ADMIN  (password for both: Admin@123)
       ================================================================= */
    INSERT INTO dbo.ADMIN (username, password_hash) VALUES
    ('admin',   'PBKDF2$SHA256$100000$/s2iZJEAG2P90+eeX6dijA==$fjumz6XOUX7zWWYqUseU8inXbbL4AdAFk21k8Ibt46E='),
    ('manager', 'PBKDF2$SHA256$100000$U+E8kWEGHK+0EO0A4ZWgzg==$tKk3eWCLhmI5bfxxx/Jy7fbaizLl9rn5h4r4kiqAOAo=');

    /* =================================================================
       2) CUSTOMER  (password for all: Customer@123)
       ================================================================= */
    INSERT INTO dbo.CUSTOMER (full_name, phone, email, password_hash) VALUES
    (N'Ahmed Raza',      '03001234567', N'ahmed.raza@example.com',      'PBKDF2$SHA256$100000$dxzkz8HCpxMyqaPamFjbmw==$AZp06PiLOXyRI/kKVb8Mqn3AyzUv3DFwm6ZVvsrQpFM='),
    (N'Ayesha Siddiqui', '03211234567', N'ayesha.siddiqui@example.com', 'PBKDF2$SHA256$100000$kpAZMHhj2VxVzQRhYgaZ6g==$or14AA5SpIaJK64IPmzvGgO5Jr/4WhE2+hoc7InmRB8='),
    (N'Hamza Malik',     '03331234567', N'hamza.malik@example.com',     'PBKDF2$SHA256$100000$hohNlMAAdsxmS3rk6x+RmA==$BStaYIvK8M81uXVEDvaWG18LY4hUhBxubRqU3hvqypY='),
    (N'Fatima Noor',     '03451234567', N'fatima.noor@example.com',     'PBKDF2$SHA256$100000$0YMtKp5GqzNrF8kvMcLP1Q==$MxvlAHZx3rGXF2waamTz/dNMWbnUo8OrE2eRn/bOZYg='),
    (N'Usman Tariq',     '03011234567', N'usman.tariq@example.com',     'PBKDF2$SHA256$100000$1A9fpOSjWNWadwteXy3CRg==$Q+5Zy4Woi7ALC/nLe/jALBCmXE9BSDKNlALEFJ6606w='),
    (N'Zainab Qureshi',  '03121234567', N'zainab.qureshi@example.com',  'PBKDF2$SHA256$100000$3/I2yZ4g4HNPQHTsKf9QBw==$Fyodzj1GwOR2MO62FIE6tn53EcwC5wkNOSc/csml8uk=');

    /* =================================================================
       3) HALL  (8 halls in 8 cities; base_price = hall rent in PKR)
       image_path points to files we will add to wwwroot/images/halls later.
       ================================================================= */
    INSERT INTO dbo.HALL (hall_name, address, city, capacity, base_price, description, image_path) VALUES
    (N'Royal Palm Banquet',   N'Main Boulevard, Gulberg III',      N'Lahore',     800,  250000,
        N'An elegant air-conditioned banquet hall with crystal chandeliers, a grand stage, bridal room and ample parking. Ideal for weddings and walima receptions.',
        N'/images/halls/royal-palm-banquet.jpg'),
    (N'Al-Noor Marquee',      N'Block C, Johar Town',              N'Lahore',    1000,  300000,
        N'A spacious marquee with a lush lawn, covered dining area and separate family and gents entrances. Popular for large mehndi and barat events.',
        N'/images/halls/al-noor-marquee.jpg'),
    (N'Margalla View Banquet',N'Sector F-10 Markaz',               N'Islamabad',  600,  350000,
        N'A modern banquet with panoramic Margalla Hills views, contemporary lighting and a dedicated corporate-events setup.',
        N'/images/halls/margalla-view-banquet.jpg'),
    (N'Seaview Pearl Marquee',N'Clifton Block 5',                  N'Karachi',   1200,  450000,
        N'A premium seaside marquee with an open-air terrace, LED stage backdrop and valet parking for large wedding functions.',
        N'/images/halls/seaview-pearl-marquee.jpg'),
    (N'Chenab Garden Marquee',N'Satiana Road',                     N'Faisalabad', 900,  180000,
        N'A family-friendly garden marquee with generous seating, generator backup and affordable packages for big gatherings.',
        N'/images/halls/chenab-garden-marquee.jpg'),
    (N'Rawal Heritage Hall',  N'Adiala Road',                      N'Rawalpindi', 500,  150000,
        N'A classic heritage-style hall with warm interiors, perfect for engagements, birthdays and intimate wedding functions.',
        N'/images/halls/rawal-heritage-hall.jpg'),
    (N'Sultan Palace Banquet',N'Bosan Road',                       N'Multan',     700,  160000,
        N'A palace-inspired banquet with blue-tile architecture, a spacious dance floor and professional service staff.',
        N'/images/halls/sultan-palace-banquet.jpg'),
    (N'Khyber Pearl Banquet', N'University Road',                  N'Peshawar',   650,  170000,
        N'A stylish banquet hall with a traditional Peshawari touch, separate ladies section and easy access from the main road.',
        N'/images/halls/khyber-pearl-banquet.jpg');

    /* =================================================================
       4) MENU  (3 menus per hall: Standard, Premium, Buffet; PKR per person)
       The hall is found by NAME, so we never have to guess an ID number.
       ================================================================= */
    INSERT INTO dbo.MENU (hall_id, menu_name, menu_type, price_per_person, description)
    SELECT  h.hall_id,
            v.menu_name,
            v.menu_type,
            v.price,
            CASE v.menu_type
                WHEN 'Standard' THEN N'Chicken biryani, chicken qorma, naan, raita, salad and kheer.'
                WHEN 'Premium'  THEN N'Chicken biryani, mutton karahi, chicken handi, naan, raita, salad, kheer, gulab jamun and soft drinks.'
                ELSE                 N'Live BBQ and tikka counter, biryani, karahi, handi, assorted breads, salads, two desserts, tea and soft drinks.'
            END
    FROM (VALUES
        (N'Royal Palm Banquet',    N'Desi Classic',        'Standard', 2200),
        (N'Royal Palm Banquet',    N'Royal Premium',       'Premium',  3200),
        (N'Royal Palm Banquet',    N'Grand Buffet',        'Buffet',   3900),

        (N'Al-Noor Marquee',       N'Family Feast',        'Standard', 2000),
        (N'Al-Noor Marquee',       N'Noor Premium',        'Premium',  2900),
        (N'Al-Noor Marquee',       N'Shahi Buffet',        'Buffet',   3600),

        (N'Margalla View Banquet', N'Classic Dinner',      'Standard', 2800),
        (N'Margalla View Banquet', N'Executive Premium',   'Premium',  4000),
        (N'Margalla View Banquet', N'Margalla Buffet',     'Buffet',   4800),

        (N'Seaview Pearl Marquee', N'Coastal Classic',     'Standard', 3000),
        (N'Seaview Pearl Marquee', N'Pearl Premium',       'Premium',  4200),
        (N'Seaview Pearl Marquee', N'Seaview Grand Buffet','Buffet',   5200),

        (N'Chenab Garden Marquee', N'Punjabi Dawat',       'Standard', 1800),
        (N'Chenab Garden Marquee', N'Chenab Special',      'Premium',  2600),
        (N'Chenab Garden Marquee', N'Garden Buffet',       'Buffet',   3200),

        (N'Rawal Heritage Hall',   N'Rawal Classic',       'Standard', 2000),
        (N'Rawal Heritage Hall',   N'Heritage Premium',    'Premium',  3000),
        (N'Rawal Heritage Hall',   N'Royal Buffet',        'Buffet',   3600),

        (N'Sultan Palace Banquet', N'Multani Dawat',       'Standard', 1900),
        (N'Sultan Palace Banquet', N'Sultani Premium',     'Premium',  2800),
        (N'Sultan Palace Banquet', N'Palace Buffet',       'Buffet',   3400),

        (N'Khyber Pearl Banquet',  N'Peshawari Dawat',     'Standard', 2100),
        (N'Khyber Pearl Banquet',  N'Khyber Premium',      'Premium',  3100),
        (N'Khyber Pearl Banquet',  N'Khyber Grand Buffet', 'Buffet',   3700)
    ) AS v (hall_name, menu_name, menu_type, price)
    JOIN dbo.HALL AS h ON h.hall_name = v.hall_name;

    /* =================================================================
       5) EXTRA_SERVICE  (4 add-ons per hall; price per unit in PKR)
       ================================================================= */
    INSERT INTO dbo.EXTRA_SERVICE (hall_id, item_name, price)
    SELECT h.hall_id, v.item_name, v.price
    FROM (VALUES
        (N'Royal Palm Banquet',    N'Floral Stage Decoration',          85000),
        (N'Royal Palm Banquet',    N'Sound System & DJ',                45000),
        (N'Royal Palm Banquet',    N'Photography & Videography',        60000),
        (N'Royal Palm Banquet',    N'Valet Parking Service',            25000),

        (N'Al-Noor Marquee',       N'Floral Stage Decoration',          95000),
        (N'Al-Noor Marquee',       N'Sound System & DJ',                50000),
        (N'Al-Noor Marquee',       N'LED Wall Screen',                  40000),
        (N'Al-Noor Marquee',       N'Extra Service Staff (per person)',  2500),

        (N'Margalla View Banquet', N'Stage & Lighting Setup',          120000),
        (N'Margalla View Banquet', N'Sound System & DJ',                60000),
        (N'Margalla View Banquet', N'Photography & Videography',       75000),
        (N'Margalla View Banquet', N'Valet Parking Service',            30000),

        (N'Seaview Pearl Marquee', N'Floral Stage Decoration',         150000),
        (N'Seaview Pearl Marquee', N'Sound System & DJ',                70000),
        (N'Seaview Pearl Marquee', N'LED Wall Screen',                  55000),
        (N'Seaview Pearl Marquee', N'Bridal Entry Fog & Lights',        25000),

        (N'Chenab Garden Marquee', N'Floral Stage Decoration',          70000),
        (N'Chenab Garden Marquee', N'Sound System & DJ',                35000),
        (N'Chenab Garden Marquee', N'Photography & Videography',        45000),
        (N'Chenab Garden Marquee', N'Extra Service Staff (per person)',  2000),

        (N'Rawal Heritage Hall',   N'Floral Stage Decoration',          55000),
        (N'Rawal Heritage Hall',   N'Sound System & DJ',                30000),
        (N'Rawal Heritage Hall',   N'Photography & Videography',        40000),
        (N'Rawal Heritage Hall',   N'Valet Parking Service',            15000),

        (N'Sultan Palace Banquet', N'Floral Stage Decoration',          75000),
        (N'Sultan Palace Banquet', N'Sound System & DJ',                38000),
        (N'Sultan Palace Banquet', N'LED Wall Screen',                  35000),
        (N'Sultan Palace Banquet', N'Extra Service Staff (per person)',  2000),

        (N'Khyber Pearl Banquet',  N'Floral Stage Decoration',          80000),
        (N'Khyber Pearl Banquet',  N'Sound System & DJ',                40000),
        (N'Khyber Pearl Banquet',  N'Photography & Videography',        50000),
        (N'Khyber Pearl Banquet',  N'Valet Parking Service',            20000)
    ) AS v (hall_name, item_name, price)
    JOIN dbo.HALL AS h ON h.hall_name = v.hall_name;

    /* =================================================================
       6) BOOKING  (9 sample bookings covering every status)
       hall_rent  = copied from the hall
       menu_total = menu price x guests
       extras_total starts at 0 and is filled in step 8 from BOOKING_EXTRA.
       total_cost / advance_amount / balance_amount are calculated by SQL Server.

       NOTE: bookings 1 and 6 use the SAME hall, date and slot. That is allowed
       because booking 6 is Rejected, so it is not an "active" booking.
       ================================================================= */
    INSERT INTO dbo.BOOKING
        (customer_id, hall_id, menu_id, admin_id, event_type, event_date, time_slot,
         guest_count, hall_rent, menu_total, extras_total, advance_percent, status, admin_remarks)
    SELECT  c.customer_id,
            h.hall_id,
            m.menu_id,
            a.admin_id,
            v.event_type,
            v.event_date,
            v.time_slot,
            v.guests,
            h.base_price,
            m.price_per_person * v.guests,
            0,
            v.adv_pct,
            v.status,
            v.remarks
    FROM (VALUES
        -- email,                          hall,                      menu,                 admin,     event,          date,       slot,        guests, adv%, status,      remarks
        (N'ahmed.raza@example.com',      N'Royal Palm Banquet',    N'Desi Classic',      N'admin',   N'Wedding',     '20270214', 'Evening',   600, 30, 'Approved',  N'Approved. Advance to be paid within 3 days.'),
        (N'ayesha.siddiqui@example.com', N'Al-Noor Marquee',       N'Noor Premium',      N'admin',   N'Mehndi',      '20270120', 'Evening',   450, 30, 'Approved',  N'Approved. Please confirm final guest count one week before.'),
        (N'hamza.malik@example.com',     N'Margalla View Banquet', N'Margalla Buffet',   NULL,       N'Corporate Dinner','20261220','Evening',300, 30, 'Pending',   NULL),
        (N'fatima.noor@example.com',     N'Seaview Pearl Marquee', N'Pearl Premium',     NULL,       N'Walima',      '20270305', 'Afternoon', 800, 30, 'Pending',   NULL),
        (N'usman.tariq@example.com',     N'Chenab Garden Marquee', N'Punjabi Dawat',     N'manager', N'Wedding',     '20270227', 'Evening',   700, 40, 'Approved',  N'Approved with 40% advance as discussed by phone.'),
        (N'zainab.qureshi@example.com',  N'Royal Palm Banquet',    N'Royal Premium',     N'admin',   N'Engagement',  '20270214', 'Evening',   500, 30, 'Rejected',  N'Rejected: this slot was already approved for another customer.'),
        (N'ahmed.raza@example.com',      N'Rawal Heritage Hall',   N'Rawal Classic',     NULL,       N'Birthday',    '20270110', 'Afternoon', 200, 30, 'Cancelled', N'Cancelled by customer.'),
        (N'ayesha.siddiqui@example.com', N'Sultan Palace Banquet', N'Palace Buffet',     NULL,       N'Wedding',     '20270312', 'Evening',   650, 30, 'Pending',   NULL),
        (N'hamza.malik@example.com',     N'Al-Noor Marquee',       N'Family Feast',      N'manager', N'Walima',      '20270121', 'Afternoon', 400, 30, 'Approved',  N'Approved. Advance received at the office.')
    ) AS v (email, hall_name, menu_name, admin_username, event_type, event_date, time_slot, guests, adv_pct, status, remarks)
    JOIN      dbo.CUSTOMER AS c ON c.email     = v.email
    JOIN      dbo.HALL     AS h ON h.hall_name = v.hall_name
    JOIN      dbo.MENU     AS m ON m.hall_id   = h.hall_id AND m.menu_name = v.menu_name
    LEFT JOIN dbo.ADMIN    AS a ON a.username  = v.admin_username;

    /* =================================================================
       7) BOOKING_EXTRA  (extras chosen for each booking; price copied from EXTRA_SERVICE)
       A booking is identified here by customer + hall + date + slot.
       ================================================================= */
    INSERT INTO dbo.BOOKING_EXTRA (booking_id, extra_id, quantity, unit_price)
    SELECT  b.booking_id, e.extra_id, v.qty, e.price
    FROM (VALUES
        (N'ahmed.raza@example.com',      N'Royal Palm Banquet',    '20270214', 'Evening',   N'Floral Stage Decoration',           1),
        (N'ahmed.raza@example.com',      N'Royal Palm Banquet',    '20270214', 'Evening',   N'Sound System & DJ',                 1),

        (N'ayesha.siddiqui@example.com', N'Al-Noor Marquee',       '20270120', 'Evening',   N'Floral Stage Decoration',           1),
        (N'ayesha.siddiqui@example.com', N'Al-Noor Marquee',       '20270120', 'Evening',   N'LED Wall Screen',                   1),
        (N'ayesha.siddiqui@example.com', N'Al-Noor Marquee',       '20270120', 'Evening',   N'Extra Service Staff (per person)', 20),

        (N'hamza.malik@example.com',     N'Margalla View Banquet', '20261220', 'Evening',   N'Stage & Lighting Setup',            1),
        (N'hamza.malik@example.com',     N'Margalla View Banquet', '20261220', 'Evening',   N'Photography & Videography',         1),

        (N'fatima.noor@example.com',     N'Seaview Pearl Marquee', '20270305', 'Afternoon', N'Floral Stage Decoration',           1),
        (N'fatima.noor@example.com',     N'Seaview Pearl Marquee', '20270305', 'Afternoon', N'Bridal Entry Fog & Lights',         1),
        (N'fatima.noor@example.com',     N'Seaview Pearl Marquee', '20270305', 'Afternoon', N'Sound System & DJ',                 1),

        (N'usman.tariq@example.com',     N'Chenab Garden Marquee', '20270227', 'Evening',   N'Floral Stage Decoration',           1),
        (N'usman.tariq@example.com',     N'Chenab Garden Marquee', '20270227', 'Evening',   N'Photography & Videography',         1),

        (N'zainab.qureshi@example.com',  N'Royal Palm Banquet',    '20270214', 'Evening',   N'Valet Parking Service',             1),

        (N'ayesha.siddiqui@example.com', N'Sultan Palace Banquet', '20270312', 'Evening',   N'LED Wall Screen',                   1),
        (N'ayesha.siddiqui@example.com', N'Sultan Palace Banquet', '20270312', 'Evening',   N'Extra Service Staff (per person)', 30),

        (N'hamza.malik@example.com',     N'Al-Noor Marquee',       '20270121', 'Afternoon', N'Sound System & DJ',                 1)
    ) AS v (email, hall_name, event_date, time_slot, item_name, qty)
    JOIN dbo.CUSTOMER      AS c ON c.email     = v.email
    JOIN dbo.HALL          AS h ON h.hall_name = v.hall_name
    JOIN dbo.BOOKING       AS b ON b.customer_id = c.customer_id
                               AND b.hall_id     = h.hall_id
                               AND b.event_date  = v.event_date
                               AND b.time_slot   = v.time_slot
    JOIN dbo.EXTRA_SERVICE AS e ON e.hall_id   = h.hall_id AND e.item_name = v.item_name;

    /* =================================================================
       8) Fill BOOKING.extras_total from the extras we just inserted,
          so the totals always match the line items exactly.
       ================================================================= */
    UPDATE b
       SET b.extras_total = x.line_total
    FROM dbo.BOOKING AS b
    JOIN (SELECT booking_id, SUM(quantity * unit_price) AS line_total
          FROM dbo.BOOKING_EXTRA
          GROUP BY booking_id) AS x ON x.booking_id = b.booking_id;

    /* =================================================================
       9) PAYMENT  (manual payments recorded by the admin)
       Every Approved booking has paid its advance; one booking also
       paid a second instalment in cash.
       ================================================================= */
    INSERT INTO dbo.PAYMENT (booking_id, amount, pay_type, notes)
    SELECT b.booking_id, b.advance_amount, 'Advance', N'Advance received via bank transfer.'
    FROM dbo.BOOKING AS b
    WHERE b.status = 'Approved';

    INSERT INTO dbo.PAYMENT (booking_id, amount, pay_type, notes)
    SELECT b.booking_id, 400000, 'Partial', N'Second instalment received in cash at the office.'
    FROM dbo.BOOKING  AS b
    JOIN dbo.CUSTOMER AS c ON c.customer_id = b.customer_id
    WHERE c.email = N'ahmed.raza@example.com'
      AND b.event_date = '20270214'
      AND b.status = 'Approved';

    COMMIT TRANSACTION;

    PRINT N'02_seed.sql finished: sample data inserted successfully.';

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;   -- undo everything if anything failed
    PRINT N'Seed FAILED and was rolled back. Nothing was inserted.';
    THROW;                                     -- show the original error message
END CATCH
GO

SET NOEXEC OFF;
GO
