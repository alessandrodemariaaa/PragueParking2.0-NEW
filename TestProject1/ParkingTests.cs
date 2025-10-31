using Microsoft.VisualStudio.TestTools.UnitTesting;
using PragueParking2._0.Core.Domain;
using PragueParking2._0.Core.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ConstrainedExecution;

namespace PragueParking2._0.Tests
{
    [TestClass]
    public class ParkingTests
    {
        [TestMethod]
        public void CheckInCar_ShouldTakeOneSpot()
        {
            // Arrange
            // Skapa ett temporärt litet garage för test
            var spot = new ParkingSpot(1);
            var garage = new ParkingGarage(new List<ParkingSpot> { spot });
            var car = new Car("ABC1234");

            // Act
            var (success, spotNumber) = garage.CheckInVehicle(car);

            // Assert
            Assert.IsTrue(success, "Bilen skulle kunna checkas in.");
            Assert.AreEqual(1, spotNumber, "Bilen skulle parkera på plats 1.");
            Assert.AreEqual(1.0, spot.OccupiedSpace, "Bilen ska ta 1.0 enhet av platsen.");
        }

        [TestMethod]
        public void CheckInTwoMCs_ShouldFitInOneSpot()
        {
            // Arrange
            // Skapa ett temporärt litet garage för test
            var spot = new ParkingSpot(1);
            var garage = new ParkingGarage(new List<ParkingSpot> { spot });
            var mc1 = new MC("MC001");
            var mc2 = new MC("MC002");

            // Act (Programmet ska prioritera stapling, så båda ska hamna på plats 1)
            var (success1, spot1) = garage.CheckInVehicle(mc1);
            var (success2, spot2) = garage.CheckInVehicle(mc2);

            // Assert
            Assert.IsTrue(success1 && success2, "Båda MC skulle kunna checkas in.");
            Assert.AreEqual(spot1, spot2, "Båda MC skulle parkera på samma plats (stapling).");
            Assert.AreEqual(2, spot.ParkedVehicles.Count, "Två MC ska finnas i listan.");
            Assert.AreEqual(1.0, spot.OccupiedSpace, "Två MC ska ta totalt 1.0 enhet.");
        }

        [TestMethod]
        public void CheckInBus_ShouldTakeFourSpots()
        {
            // Arrange
            // Skapa ett block av 4 platser
            var spots = new List<ParkingSpot> { new ParkingSpot(1), new ParkingSpot(2), new ParkingSpot(3), new ParkingSpot(4) };
            var garage = new ParkingGarage(spots);
            var bus = new Bus("BUS555");

            // Act
            var (success, startSpot) = garage.CheckInVehicle(bus);

            // Assert
            Assert.IsTrue(success, "Bussen skulle kunna checkas in.");
            Assert.AreEqual(1, startSpot, "Bussen ska börja på plats 1.");

            // Kontrollera att alla 4 platser är blockerade (OccupationLicensePlate sätts i ParkingGarage.cs)
            Assert.AreEqual("BUS555", spots[0].OccupyingVehicleLicensePlate, "Plats 1 ska vara blockerad.");
            Assert.AreEqual("BUS555", spots[3].OccupyingVehicleLicensePlate, "Plats 4 ska vara blockerad.");

            // Kontrollera att plats 1 fysiskt innehåller fordonsobjektet
            Assert.IsTrue(spots[0].ParkedVehicles.Any(v => v.LicensePlate == "BUS555"), "Bussen måste finnas i ParkedVehicles på startplatsen.");
        }

        [TestMethod]
        public void CalculateParkingCost_TenMinutesFree()
        {
            // Arrange
            var mc = new MC("FREE99");

            // Sätt ArrivalTime till 5 minuter före nu (gratis)
            mc.ArrivalTime = DateTime.Now.AddMinutes(-5);

            var spot = new ParkingSpot(1);
            spot.ParkVehicle(mc);
            var garage = new ParkingGarage(new List<ParkingSpot> { spot });

            // Act
            // Den nya CheckOutVehicle returnerar 5 element
            var (_, _, _, _, cost) = garage.CheckOutVehicle(mc.LicensePlate);

            // Assert
            Assert.AreEqual(0m, cost, "Parkeringstiden (5 min) ska vara gratis.");
        }

        [TestMethod]
        public void CalculateParkingCost_ShouldBeTwoHours()
        {
            // Arrange
            var car = new Car("PAID12");

            // Sätt ArrivalTime till 1 timme och 15 minuter före nu (avrundas uppåt till 2 timmar)
            car.ArrivalTime = DateTime.Now.AddMinutes(-75);

            // Vi vet att priset för bil är 20 CZK/timme
            decimal expectedCost = 2 * 20m; // 2 timmar * 20 CZK

            var spot = new ParkingSpot(1);
            spot.ParkVehicle(car);
            var garage = new ParkingGarage(new List<ParkingSpot> { spot });

            // Act
            // Den nya CheckOutVehicle returnerar 5 element
            var (_, _, _, _, cost) = garage.CheckOutVehicle(car.LicensePlate);

            // Assert
            Assert.AreEqual(expectedCost, cost, "Parkeringstiden (75 min) ska kosta 40 CZK (2 påbörjade timmar).");
        }
    }
}