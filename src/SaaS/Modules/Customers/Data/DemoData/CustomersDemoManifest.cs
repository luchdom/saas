using System.Collections.Immutable;

namespace SaaS.Modules.Customers.Data.DemoData;

public sealed record CustomersDemoManifest(ImmutableArray<PublishedDemoCustomer> Customers);
