$ErrorActionPreference = 'Stop'
$cs = (dotnet user-secrets list --project src/OrdinaryGeeks.Api |
       Select-String '^ConnectionStrings:Default\s*=').Line -replace '^[^=]+=\s*',''
if (-not $cs) { throw "ConnectionStrings:Default not found" }
dotnet ef database update --connection $cs `
    --context TransformDbContext `
    --project src/OrdinaryGeeks.Transform `
    --startup-project src/OrdinaryGeeks.Api