using System;
using System.Linq;
using PragueParking2._0.Core.Domain;
using PragueParking2._0.Core.Services;
using Spectre.Console;
using System.Collections.Generic;

namespace PragueParking2._0
{
    class Program
    {
        static void Main(string[] args)
        {
            var config = Configuration.Current;
            var garage = ParkingGarage.Instance;

            AnsiConsole.Write(new FigletText("Prague Parking 2.0").Color(Color.Yellow));
            AnsiConsole.MarkupLine($"[green]Garaget har {config.GarageCapacity} platser.[/]");
            // Visar prislista med null-hantering
            AnsiConsole.MarkupLine($"[yellow]Prislista: Bil {config.GetRate("Bil")?.PricePerHour} CZK/tim, MC {config.GetRate("MC")?.PricePerHour} CZK/tim, Buss {config.GetRate("Buss")?.PricePerHour} CZK/tim. {config.FreeParkingMinutes} minuter gratis.[/]");

            MainMenu(garage);

            AnsiConsole.MarkupLine("[bold blue]Programmet avslutas. Tack för idag![/]");
        }

        static void MainMenu(ParkingGarage garage)
        {
            while (true)
            {
                var choice = AnsiConsole.Prompt(
                    new SelectionPrompt<string>()
                        .Title("Vad vill du göra?")
                        .PageSize(9)
                        .AddChoices(new[] {
                            "1. Checka in fordon",
                            "2. Checka ut fordon",
                            "3. Hitta fordon",
                            "4. Flytta fordon",
                            "5. Visa P-huset (karta)",
                            "6. Visa Garagestatistik",
                            "7. Ladda om konfiguration/prislista",
                            "8. Avsluta programmet"
                        }));

                switch (choice.Split('.')[0])
                {
                    case "1": CheckInVehicle(garage); break;
                    case "2": CheckOutVehicle(garage); break;
                    case "3": FindVehicle(garage); break;
                    case "4": MoveVehicle(garage); break;
                    case "5": DisplayMap(garage); break;
                    case "6": ShowStatistics(garage); break;
                    case "7": ReloadConfiguration(); break;
                    case "8": return;
                    default: AnsiConsole.MarkupLine("[red]Ogiltigt val.[/]"); break;
                }
                AnsiConsole.WriteLine();
            }
        }

