var builder = DistributedApplication.CreateBuilder(args);

var sqlPassword = builder.AddParameter("sql-password", secret: true);
var sql = builder.AddSqlServer("sql", password: sqlPassword)
    .WithDataVolume()
    .AddDatabase("bibliotrack");

var keycloakPassword = builder.AddParameter("keycloak-admin-password", secret: true);
var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak:26.4")
    .WithHttpEndpoint(port: 8081, targetPort: 8080, name: "http")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", keycloakPassword)
    .WithArgs("start-dev", "--import-realm")
    .WithBindMount(Path.GetFullPath("../keycloak"), "/opt/keycloak/data/import", isReadOnly: true);

var apiService = builder.AddProject<Projects.BiblioTrack_ApiService>("apiservice")
    .WithReference(sql)
    .WaitFor(sql)
    .WithEnvironment("Authentication__Authority", "http://localhost:8081/realms/bibliotrack")
    .WithHttpHealthCheck("/health");

builder.AddProject<Projects.BiblioTrack_Web>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(apiService)
    .WithEnvironment("Authentication__Authority", "http://localhost:8081/realms/bibliotrack")
    .WaitFor(keycloak)
    .WaitFor(apiService);

builder.Build().Run();
