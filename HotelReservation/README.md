# Application de réservation d'hôtel — Mini-projet DotNet (EMSI)

**Équipe :** SABER Rim, EZITOUNI Hiba, ELATTIOUI Sara, GHANBI Badr — EMSI, Ingénierie Informatique et Réseaux, 2026-2027.

Solution Visual Studio 2022 (.NET 8) composée de trois projets :

| Projet | Rôle |
|---|---|
| `Hotel.Data` | Modèle, EF Core + SQLite, services (réservation, paiement, email asynchrone, QR Code, PDF, import/export, tableau de bord, logs) |
| `Hotel.BackOffice` | Application WPF réservée aux administrateurs / employés |
| `Hotel.FrontOffice` | Site ASP.NET Core MVC pour les clients |

## Lancer
1. Ouvrir `HotelReservation.sln` dans Visual Studio 2022 (charge de travail « Développement .NET Desktop » + « ASP.NET »).
2. Restaurer les packages NuGet (automatique) puis générer la solution.
3. Démarrer `Hotel.BackOffice` (WPF) ou `Hotel.FrontOffice` (MVC). La base SQLite est créée automatiquement
   dans `%LOCALAPPDATA%\HotelReservation\hotel.db` et partagée par les deux applications.

## Comptes de démonstration
- Back-office : `admin@hotel.ma` / `Admin@123` (administrateur), `reception@hotel.ma` / `Reception@123` (employé)
- Front-office : créer un compte depuis le site.

## Emails
Les paramètres SMTP sont lus dans `%LOCALAPPDATA%\HotelReservation\email.json` (créé au premier envoi).
Sans serveur SMTP configuré, l'envoi est simulé et écrit dans le fichier de logs.

## Logs
`%LOCALAPPDATA%\HotelReservation\Logs\hotel-AAAA-MM-JJ.log`
