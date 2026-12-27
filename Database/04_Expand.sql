-- Run via START.cmd on your existing local demo database.
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
IF DB_NAME() <> N'EventHallBookingDB' THROW 51000, 'Wrong database.', 1;
IF @@TRANCOUNT <> 0 THROW 51001, 'Use a fresh query window.', 1;
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @before int, @need int;
 SELECT @before=COUNT(*) FROM dbo.HALL WITH (TABLOCKX,HOLDLOCK) WHERE is_active=1;
 SET @need=CASE WHEN @before<50 THEN 50-@before ELSE 0 END;
 DECLARE @added TABLE(id int PRIMARY KEY, capacity int);
 INSERT dbo.HALL(hall_name,city,address,capacity,base_price,image_path,description,is_active)
 OUTPUT inserted.hall_id, inserted.capacity INTO @added(id,capacity)
 SELECT TOP (@need) v.title,v.city,v.area,v.guests,v.rent,v.photo,
 CONCAT(N'Sample venue in ',v.area,N', ',v.city,N'. ',
 CASE WHEN v.guests<350 THEN N'Suited to small receptions and engagement dinners.'
 WHEN v.guests<700 THEN N'Flexible seating for mehndi nights and family dinners.'
 ELSE N'Room for large wedding receptions and walima gatherings.' END),1
 FROM (VALUES
(1,N'Aabshar Banquet',N'Lahore',N'DHA Phase 5',150,62500,N'/images/halls/demo-01.jpg'),
(2,N'Amber Marquee',N'Karachi',N'Gulshan-e-Iqbal',500,125000,N'/images/halls/demo-02.jpg'),
(3,N'Armaan Event Hall',N'Islamabad',N'E-11',850,187500,N'/images/halls/demo-03.jpg'),
(4,N'Aster Palace',N'Rawalpindi',N'Saddar',200,100000,N'/images/halls/demo-04.jpg'),
(5,N'Azalea Banquet',N'Faisalabad',N'Canal Road',550,162500,N'/images/halls/demo-05.jpg'),
(6,N'Bahaar Marquee',N'Multan',N'Gulgasht',900,225000,N'/images/halls/demo-06.jpg'),
(7,N'Basant Event Hall',N'Peshawar',N'Hayatabad',250,137500,N'/images/halls/demo-07.jpg'),
(8,N'Bela Palace',N'Gujranwala',N'GT Road',600,130000,N'/images/halls/demo-08.jpg'),
(9,N'Bluebell Banquet',N'Sialkot',N'Cantt',950,192500,N'/images/halls/demo-09.jpg'),
(10,N'Cedar Marquee',N'Bahawalpur',N'Model Town A',300,105000,N'/images/halls/demo-10.jpg'),
(11,N'Chaman Event Hall',N'Lahore',N'Canal Road',650,167500,N'/images/halls/demo-11.jpg'),
(12,N'Dastaan Palace',N'Karachi',N'North Nazimabad',1000,230000,N'/images/halls/demo-12.jpg'),
(13,N'Deodar Banquet',N'Islamabad',N'G-13',350,142500,N'/images/halls/demo-13.jpg'),
(14,N'Dhanak Marquee',N'Rawalpindi',N'Satellite Town',700,205000,N'/images/halls/demo-14.jpg'),
(15,N'Dilara Event Hall',N'Faisalabad',N'Kohinoor City',1050,197500,N'/images/halls/demo-15.jpg'),
(16,N'Elara Palace',N'Multan',N'Cantt',400,110000,N'/images/halls/demo-16.jpg'),
(17,N'Feroza Banquet',N'Peshawar',N'Ring Road',750,172500,N'/images/halls/demo-17.jpg'),
(18,N'Gulbahar Marquee',N'Gujranwala',N'Satellite Town',1100,235000,N'/images/halls/demo-18.jpg'),
(19,N'Gulmohar Event Hall',N'Sialkot',N'Paris Road',450,147500,N'/images/halls/demo-19.jpg'),
(20,N'Hina Palace',N'Bahawalpur',N'Satellite Town',800,210000,N'/images/halls/demo-20.jpg'),
(21,N'Iris Banquet',N'Lahore',N'Model Town',150,122500,N'/images/halls/demo-21.jpg'),
(22,N'Jahan Marquee',N'Karachi',N'PECHS',500,115000,N'/images/halls/demo-22.jpg'),
(23,N'Jasmine Event Hall',N'Islamabad',N'I-8',850,177500,N'/images/halls/demo-23.jpg'),
(24,N'Kachnar Palace',N'Rawalpindi',N'Bahria Town',200,90000,N'/images/halls/demo-24.jpg'),
(25,N'Khayaal Banquet',N'Faisalabad',N'D Ground',550,152500,N'/images/halls/demo-25.jpg'),
(26,N'Laurel Marquee',N'Multan',N'Model Town',900,215000,N'/images/halls/demo-26.jpg'),
(27,N'Lotus Event Hall',N'Peshawar',N'Saddar',250,127500,N'/images/halls/demo-27.jpg'),
(28,N'Mahnoor Palace',N'Gujranwala',N'Model Town',600,190000,N'/images/halls/demo-28.jpg'),
(29,N'Mehran Banquet',N'Sialkot',N'Kashmir Road',950,182500,N'/images/halls/demo-29.jpg'),
(30,N'Mirha Marquee',N'Bahawalpur',N'University Chowk',300,95000,N'/images/halls/demo-30.jpg'),
(31,N'Nargis Event Hall',N'Lahore',N'Raiwind Road',650,157500,N'/images/halls/demo-31.jpg'),
(32,N'Neelam Palace',N'Karachi',N'DHA Phase 6',1000,220000,N'/images/halls/demo-32.jpg'),
(33,N'Nooray Banquet',N'Islamabad',N'Bani Gala',350,132500,N'/images/halls/demo-33.jpg'),
(34,N'Orchid Marquee',N'Rawalpindi',N'Peshawar Road',700,195000,N'/images/halls/demo-34.jpg'),
(35,N'Palash Event Hall',N'Faisalabad',N'Jaranwala Road',1050,257500,N'/images/halls/demo-35.jpg'),
(36,N'Parizaad Palace',N'Multan',N'Vehari Road',400,100000,N'/images/halls/demo-36.jpg'),
(37,N'Peony Banquet',N'Peshawar',N'Warsak Road',750,162500,N'/images/halls/demo-37.jpg'),
(38,N'Raina Marquee',N'Gujranwala',N'Wapda Town',1100,225000,N'/images/halls/demo-38.jpg'),
(39,N'Rangrez Event Hall',N'Sialkot',N'Defence Road',450,137500,N'/images/halls/demo-39.jpg'),
(40,N'Roshan Palace',N'Bahawalpur',N'Cantt',800,200000,N'/images/halls/demo-40.jpg'),
(41,N'Saffron Banquet',N'Lahore',N'Garden Town',150,112500,N'/images/halls/demo-41.jpg'),
(42,N'Sahar Marquee',N'Karachi',N'Malir',500,175000,N'/images/halls/demo-42.jpg'),
(43,N'Shaam Event Hall',N'Islamabad',N'F-8',850,167500,N'/images/halls/demo-43.jpg'),
(44,N'Shalimar Palace',N'Rawalpindi',N'Chaklala',200,80000,N'/images/halls/demo-44.jpg'),
(45,N'Sitara Banquet',N'Faisalabad',N'Madina Town',550,142500,N'/images/halls/demo-45.jpg'),
(46,N'Sunehri Marquee',N'Multan',N'Shah Rukn-e-Alam',900,205000,N'/images/halls/demo-46.jpg'),
(47,N'Tulip Event Hall',N'Peshawar',N'Gulbahar',250,117500,N'/images/halls/demo-47.jpg'),
(48,N'Willow Palace',N'Gujranwala',N'Civil Lines',600,180000,N'/images/halls/demo-48.jpg'),
(49,N'Yasmin Banquet',N'Sialkot',N'Shahabpura',950,242500,N'/images/halls/demo-49.jpg'),
(50,N'Zareen Marquee',N'Bahawalpur',N'Circular Road',300,85000,N'/images/halls/demo-50.jpg')
 ) v(seq,title,city,area,guests,rent,photo)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.HALL h WHERE h.hall_name=v.title AND h.city=v.city)
 ORDER BY v.seq;

 INSERT dbo.MENU(hall_id,menu_name,menu_type,price_per_person,description)
 SELECT a.id,m.title,m.kind,m.price+(a.capacity/200)*100,m.dishes
 FROM @added a CROSS JOIN (VALUES
 (N'Classic Dinner','Standard',1250,N'Chicken pulao, chicken qorma, naan, raita and kheer'),
 (N'Royal Feast','Premium',1950,N'Mutton karahi, chicken tikka, biryani, naan and gulab jamun'),
 (N'Celebration Buffet','Buffet',2550,N'Seekh kebab, fish, chicken handi, pulao, salad and dessert bar')
 ) m(title,kind,price,dishes);
 INSERT dbo.EXTRA_SERVICE(hall_id,item_name,price)
 SELECT a.id,s.title,s.price FROM @added a CROSS JOIN (VALUES
 (N'Floral stage decoration',35000),(N'Event photography',25000),
 (N'Additional lighting',12000),(N'Welcome drinks per guest',150)
 ) s(title,price);
 DECLARE @n int=(SELECT COUNT(*) FROM @added);
 IF (SELECT COUNT(*) FROM dbo.MENU m JOIN @added a ON m.hall_id=a.id)<>3*@n
 OR (SELECT COUNT(*) FROM dbo.EXTRA_SERVICE e JOIN @added a ON e.hall_id=a.id)<>4*@n
 THROW 51002, 'Unexpected menu or service count.', 1;
 COMMIT;
 SELECT @before AS active_before,@n AS halls_added,@before+@n AS active_after,
 3*@n AS menus_added,4*@n AS services_added;
 IF @n<@need PRINT 'Some sample names are already in use. Existing inactive halls were left unchanged.';
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
