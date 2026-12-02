namespace DuckTrace
{
    internal enum EDiagnosticStatus
    {
        New,
        Existing
    }

    internal sealed class DiagnosticComparison
    {
        public IReadOnlyList<EDiagnosticStatus> Statuses { get; }
        public IReadOnlyList<DiagnosticRecord> Resolved { get; }
        public int NewCount { get; }
        public int ExistingCount { get; }

        private DiagnosticComparison(IReadOnlyList<EDiagnosticStatus> statuses, IReadOnlyList<DiagnosticRecord> resolved)
        {
            Statuses = statuses;
            Resolved = resolved;
            NewCount = statuses.Count(status => status == EDiagnosticStatus.New);
            ExistingCount = statuses.Count - NewCount;
        }

        // 같은 지문이 여러 개면 개수만큼만 기존 위반으로 인정하고 초과분은 신규로 본다.
        public static DiagnosticComparison Compare(IReadOnlyList<DiagnosticRecord> baseline, IReadOnlyList<DiagnosticRecord> current)
        {
            Dictionary<string, Queue<DiagnosticRecord>> remaining = new Dictionary<string, Queue<DiagnosticRecord>>();
            foreach (DiagnosticRecord record in baseline)
            {
                Queue<DiagnosticRecord>? queueOrNull;
                if (!remaining.TryGetValue(record.Fingerprint, out queueOrNull))
                {
                    queueOrNull = new Queue<DiagnosticRecord>();
                    remaining[record.Fingerprint] = queueOrNull;
                }
                queueOrNull.Enqueue(record);
            }

            List<EDiagnosticStatus> statuses = new List<EDiagnosticStatus>();
            foreach (DiagnosticRecord record in current)
            {
                Queue<DiagnosticRecord>? queueOrNull;
                if (remaining.TryGetValue(record.Fingerprint, out queueOrNull) && queueOrNull.Count > 0)
                {
                    queueOrNull.Dequeue();
                    statuses.Add(EDiagnosticStatus.Existing);
                }
                else
                {
                    statuses.Add(EDiagnosticStatus.New);
                }
            }

            List<DiagnosticRecord> resolved = new List<DiagnosticRecord>();
            foreach (Queue<DiagnosticRecord> queue in remaining.Values)
            {
                resolved.AddRange(queue);
            }
            return new DiagnosticComparison(statuses, resolved);
        }
    }
}
