using System;
using System.Collections.Generic;
using System.Linq;
using PragueParking2._0.Core.Domain;
using PragueParking2._0.Core.Infrastructure;

namespace PragueParking2._0.Core.Services
{
    public class ParkingGarage
    {
        private readonly List<ParkingSpot> _spots;
        private static ParkingGarage? _instance; 

        public static ParkingGarage Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FileManager.LoadGarageState() ?? new ParkingGarage(Configuration.Current.GarageCapacity);
                }
                return _instance;
            }
        }

        private ParkingGarage(int capacity)
        {
            _spots = new List<ParkingSpot>(capacity);
            for (int i = 1; i <= capacity; i++)
            {
                _spots.Add(new ParkingSpot(i));
            }
        }

        public ParkingGarage(List<ParkingSpot> spots)
        {
            _spots = spots;
        }

        public IReadOnlyList<ParkingSpot> AllSpots => _spots.AsReadOnly();

        private (bool available, List<ParkingSpot>? spots) FindAvailableBlock(Vehicle vehicle)
        {
            int requiredSpots = (int)Math.Ceiling(vehicle.Size);

            if (requiredSpots <= 1)
            {
                if (vehicle is MC)
                {
                    var partialSpot = _spots.FirstOrDefault(s =>
                        s.ParkedVehicles.Any(v => v is MC) && s.CanParkSmallVehicle(vehicle)
                    );
                    if (partialSpot != null) return (true, new List<ParkingSpot> { partialSpot });
                }

                var fullSpot = _spots.FirstOrDefault(s => s.IsFree && s.CanParkSmallVehicle(vehicle));
                if (fullSpot != null) return (true, new List<ParkingSpot> { fullSpot });

                return (false, null);
            }

            for (int i = 0; i <= _spots.Count - requiredSpots; i++)
            {
                var block = _spots.GetRange(i, requiredSpots);
                if (block.All(s => s.IsFree)) return (true, block);
            }
            return (false, null);
        }

        public (bool success, int startSpotNumber) CheckInVehicle(Vehicle vehicle)
        {
            var (available, spots) = FindAvailableBlock(vehicle);

            if (available && spots != null && spots.Any())
            {
                var startSpot = spots.First();

                startSpot.ParkVehicle(vehicle);

                if (vehicle.Size > 1.0)
                {
                    foreach (var spot in spots) spot.OccupyingVehicleLicensePlate = vehicle.LicensePlate;
                }

                FileManager.SaveGarageState(this);
                return (true, startSpot.Number);
            }
            return (false, 0);
        }

        public (bool Success, string VehicleType, int? SpotNumber, TimeSpan? Duration, decimal? Cost) CheckOutVehicle(string licensePlate)
        {
            var license = licensePlate.ToUpper();
            var spot = AllSpots.FirstOrDefault(s => s.ParkedVehicles.Any(v => v.LicensePlate.Equals(license, StringComparison.OrdinalIgnoreCase)));

            if (spot == null)
            {
                spot = AllSpots.FirstOrDefault(s => s.OccupyingVehicleLicensePlate.Equals(license, StringComparison.OrdinalIgnoreCase));
                if (spot == null) return (false, "Fordon hittades inte.", null, null, null);
            }

            var vehicle = spot.ParkedVehicles.FirstOrDefault(v => v.LicensePlate.Equals(license, StringComparison.OrdinalIgnoreCase));

            if (vehicle == null)
            {
                vehicle = AllSpots.SelectMany(s => s.ParkedVehicles).FirstOrDefault(v => v.LicensePlate.Equals(license, StringComparison.OrdinalIgnoreCase));
                if (vehicle == null) return (false, "Fordon hittades inte.", null, null, null);
                spot = AllSpots.First(s => s.ParkedVehicles.Contains(vehicle)); 
            }

            var now = DateTime.Now;
            var duration = now - vehicle.ArrivalTime;
            var rate = Configuration.Current.GetRate(vehicle.Type);

            if (rate == null)
            {
                return (false, $"Prislistan saknar taxa för fordonstypen: {vehicle.Type}", null, null, null);
            }

            decimal cost = CalculateParkingCost(duration, rate);

            spot.ParkedVehicles.Remove(vehicle);

            if (vehicle.Size > 1.0)
            {
                var blockedSpots = AllSpots.Where(s => s.OccupyingVehicleLicensePlate.Equals(license, StringComparison.OrdinalIgnoreCase)).ToList();
                foreach (var blockedSpot in blockedSpots) blockedSpot.OccupyingVehicleLicensePlate = string.Empty;
            }

            FileManager.SaveGarageState(this);

            return (true, vehicle.Type, spot.Number, duration, cost);
        }

        public ParkingSpot? FindVehicle(string licensePlate)
        {
            var license = licensePlate.ToUpper();
            return _spots.FirstOrDefault(s =>
                s.ParkedVehicles.Any(v => v.LicensePlate.Equals(license, StringComparison.OrdinalIgnoreCase)) ||
                s.OccupyingVehicleLicensePlate.Equals(license, StringComparison.OrdinalIgnoreCase)
            );
        }

        public (bool success, int oldSpot, int newSpot) MoveVehicle(string licensePlate, int newSpotNumber)
        {
            var license = licensePlate.ToUpper();
            var oldSpot = _spots.FirstOrDefault(s => s.ParkedVehicles.Any(v => v.LicensePlate.Equals(license, StringComparison.OrdinalIgnoreCase)));
            var vehicle = oldSpot?.ParkedVehicles.FirstOrDefault(v => v.LicensePlate.Equals(license, StringComparison.OrdinalIgnoreCase));

            if (vehicle == null || oldSpot == null) return (false, 0, 0);
            if (oldSpot.Number == newSpotNumber) return (true, oldSpot.Number, newSpotNumber);

            if (vehicle.Size > 1.0)
            {
                var newSpotsResult = FindAvailableBlock(vehicle);

                if (newSpotsResult.available && newSpotsResult.spots != null && newSpotsResult.spots.First().Number == newSpotNumber)
                {
                    var oldBlockedSpots = _spots.Where(s => s.OccupyingVehicleLicensePlate.Equals(license, StringComparison.OrdinalIgnoreCase)).ToList();
                    foreach (var s in oldBlockedSpots) s.OccupyingVehicleLicensePlate = string.Empty;
                    oldSpot.RemoveVehicle(license);

                    var newBlock = newSpotsResult.spots;
                    var newStartSpot = newBlock.First();
                    newStartSpot.ParkVehicle(vehicle);

                    foreach (var spot in newBlock) spot.OccupyingVehicleLicensePlate = vehicle.LicensePlate;

                    FileManager.SaveGarageState(this);
                    return (true, oldSpot.Number, newSpotNumber);
                }
                return (false, oldSpot.Number, 0);
            }

            var newSpot = _spots.FirstOrDefault(s => s.Number == newSpotNumber);

            if (newSpot != null && newSpot.CanParkSmallVehicle(vehicle))
            {
                oldSpot.RemoveVehicle(license);
                newSpot.ParkVehicle(vehicle);
                FileManager.SaveGarageState(this);
                return (true, oldSpot.Number, newSpotNumber);
            }

            return (false, oldSpot.Number, 0);
        }

        private decimal CalculateParkingCost(TimeSpan duration, PriceRate? rate)
        {
            if (rate == null) return 0m;

            if (duration.TotalMinutes <= Configuration.Current.FreeParkingMinutes)
            {
                return 0m;
            }

            var totalHours = (int)Math.Ceiling(duration.TotalHours);

            return totalHours * rate.PricePerHour;
        }
    }
}