using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace SaaS.Shared.Persistence;

public static class SharedRelationalTransactionExtensions
{
    public static async Task EnlistAsync(
        this DbContext dbContext,
        SharedRelationalTransaction transaction,
        CancellationToken cancellationToken)
    {
        var currentTransaction = dbContext.Database.CurrentTransaction;
        if (currentTransaction is not null)
        {
            if (ReferenceEquals(currentTransaction.GetDbTransaction(), transaction.Transaction))
            {
                return;
            }

            await currentTransaction.DisposeAsync();
        }

        var current = dbContext.Database.GetDbConnection();
        if (!ReferenceEquals(current, transaction.Connection))
        {
            if (current.State is not System.Data.ConnectionState.Closed)
            {
                throw new InvalidOperationException("A module context must be closed before joining a shared transaction.");
            }

            dbContext.Database.SetDbConnection(transaction.Connection, contextOwnsConnection: false);
        }

        await dbContext.Database.UseTransactionAsync(transaction.Transaction, cancellationToken);
    }
}
