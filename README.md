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

## Conturi pentru testarea rolurilor

În mediul Development, aplicația poate crea conturile de test `admin@campusmarket.test`, `seller@campusmarket.test` și `user@campusmarket.test`. Pentru fiecare cont pe care vreți să-l folosiți, configurați o parolă proprie în User Secrets înainte de pornire.

```powershell
dotnet user-secrets set "SeedUsers:AdminPassword" "<parola administratorului>" --project CampusMarket
dotnet user-secrets set "SeedUsers:SellerPassword" "<parola vânzătorului>" --project CampusMarket
dotnet user-secrets set "SeedUsers:UserPassword" "<parola utilizatorului>" --project CampusMarket
```

Intrați cu un cont obișnuit, trimiteți o cerere din **Devino vânzător**, apoi decideți asupra ei din **Cereri de vânzător** cu contul de administrator. După aprobare, utilizatorul se autentifică din nou pentru a încărca rolul nou.
