using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using RideSync.Dao;
using RideSync.Entity;
using RideSync.Exceptions;

namespace RideSync.Main
{
    public class MainModule
    {
        private readonly IRideSyncService _service;

        public MainModule()
        {
            _service = new RideSyncServiceImpl();
        }

        public void Run()
        {
            bool running = true;
            while (running)
            {
                Console.WriteLine("===== RideSync Console Application =====");
                Console.WriteLine("1. Register Driver");
                Console.WriteLine("2. Update Driver Status");
                Console.WriteLine("3. Request Ride");
                Console.WriteLine("4. Match Driver");
                Console.WriteLine("5. Confirm Match");
                Console.WriteLine("6. Start Trip");
                Console.WriteLine("7. Complete Trip");
                Console.WriteLine("8. Cancel Trip");
                Console.WriteLine("0. Exit");
                Console.Write("Enter your choice: ");
                string choice = Console.ReadLine();
                try
                {
                    switch (choice)
                    {
                        case "1":
                            RegisterDriver();
                            break;

                        case "2":
                            UpdateDriverStatus();
                            break;

                        case "3":
                            RequestRide();
                            break;

                        case "4":
                            MatchDriver();
                            break;

                        case "5":
                            ConfirmMatch();
                            break;

                        case "6":
                            StartTrip();
                            break;

                        case "7":
                            CompleteTrip();
                            break;

                        case "8":
                            CancelTrip();
                            break;

                        case "0":
                            running = false;
                            Console.WriteLine("Thank you...");
                            break;

                        default:
                            Console.WriteLine("Invalid choice");
                            break;
                    }
                }
                catch (DriverNotFoundException ex)
                {
                    Console.WriteLine($"Driver Error: {ex.Message}");
                }
                catch (NoDriversAvailableException ex)
                {
                    Console.WriteLine($"Matching Error: {ex.Message}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                }
            }
        }

        private void RegisterDriver()
        {
            Console.WriteLine("\n--- Register Driver ---");
            Driver driver = new Driver();
            Console.Write("Enter first name: ");
            driver.FirstName = Console.ReadLine();
            Console.Write("Enter last name: ");
            driver.LastName = Console.ReadLine();
            Console.Write("Enter vehicle ID (or 0 if unavailable): ");
            int vehicleId = ReadInt();
            driver.VehicleId = vehicleId == 0 ? (int?)null : vehicleId;
            driver.Status = "Offline";
            _service.RegisterDriver(driver);
            Console.WriteLine("Driver registered successfully.");
        }
        private void UpdateDriverStatus()
        {
            Console.WriteLine("\n--- Update Driver Status ---");
            Console.Write("Enter driver ID: ");
            int driverId = ReadInt();
            Console.Write("Enter status (Online / Offline): ");
            string status = Console.ReadLine();
            _service.UpdateDriverStatus(driverId, status);
            Console.WriteLine("Driver status updated successfully.");
        }

        private void RequestRide()
        {
            Console.WriteLine("\n--- Request Ride ---");
            Console.Write("Enter rider ID: ");
            int riderId = ReadInt();
            Console.Write("Enter pickup latitude: ");
            decimal latitude = ReadDecimal();
            Console.Write("Enter pickup longitude: ");
            decimal longitude = ReadDecimal();
            int tripId = _service.RequestRide(riderId, latitude, longitude);
            Console.WriteLine("Ride requested successfully.");
            Console.WriteLine("Generated Trip ID: " + tripId);
        }

        private void MatchDriver()
        {
            Console.WriteLine("\n--- Match Driver ---");
            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();
            int driverId = _service.MatchDriver(tripId);
            Console.WriteLine("Driver matched successfully.");
            Console.WriteLine("Assigned Driver ID: " + driverId);
        }

        private void ConfirmMatch()
        {
            Console.WriteLine("\n--- Confirm Match ---");
            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();
            Console.Write("Enter driver ID: ");
            int driverId = ReadInt();
            _service.ConfirmMatch(tripId, driverId);
            Console.WriteLine("Match confirmed successfully.");
        }

        private void StartTrip()
        {
            Console.WriteLine("\n--- Start Trip ---");
            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();
            _service.StartTrip(tripId);
            Console.WriteLine("Trip started successfully.");
        }

        private void CompleteTrip()
        {
            Console.WriteLine("\n--- Complete Trip ---");
            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();
            Console.Write("Enter final fare: ");
            decimal fare = ReadDecimal();
            _service.CompleteTrip(tripId, fare);
            Console.WriteLine("Trip completed successfully.");
        }

        private void CancelTrip()
        {
            Console.WriteLine("\n--- Cancel Trip ---");
            Console.Write("Enter trip ID: ");
            int tripId = ReadInt();
            Console.Write("Enter cancellation reason: ");
            string reason = Console.ReadLine();
            _service.CancelTrip(tripId, reason);
            Console.WriteLine("Trip cancelled successfully.");
        }

        private int ReadInt()
        {
            int value;
            while (!int.TryParse(Console.ReadLine(), out value))
            {
                Console.Write("Invalid input. Enter a valid number: ");
            }
            return value;
        }

        private decimal ReadDecimal()
        {
            decimal value;
            while (!decimal.TryParse(Console.ReadLine(), out value))
            {
                Console.Write("Invalid input. Enter a valid decimal number: ");
            }
            return value;
        }
    }
}
