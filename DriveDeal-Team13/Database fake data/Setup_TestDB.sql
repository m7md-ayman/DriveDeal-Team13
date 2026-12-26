/*
DriveDeal - Test database setup (final schema) for Microsoft SQL Server

HOW TO RUN (SSMS):
1. Connect to your local SQL Server instance (for example, (localdb)\MSSQLLocalDB).
2. Open this file and click Execute.

This script creates Test if it does not exist, then creates
the final schema and inserts the sample data from FakeData.sql.
If the database already contains tables, setup stops without changing them.

If Test contains an older schema, this script does not migrate it.
To intentionally reset Test, back up your data first. In a separate copy
of FakeData.sql, change USE [DriveDealDB_Final] to USE [Test], then run it.
That file drops and recreates project tables in the selected database.

APP CONNECTION STRING:
Set DefaultConnection in appsettings.Development.json to your own server
and Database=Test.
Example: Server=(localdb)\MSSQLLocalDB;Database=Test;Trusted_Connection=True;TrustServerCertificate=True;

TEST LOGIN ACCOUNTS (password for all): Password123!
Owner:    omar.hassan
Admin:    sara.mansour
Agent:    maya.chen
Customer: alex.morgan
*/

USE [master];
GO

IF DB_ID(N'Test') IS NULL
    EXEC(N'CREATE DATABASE [Test]');
GO

USE [Test];
GO

IF DB_NAME() <> N'Test'
    THROW 50001, 'Wrong database. Setup stopped.', 1;

IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
BEGIN
    PRINT 'Test already contains tables. No changes were made.';
    RETURN;
END;

SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

CREATE TABLE Users
(
  User_ID INT NOT NULL,
  Username VARCHAR(50) NOT NULL,
  Email VARCHAR(255) NOT NULL,
  Password VARCHAR(255) NOT NULL,
  First_Name VARCHAR(50) NOT NULL,
  Last_Name VARCHAR(50) NOT NULL,
  Phone VARCHAR(20),
  Account_Status VARCHAR(20) NOT NULL,
  PRIMARY KEY (User_ID),
  UNIQUE (Username),
  UNIQUE (Email),
  UNIQUE (Phone)
);

CREATE TABLE Owner
(
  Owner_ID INT NOT NULL,
  PRIMARY KEY (Owner_ID),
  FOREIGN KEY (Owner_ID) REFERENCES Users(User_ID)
);

CREATE TABLE Admin
(
  Admin_Id INT NOT NULL,
  Owner_ID INT NOT NULL,
  PRIMARY KEY (Admin_Id),
  FOREIGN KEY (Admin_Id) REFERENCES Users(User_ID),
  FOREIGN KEY (Owner_ID) REFERENCES Owner(Owner_ID)
);

CREATE TABLE Sales_Agent
(
  Hire_Date DATE NOT NULL,
  Commision_Rate NUMERIC(5,2) NOT NULL,
  Agent_ID INT NOT NULL,
  Created_By_User_ID INT NOT NULL,
  PRIMARY KEY (Agent_ID),
  FOREIGN KEY (Agent_ID) REFERENCES Users(User_ID),
  FOREIGN KEY (Created_By_User_ID) REFERENCES Users(User_ID)
);

CREATE TABLE Customer
(
  Customer_ID INT NOT NULL,
  Created_By_User_ID INT NOT NULL,
  PRIMARY KEY (Customer_ID),
  FOREIGN KEY (Customer_ID) REFERENCES Users(User_ID),
  FOREIGN KEY (Created_By_User_ID) REFERENCES Users(User_ID)
);

CREATE TABLE Customer_Assignment
(
  Customer_ID INT NOT NULL,
  Agent_ID INT NOT NULL,
  PRIMARY KEY (Customer_ID),
  FOREIGN KEY (Customer_ID) REFERENCES Customer(Customer_ID),
  FOREIGN KEY (Agent_ID) REFERENCES Sales_Agent(Agent_ID)
);

CREATE TABLE Brand
(
  Brand_ID INT NOT NULL,
  Brand_Name VARCHAR(50) NOT NULL,
  Added_By_User_ID INT NOT NULL,
  PRIMARY KEY (Brand_ID),
  UNIQUE (Brand_Name),
  FOREIGN KEY (Added_By_User_ID) REFERENCES Users(User_ID)
);

CREATE TABLE Car_Model
(
  Model_ID INT NOT NULL,
  Model_Name VARCHAR(50) NOT NULL,
  Body_Type VARCHAR(30) NOT NULL,
  Fuel_Type VARCHAR(30) NOT NULL,
  Brand_ID INT NOT NULL,
  Added_By_User_ID INT NOT NULL,
  PRIMARY KEY (Model_ID),
  FOREIGN KEY (Brand_ID) REFERENCES Brand(Brand_ID),
  FOREIGN KEY (Added_By_User_ID) REFERENCES Users(User_ID)
);

CREATE TABLE Car
(
  Car_ID INT NOT NULL,
  Chassis_Number VARCHAR(17) NOT NULL,
  Plate_Number VARCHAR(15),
  Manufacturing_Year INT NOT NULL,
  Transmission VARCHAR(30) NOT NULL,
  Status VARCHAR(20) NOT NULL,
  Color VARCHAR(30) NOT NULL,
  Asking_Price NUMERIC(12,2) NOT NULL,
  Mileage INT NOT NULL,
  Added_By_User_ID INT NOT NULL,
  Model_ID INT NOT NULL,
  PRIMARY KEY (Car_ID),
  FOREIGN KEY (Added_By_User_ID) REFERENCES Users(User_ID),
  FOREIGN KEY (Model_ID) REFERENCES Car_Model(Model_ID),
  UNIQUE (Chassis_Number),
  UNIQUE (Plate_Number)
);

CREATE TABLE Inspection_Item
(
  Item_Number INT NOT NULL,
  Part_Checked VARCHAR(50) NOT NULL,
  Item_Condition VARCHAR(10) NOT NULL,
  Notes TEXT,
  Car_ID INT NOT NULL,
  Inspected_By_User_ID INT NOT NULL,
  PRIMARY KEY (Car_ID, Item_Number),
  FOREIGN KEY (Car_ID) REFERENCES Car(Car_ID),
  FOREIGN KEY (Inspected_By_User_ID) REFERENCES Users(User_ID)
);

CREATE TABLE Test_Drive
(
  Test_Drive_ID INT NOT NULL,
  Test_Date DATE NOT NULL,
  Test_Time TIME NOT NULL,
  Status VARCHAR(20) NOT NULL,
  Agent_ID INT,
  Customer_ID INT NOT NULL,
  Car_ID INT NOT NULL,
  PRIMARY KEY (Test_Drive_ID),
  FOREIGN KEY (Agent_ID) REFERENCES Sales_Agent(Agent_ID),
  FOREIGN KEY (Customer_ID) REFERENCES Customer(Customer_ID),
  FOREIGN KEY (Car_ID) REFERENCES Car(Car_ID)
);

CREATE TABLE Sale
(
  Sale_ID INT NOT NULL,
  Sale_Date DATE NOT NULL,
  Final_Price NUMERIC(12,2) NOT NULL,
  Payment_Type VARCHAR(50) NOT NULL,
  Reservation_Expiry DATE,
  Status VARCHAR(20) NOT NULL,
  Agent_ID INT NOT NULL,
  Customer_ID INT NOT NULL,
  Car_ID INT NOT NULL,
  PRIMARY KEY (Sale_ID),
  FOREIGN KEY (Agent_ID) REFERENCES Sales_Agent(Agent_ID),
  FOREIGN KEY (Customer_ID) REFERENCES Customer(Customer_ID),
  FOREIGN KEY (Car_ID) REFERENCES Car(Car_ID),
  UNIQUE (Car_ID)
);

CREATE TABLE Payment
(
  Payment_ID INT NOT NULL,
  Payment_Purpose VARCHAR(50) NOT NULL,
  Amount NUMERIC(12,2) NOT NULL,
  Payment_Date DATE,
  Due_Date DATE,
  Status VARCHAR(20) NOT NULL,
  Sale_ID INT NOT NULL,
  PRIMARY KEY (Payment_ID),
  FOREIGN KEY (Sale_ID) REFERENCES Sale(Sale_ID)
);

CREATE TABLE Guest
(
  Guest_ID INT NOT NULL,
  Guest_Name VARCHAR(100) NOT NULL,
  Guest_Email VARCHAR(255) NOT NULL,
  PRIMARY KEY (Guest_ID),
  UNIQUE (Guest_Email)
);

CREATE TABLE Inquiry
(
  Inquiry_ID INT NOT NULL,
  Message TEXT NOT NULL,
  Date_Sent DATE NOT NULL,
  Status VARCHAR(20) NOT NULL,
  Guest_ID INT,                                                           
  Customer_ID INT,                                                        
  Car_ID INT,                                                             
  PRIMARY KEY (Inquiry_ID),
  FOREIGN KEY (Guest_ID) REFERENCES Guest(Guest_ID),
  FOREIGN KEY (Customer_ID) REFERENCES Customer(Customer_ID),
  FOREIGN KEY (Car_ID) REFERENCES Car(Car_ID),
  CHECK ((Guest_ID IS NULL AND Customer_ID IS NOT NULL)
      OR (Guest_ID IS NOT NULL AND Customer_ID IS NULL))
);

CREATE TABLE Inquiry_Assignment
(
  Inquiry_ID INT NOT NULL,
  Agent_ID INT NOT NULL,
  Admin_Id INT NOT NULL,
  PRIMARY KEY (Inquiry_ID),
  FOREIGN KEY (Inquiry_ID) REFERENCES Inquiry(Inquiry_ID),
  FOREIGN KEY (Agent_ID) REFERENCES Sales_Agent(Agent_ID),
  FOREIGN KEY (Admin_Id) REFERENCES Admin(Admin_Id)
);

