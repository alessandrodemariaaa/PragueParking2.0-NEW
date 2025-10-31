Prague Parking 2.0 – Objektorienterad Version

Detta projekt är en modernisering av det gamla parkeringssystemet i Prag, byggt med C# .NET 8.0 och Spectre.Console. Systemet använder objektorienterad programmering (OOP) för att hantera olika fordonstyper och persistenta data.

**Projektstruktur**
Lösningen är uppdelad i tre projekt i modern SDK-stil:
**Projekt,Typ,Innehåll**
**PragueParking2.0**,**Konsolapplikation**,"Huvudprogrammet, menyer, UI-visning (DisplayMap, kvitto, statistik)."
**PragueParking2.0.Core**,**Klassbibliotek**,"Kärnlogik (ParkingGarage, ParkingSpot) och Dataåtkomst (FileManager)."
**PragueParking2.0.Tests**,**Enhetstestprojekt**,Testning av affärslogiken med MSTest.

**Funktioner**
OOP-Design: Använder arv (Car, MC, Bus ärver från Vehicle).
Flexibel Platsallokering:
MC: Tar 0.5 plats (2 MC per plats).
Bil: Tar 1.0 plats.
Buss: Tar 4.0 intilliggande platser (hanteras som ett block).
Persistens & Konfiguration: Data sparas och laddas i garage_data.json. Priser (inklusive Bus $80$ CZK/timme) och garagekapacitet laddas från config.json.
Avgiftslogik: Debiterar per påbörjad timme efter en gratisperiod på 10 minuter.
Nytt UI: Visar detaljerade Kvitton vid utcheckning och Statistik över beläggning.

**Kompilering och Körning**
Förutsättningar:
.NET 8.0 SDK
Visual Studio 2022 (rekommenderas)

Steg
Ladda Lösningen: Öppna [Din_Lösning_Mapp]\PragueParking20.sln i Visual Studio.
Sätt Startprojekt: Högerklicka på PragueParking2.0 $\rightarrow$ Set as Startup Project.
Bygg Lösningen: Välj Build $\rightarrow$ Rebuild Solution.
Kör: Tryck på F5.

**Köra Enhetstester**
För att köra testerna i projektet:
Gå till menyn Test --> Test Explorer.
Välj "Run All Tests" (Kör alla tester).
