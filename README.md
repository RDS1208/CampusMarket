# CampusMarket

Proiect de laborator ASP.NET Core MVC pentru anunțuri second-hand între studenți.

## Pornire pe Windows

Instalați un SDK .NET compatibil cu .NET 10, runtime-ul ASP.NET Core 10 și SQL Server Express LocalDB. Din PowerShell, în directorul care conține `CampusMarket.slnx`, rulați:

```powershell
dotnet tool restore
dotnet ef database update --project CampusMarket
dotnet run --project CampusMarket
```

Deschideți adresa afișată în terminal. Fiecare coleg are propria bază `CampusMarket` pe instanța `(localdb)\MSSQLLocalDB`, cu autentificare Windows. Prima migrație creează tabelele ASP.NET Identity. După un pull care aduce migrații noi, rulați din nou comanda `dotnet ef database update --project CampusMarket`.
