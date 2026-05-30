$ErrorActionPreference = 'Stop'
$cs = (dotnet user-secrets list --project src/OrdinaryGeeks.Api |
       Select-String '^ConnectionStrings:Default\s*=').Line -replace '^[^=]+=\s*',''
if (-not $cs) { throw "ConnectionStrings:Default not found" }
dotnet ef database update --connection $cs `
    --context TLifeDbContext `
    --project src/OrdinaryGeeks.TLife `
    --startup-project src/OrdinaryGeeks.Api
dotnet ef database update --connection $cs `
    --context VersusConnectDbContext `
    --project src/OrdinaryGeeks.VersusConnect `
    --startup-project src/OrdinaryGeeks.Api
dotnet ef database update --connection $cs `
    --context BudgetDbContext `
    --project src/OrdinaryGeeks.Budget `
    --startup-project src/OrdinaryGeeks.Api
dotnet ef database update --connection $cs `
    --context GrillCookDbContext `
    --project src/OrdinaryGeeks.GrillCook `
    --startup-project src/OrdinaryGeeks.Api
dotnet ef database update --connection $cs `
    --context GroupNoteTakeDbContext `
    --project src/OrdinaryGeeks.GroupNoteTake `
    --startup-project src/OrdinaryGeeks.Api
dotnet ef database update --connection $cs `
    --context CasinoDbContext `
    --project src/OrdinaryGeeks.Casino `
    --startup-project src/OrdinaryGeeks.Api
dotnet ef database update --connection $cs `
    --context ShuffleUpDbContext `
    --project src/OrdinaryGeeks.ShuffleUp `
    --startup-project src/OrdinaryGeeks.Api
dotnet ef database update --connection $cs `
    --context GoalsDbContext `
    --project src/OrdinaryGeeks.Goals `
    --startup-project src/OrdinaryGeeks.Api
