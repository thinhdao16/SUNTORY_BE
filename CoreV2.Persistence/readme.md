## Generate

dotnet ef dbcontext scaffold 'server=14.225.220.56;port=15479;database=wayjet_system;user=way_root;password=YmhNWpppahN92AtJotFDoHnCoW38keDp' Pomelo.EntityFrameworkCore.MySql --project CoreV2.Persistence --namespace CoreV2.Domain.Entities --output-dir ../CoreV2.Domain/Entities --context-namespace CoreV2.Persistence.Contexts --context-dir Contexts --context DatabaseContext --force


## Optimize Database

dotnet ef dbcontext optimize --project CoreV2.Persistence -o CompileModels -c DatabaseContext