CREATE TABLE Inquiry_Reply
(
  Inquiry_ID INT NOT NULL,
  Reply TEXT NOT NULL,
  PRIMARY KEY (Inquiry_ID),
  FOREIGN KEY (Inquiry_ID) REFERENCES Inquiry_Assignment(Inquiry_ID)
);

-- =====================================================================
-- DriveDeal - SAMPLE DATA
-- Every account's password is:  Password123!
-- stored as SHA-256 hex of  "<username>:Password123!"
-- =====================================================================

-- 30 users: 1 owner, 3 admins, 6 sales agents, 20 customers
INSERT INTO Users (User_ID, Username, Email, Password, First_Name, Last_Name, Phone, Account_Status) VALUES
  (1, 'omar.hassan', 'omar@drivedeal.example', '15573d8a07ebde986dcd60401d178eeed4864211cfc3bf0a23844c65e11677e6', 'Omar', 'Hassan', '+20 100 000 0001', 'Active'),
  (2, 'sara.mansour', 'sara@drivedeal.example', '883f6a3d9ab6bafe007b66f44020615967ee5c440eddfbe8d591d97c6b3a9b48', 'Sara', 'Mansour', '+20 100 000 0002', 'Active'),
  (3, 'karim.adel', 'karim@drivedeal.example', '483b47f25d0382e08aae1a39a79c2d28451128815267e99130ed072677e64176', 'Karim', 'Adel', '+20 100 000 0003', 'Active'),
  (4, 'lina.haddad', 'lina@drivedeal.example', 'c15e2110d92b8208ec90f586ef644d24745e0d7d43add25b01227cf7b2d66a07', 'Lina', 'Haddad', '+20 100 000 0004', 'Active'),
  (5, 'maya.chen', 'maya@drivedeal.example', 'a8691dc8bda8faa24968bb99ea7df44fecc49613565a46f5ece429acc3aca598', 'Maya', 'Chen', '+20 100 000 0005', 'Active'),
  (6, 'jordan.blake', 'jordan@drivedeal.example', 'a876fc56b7606ceda6ccae726a13988858418034f5e385d131deaca58a5b9389', 'Jordan', 'Blake', '+20 100 000 0006', 'Suspended'),
  (7, 'priya.shah', 'priya@drivedeal.example', '9466088ba65e55622eb3dba3fee34123cfb61d9e721cc5a9eded7b1824ecca1d', 'Priya', 'Shah', '+20 100 000 0007', 'Active'),
  (8, 'leo.martin', 'leo@drivedeal.example', '5f412153e070abf23961df39220865bc6f57bcc343830d14074ee95f0b232bbe', 'Leo', 'Martin', '+20 100 000 0008', 'Active'),
  (9, 'hana.youssef', 'hana@drivedeal.example', 'b90f75ddb52512e52fe1dda604c7adeb31e3684afdf27b83c0189d8926ab0db4', 'Hana', 'Youssef', '+20 100 000 0009', 'Active'),
  (10, 'daniel.okafor', 'daniel@drivedeal.example', '63d063d9050e0e6863c87dae50f33eefee4d663f3128a2dae0659e443e374017', 'Daniel', 'Okafor', '+20 100 000 0010', 'Suspended'),
  (11, 'alex.morgan', 'alex.morgan@example.com', 'f47e93dfa061428f5552b6b1a936a2cc32b1a1edc67be6e923ed58740a8af18e', 'Alex', 'Morgan', '+20 111 200 1000', 'Active'),
  (12, 'nina.patel', 'nina.patel@example.com', '407070f3eef9e91515365a9cfee0625b5d93d63de3f70e85734be1519329f90d', 'Nina', 'Patel', '+20 111 201 1037', 'Active'),
  (13, 'sam.lee', 'sam.lee@example.com', 'f1e4392be0feeab3a4580bb9566aeaf747b79be96d482feff56ca953c1768f07', 'Sam', 'Lee', '+20 111 202 1074', 'Active'),
  (14, 'youssef.nabil', 'youssef.nabil@example.com', '1c94e779c249499042ed2a8fe116b6bc9be6d914ef66b25d5744de8a86e23b27', 'Youssef', 'Nabil', '+20 111 203 1111', 'Active'),
  (15, 'mariam.fathy', 'mariam.fathy@example.com', 'e14ecc3b61c4a37ca1694ad0bc46ecfb452bb5bb16fe0bdfd5185f104283c931', 'Mariam', 'Fathy', '+20 111 204 1148', 'Active'),
  (16, 'omar.tarek', 'omar.tarek@example.com', '9d242f008255d8ca82d18a42dbd8b80b6c92577cbddcef6a179ad365e6fece76', 'Omar', 'Tarek', '+20 111 205 1185', 'Active'),
  (17, 'salma.ibrahim', 'salma.ibrahim@example.com', 'd806f12a64a269b2681a59a5bf0958e7dffbea08997fa95a0e6fe7969bc22b0a', 'Salma', 'Ibrahim', '+20 111 206 1222', 'Active'),
  (18, 'ahmed.khaled', 'ahmed.khaled@example.com', '7f3fad0755aff591180fe1950d7c95535f48b654d4334aeba5aef007a71bd7c4', 'Ahmed', 'Khaled', '+20 111 207 1259', 'Active'),
  (19, 'laila.hassan', 'laila.hassan@example.com', 'ac6443355df366ed5b9e400586e89a46b7fa116727930abf711ca7d9b01ce467', 'Laila', 'Hassan', '+20 111 208 1296', 'Active'),
  (20, 'tamer.zaki', 'tamer.zaki@example.com', '20c4cbbcca69de7dd1b98e7da605e3b92005e5f198019eb08c1a4626f297303a', 'Tamer', 'Zaki', '+20 111 209 1333', 'Active'),
  (21, 'dina.samir', 'dina.samir@example.com', '1e87fadc872fb141f6b66f3a53588b752c915cc71f5c7086ed307c60f2f3f44b', 'Dina', 'Samir', '+20 111 210 1370', 'Active'),
  (22, 'karen.wilson', 'karen.wilson@example.com', '7f059773eb35855cde3126da56e37c04cf89525cd18c41a716bb6de4a4d7fb05', 'Karen', 'Wilson', '+20 111 211 1407', 'Active'),
  (23, 'ethan.brooks', 'ethan.brooks@example.com', '520571c73221f4abc49461bcc9a13fa8adb30f90e5c6969f2c82164c1da1ee25', 'Ethan', 'Brooks', '+20 111 212 1444', 'Active'),
  (24, 'fatima.alsayed', 'fatima.alsayed@example.com', 'c50e7a4ac8e5e35a50a285cc496d7bf727da536e8b4ef5ba4d32b7796f408f6d', 'Fatima', 'Al-Sayed', '+20 111 213 1481', 'Active'),
  (25, 'noah.carter', 'noah.carter@example.com', '2f9247c061395f391765bc66d0f61676e1e2de8378afb5dd81572d765ee3cc5b', 'Noah', 'Carter', '+20 111 214 1518', 'Active'),
  (26, 'yara.mostafa', 'yara.mostafa@example.com', '9911ca1bc711cfa982b61a58757aaf312179d6afa03dbeffafb2252cfca78d76', 'Yara', 'Mostafa', '+20 111 215 1555', 'Active'),
  (27, 'hossam.ragab', 'hossam.ragab@example.com', '4a4db8fd0e1ba55b4186b17f42a1c613895c9278ab44ce62c525380812572b23', 'Hossam', 'Ragab', '+20 111 216 1592', 'Active'),
  (28, 'aya.mahmoud', 'aya.mahmoud@example.com', '5a21538733f5ab8df47905e5e33af521df1a9fd7db7e6d01e41001a85be39fb3', 'Aya', 'Mahmoud', '+20 111 217 1629', 'Active'),
  (29, 'chris.delgado', 'chris.delgado@example.com', '370ff16b70f76fa9b44ff188018ac2e28244f559dbfa0bd1b147b2d2a49ef5c8', 'Chris', 'Delgado', '+20 111 218 1666', 'Suspended'),
  (30, 'rana.elsherif', 'rana.elsherif@example.com', 'f2370e416d772430d4b789dc90b087a1c456f633925335b37fca2f1037391c71', 'Rana', 'Elsherif', '+20 111 219 1703', 'Active');

INSERT INTO Owner (Owner_ID) VALUES
  (1);

INSERT INTO Admin (Admin_Id, Owner_ID) VALUES
  (2, 1),
  (3, 1),
  (4, 1);

INSERT INTO Sales_Agent (Agent_ID, Hire_Date, Commision_Rate, Created_By_User_ID) VALUES
  (5, '2023-02-01', '3.00', 1),
  (6, '2023-06-15', '2.50', 1),
  (7, '2024-01-10', '3.00', 2),
  (8, '2024-04-22', '3.50', 2),
  (9, '2025-03-03', '3.00', 3),
  (10, '2025-08-18', '2.50', 4);

-- 4 customers were created by the owner, 4 by an admin, 12 signed up themselves (Created_By_User_ID = their own ID)
INSERT INTO Customer (Customer_ID, Created_By_User_ID) VALUES
  (11, 11),
  (12, 12),
  (13, 1),
  (14, 14),
  (15, 2),
  (16, 16),
  (17, 17),
  (18, 18),
  (19, 1),
  (20, 20),
  (21, 2),
  (22, 1),
  (23, 23),
  (24, 24),
  (25, 25),
  (26, 4),
  (27, 27),
  (28, 1),
  (29, 4),
  (30, 30);

