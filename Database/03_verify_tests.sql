/* =====================================================================
   Smart Event Hall Booking and Management System
   File    : 03_verify_tests.sql   (OPTIONAL - run after 01 and 02)
   Purpose : 1) Checks that all objects were created.
             2) Proves that the database rules really work
                (double booking, wrong menu, wrong extra ...).
             3) Shows example queries for the instructor.
   Safe    : Every test runs inside a transaction that is ALWAYS rolled
             back, so your sample data is never changed.
   How to read the results: open the "Messages" tab in SSMS.
             Every test prints PASS or FAIL.
   ===================================================================== */

USE EventHallBookingDB;
GO

IF DB_NAME() <> N'EventHallBookingDB'
BEGIN
    RAISERROR(N'STOP: current database is not EventHallBookingDB.', 16, 1);
    SET NOEXEC ON;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------------
   PART A - Do all objects exist?  (expect 8 tables, 1 view, 1 trigger)
   --------------------------------------------------------------------- */
SELECT t.name AS table_name,
       SUM(CASE WHEN p.index_id IN (0,1) THEN p.rows ELSE 0 END) AS row_count
FROM sys.tables AS t
JOIN sys.partitions AS p ON p.object_id = t.object_id
WHERE t.name IN ('CUSTOMER','ADMIN','HALL','MENU','EXTRA_SERVICE','BOOKING','BOOKING_EXTRA','PAYMENT')
GROUP BY t.name
ORDER BY t.name;
-- Expected row counts after 02_seed.sql:
-- ADMIN 2 | BOOKING 9 | BOOKING_EXTRA 16 | CUSTOMER 6 | EXTRA_SERVICE 32 | HALL 8 | MENU 24 | PAYMENT 5

SELECT name AS view_name    FROM sys.views    WHERE name = 'vw_BookingSummary';
SELECT name AS trigger_name FROM sys.triggers WHERE name = 'trg_BOOKING_EXTRA_same_hall';
SELECT name AS index_name, is_unique, filter_definition
FROM sys.indexes
WHERE object_id = OBJECT_ID('dbo.BOOKING') AND name IS NOT NULL
ORDER BY name;
GO

/* ---------------------------------------------------------------------
   PART B - The automatic calculations
   Ahmed Raza's wedding: rent 250,000 + menu (600 x 2,200 = 1,320,000)
                         + extras (85,000 + 45,000 = 130,000)
   Expected: total 1,700,000 | advance (30%) 510,000 | balance 1,190,000
   --------------------------------------------------------------------- */
SELECT booking_id, customer_name, hall_name, hall_rent, menu_total, extras_total,
       total_cost, advance_percent, advance_amount, balance_amount,
       paid_amount, outstanding_amount, status
FROM dbo.vw_BookingSummary
ORDER BY event_date, booking_id;
GO

/* ---------------------------------------------------------------------
   PART C - Rule tests (each one must print PASS)
   --------------------------------------------------------------------- */
SET NOCOUNT ON;

DECLARE @cust       INT = (SELECT customer_id FROM dbo.CUSTOMER WHERE email = N'zainab.qureshi@example.com');
DECLARE @hall       INT = (SELECT hall_id FROM dbo.HALL WHERE hall_name = N'Royal Palm Banquet');
DECLARE @menu       INT = (SELECT menu_id FROM dbo.MENU WHERE hall_id = @hall AND menu_name = N'Royal Premium');
DECLARE @otherMenu  INT = (SELECT TOP 1 menu_id  FROM dbo.MENU          WHERE hall_id <> @hall ORDER BY menu_id);
DECLARE @otherExtra INT = (SELECT TOP 1 extra_id FROM dbo.EXTRA_SERVICE WHERE hall_id <> @hall ORDER BY extra_id);
DECLARE @approved   INT = (SELECT TOP 1 booking_id FROM dbo.BOOKING WHERE hall_id = @hall AND status = 'Approved');
DECLARE @existingExtra INT = (SELECT TOP 1 extra_id FROM dbo.BOOKING_EXTRA WHERE booking_id = @approved);

