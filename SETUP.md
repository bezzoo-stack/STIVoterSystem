# STI Voter System - Project Setup Guide
# PowerShell commands to build, migrate, seed, and run the application.

cd "path\to\STIVoterSystem"

# 1. Restore NuGet packages
dotnet restore

# 2. Apply the EF Core migration (creates the database + tables + seed data).
#    The database already migrated + seeded on first `dotnet run`; running this
#    again is harmless (migrations are idempotent).
dotnet ef database update

# 3. Build
dotnet build

# 4. Set seed passwords (required before first run)
$env:STI_ADMIN_PASSWORD = "<strong-admin-password>"
$env:STI_STUDENT_PASSWORD = "<strong-student-password>"

# 5. Run
dotnet run
# Local:  http://localhost:5000
# Others: http://<your-LAN-IP>:5000  (e.g. http://192.168.254.169:5000)

# LAN access notes:
# - The app listens on all interfaces (http://0.0.0.0:5000), so other devices on
#   the same Wi-Fi/LAN can connect using the host machine's IPv4 address.
# - If they cannot connect, allow the app through Windows Firewall (Private profile).
# - In Admin > Settings, set the Site URL to the LAN address above so shared links work.
# - The LAN IP can change; check it with: ipconfig
