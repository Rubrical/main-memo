using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MainMemo.Core.Data;

public static class TransactionExtensions
{
    private const int MaxAttempts = 3;

    /// <summary>
    /// Executa o trabalho em uma transação, com até 3 tentativas (OP-03). Uma corrida em índice único também
    /// repete, e na segunda vez o item já é encontrado. Chamadas aninhadas usam a transação já aberta.
    /// </summary>
    public static async Task<T> InTransaction<T>(this MemoDb db, Func<Task<T>> work)
    {
        if (db.Database.CurrentTransaction is not null) return await work();

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await db.RunOnce(work);
            }
            catch (DbUpdateException error) when (attempt < MaxAttempts && IsUniqueViolation(error))
            {
                // Outra requisição gravou primeiro: tenta de novo.
            }
        }
    }

    private static Task<T> RunOnce<T>(this MemoDb db, Func<Task<T>> work) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();

            var result = await work();

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return result;
        });

    private static bool IsUniqueViolation(DbUpdateException error) =>
        error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