-- Customers 26-30 have no agent yet, so they have no row here
INSERT INTO Customer_Assignment (Customer_ID, Agent_ID) VALUES
  (11, 5),
  (12, 7),
  (13, 7),
  (14, 5),
  (15, 8),
  (16, 8),
  (17, 9),
  (18, 5),
  (19, 7),
  (20, 9),
  (21, 8),
  (22, 6),
  (23, 10),
  (24, 9),
  (25, 5);

-- 20 brands (5 added by the owner, 15 by admins - both stored in Added_By_User_ID)
INSERT INTO Brand (Brand_ID, Brand_Name, Added_By_User_ID) VALUES
  (1, 'Toyota', 1),
  (2, 'Honda', 3),
  (3, 'Ford', 4),
  (4, 'Mazda', 2),
  (5, 'Hyundai', 1),
  (6, 'Nissan', 4),
  (7, 'BMW', 2),
  (8, 'Mercedes-Benz', 3),
  (9, 'Kia', 1),
  (10, 'Chevrolet', 2),
  (11, 'Volkswagen', 3),
  (12, 'Audi', 4),
  (13, 'Peugeot', 1),
  (14, 'Renault', 3),
  (15, 'Suzuki', 4),
  (16, 'Mitsubishi', 2),
  (17, 'Skoda', 1),
  (18, 'Subaru', 4),
  (19, 'Jeep', 2),
  (20, 'Fiat', 3);

-- 30 car models (6 added by the owner, 24 by admins)
INSERT INTO Car_Model (Model_ID, Model_Name, Body_Type, Fuel_Type, Brand_ID, Added_By_User_ID) VALUES
  (1, 'Corolla', 'Sedan', 'Petrol', 1, 1),
  (2, 'Yaris', 'Hatchback', 'Petrol', 1, 3),
  (3, 'RAV4', 'SUV', 'Hybrid', 1, 4),
  (4, 'Civic', 'Sedan', 'Petrol', 2, 2),
  (5, 'CR-V', 'SUV', 'Petrol', 2, 3),
  (6, 'Escape', 'SUV', 'Petrol', 3, 1),
  (7, 'Focus', 'Hatchback', 'Petrol', 3, 2),
  (8, 'Ranger', 'Pickup', 'Diesel', 3, 3),
  (9, 'CX-5', 'SUV', 'Petrol', 4, 4),
  (10, 'Mazda3', 'Sedan', 'Petrol', 4, 2),
  (11, 'Elantra', 'Sedan', 'Petrol', 5, 1),
  (12, 'Tucson', 'SUV', 'Petrol', 5, 4),
  (13, 'Sentra', 'Sedan', 'Petrol', 6, 2),
  (14, 'Qashqai', 'SUV', 'Petrol', 6, 3),
  (15, '320i', 'Sedan', 'Petrol', 7, 4),
  (16, 'C200', 'Sedan', 'Petrol', 8, 1),
  (17, 'Cerato', 'Sedan', 'Petrol', 9, 3),
  (18, 'Sportage', 'SUV', 'Petrol', 9, 4),
  (19, 'Picanto', 'Hatchback', 'Petrol', 9, 2),
  (20, 'Cruze', 'Sedan', 'Petrol', 10, 3),
  (21, 'Golf', 'Hatchback', 'Petrol', 11, 1),
  (22, 'Tiguan', 'SUV', 'Petrol', 11, 2),
  (23, 'A4', 'Sedan', 'Petrol', 12, 3),
  (24, '301', 'Sedan', 'Petrol', 13, 4),
  (25, 'Duster', 'SUV', 'Diesel', 14, 2),
  (26, 'Swift', 'Hatchback', 'Petrol', 15, 1),
  (27, 'Octavia', 'Sedan', 'Petrol', 17, 4),
  (28, 'Compass', 'SUV', 'Petrol', 19, 2),
  (29, 'Outlander', 'SUV', 'Petrol', 16, 3),
  (30, 'Tipo', 'Sedan', 'Diesel', 20, 4);

-- 40 cars: 17 Sold, 5 Reserved, 18 Available (8 added by the owner, 32 by admins)
INSERT INTO Car (Car_ID, Plate_Number, Chassis_Number, Manufacturing_Year, Mileage, Color, Transmission, Asking_Price, Status, Model_ID, Added_By_User_ID) VALUES
  (1, 'AHT 3090', '69GJUYG1KZYLRZVK7', 2018, 88000, 'White', 'Manual', 9800.00, 'Sold', 2, 3),
  (2, 'HHC 4364', 'TGAV39DCCF1Z3NF59', 2019, 64000, 'Black', 'Automatic', 13900.00, 'Sold', 11, 4),
  (3, 'CBC 6249', '7XP7WWLN1XAS34JYU', 2018, 91000, 'Silver', 'Automatic', 11200.00, 'Sold', 17, 2),
  (4, 'RVD 6666', '1Y0WP1YBRSKYJ7YGM', 2019, 73500, 'Gray', 'Automatic', 21500.00, 'Sold', 5, 3),
  (5, 'EMK 4947', '5WJD6ZG5FLNHDFJBV', 2019, 71400, 'Blue', 'Automatic', 20200.00, 'Sold', 6, 1),
  (6, 'RBY 4494', 'FB4T4GZ5U9YM6WZ77', 2017, 102000, 'White', 'Automatic', 10400.00, 'Sold', 13, 2),
  (7, 'MNY 4540', 'H82TF4YXT5V0MBFA1', 2020, 52300, 'Red', 'Automatic', 16800.00, 'Sold', 10, 3),
  (8, 'EBX 7826', 'BB1821VG98XB6W4LA', 2020, 58900, 'White', 'Automatic', 26700.00, 'Sold', 3, 4),
  (9, 'YEX 8792', '14ACWFX5YG26RJVKS', 2018, 83200, 'Gray', 'Manual', 12300.00, 'Sold', 21, 2),
  (10, 'KCT 7392', '3BYTTW1WU46B7T15X', 2019, 77000, 'Brown', 'Manual', 11900.00, 'Sold', 25, 1),
  (11, 'TTJ 3073', '9V3ZYN35MGU0SKK0H', 2019, 69800, 'Black', 'Automatic', 15400.00, 'Sold', 1, 4),
  (12, 'VTK 7469', 'HBA66SCMNUS14UX8G', 2017, 110500, 'Silver', 'Manual', 8900.00, 'Sold', 7, 2),
  (13, 'CDK 1186', '2LJASJT552BFC9CPB', 2020, 45600, 'White', 'Automatic', 19800.00, 'Sold', 18, 3),
  (14, 'JAY 8275', '9PMP110GBF4LMTNDW', 2021, 32100, 'Red', 'Manual', 11500.00, 'Sold', 26, 4),
  (15, 'EGY 1196', 'V081CL77X7HNJR6C8', 2021, 39800, 'Gray', 'Automatic', 23600.00, 'Sold', 12, 1),
  (16, 'PVM 7679', 'K3C4A6Z286TTL3ZYY', 2020, 47200, 'Blue', 'Automatic', 12900.00, 'Sold', 2, 3),
  (17, 'FHM 4314', 'FA7724EU5LB70ZN2J', 2019, 61500, 'Black', 'Automatic', 28900.00, 'Sold', 15, 4),
  (18, 'JLK 8812', 'M52HCZ126YKBVDP1F', 2020, 62100, 'Silver', 'Automatic', 17500.00, 'Reserved', 4, 2),
  (19, 'KPU 2049', 'GRAXLS9GC6H26VF9K', 2022, 28400, 'Gray', 'Automatic', 24300.00, 'Reserved', 9, 3),
  (20, 'ARF 2706', 'FTHU6M0YFEEMED9S6', 2018, 78800, 'White', 'Automatic', 27900.00, 'Reserved', 16, 1),
  (21, 'UWH 9071', 'XKXX7DRP92Y1RFPX7', 2019, 66700, 'Blue', 'Automatic', 14800.00, 'Reserved', 27, 2),
  (22, 'RXC 3966', '6ZZ002R1VXDGLG7N7', 2018, 84900, 'Black', 'Automatic', 24600.00, 'Reserved', 23, 3),
  (23, 'UUX 3562', '7GGA3095F1LZZ4XFK', 2018, 72200, 'White', 'Manual', 8600.00, 'Available', 24, 4),
  (24, 'TMY 9697', 'WM8GYPKZ270V3KFZ4', 2019, 69100, 'Gray', 'Automatic', 19400.00, 'Available', 28, 2),
  (25, 'ENC 5964', '8R04ZPJF8PEWTCGMG', 2021, 41200, 'White', 'Automatic', 19300.00, 'Available', 4, 1),
  (26, 'ABC 2041', 'A8HXTT7N7L825VZWD', 2021, 48200, 'Silver', 'Automatic', 18900.00, 'Available', 1, 4),
  (27, 'NPC 4606', '10T7XXTXWZFT86YKK', 2021, 37600, 'Red', 'Automatic', 22500.00, 'Available', 9, 2),
  (28, 'ZYX 9985', 'XJ1K31UYMY5VJB5RW', 2020, 66900, 'White', 'Manual', 24800.00, 'Available', 8, 3),
  (29, 'BUR 7339', '0DBYMSSHAKJ1WTK3A', 2022, 22500, 'Blue', 'Automatic', 17900.00, 'Available', 11, 4),
  (30, 'EKN 1359', '32BHZS572KA3N46VS', 2021, 29400, 'Yellow', 'Automatic', 9400.00, 'Available', 19, 1),
  (31, 'MBK 7135', 'V7UW06DE6U6870NDV', 2021, 43100, 'Gray', 'Automatic', 27900.00, 'Available', 3, 3),
  (32, 'LPV 2577', '4NFJP5FJ7EF04GABY', 2020, 55700, 'Black', 'Automatic', 17200.00, 'Available', 14, 4),
  (33, 'JSE 2107', '15TWF0T2FRCNX8HRK', 2019, 78400, 'Gray', 'Automatic', 15900.00, 'Available', 4, 2),
  (34, 'JTZ 2894', '3JM0XASGSK8RXPJ7A', 2019, 69500, 'White', 'Automatic', 20800.00, 'Available', 22, 3),
  (35, 'NJV 4020', 'KYXJFZXLU2WWNF4E2', 2019, 58000, 'White', 'Automatic', 11800.00, 'Available', 2, 1),
  (36, 'CYY 1095', 'WEY5A0F9ZBU9010VC', 2020, 52800, 'Silver', 'Automatic', 19700.00, 'Available', 6, 2),
  (37, 'TWK 3773', '92F4HJ0CGT8C7CEPU', 2019, 70200, 'Blue', 'Manual', 13600.00, 'Available', 10, 3),
  (38, 'EWJ 8226', 'SLZN7DGVR31T71A9F', 2019, 81300, 'Black', 'Automatic', 17300.00, 'Available', 18, 4),
  (39, 'TVC 4804', 'XD0L41U2E2SUWX30W', 2017, 96500, 'Gray', 'Automatic', 9900.00, 'Available', 20, 2),
  (40, 'HZU 1737', 'ZV38STWL3JYJZNXS2', 2020, 59400, 'White', 'Manual', 14600.00, 'Available', 1, 1);

