using System.Data.Common;

namespace SaaS.Shared.Persistence;

public sealed record SharedRelationalTransaction(DbConnection Connection, DbTransaction Transaction);
