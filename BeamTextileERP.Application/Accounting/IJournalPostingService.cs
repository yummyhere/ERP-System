namespace BeamTextileERP.Application.Accounting;

public interface IJournalPostingService
{
    Task<long> PostAsync(
        string voucherNumber,
        DateTime voucherDate,
        string description,
        string sourceModule,
        long? sourceRecordId,
        IReadOnlyCollection<JournalLineRequest> lines,
        CancellationToken cancellationToken = default);
}
