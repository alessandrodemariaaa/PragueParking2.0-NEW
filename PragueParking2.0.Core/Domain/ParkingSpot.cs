using System;
using System.Collections.Generic;
using System.Linq;

namespace PragueParking2._0.Core.Domain
{
    public class ParkingSpot
    {
        private const double MaxCapacity = 1.0;

        public int Number { get; set; }
        public List<Vehicle> ParkedVehicles { get; set; } = new List<Vehicle>();

        public string OccupyingVehicleLicensePlate { get; set; } = string.Empty;

        public double OccupiedSpace => ParkedVehicles.Sum(v => v.Size);
        public double RemainingSpace => MaxCapacity - OccupiedSpace;

        public bool IsOccupied => RemainingSpace < 0.01 || !string.IsNullOrEmpty(OccupyingVehicleLicensePlate);
        public bool IsFree => RemainingSpace >= 0.01 && string.IsNullOrEmpty(OccupyingVehicleLicensePlate);

        public ParkingSpot(int number)
        {
            Number = number;
        }

        public ParkingSpot() { }

        public bool CanParkSmallVehicle(Vehicle vehicle)
        {
            return IsFree && RemainingSpace >= vehicle.Size && vehicle.Size <= MaxCapacity;
        }

        public void ParkVehicle(Vehicle vehicle)
        {
            ParkedVehicles.Add(vehicle);
        }

        public Vehicle? RemoveVehicle(string licensePlate)
        {
            var vehicle = ParkedVehicles.FirstOrDefault(v => v.LicensePlate.Equals(licensePlate, StringComparison.OrdinalIgnoreCase));
            if (vehicle != null)
            {
                ParkedVehicles.Remove(vehicle);
                return vehicle;
            }
            return null;
        }
    }
}