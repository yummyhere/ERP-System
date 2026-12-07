namespace BeamTextileERP.Application.Accounting;

public sealed record JournalLineRequest(long AccountId, decimal Debit, decimal Credit, string? Description = null);
