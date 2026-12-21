var builder = DistributedApplication.CreateBuilder(args);

var nats = builder.AddNats("Nats");
builder.AddDotnetProject("aspirenatssample-serviceapp", "../Aspire.NatsSample.ServiceApp/Aspire.NatsSample.ServiceApp.csproj")
	.WithReference(nats)
	.WaitFor(nats);

builder.AddDotnetProject("aspirenatssample-clientapp", "../Aspire.NatsSample.ClientApp/Aspire.NatsSample.ClientApp.csproj")
	.WithReference(nats)
	.WaitFor(nats);

builder.Build().Run();
