using BeamTextileERP.Application.Accounting;
using BeamTextileERP.Domain.Accounting;
using BeamTextileERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeamTextileERP.Infrastructure.Accounting;

public sealed class JournalPostingService : IJournalPostingService
{
    private readonly BeamDbContext _db;

    public JournalPostingService(BeamDbContext db) => _db = db;

    public async Task<long> PostAsync(
        string voucherNumber,
        DateTime voucherDate,
        string description,
        string sourceModule,
        long? sourceRecordId,
        IReadOnlyCollection<JournalLineRequest> lines,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(voucherNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        if (lines.Count == 0)
        {
            throw new InvalidOperationException("A journal voucher must contain at least one line.");
        }

        var totalDebit = lines.Sum(x => x.Debit);
        var totalCredit = lines.Sum(x => x.Credit);
        if (totalDebit != totalCredit)
        {
            throw new InvalidOperationException($"Unbalanced journal: debits {totalDebit:N4}, credits {totalCredit:N4}.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        if (await _db.JournalVouchers.AnyAsync(x => x.VoucherNumber == voucherNumber, cancellationToken))
        {
            throw new InvalidOperationException($"Voucher number '{voucherNumber}' already exists.");
        }

        var accountIds = lines.Select(x => x.AccountId).Distinct().ToArray();
        var existingAccountCount = await _db.Accounts
            .CountAsync(x => accountIds.Contains(x.Id) && x.IsActive && x.IsPostingAccount, cancellationToken);
        if (existingAccountCount != accountIds.Length)
        {
            throw new InvalidOperationException("One or more journal accounts are inactive or are not posting accounts.");
        }

        var voucher = new JournalVoucher
        {
            VoucherNumber = voucherNumber,
            VoucherDate = voucherDate,
            Description = description,
            SourceModule = sourceModule,
            SourceRecordId = sourceRecordId,
            Status = VoucherStatus.Posted
        };

        foreach (var line in lines)
        {
            if (line.Debit < 0 || line.Credit < 0)
            {
                throw new InvalidOperationException("Journal line debit and credit values must not be negative.");
            }
            if (line.Debit != 0 && line.Credit != 0)
            {
                throw new InvalidOperationException("A journal line cannot contain both debit and credit values.");
            }
            voucher.Lines.Add(new JournalVoucherLine
            {
                AccountId = line.AccountId,
                Debit = line.Debit,
                Credit = line.Credit,
                Description = line.Description
            });
        }

        _db.JournalVouchers.Add(voucher);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return voucher.Id;
    }
}
