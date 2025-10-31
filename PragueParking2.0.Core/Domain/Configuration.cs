using System.Collections.Generic;
using System.Linq;
using PragueParking2._0.Core.Infrastructure;

namespace PragueParking2._0.Core.Domain
{
    public class PriceRate
    {
        public string VehicleType { get; set; } = string.Empty;
        public decimal PricePerHour { get; set; }
    }

    public class Configuration
    {
        // Null-säker deklaration
        private static Configuration? _current;

        public int GarageCapacity { get; set; } = 100;
        public int FreeParkingMinutes { get; set; } = 10;

        public List<PriceRate> PriceList { get; set; } = new List<PriceRate>
        {
            new PriceRate { VehicleType = "Bil", PricePerHour = 20 },
            new PriceRate { VehicleType = "MC", PricePerHour = 10 },
            new PriceRate { VehicleType = "Buss", PricePerHour = 80 } // UPPDATERAT BUSSPRIS
        };

        public static Configuration Current
        {
            get
            {
                if (_current == null)
                {
                    _current = FileManager.LoadConfiguration() ?? new Configuration();
                    FileManager.SaveConfiguration(_current);
                }
                return _current;
            }
        }

        public static void Reload()
        {
            _current = FileManager.LoadConfiguration() ?? new Configuration();
        }

        public PriceRate? GetRate(string vehicleType)
        {
            return PriceList.FirstOrDefault(r => r.VehicleType.Equals(vehicleType, StringComparison.OrdinalIgnoreCase));
        }
    }
}