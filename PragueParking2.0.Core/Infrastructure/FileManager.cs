using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using PragueParking2._0.Core.Domain;
using PragueParking2._0.Core.Services;

namespace PragueParking2._0.Core.Infrastructure
{
    public static class FileManager
    {
        private static readonly string GarageFilePath = "garage_data.json";
        private static readonly string ConfigFilePath = "config.json";

        // JsonOptions för att hantera polymorfi (om du är på .NET 8)
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            // ReferenceHandler.Preserve är borttaget då det strider mot JsonDerivedType
            PropertyNameCaseInsensitive = true,
        };

        private static readonly JsonSerializerOptions ConfigJsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
        };

        public static void SaveGarageState(ParkingGarage garage)
        {
            try
            {
                var jsonString = JsonSerializer.Serialize(garage.AllSpots, JsonOptions);
                File.WriteAllText(GarageFilePath, jsonString);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ett fel uppstod vid sparning av garagetillstånd: {ex.Message}");
            }
        }

        public static ParkingGarage? LoadGarageState()
        {
            if (!File.Exists(GarageFilePath)) return null;

            try
            {
                var jsonString = File.ReadAllText(GarageFilePath);
                // Vi måste hantera fallet att Deserialize returnerar null
                var spots = JsonSerializer.Deserialize<List<ParkingSpot>>(jsonString, JsonOptions);

                if (spots != null)
                {
                    return new ParkingGarage(spots);
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ett fel uppstod vid laddning av garagetillstånd: {ex.Message}. Återgår till standard.");
                // Filen raderas om den är korrupt
                if (File.Exists(GarageFilePath)) File.Delete(GarageFilePath);
                return null;
            }
        }

        public static Configuration? LoadConfiguration()
        {
            if (!File.Exists(ConfigFilePath)) return null;

            try
            {
                var jsonString = File.ReadAllText(ConfigFilePath);
                return JsonSerializer.Deserialize<Configuration>(jsonString, ConfigJsonOptions);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ett fel uppstod vid laddning av konfiguration: {ex.Message}. Använder standardinställningar.");
                return new Configuration();
            }
        }

        public static void SaveConfiguration(Configuration config)
        {
            try
            {
                var jsonString = JsonSerializer.Serialize(config, ConfigJsonOptions);
                File.WriteAllText(ConfigFilePath, jsonString);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ett fel uppstod vid sparning av konfiguration: {ex.Message}");
            }
        }
    }
}