-- TEST 1: a second ACTIVE booking for the same hall + date + slot must be refused
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.BOOKING (customer_id, hall_id, menu_id, event_type, event_date, time_slot, guest_count, hall_rent, menu_total)
    VALUES (@cust, @hall, @menu, N'Wedding', '20270214', 'Evening', 100, 250000, 320000);
    ROLLBACK TRANSACTION;
    PRINT 'TEST 1 FAIL: double booking was allowed!';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'TEST 1 PASS: double booking blocked  -> ' + ERROR_MESSAGE();
END CATCH;

-- TEST 2: a CANCELLED booking in the same slot is allowed (cancelled slots become free)
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.BOOKING (customer_id, hall_id, menu_id, admin_id, event_type, event_date, time_slot, guest_count, hall_rent, menu_total, status)
    VALUES (@cust, @hall, @menu, NULL, N'Wedding', '20270214', 'Evening', 100, 250000, 320000, 'Cancelled');
    ROLLBACK TRANSACTION;
    PRINT 'TEST 2 PASS: cancelled booking does not block the slot.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'TEST 2 FAIL: ' + ERROR_MESSAGE();
END CATCH;

-- TEST 3: a menu that belongs to a DIFFERENT hall must be refused (composite foreign key)
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.BOOKING (customer_id, hall_id, menu_id, event_type, event_date, time_slot, guest_count, hall_rent, menu_total)
    VALUES (@cust, @hall, @otherMenu, N'Wedding', '20271231', 'Evening', 100, 250000, 100000);
    ROLLBACK TRANSACTION;
    PRINT 'TEST 3 FAIL: menu from another hall was accepted!';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'TEST 3 PASS: wrong-hall menu blocked -> ' + ERROR_MESSAGE();
END CATCH;

-- TEST 4: an extra service from a DIFFERENT hall must be refused (trigger)
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.BOOKING_EXTRA (booking_id, extra_id, quantity, unit_price)
    VALUES (@approved, @otherExtra, 1, 1000);
    ROLLBACK TRANSACTION;
    PRINT 'TEST 4 FAIL: extra from another hall was accepted!';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'TEST 4 PASS: wrong-hall extra blocked -> ' + ERROR_MESSAGE();
END CATCH;

-- TEST 5: an Approved booking with no reviewing admin must be refused
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.BOOKING (customer_id, hall_id, menu_id, admin_id, event_type, event_date, time_slot, guest_count, hall_rent, menu_total, status)
    VALUES (@cust, @hall, @menu, NULL, N'Wedding', '20271231', 'Evening', 100, 250000, 320000, 'Approved');
    ROLLBACK TRANSACTION;
    PRINT 'TEST 5 FAIL: approved booking without admin was accepted!';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'TEST 5 PASS: approval without admin blocked -> ' + ERROR_MESSAGE();
END CATCH;

-- TEST 6: zero guests must be refused
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.BOOKING (customer_id, hall_id, menu_id, event_type, event_date, time_slot, guest_count, hall_rent, menu_total)
    VALUES (@cust, @hall, @menu, N'Wedding', '20271231', 'Evening', 0, 250000, 0);
    ROLLBACK TRANSACTION;
    PRINT 'TEST 6 FAIL: zero guests accepted!';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'TEST 6 PASS: zero guests blocked -> ' + ERROR_MESSAGE();
END CATCH;

-- TEST 7: an invalid time slot must be refused
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.BOOKING (customer_id, hall_id, menu_id, event_type, event_date, time_slot, guest_count, hall_rent, menu_total)
    VALUES (@cust, @hall, @menu, N'Wedding', '20271231', 'Midnight', 100, 250000, 320000);
    ROLLBACK TRANSACTION;
    PRINT 'TEST 7 FAIL: invalid slot accepted!';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'TEST 7 PASS: invalid slot blocked -> ' + ERROR_MESSAGE();
END CATCH;

-- TEST 8: the same extra cannot be added twice to one booking (composite primary key)
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.BOOKING_EXTRA (booking_id, extra_id, quantity, unit_price)
    VALUES (@approved, @existingExtra, 1, 1000);
    ROLLBACK TRANSACTION;
    PRINT 'TEST 8 FAIL: duplicate extra accepted!';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'TEST 8 PASS: duplicate extra blocked -> ' + ERROR_MESSAGE();
END CATCH;

