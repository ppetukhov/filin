namespace Release.Automation;

/// <summary>
/// Represents a Git commit message split into its hash, subject, and body.
/// </summary>
sealed record GitCommit(string Hash, string Subject, string Body);