        static void CheckInVehicle(ParkingGarage garage)
        {
            try
            {
                var type = AnsiConsole.Prompt(
                    new SelectionPrompt<string>()
                        .Title("Vilken typ av fordon?")
                        .AddChoices(new[] { "Bil", "MC", "Buss" }));

                var license = AnsiConsole.Ask<string>("Ange [yellow]registreringsskylt[/]:").ToUpper();

                if (garage.FindVehicle(license) != null)
                {
                    AnsiConsole.MarkupLine("[red]Fordonet är redan incheckat![/]");
                    return;
                }

                Vehicle vehicle = type switch
                {
                    "Bil" => new Car(license),
                    "MC" => new MC(license),
                    "Buss" => new Bus(license),
                    _ => throw new ArgumentException("Ogiltig fordonstyp")
                };

                var result = garage.CheckInVehicle(vehicle);
                if (result.success)
                {
                    AnsiConsole.MarkupLine($"[green]Fordon {vehicle.LicensePlate} incheckad på plats {result.startSpotNumber} (tar {vehicle.Size} plats(er)).[/]");
                }
                else
                {
                    AnsiConsole.MarkupLine("[red]Tyvärr, garaget är fullt eller ingen passande plats hittades.[/]");
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Fel vid incheckning:[/] {ex.Message}");
            }
        }

        // KORRIGERAD METOD (Ligger nu på rätt nivå)
        static void CheckOutVehicle(ParkingGarage garage)
        {
            AnsiConsole.WriteLine("--- Utcheckning av fordon ---");
            // Lägger till deklarationen av licensePlate här för att lösa CS0103
            var licensePlate = AnsiConsole.Ask<string>("Ange registreringsskylten på fordonet:").ToUpper();

            // Anropar Core-metoden och fångar de 5 returvärdena.
            var (success, vehicleType, spotNumber, duration, cost) = garage.CheckOutVehicle(licensePlate);

            if (success)
            {
                // Vi använder !.Value för att unboxa nullable typer.
                ShowReceipt(licensePlate, vehicleType, spotNumber!.Value, duration!.Value, cost!.Value);
            }
            else
            {
                // Vid fel innehåller 'vehicleType' nu felmeddelandet
                AnsiConsole.MarkupLine($"[red]{vehicleType}[/]");
            }

            AnsiConsole.WriteLine("Tryck på valfri tangent för att fortsätta...");
            Console.ReadKey();
        }

        // KVITTOMETOD (Ligger nu på rätt nivå)
        static void ShowReceipt(string licensePlate, string vehicleType, int spotNumber, TimeSpan duration, decimal cost)
        {
            var header = $"--- KVITTO: {licensePlate} ---";
            var durationString = $"{(int)duration.TotalHours} timmar och {duration.Minutes} minuter";

            var rate = Configuration.Current.GetRate(vehicleType);

            var receiptTable = new Table()
                .Border(TableBorder.None)
                .HideHeaders()
                .AddColumn(new TableColumn("Key").Width(20))
                .AddColumn(new TableColumn("Value"));

            receiptTable.AddRow(new Markup("Fordonstyp:"), new Markup($"[bold]{vehicleType}[/]"));
            receiptTable.AddRow(new Markup("Utcheckningstid:"), new Markup($"[bold]{DateTime.Now:yyyy-MM-dd HH:mm:ss}[/]"));
            receiptTable.AddRow(new Markup("Parkerad på plats:"), new Markup($"[bold]{spotNumber}[/]"));
            receiptTable.AddEmptyRow();

            receiptTable.AddRow(new Markup("[yellow]Parkeringstid[/]"), new Markup(""));
            receiptTable.AddRow(new Markup("Total tid:"), new Markup($"[bold]{durationString}[/]"));
            receiptTable.AddRow(new Markup("Avgiftsgrundande tid:"), new Markup($"[bold]{(int)Math.Ceiling(duration.TotalHours)} timmar[/]"));
            receiptTable.AddEmptyRow();

            receiptTable.AddRow(new Markup("[yellow]Kostnad[/]"), new Markup(""));
            receiptTable.AddRow(new Markup("Pris per timme:"), new Markup($"[bold]{rate?.PricePerHour} CZK[/]"));
            receiptTable.AddRow(new Markup("Total kostnad:"), new Markup($"[bold green]{cost} CZK[/]"));


            AnsiConsole.Write(
                new Panel(receiptTable)
                    .Header(new PanelHeader(header, Justify.Center))
                    .BorderColor(Color.Yellow)
            );
        }

        // STATISTIK-METOD (Ligger nu på rätt nivå)
        static void ShowStatistics(ParkingGarage garage)
        {
            AnsiConsole.WriteLine("--- Garagestatistik ---");

            var totalSpots = Configuration.Current.GarageCapacity;
            var occupiedSpots = garage.AllSpots.Count(s => s.IsOccupied);
            var availableSpots = totalSpots - occupiedSpots;

            var vehicleCounts = garage.AllSpots
                .SelectMany(s => s.ParkedVehicles)
                .GroupBy(v => v.Type)
                .ToDictionary(g => g.Key, g => g.Count());

            var table = new Table()
                .BorderColor(Color.Blue) // Använder Color.Blue för kompatibilitet
                .AddColumn("[bold]Statistik[/]")
                .AddColumn("[bold]Värde[/]");

            table.AddRow("Total kapacitet", totalSpots.ToString());
            table.AddRow("Antal lediga platser", $"[green]{availableSpots}[/]");
            table.AddRow("Antal upptagna platser", $"[red]{occupiedSpots}[/]");
            table.AddEmptyRow();

            table.AddRow("[bold]Fordon per typ[/]", "");
            table.AddRow("Antal Bilar", vehicleCounts.GetValueOrDefault("Bil", 0).ToString());
            table.AddRow("Antal MC", vehicleCounts.GetValueOrDefault("MC", 0).ToString());
            table.AddRow("Antal Bussar", vehicleCounts.GetValueOrDefault("Buss", 0).ToString());

            AnsiConsole.Write(table);

            AnsiConsole.WriteLine("Tryck på valfri tangent för att fortsätta...");
            Console.ReadKey();
        }

        static void FindVehicle(ParkingGarage garage)
        {
            var license = AnsiConsole.Ask<string>("Ange [yellow]registreringsskylt[/] att söka efter:").ToUpper();
            var spot = garage.FindVehicle(license);

            if (spot != null)
            {
                string occupiedBy = !string.IsNullOrEmpty(spot.OccupyingVehicleLicensePlate) ? $" (Blockerad av {spot.OccupyingVehicleLicensePlate})" : "";

                AnsiConsole.MarkupLine($"[green]Fordon {license} hittades på plats [bold]{spot.Number}{occupiedBy}[/].[/]");

                if (spot.ParkedVehicles.Any())
                {
                    AnsiConsole.MarkupLine($"Den delar plats med: {string.Join(", ", spot.ParkedVehicles.Select(v => v.LicensePlate))}");
                }
            }
            else
            {
                AnsiConsole.MarkupLine("[red]Fordonet hittades inte i garaget.[/]");
            }
        }

        static void MoveVehicle(ParkingGarage garage)
        {
            var license = AnsiConsole.Ask<string>("Ange [yellow]registreringsskylt[/] att flytta:").ToUpper();
            var vehicleSpot = garage.FindVehicle(license);

            if (vehicleSpot == null)
            {
                AnsiConsole.MarkupLine("[red]Fordonet hittades inte i garaget.[/]");
                return;
            }

            var newSpotNumber = AnsiConsole.Ask<int>($"Fordonet är på plats {vehicleSpot.Number}. Ange [yellow]nytt startplatsnummer[/] (1-{Configuration.Current.GarageCapacity}):");

            if (newSpotNumber < 1 || newSpotNumber > Configuration.Current.GarageCapacity)
            {
                AnsiConsole.MarkupLine("[red]Ogiltigt platsnummer.[/]");
                return;
            }

            var (success, oldSpot, newSpot) = garage.MoveVehicle(license, newSpotNumber);

            if (success && oldSpot == newSpot)
            {
                AnsiConsole.MarkupLine("[yellow]Fordonet är redan på den platsen.[/]");
            }
            else if (success)
            {
                AnsiConsole.MarkupLine($"[green]Fordon {license} flyttades från plats {oldSpot} till plats {newSpot}.[/]");
            }
            else
            {
                AnsiConsole.MarkupLine("[red]Kunde inte flytta. Antingen är nya platsen full/blockerad eller ogiltig.[/]");
            }
        }

        static void DisplayMap(ParkingGarage garage)
        {
            var totalSpots = Configuration.Current.GarageCapacity;
            var occupiedSpots = garage.AllSpots.Count(s => s.IsOccupied);
            var availableSpots = totalSpots - occupiedSpots;

            AnsiConsole.MarkupLine($"[bold blue]Parkeringshuskarta[/] | Totalt: {totalSpots} | Upptagna: [red]{occupiedSpots}[/] | Lediga: [green]{availableSpots}[/]");

            var grid = new Grid();
            int columns = 10;
            grid.AddColumns(columns);

            var currentRow = new List<string>();

            for (int i = 0; i < garage.AllSpots.Count; i++)
            {
                var spot = garage.AllSpots[i];
                string status = "";
                string vehicles = "";

                if (!string.IsNullOrEmpty(spot.OccupyingVehicleLicensePlate))
                {
                    status = "[white on red]";
                    vehicles = "BUS";
                }
                else if (spot.ParkedVehicles.Any())
                {
                    status = "[white on blue]";

                    if (spot.RemainingSpace < 0.01)
                    {
                        status = "[yellow on blue]";
                    }

                    vehicles = string.Join("/", spot.ParkedVehicles.Select(v => v.Type.Substring(0, 1)));
                }
                else
                {
                    status = "[white on green]";
                    vehicles = "";
                }

                string content = $"{status}{spot.Number:000} {vehicles.PadRight(3)}[/]";
                currentRow.Add(content);

                if (currentRow.Count == columns || i == garage.AllSpots.Count - 1)
                {
                    grid.AddRow(currentRow.ToArray());
                    currentRow.Clear();
                }
            }

            AnsiConsole.Write(grid);
        }

        static void ReloadConfiguration()
        {
            try
            {
                Configuration.Reload();
                var config = Configuration.Current;
                AnsiConsole.MarkupLine("[green]Konfiguration och prislista har laddats om.[/]");
                AnsiConsole.MarkupLine($"[yellow]Ny kapacitet: {config.GarageCapacity}. Nytt MC-pris: {config.GetRate("MC")?.PricePerHour} CZK/tim.[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Kunde inte ladda om konfigurationen:[/]{ex.Message}");
            }
        }
    }
}