-- 213 inspection items (5-6 per car; Notes is optional; done by the owner or an admin)
INSERT INTO Inspection_Item (Car_ID, Item_Number, Part_Checked, Item_Condition, Notes, Inspected_By_User_ID) VALUES
  (1, 1, 'Engine', 'Good', 'No leaks or unusual noise', 3),
  (1, 2, 'Brakes', 'Good', 'Pads have normal wear', 3),
  (1, 3, 'Tires', 'Fair', 'Front tires recommended within 6 months', 3),
  (1, 4, 'Interior', 'Fair', 'Stains on rear seats, worn steering wheel', 3),
  (1, 5, 'Body', 'Good', 'Small scratch on rear bumper', 3),
  (2, 1, 'Engine', 'Good', 'No leaks or unusual noise', 4),
  (2, 2, 'Brakes', 'Good', 'Pads have normal wear', 4),
  (2, 3, 'Tires', 'Fair', 'Front tires recommended within 6 months', 4),
  (2, 4, 'Interior', 'Fair', 'Stains on rear seats, worn steering wheel', 4),
  (2, 5, 'Body', 'Good', 'Small scratch on rear bumper', 4),
  (3, 1, 'Engine', 'Excellent', 'Runs smoothly, no leaks or noises', 2),
  (3, 2, 'Brakes', 'Good', 'Pads have normal wear', 2),
  (3, 3, 'Tires', 'Good', 'Even wear, good tread', 2),
  (3, 4, 'Interior', 'Fair', 'Stains on rear seats, worn steering wheel', 2),
  (3, 5, 'Body', 'Fair', 'Several small dents, repainted door', 2),
  (3, 6, 'Transmission', 'Excellent', 'Smooth shifts at all speeds', 2),
  (4, 1, 'Engine', 'Excellent', 'Runs smoothly, no leaks or noises', 3),
  (4, 2, 'Brakes', 'Good', 'Pads have normal wear', 3),
  (4, 3, 'Tires', 'Good', 'Even wear, good tread', 3),
  (4, 4, 'Interior', 'Good', 'Minor wear on driver seat', 3),
  (4, 5, 'Body', 'Excellent', 'No dents or scratches', 3),
  (5, 1, 'Engine', 'Fair', 'Slight oil seepage at valve cover', 1),
  (5, 2, 'Brakes', 'Good', 'Pads have normal wear', 1),
  (5, 3, 'Tires', 'Good', 'Even wear, good tread', 1),
  (5, 4, 'Interior', 'Good', 'Minor wear on driver seat', 1),
  (5, 5, 'Body', 'Good', 'Small scratch on rear bumper', 1),
  (6, 1, 'Engine', 'Fair', 'Slight oil seepage at valve cover', 2),
  (6, 2, 'Brakes', 'Good', 'Pads have normal wear', 2),
  (6, 3, 'Tires', 'Fair', 'Front tires recommended within 6 months', 2),
  (6, 4, 'Interior', 'Fair', 'Stains on rear seats, worn steering wheel', 2),
  (6, 5, 'Body', 'Good', 'Small scratch on rear bumper', 2),
  (6, 6, 'Transmission', 'Excellent', 'Smooth shifts at all speeds', 2),
  (7, 1, 'Engine', 'Good', 'No leaks or unusual noise', 1),
  (7, 2, 'Brakes', 'Fair', 'Rear pads at 30% - replace soon', 1),
  (7, 3, 'Tires', 'Good', 'Even wear, good tread', 1),
  (7, 4, 'Interior', 'Good', 'Minor wear on driver seat', 1),
  (7, 5, 'Body', 'Good', 'Small scratch on rear bumper', 1),
  (8, 1, 'Engine', 'Good', 'No leaks or unusual noise', 4),
  (8, 2, 'Brakes', 'Excellent', 'New pads and discs', 4),
  (8, 3, 'Tires', 'Fair', 'Front tires recommended within 6 months', 4),
  (8, 4, 'Interior', 'Good', 'Minor wear on driver seat', 4),
  (8, 5, 'Body', 'Excellent', 'No dents or scratches', 4),
  (9, 1, 'Engine', 'Good', 'No leaks or unusual noise', 2),
  (9, 2, 'Brakes', 'Good', NULL, 2),
  (9, 3, 'Tires', 'Excellent', 'New set, full tread', 2),
  (9, 4, 'Interior', 'Excellent', 'Like new, no wear', 2),
  (9, 5, 'Body', 'Good', NULL, 2),
  (9, 6, 'Transmission', 'Excellent', 'Smooth shifts at all speeds', 2),
  (10, 1, 'Engine', 'Good', 'No leaks or unusual noise', 1),
  (10, 2, 'Brakes', 'Good', 'Pads have normal wear', 1),
  (10, 3, 'Tires', 'Good', 'Even wear, good tread', 1),
  (10, 4, 'Interior', 'Good', 'Minor wear on driver seat', 1),
  (10, 5, 'Body', 'Excellent', NULL, 1),
  (11, 1, 'Engine', 'Excellent', 'Runs smoothly, no leaks or noises', 4),
  (11, 2, 'Brakes', 'Good', 'Pads have normal wear', 4),
  (11, 3, 'Tires', 'Good', NULL, 4),
  (11, 4, 'Interior', 'Fair', 'Stains on rear seats, worn steering wheel', 4),
  (11, 5, 'Body', 'Fair', 'Several small dents, repainted door', 4),
  (12, 1, 'Engine', 'Good', 'No leaks or unusual noise', 2),
  (12, 2, 'Brakes', 'Good', 'Pads have normal wear', 2),
  (12, 3, 'Tires', 'Excellent', 'New set, full tread', 2),
  (12, 4, 'Interior', 'Excellent', 'Like new, no wear', 2),
  (12, 5, 'Body', 'Fair', 'Several small dents, repainted door', 2),
  (12, 6, 'Transmission', 'Good', 'Smooth shifting, fluid clean', 2),
  (13, 1, 'Engine', 'Good', 'No leaks or unusual noise', 3),
  (13, 2, 'Brakes', 'Fair', 'Rear pads at 30% - replace soon', 3),
  (13, 3, 'Tires', 'Good', 'Even wear, good tread', 3),
  (13, 4, 'Interior', 'Fair', 'Stains on rear seats, worn steering wheel', 3),
  (13, 5, 'Body', 'Fair', 'Several small dents, repainted door', 3),
  (14, 1, 'Engine', 'Fair', 'Slight oil seepage at valve cover', 1),
  (14, 2, 'Brakes', 'Excellent', 'New pads and discs', 1),
  (14, 3, 'Tires', 'Good', 'Even wear, good tread', 1),
  (14, 4, 'Interior', 'Good', 'Minor wear on driver seat', 1),
  (14, 5, 'Body', 'Fair', 'Several small dents, repainted door', 1),
  (15, 1, 'Engine', 'Good', 'No leaks or unusual noise', 1),
  (15, 2, 'Brakes', 'Good', NULL, 1),
  (15, 3, 'Tires', 'Poor', 'Worn below legal limit', 1),
  (15, 4, 'Interior', 'Fair', 'Stains on rear seats, worn steering wheel', 1),
  (15, 5, 'Body', 'Good', 'Small scratch on rear bumper', 1),
  (15, 6, 'Transmission', 'Fair', 'Slight delay when shifting to drive', 1),
  (16, 1, 'Engine', 'Fair', 'Slight oil seepage at valve cover', 3),
  (16, 2, 'Brakes', 'Good', 'Pads have normal wear', 3),
  (16, 3, 'Tires', 'Good', 'Even wear, good tread', 3),
  (16, 4, 'Interior', 'Good', 'Minor wear on driver seat', 3),
  (16, 5, 'Body', 'Good', 'Small scratch on rear bumper', 3),
  (17, 1, 'Engine', 'Excellent', 'Runs smoothly, no leaks or noises', 4),
  (17, 2, 'Brakes', 'Good', 'Pads have normal wear', 4),
  (17, 3, 'Tires', 'Excellent', 'New set, full tread', 4),
  (17, 4, 'Interior', 'Poor', 'Torn upholstery, cracked dashboard', 4),
  (17, 5, 'Body', 'Good', 'Small scratch on rear bumper', 4),
  (18, 1, 'Engine', 'Good', 'No leaks or unusual noise', 2),
  (18, 2, 'Brakes', 'Good', 'Pads have normal wear', 2),
  (18, 3, 'Tires', 'Good', 'Even wear, good tread', 2),
  (18, 4, 'Interior', 'Good', 'Minor wear on driver seat', 2),
  (18, 5, 'Body', 'Excellent', 'No dents or scratches', 2),
  (18, 6, 'Transmission', 'Good', 'Smooth shifting, fluid clean', 2),
  (19, 1, 'Engine', 'Fair', 'Slight oil seepage at valve cover', 3),
  (19, 2, 'Brakes', 'Good', 'Pads have normal wear', 3),
  (19, 3, 'Tires', 'Fair', 'Front tires recommended within 6 months', 3),
  (19, 4, 'Interior', 'Good', 'Minor wear on driver seat', 3),
  (19, 5, 'Body', 'Good', 'Small scratch on rear bumper', 3),
  (20, 1, 'Engine', 'Good', 'No leaks or unusual noise', 1),
  (20, 2, 'Brakes', 'Fair', 'Rear pads at 30% - replace soon', 1),
  (20, 3, 'Tires', 'Good', 'Even wear, good tread', 1),
  (20, 4, 'Interior', 'Poor', 'Torn upholstery, cracked dashboard', 1),
  (20, 5, 'Body', 'Fair', 'Several small dents, repainted door', 1),
  (21, 1, 'Engine', 'Good', 'No leaks or unusual noise', 1),
  (21, 2, 'Brakes', 'Good', 'Pads have normal wear', 1),
  (21, 3, 'Tires', 'Good', 'Even wear, good tread', 1),
  (21, 4, 'Interior', 'Good', 'Minor wear on driver seat', 1),
  (21, 5, 'Body', 'Fair', 'Several small dents, repainted door', 1),
  (21, 6, 'Transmission', 'Fair', 'Slight delay when shifting to drive', 1),
  (22, 1, 'Engine', 'Fair', 'Slight oil seepage at valve cover', 3),
  (22, 2, 'Brakes', 'Good', 'Pads have normal wear', 3),
  (22, 3, 'Tires', 'Good', 'Even wear, good tread', 3),
  (22, 4, 'Interior', 'Good', 'Minor wear on driver seat', 3),
  (22, 5, 'Body', 'Good', 'Small scratch on rear bumper', 3),
  (23, 1, 'Engine', 'Good', 'No leaks or unusual noise', 4),
  (23, 2, 'Brakes', 'Fair', 'Rear pads at 30% - replace soon', 4),
  (23, 3, 'Tires', 'Good', 'Even wear, good tread', 4),
  (23, 4, 'Interior', 'Excellent', NULL, 4),
  (23, 5, 'Body', 'Excellent', 'No dents or scratches', 4),
  (24, 1, 'Engine', 'Good', 'No leaks or unusual noise', 2),
  (24, 2, 'Brakes', 'Good', 'Pads have normal wear', 2),
  (24, 3, 'Tires', 'Excellent', 'New set, full tread', 2),
  (24, 4, 'Interior', 'Good', 'Minor wear on driver seat', 2),
  (24, 5, 'Body', 'Good', 'Small scratch on rear bumper', 2),
  (24, 6, 'Transmission', 'Fair', 'Slight delay when shifting to drive', 2),
  (25, 1, 'Engine', 'Good', 'No leaks or unusual noise', 1),
  (25, 2, 'Brakes', 'Good', 'Pads have normal wear', 1),
  (25, 3, 'Tires', 'Good', 'Even wear, good tread', 1),
  (25, 4, 'Interior', 'Good', 'Minor wear on driver seat', 1),
  (25, 5, 'Body', 'Good', 'Small scratch on rear bumper', 1),
  (26, 1, 'Engine', 'Good', 'No leaks or unusual noise', 4),
  (26, 2, 'Brakes', 'Good', 'Pads have normal wear', 4),
  (26, 3, 'Tires', 'Fair', 'Front tires recommended within 6 months', 4),
  (26, 4, 'Interior', 'Good', 'Minor wear on driver seat', 4),
  (26, 5, 'Body', 'Good', 'Small scratch on rear bumper', 4),
  (27, 1, 'Engine', 'Fair', 'Slight oil seepage at valve cover', 2),
  (27, 2, 'Brakes', 'Good', 'Pads have normal wear', 2),
  (27, 3, 'Tires', 'Good', NULL, 2),
  (27, 4, 'Interior', 'Fair', 'Stains on rear seats, worn steering wheel', 2),
  (27, 5, 'Body', 'Good', 'Small scratch on rear bumper', 2),
  (27, 6, 'Transmission', 'Good', 'Smooth shifting, fluid clean', 2),
  (28, 1, 'Engine', 'Fair', 'Slight oil seepage at valve cover', 1),
  (28, 2, 'Brakes', 'Good', 'Pads have normal wear', 1),
  (28, 3, 'Tires', 'Excellent', 'New set, full tread', 1),
  (28, 4, 'Interior', 'Poor', 'Torn upholstery, cracked dashboard', 1),
  (28, 5, 'Body', 'Good', 'Small scratch on rear bumper', 1),
  (29, 1, 'Engine', 'Good', 'No leaks or unusual noise', 4),
  (29, 2, 'Brakes', 'Excellent', 'New pads and discs', 4),
  (29, 3, 'Tires', 'Good', 'Even wear, good tread', 4),
  (29, 4, 'Interior', 'Good', 'Minor wear on driver seat', 4),
  (29, 5, 'Body', 'Fair', 'Several small dents, repainted door', 4),
  (30, 1, 'Engine', 'Good', NULL, 1),
  (30, 2, 'Brakes', 'Good', 'Pads have normal wear', 1),
  (30, 3, 'Tires', 'Good', 'Even wear, good tread', 1),
  (30, 4, 'Interior', 'Good', 'Minor wear on driver seat', 1),
  (30, 5, 'Body', 'Excellent', 'No dents or scratches', 1),
  (30, 6, 'Transmission', 'Poor', 'Slipping in 3rd gear', 1),
  (31, 1, 'Engine', 'Good', 'No leaks or unusual noise', 3),
  (31, 2, 'Brakes', 'Fair', 'Rear pads at 30% - replace soon', 3),
  (31, 3, 'Tires', 'Fair', 'Front tires recommended within 6 months', 3),
  (31, 4, 'Interior', 'Fair', 'Stains on rear seats, worn steering wheel', 3),
  (31, 5, 'Body', 'Good', 'Small scratch on rear bumper', 3),
  (32, 1, 'Engine', 'Excellent', NULL, 4),
  (32, 2, 'Brakes', 'Fair', 'Rear pads at 30% - replace soon', 4),
  (32, 3, 'Tires', 'Fair', 'Front tires recommended within 6 months', 4),
  (32, 4, 'Interior', 'Good', 'Minor wear on driver seat', 4),
  (32, 5, 'Body', 'Excellent', NULL, 4),
  (33, 1, 'Engine', 'Good', 'No leaks or unusual noise', 2),
  (33, 2, 'Brakes', 'Poor', 'Discs warped, replace before sale', 2),
  (33, 3, 'Tires', 'Good', 'Even wear, good tread', 2),
  (33, 4, 'Interior', 'Good', 'Minor wear on driver seat', 2),
  (33, 5, 'Body', 'Good', 'Small scratch on rear bumper', 2),
  (33, 6, 'Transmission', 'Good', 'Smooth shifting, fluid clean', 2),
  (34, 1, 'Engine', 'Excellent', 'Runs smoothly, no leaks or noises', 3),
  (34, 2, 'Brakes', 'Excellent', NULL, 3),
  (34, 3, 'Tires', 'Fair', 'Front tires recommended within 6 months', 3),
  (34, 4, 'Interior', 'Good', 'Minor wear on driver seat', 3),
  (34, 5, 'Body', 'Good', 'Small scratch on rear bumper', 3),
  (35, 1, 'Engine', 'Fair', 'Slight oil seepage at valve cover', 1),
  (35, 2, 'Brakes', 'Excellent', 'New pads and discs', 1),
  (35, 3, 'Tires', 'Excellent', 'New set, full tread', 1),
  (35, 4, 'Interior', 'Excellent', 'Like new, no wear', 1),
  (35, 5, 'Body', 'Fair', 'Several small dents, repainted door', 1),
  (36, 1, 'Engine', 'Fair', 'Slight oil seepage at valve cover', 2),
  (36, 2, 'Brakes', 'Good', 'Pads have normal wear', 2),
  (36, 3, 'Tires', 'Good', 'Even wear, good tread', 2),
  (36, 4, 'Interior', 'Poor', 'Torn upholstery, cracked dashboard', 2),
  (36, 5, 'Body', 'Good', 'Small scratch on rear bumper', 2),
  (36, 6, 'Transmission', 'Good', 'Smooth shifting, fluid clean', 2),
  (37, 1, 'Engine', 'Good', 'No leaks or unusual noise', 3),
  (37, 2, 'Brakes', 'Excellent', 'New pads and discs', 3),
  (37, 3, 'Tires', 'Good', 'Even wear, good tread', 3),
  (37, 4, 'Interior', 'Good', 'Minor wear on driver seat', 3),
  (37, 5, 'Body', 'Good', 'Small scratch on rear bumper', 3),
  (38, 1, 'Engine', 'Good', 'No leaks or unusual noise', 4),
  (38, 2, 'Brakes', 'Excellent', 'New pads and discs', 4),
  (38, 3, 'Tires', 'Good', 'Even wear, good tread', 4),
  (38, 4, 'Interior', 'Good', 'Minor wear on driver seat', 4),
  (38, 5, 'Body', 'Poor', 'Rust on sills and rear arch', 4),
  (39, 1, 'Engine', 'Good', 'No leaks or unusual noise', 2),
  (39, 2, 'Brakes', 'Good', 'Pads have normal wear', 2),
  (39, 3, 'Tires', 'Good', 'Even wear, good tread', 2),
  (39, 4, 'Interior', 'Fair', 'Stains on rear seats, worn steering wheel', 2),
  (39, 5, 'Body', 'Excellent', 'No dents or scratches', 2),
  (39, 6, 'Transmission', 'Excellent', 'Smooth shifts at all speeds', 2),
  (40, 1, 'Engine', 'Good', 'No leaks or unusual noise', 1),
  (40, 2, 'Brakes', 'Poor', 'Discs warped, replace before sale', 1),
  (40, 3, 'Tires', 'Good', 'Even wear, good tread', 1),
  (40, 4, 'Interior', 'Poor', 'Torn upholstery, cracked dashboard', 1),
  (40, 5, 'Body', 'Fair', 'Several small dents, repainted door', 1);

