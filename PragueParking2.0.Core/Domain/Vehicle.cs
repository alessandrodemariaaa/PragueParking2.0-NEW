using System;
using System.Text.Json.Serialization; // Nödvändig för polymorfi

namespace PragueParking2._0.Core.Domain
{
    // Attribut för JSON-deserialisering: berättar för läsaren vilka subklasser som existerar.
    [JsonDerivedType(typeof(Car), nameof(Car))]
    [JsonDerivedType(typeof(MC), nameof(MC))]
    [JsonDerivedType(typeof(Bus), nameof(Bus))]
    public abstract class Vehicle
    {
        public string LicensePlate { get; set; } = string.Empty; // Initialiserad för att undvika Null-varningar
        public DateTime ArrivalTime { get; set; }
        public abstract double Size { get; } // 1.0, 0.5 eller 4.0
        public abstract string Type { get; }

        protected Vehicle(string licensePlate)
        {
            if (string.IsNullOrWhiteSpace(licensePlate) || licensePlate.Length < 1 || licensePlate.Length > 10)
            {
                throw new ArgumentException("Ogiltig registreringsskylt. Måste vara mellan 1 och 10 tecken.", nameof(licensePlate));
            }
            LicensePlate = licensePlate.ToUpper();
            ArrivalTime = DateTime.Now;
        }

        protected Vehicle() { } // Krävs för deserialisering från JSON
    }

    public class Car : Vehicle
    {
        public override double Size => 1.0;
        public override string Type => "Bil";
        public Car(string licensePlate) : base(licensePlate) { }
        public Car() { }
    }

    public class MC : Vehicle
    {
        public override double Size => 0.5;
        public override string Type => "MC";
        public MC(string licensePlate) : base(licensePlate) { }
        public MC() { }
    }

    public class Bus : Vehicle
    {
        public override double Size => 4.0;
        public override string Type => "Buss";
        public Bus(string licensePlate) : base(licensePlate) { }
        public Bus() { }
    }
}