import { asUtc, dateOnly, fromIsoDate, humanize, toIsoDate } from './format';

describe('format helpers', () => {
  it('humanizes enum names', () => {
    expect(humanize('InApproval')).toBe('In approval');
    expect(humanize('PremiumEconomy')).toBe('Premium economy');
    expect(humanize(null)).toBe('');
  });

  it('formats a local date without timezone shifts', () => {
    expect(toIsoDate(new Date(2026, 11, 20))).toBe('2026-12-20');
    expect(toIsoDate(new Date(2026, 0, 5))).toBe('2026-01-05');
  });

  it('parses an ISO date back to the same local day', () => {
    const date = fromIsoDate('2026-12-20T00:00:00');
    expect([date.getFullYear(), date.getMonth(), date.getDate()]).toEqual([2026, 11, 20]);
    expect(dateOnly('2026-12-20T08:30:00')).toBe('2026-12-20');
  });

  it('marks server timestamps as UTC exactly once', () => {
    expect(asUtc('2026-11-26T09:00:00')).toBe('2026-11-26T09:00:00Z');
    expect(asUtc('2026-11-26T09:00:00Z')).toBe('2026-11-26T09:00:00Z');
    expect(asUtc('2026-11-26T09:00:00+05:30')).toBe('2026-11-26T09:00:00+05:30');
    expect(asUtc(null)).toBeNull();
  });
});