-- 22 sales: 17 sold (8 cash / 9 installment) + 5 active reservations. Remaining balance is NOT stored: it is Final_Price - SUM(paid payments)
INSERT INTO Sale (Sale_ID, Sale_Date, Final_Price, Payment_Type, Reservation_Expiry, Status, Agent_ID, Customer_ID, Car_ID) VALUES
  (1, '2026-03-05', 9600.00, 'Installment', NULL, 'Completed', 5, 14, 1),
  (2, '2026-03-19', 13900.00, 'Cash', NULL, 'Completed', 8, 15, 2),
  (3, '2026-04-08', 10600.00, 'Installment', NULL, 'Completed', 8, 16, 3),
  (4, '2026-04-22', 21200.00, 'Cash', NULL, 'Completed', 9, 17, 4),
  (5, '2026-05-02', 20000.00, 'Installment', NULL, 'Active', 5, 11, 5),
  (6, '2026-05-20', 9800.00, 'Installment', NULL, 'Completed', 5, 18, 6),
  (7, '2026-06-09', 16600.00, 'Cash', NULL, 'Completed', 7, 19, 7),
  (8, '2026-06-27', 26100.00, 'Installment', NULL, 'Active', 9, 20, 8),
  (9, '2026-07-14', 12200.00, 'Cash', NULL, 'Completed', 7, 12, 9),
  (10, '2026-07-30', 11500.00, 'Installment', NULL, 'Active', 8, 21, 10),
  (11, '2026-08-12', 14800.00, 'Cash', NULL, 'Completed', 7, 13, 11),
  (12, '2026-08-28', 8900.00, 'Installment', NULL, 'Active', 6, 22, 12),
  (13, '2026-09-15', 19800.00, 'Cash', NULL, 'Completed', 10, 23, 13),
  (14, '2026-10-06', 10900.00, 'Installment', NULL, 'Active', 9, 24, 14),
  (15, '2026-10-21', 23000.00, 'Cash', NULL, 'Completed', 5, 25, 15),
  (16, '2026-11-10', 12400.00, 'Installment', NULL, 'Active', 5, 11, 16),
  (17, '2026-11-24', 28400.00, 'Cash', NULL, 'Completed', 7, 12, 17),
  (18, '2026-11-27', 17500.00, 'Installment', '2026-12-04', 'Reserved', 7, 13, 18),
  (19, '2026-11-28', 24300.00, 'Cash', '2026-12-04', 'Reserved', 8, 16, 19),
  (20, '2026-12-01', 27900.00, 'Installment', '2026-12-08', 'Reserved', 8, 15, 20),
  (21, '2026-12-02', 14800.00, 'Cash', '2026-12-09', 'Reserved', 9, 20, 21),
  (22, '2026-12-03', 24600.00, 'Installment', '2026-12-10', 'Reserved', 7, 19, 22);