-- TEST 9: the calculated columns give the expected numbers for Ahmed's wedding
IF EXISTS (SELECT 1 FROM dbo.BOOKING
           WHERE booking_id = @approved
             AND total_cost = 1700000 AND advance_amount = 510000 AND balance_amount = 1190000)
    PRINT 'TEST 9 PASS: total 1,700,000 | advance 510,000 | balance 1,190,000.';
ELSE
    PRINT 'TEST 9 FAIL: calculated amounts are not as expected.';

-- TEST 10: deleting a booking removes its extras too (ON DELETE CASCADE) - rolled back afterwards
BEGIN TRY
    BEGIN TRANSACTION;
    DELETE FROM dbo.PAYMENT WHERE booking_id = @approved;     -- payments are protected, so remove them first
    DELETE FROM dbo.BOOKING WHERE booking_id = @approved;
    IF NOT EXISTS (SELECT 1 FROM dbo.BOOKING_EXTRA WHERE booking_id = @approved)
        PRINT 'TEST 10 PASS: extras were deleted together with their booking.';
    ELSE
        PRINT 'TEST 10 FAIL: extras are still there.';
    ROLLBACK TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'TEST 10 FAIL: ' + ERROR_MESSAGE();
END CATCH;

-- Safety check: the tests must not have changed the data (expect 9 bookings)
SELECT COUNT(*) AS bookings_after_tests_should_be_9 FROM dbo.BOOKING;
GO


/* ---------------------------------------------------------------------
   PART D - Example queries (good for the viva)
   --------------------------------------------------------------------- */

-- D1. HALL SEARCH (FR-02): Lahore, 500 guests, budget Rs. 1,500,000, 14 Feb 2027, Evening.
--     Estimated cost = hall rent + cheapest menu x guests.
--     Royal Palm is already booked for that slot, so only Al-Noor Marquee should appear.
DECLARE @city   NVARCHAR(60)  = N'Lahore';
DECLARE @guests INT           = 500;
DECLARE @budget DECIMAL(12,2) = 1500000;
DECLARE @date   DATE          = '20270214';
DECLARE @slot   VARCHAR(10)   = 'Evening';

SELECT  h.hall_id, h.hall_name, h.city, h.capacity, h.base_price,
        cheapest.min_price                              AS cheapest_menu_per_person,
        h.base_price + cheapest.min_price * @guests     AS estimated_cost
FROM    dbo.HALL AS h
CROSS APPLY (SELECT MIN(m.price_per_person) AS min_price
             FROM dbo.MENU AS m
             WHERE m.hall_id = h.hall_id AND m.is_active = 1) AS cheapest
WHERE   h.is_active = 1
  AND   cheapest.min_price IS NOT NULL
  AND   h.capacity >= @guests
  AND   (h.city LIKE N'%' + @city + N'%' OR h.address LIKE N'%' + @city + N'%')
  AND   h.base_price + cheapest.min_price * @guests <= @budget
  AND   NOT EXISTS (SELECT 1 FROM dbo.BOOKING AS b            -- availability check
                    WHERE b.hall_id = h.hall_id
                      AND b.event_date = @date
                      AND b.time_slot  = @slot
                      AND b.status IN ('Pending', 'Approved'))
ORDER BY estimated_cost;

-- D2. Revenue per hall from Approved bookings (JOIN + GROUP BY + HAVING)
SELECT  h.hall_name,
        COUNT(*)           AS approved_bookings,
        SUM(b.total_cost)  AS total_value_pkr
FROM    dbo.BOOKING AS b
JOIN    dbo.HALL    AS h ON h.hall_id = b.hall_id
WHERE   b.status = 'Approved'
GROUP BY h.hall_name
HAVING  COUNT(*) >= 1
ORDER BY total_value_pkr DESC;

-- D3. Number of bookings in each status (admin dashboard card)
SELECT status, COUNT(*) AS bookings
FROM dbo.BOOKING
GROUP BY status
ORDER BY bookings DESC;

-- D4. Money still to collect on Approved bookings (uses the view)
SELECT booking_id, customer_name, hall_name, total_cost, paid_amount, outstanding_amount
FROM dbo.vw_BookingSummary
WHERE status = 'Approved'
ORDER BY outstanding_amount DESC;
GO

SET NOEXEC OFF;
GO