-- 121 payments (deposits, down payments, installments, full payments)
INSERT INTO Payment (Payment_ID, Amount, Due_Date, Payment_Date, Status, Payment_Purpose, Sale_ID) VALUES
  (1, 500.00, '2026-03-05', '2026-03-05', 'Paid', 'Deposit', 1),
  (2, 1400.00, '2026-03-05', '2026-03-05', 'Paid', 'Down payment', 1),
  (3, 1283.33, '2026-04-05', '2026-04-03', 'Paid', 'Installment 1 of 6', 1),
  (4, 1283.33, '2026-05-05', '2026-05-07', 'Paid', 'Installment 2 of 6', 1),
  (5, 1283.33, '2026-06-05', '2026-06-02', 'Paid', 'Installment 3 of 6', 1),
  (6, 1283.33, '2026-07-05', '2026-07-04', 'Paid', 'Installment 4 of 6', 1),
  (7, 1283.33, '2026-08-05', '2026-08-07', 'Paid', 'Installment 5 of 6', 1),
  (8, 1283.35, '2026-09-05', '2026-09-05', 'Paid', 'Installment 6 of 6', 1),
  (9, 13900.00, '2026-03-19', '2026-03-19', 'Paid', 'Full payment', 2),
  (10, 500.00, '2026-04-08', '2026-04-08', 'Paid', 'Deposit', 3),
  (11, 1600.00, '2026-04-08', '2026-04-08', 'Paid', 'Down payment', 3),
  (12, 1416.67, '2026-05-08', '2026-05-08', 'Paid', 'Installment 1 of 6', 3),
  (13, 1416.67, '2026-06-08', '2026-06-06', 'Paid', 'Installment 2 of 6', 3),
  (14, 1416.67, '2026-07-08', '2026-07-08', 'Paid', 'Installment 3 of 6', 3),
  (15, 1416.67, '2026-08-08', '2026-08-09', 'Paid', 'Installment 4 of 6', 3),
  (16, 1416.67, '2026-09-08', '2026-09-09', 'Paid', 'Installment 5 of 6', 3),
  (17, 1416.65, '2026-10-08', '2026-10-08', 'Paid', 'Installment 6 of 6', 3),
  (18, 21200.00, '2026-04-22', '2026-04-22', 'Paid', 'Full payment', 4),
  (19, 500.00, '2026-05-02', '2026-05-02', 'Paid', 'Deposit', 5),
  (20, 3000.00, '2026-05-02', '2026-05-02', 'Paid', 'Down payment', 5),
  (21, 1375.00, '2026-06-02', '2026-06-02', 'Paid', 'Installment 1 of 12', 5),
  (22, 1375.00, '2026-07-02', '2026-07-02', 'Paid', 'Installment 2 of 12', 5),
  (23, 1375.00, '2026-08-02', '2026-08-02', 'Paid', 'Installment 3 of 12', 5),
  (24, 1375.00, '2026-09-02', '2026-08-30', 'Paid', 'Installment 4 of 12', 5),
  (25, 1375.00, '2026-10-02', '2026-10-01', 'Paid', 'Installment 5 of 12', 5),
  (26, 1375.00, '2026-11-02', '2026-11-02', 'Paid', 'Installment 6 of 12', 5),
  (27, 1375.00, '2026-12-02', '2026-12-03', 'Paid', 'Installment 7 of 12', 5),
  (28, 1375.00, '2027-01-02', NULL, 'Upcoming', 'Installment 8 of 12', 5),
  (29, 1375.00, '2027-02-02', NULL, 'Upcoming', 'Installment 9 of 12', 5),
  (30, 1375.00, '2027-03-02', NULL, 'Upcoming', 'Installment 10 of 12', 5),
  (31, 1375.00, '2027-04-02', NULL, 'Upcoming', 'Installment 11 of 12', 5),
  (32, 1375.00, '2027-05-02', NULL, 'Upcoming', 'Installment 12 of 12', 5),
  (33, 500.00, '2026-05-20', '2026-05-20', 'Paid', 'Deposit', 6),
  (34, 1500.00, '2026-05-20', '2026-05-20', 'Paid', 'Down payment', 6),
  (35, 1300.00, '2026-06-20', '2026-06-17', 'Paid', 'Installment 1 of 6', 6),
  (36, 1300.00, '2026-07-20', '2026-07-20', 'Paid', 'Installment 2 of 6', 6),
  (37, 1300.00, '2026-08-20', '2026-08-20', 'Paid', 'Installment 3 of 6', 6),
  (38, 1300.00, '2026-09-20', '2026-09-21', 'Paid', 'Installment 4 of 6', 6),
  (39, 1300.00, '2026-10-20', '2026-10-17', 'Paid', 'Installment 5 of 6', 6),
  (40, 1300.00, '2026-11-20', '2026-11-22', 'Paid', 'Installment 6 of 6', 6),
  (41, 16600.00, '2026-06-09', '2026-06-09', 'Paid', 'Full payment', 7),
  (42, 500.00, '2026-06-27', '2026-06-27', 'Paid', 'Deposit', 8),
  (43, 3900.00, '2026-06-27', '2026-06-27', 'Paid', 'Down payment', 8),
  (44, 1808.33, '2026-07-27', '2026-07-25', 'Paid', 'Installment 1 of 12', 8),
  (45, 1808.33, '2026-08-27', '2026-08-27', 'Paid', 'Installment 2 of 12', 8),
  (46, 1808.33, '2026-09-27', '2026-09-25', 'Paid', 'Installment 3 of 12', 8),
  (47, 1808.33, '2026-10-27', '2026-10-27', 'Paid', 'Installment 4 of 12', 8),
  (48, 1808.33, '2026-11-27', NULL, 'Overdue', 'Installment 5 of 12', 8),
  (49, 1808.33, '2026-12-27', NULL, 'Upcoming', 'Installment 6 of 12', 8),
  (50, 1808.33, '2027-01-27', NULL, 'Upcoming', 'Installment 7 of 12', 8),
  (51, 1808.33, '2027-02-27', NULL, 'Upcoming', 'Installment 8 of 12', 8),
  (52, 1808.33, '2027-03-27', NULL, 'Upcoming', 'Installment 9 of 12', 8),
  (53, 1808.33, '2027-04-27', NULL, 'Upcoming', 'Installment 10 of 12', 8),
  (54, 1808.33, '2027-05-27', NULL, 'Upcoming', 'Installment 11 of 12', 8),
  (55, 1808.37, '2027-06-27', NULL, 'Upcoming', 'Installment 12 of 12', 8),
  (56, 12200.00, '2026-07-14', '2026-07-14', 'Paid', 'Full payment', 9),
  (57, 500.00, '2026-07-30', '2026-07-30', 'Paid', 'Deposit', 10),
  (58, 1700.00, '2026-07-30', '2026-07-30', 'Paid', 'Down payment', 10),
  (59, 775.00, '2026-08-30', '2026-08-27', 'Paid', 'Installment 1 of 12', 10),
  (60, 775.00, '2026-09-30', '2026-10-02', 'Paid', 'Installment 2 of 12', 10),
  (61, 775.00, '2026-10-30', '2026-11-01', 'Paid', 'Installment 3 of 12', 10),
  (62, 775.00, '2026-11-30', NULL, 'Overdue', 'Installment 4 of 12', 10),
  (63, 775.00, '2026-12-30', NULL, 'Upcoming', 'Installment 5 of 12', 10),
  (64, 775.00, '2027-01-30', NULL, 'Upcoming', 'Installment 6 of 12', 10),
  (65, 775.00, '2027-02-28', NULL, 'Upcoming', 'Installment 7 of 12', 10),
  (66, 775.00, '2027-03-30', NULL, 'Upcoming', 'Installment 8 of 12', 10),
  (67, 775.00, '2027-04-30', NULL, 'Upcoming', 'Installment 9 of 12', 10),
  (68, 775.00, '2027-05-30', NULL, 'Upcoming', 'Installment 10 of 12', 10),
  (69, 775.00, '2027-06-30', NULL, 'Upcoming', 'Installment 11 of 12', 10),
  (70, 775.00, '2027-07-30', NULL, 'Upcoming', 'Installment 12 of 12', 10),
  (71, 14800.00, '2026-08-12', '2026-08-12', 'Paid', 'Full payment', 11),
  (72, 500.00, '2026-08-28', '2026-08-28', 'Paid', 'Deposit', 12),
  (73, 1300.00, '2026-08-28', '2026-08-28', 'Paid', 'Down payment', 12),
  (74, 591.67, '2026-09-28', '2026-09-26', 'Paid', 'Installment 1 of 12', 12),
  (75, 591.67, '2026-10-28', '2026-10-30', 'Paid', 'Installment 2 of 12', 12),
  (76, 591.67, '2026-11-28', NULL, 'Overdue', 'Installment 3 of 12', 12),
  (77, 591.67, '2026-12-28', NULL, 'Upcoming', 'Installment 4 of 12', 12),
  (78, 591.67, '2027-01-28', NULL, 'Upcoming', 'Installment 5 of 12', 12),
  (79, 591.67, '2027-02-28', NULL, 'Upcoming', 'Installment 6 of 12', 12),
  (80, 591.67, '2027-03-28', NULL, 'Upcoming', 'Installment 7 of 12', 12),
  (81, 591.67, '2027-04-28', NULL, 'Upcoming', 'Installment 8 of 12', 12),
  (82, 591.67, '2027-05-28', NULL, 'Upcoming', 'Installment 9 of 12', 12),
  (83, 591.67, '2027-06-28', NULL, 'Upcoming', 'Installment 10 of 12', 12),
  (84, 591.67, '2027-07-28', NULL, 'Upcoming', 'Installment 11 of 12', 12),
  (85, 591.63, '2027-08-28', NULL, 'Upcoming', 'Installment 12 of 12', 12),
  (86, 19800.00, '2026-09-15', '2026-09-15', 'Paid', 'Full payment', 13),
  (87, 500.00, '2026-10-06', '2026-10-06', 'Paid', 'Deposit', 14),
  (88, 1600.00, '2026-10-06', '2026-10-06', 'Paid', 'Down payment', 14),
  (89, 733.33, '2026-11-06', '2026-11-04', 'Paid', 'Installment 1 of 12', 14),
  (90, 733.33, '2026-12-06', NULL, 'Upcoming', 'Installment 2 of 12', 14),
  (91, 733.33, '2027-01-06', NULL, 'Upcoming', 'Installment 3 of 12', 14),
  (92, 733.33, '2027-02-06', NULL, 'Upcoming', 'Installment 4 of 12', 14),
  (93, 733.33, '2027-03-06', NULL, 'Upcoming', 'Installment 5 of 12', 14),
  (94, 733.33, '2027-04-06', NULL, 'Upcoming', 'Installment 6 of 12', 14),
  (95, 733.33, '2027-05-06', NULL, 'Upcoming', 'Installment 7 of 12', 14),
  (96, 733.33, '2027-06-06', NULL, 'Upcoming', 'Installment 8 of 12', 14),
  (97, 733.33, '2027-07-06', NULL, 'Upcoming', 'Installment 9 of 12', 14),
  (98, 733.33, '2027-08-06', NULL, 'Upcoming', 'Installment 10 of 12', 14),
  (99, 733.33, '2027-09-06', NULL, 'Upcoming', 'Installment 11 of 12', 14),
  (100, 733.37, '2027-10-06', NULL, 'Upcoming', 'Installment 12 of 12', 14),
  (101, 23000.00, '2026-10-21', '2026-10-21', 'Paid', 'Full payment', 15),
  (102, 500.00, '2026-11-10', '2026-11-10', 'Paid', 'Deposit', 16),
  (103, 1900.00, '2026-11-10', '2026-11-10', 'Paid', 'Down payment', 16),
  (104, 833.33, '2026-12-10', NULL, 'Upcoming', 'Installment 1 of 12', 16),
  (105, 833.33, '2027-01-10', NULL, 'Upcoming', 'Installment 2 of 12', 16),
  (106, 833.33, '2027-02-10', NULL, 'Upcoming', 'Installment 3 of 12', 16),
  (107, 833.33, '2027-03-10', NULL, 'Upcoming', 'Installment 4 of 12', 16),
  (108, 833.33, '2027-04-10', NULL, 'Upcoming', 'Installment 5 of 12', 16),
  (109, 833.33, '2027-05-10', NULL, 'Upcoming', 'Installment 6 of 12', 16),
  (110, 833.33, '2027-06-10', NULL, 'Upcoming', 'Installment 7 of 12', 16),
  (111, 833.33, '2027-07-10', NULL, 'Upcoming', 'Installment 8 of 12', 16),
  (112, 833.33, '2027-08-10', NULL, 'Upcoming', 'Installment 9 of 12', 16),
  (113, 833.33, '2027-09-10', NULL, 'Upcoming', 'Installment 10 of 12', 16),
  (114, 833.33, '2027-10-10', NULL, 'Upcoming', 'Installment 11 of 12', 16),
  (115, 833.37, '2027-11-10', NULL, 'Upcoming', 'Installment 12 of 12', 16),
  (116, 28400.00, '2026-11-24', '2026-11-24', 'Paid', 'Full payment', 17),
  (117, 500.00, '2026-11-27', '2026-11-27', 'Paid', 'Deposit', 18),
  (118, 500.00, '2026-11-28', '2026-11-28', 'Paid', 'Deposit', 19),
  (119, 500.00, '2026-12-01', '2026-12-01', 'Paid', 'Deposit', 20),
  (120, 500.00, '2026-12-02', '2026-12-02', 'Paid', 'Deposit', 21),
  (121, 500.00, '2026-12-03', '2026-12-03', 'Paid', 'Deposit', 22);

-- 24 test drives (9 completed, 6 confirmed, 6 pending, 3 declined)
INSERT INTO Test_Drive (Test_Drive_ID, Test_Date, Test_Time, Status, Customer_ID, Car_ID, Agent_ID) VALUES
  (1, '2026-02-26', '10:00:00', 'Completed', 14, 1, 5),
  (2, '2026-03-12', '11:30:00', 'Completed', 15, 2, 8),
  (3, '2026-04-27', '15:00:00', 'Completed', 11, 5, 5),
  (4, '2026-06-02', '13:00:00', 'Completed', 19, 7, 7),
  (5, '2026-10-30', '12:00:00', 'Completed', 11, 16, 5),
  (6, '2026-11-18', '16:30:00', 'Completed', 12, 17, 7),
  (7, '2026-11-20', '10:30:00', 'Completed', 13, 25, 7),
  (8, '2026-11-25', '14:00:00', 'Completed', 17, 27, 9),
  (9, '2026-11-29', '11:00:00', 'Completed', 25, 30, 5),
  (10, '2026-12-04', '10:30:00', 'Confirmed', 11, 26, 5),
  (11, '2026-12-05', '12:00:00', 'Confirmed', 16, 28, 8),
  (12, '2026-12-06', '11:00:00', 'Confirmed', 21, 29, 8),
  (13, '2026-12-08', '14:00:00', 'Confirmed', 18, 31, 5),
  (14, '2026-12-09', '10:00:00', 'Confirmed', 20, 32, 9),
  (15, '2026-12-10', '16:00:00', 'Confirmed', 24, 33, 9),
  (16, '2026-12-04', '14:00:00', 'Pending', 12, 34, 7),
  (17, '2026-12-07', '10:30:00', 'Pending', 13, 35, 7),
  (18, '2026-12-11', '13:00:00', 'Pending', 15, 36, 8),
  (19, '2026-12-12', '15:30:00', 'Pending', 19, 37, 7),
  (20, '2026-12-14', '11:00:00', 'Pending', 25, 38, 5),
  (21, '2026-12-15', '10:00:00', 'Pending', 26, 39, NULL),
  (22, '2026-11-15', '09:30:00', 'Declined', 14, 40, 5),
  (23, '2026-11-22', '17:00:00', 'Declined', 16, 35, 8),
  (24, '2026-11-28', '12:30:00', 'Declined', 21, 38, 8);

-- 20 guests (visitors without an account who used 'Send Inquiry')
INSERT INTO Guest (Guest_ID, Guest_Name, Guest_Email) VALUES
  (1, 'Hadi Mansour', 'hadi.mansour@mail.example'),
  (2, 'Rita Gomez', 'rita.gomez@mail.example'),
  (3, 'Kareem Fouad', 'kareem.fouad@mail.example'),
  (4, 'Olivia Grant', 'olivia.grant@mail.example'),
  (5, 'Tarek Mounir', 'tarek.mounir@mail.example'),
  (6, 'Sofia Rossi', 'sofia.rossi@mail.example'),
  (7, 'Ali Reda', 'ali.reda@mail.example'),
  (8, 'Emma Clark', 'emma.clark@mail.example'),
  (9, 'Mostafa Anwar', 'mostafa.anwar@mail.example'),
  (10, 'Jin Park', 'jin.park@mail.example'),
  (11, 'Nadine Sabry', 'nadine.sabry@mail.example'),
  (12, 'Lucas Moreau', 'lucas.moreau@mail.example'),
  (13, 'Heba Gaber', 'heba.gaber@mail.example'),
  (14, 'Victor Hugo', 'victor.hugo@mail.example'),
  (15, 'Amira Wahba', 'amira.wahba@mail.example'),
  (16, 'Daniel Reyes', 'daniel.reyes@mail.example'),
  (17, 'Mona Sherif', 'mona.sherif@mail.example'),
  (18, 'Peter Nash', 'peter.nash@mail.example'),
  (19, 'Reem Adel', 'reem.adel@mail.example'),
  (20, 'Zane Walker', 'zane.walker@mail.example');

-- 32 inquiries: 20 from guests, 12 from customers  |  4 Unassigned, 8 Assigned, 20 Replied
INSERT INTO Inquiry (Inquiry_ID, Message, Date_Sent, Status, Guest_ID, Customer_ID, Car_ID) VALUES
  (1, 'Does this vehicle come with any remaining warranty?', '2026-11-03', 'Replied', 1, NULL, 26),
  (2, 'Do you offer installment plans and what is the minimum down payment?', '2026-11-04', 'Replied', 2, NULL, NULL),
  (3, 'Can you share the accident history for the 2022 Elantra?', '2026-11-06', 'Replied', 3, NULL, 29),
  (4, 'Is the asking price of the CX-5 negotiable?', '2026-11-08', 'Replied', 4, NULL, 27),
  (5, 'Do you accept trade-ins for older cars?', '2026-11-10', 'Replied', 5, NULL, NULL),
  (6, 'What is the condition of the RAV4 hybrid battery?', '2026-11-12', 'Replied', 6, NULL, 31),
  (7, 'Is the white 2021 Civic still available this weekend?', '2026-11-14', 'Replied', 7, NULL, 25),
  (8, 'What are your showroom opening hours on Fridays?', '2026-11-16', 'Replied', 8, NULL, NULL),
  (9, 'Does the Ranger have a full service record?', '2026-11-18', 'Replied', 9, NULL, 28),
  (10, 'Can you recommend an insurance provider for the Ford Escape?', '2026-11-20', 'Replied', 10, NULL, 36),
  (11, 'Is the Picanto price final or is there a discount for cash?', '2026-11-22', 'Replied', 11, NULL, 30),
  (12, 'What documents do I need to buy a car?', '2026-11-24', 'Replied', 12, NULL, NULL),
  (13, 'Is the 2019 Civic mileage genuine?', '2026-12-01', 'Assigned', 13, NULL, 33),
  (14, 'Does the Tiguan come in any other colour?', '2026-12-02', 'Assigned', 14, NULL, 34),
  (15, 'Do you deliver cars outside Cairo?', '2026-12-03', 'Assigned', 15, NULL, NULL),
  (16, 'Is the Cruze suitable for daily city driving?', '2026-12-03', 'Assigned', 16, NULL, 39),
  (17, 'Is the Mazda3 manual gearbox in good condition?', '2026-12-03', 'Unassigned', 17, NULL, 37),
  (18, 'Can I sell my own car through your showroom?', '2026-12-04', 'Unassigned', 18, NULL, NULL),
  (19, 'How many keys come with the Sportage?', '2026-12-04', 'Unassigned', 19, NULL, 38),
  (20, 'Can I test drive the Qashqai without an account?', '2026-12-04', 'Unassigned', 20, NULL, 32),
  (21, 'Does this vehicle come with any remaining warranty?', '2026-12-04', 'Assigned', NULL, 11, 26),
  (22, 'Can I move to a longer installment plan on my current purchase?', '2026-12-04', 'Assigned', NULL, 11, NULL),
  (23, 'Please send the ownership history of the Tiguan.', '2026-12-03', 'Assigned', NULL, 12, 34),
  (24, 'Would you reduce the price of the 2019 Yaris if I pay cash?', '2026-12-02', 'Assigned', NULL, 13, 35),
  (25, 'Is the manual Corolla good for a first car?', '2026-11-13', 'Replied', NULL, 14, 40),
  (26, 'Is there any slot for the Escape on Friday?', '2026-11-17', 'Replied', NULL, 15, 36),
  (27, 'What is the towing capacity of the Ranger?', '2026-11-21', 'Replied', NULL, 16, 28),
  (28, 'Can I get a statement of all my payments?', '2026-11-26', 'Replied', NULL, 17, NULL),
  (29, 'How long can I keep the RAV4 reserved?', '2026-11-27', 'Replied', NULL, 18, 31),
  (30, 'Can I see the full inspection report for the Mazda3?', '2026-11-29', 'Replied', NULL, 19, 37),
  (31, 'Is there a discount for settling my installments early?', '2026-11-30', 'Replied', NULL, 20, NULL),
  (32, 'Do you have this Civic in black?', '2026-12-01', 'Replied', NULL, 21, 33);

-- 28 inquiries have been assigned to an agent by an admin (8 awaiting a reply + 20 replied). The 4 Unassigned ones have no row here
INSERT INTO Inquiry_Assignment (Inquiry_ID, Agent_ID, Admin_Id) VALUES
  (1, 5, 2),
  (2, 7, 3),
  (3, 8, 2),
  (4, 9, 4),
  (5, 5, 3),
  (6, 7, 2),
  (7, 8, 3),
  (8, 9, 4),
  (9, 5, 2),
  (10, 7, 3),
  (11, 8, 4),
  (12, 9, 2),
  (13, 5, 3),
  (14, 7, 4),
  (15, 8, 2),
  (16, 9, 3),
  (21, 5, 2),
  (22, 5, 2),
  (23, 7, 3),
  (24, 7, 3),
  (25, 5, 2),
  (26, 8, 3),
  (27, 8, 4),
  (28, 9, 2),
  (29, 5, 3),
  (30, 7, 4),
  (31, 9, 2),
  (32, 8, 3);

-- 20 replies (only assigned inquiries can be replied to)
INSERT INTO Inquiry_Reply (Inquiry_ID, Reply) VALUES
  (1, 'Thanks for reaching out! The 2021 Corolla has a 6-month showroom warranty included.'),
  (2, 'Thanks for reaching out! Yes - installments up to 12 months with a 15% down payment.'),
  (3, 'Thanks for reaching out! No accidents recorded; the full report is available at the showroom.'),
  (4, 'Thanks for reaching out! There is a little room for negotiation after a test drive.'),
  (5, 'Thanks for reaching out! We evaluate trade-ins in person - please bring the car and papers.'),
  (6, 'Thanks for reaching out! Battery health was checked at 92% during inspection.'),
  (7, 'Thanks for reaching out! Yes, it is available - feel free to book a test drive.'),
  (8, 'Thanks for reaching out! We are open 10 AM - 6 PM on Fridays.'),
  (9, 'Thanks for reaching out! Yes, all services were done at the authorised dealer.'),
  (10, 'Thanks for reaching out! We partner with two insurers - details are in the showroom.'),
  (11, 'Thanks for reaching out! A small cash discount is possible.'),
  (12, 'Thanks for reaching out! ID, proof of income (for installments) and a valid licence.'),
  (25, 'Thanks for reaching out! Yes - it is reliable and cheap to maintain.'),
  (26, 'Thanks for reaching out! Slots are open from 11 AM - book from the car page.'),
  (27, 'Thanks for reaching out! Up to 3,000 kg according to the manual.'),
  (28, 'Thanks for reaching out! You can download it from My Purchases & Payments.'),
  (29, 'Thanks for reaching out! Reservations last 7 days with a 500 deposit.'),
  (30, 'Thanks for reaching out! It is on the car details page under Inspection Report.'),
  (31, 'Thanks for reaching out! Yes - no penalty and the remaining interest is waived.'),
  (32, 'Thanks for reaching out! Not at the moment; we will notify you when one arrives.');

    COMMIT TRANSACTION;
    PRINT 'Test setup completed successfully.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
