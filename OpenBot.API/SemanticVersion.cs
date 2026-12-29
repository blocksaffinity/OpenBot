using System.Globalization;

namespace OpenBot.API;

/// <summary>A SemVer 2.0.0 version with precedence comparison.</summary>
public sealed class SemanticVersion : IComparable<SemanticVersion>, IEquatable<SemanticVersion>
{
    public static SemanticVersion ParseFromString(string version) => new(version);
    public uint Major { get; }
    public uint Minor { get; }
    public uint Patch { get; }
    /// <summary>Prerelease suffix including its leading hyphen, or empty for a stable version.</summary>
    public string Label { get; }

    public SemanticVersion(uint major, uint minor, uint patch, string? label = null)
    {
        Major = major; Minor = minor; Patch = patch;
        Label = string.IsNullOrEmpty(label) ? string.Empty : label[0] == '-' ? label : $"-{label}";
        if (Label.Length > 0 && !IsValidPrerelease(Label[1..]))
            throw new ArgumentException("Invalid semantic version prerelease label.", nameof(label));
    }

    public SemanticVersion(string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        string coreAndPre = version.Trim();
        int plus = coreAndPre.IndexOf('+');
        if (plus >= 0) coreAndPre = coreAndPre[..plus]; // Build metadata does not affect precedence.
        int dash = coreAndPre.IndexOf('-');
        string[] core = (dash < 0 ? coreAndPre : coreAndPre[..dash]).Split('.');
        if (core.Length != 3 || !uint.TryParse(core[0], NumberStyles.None, CultureInfo.InvariantCulture, out uint major)
            || !uint.TryParse(core[1], NumberStyles.None, CultureInfo.InvariantCulture, out uint minor)
            || !uint.TryParse(core[2], NumberStyles.None, CultureInfo.InvariantCulture, out uint patch)
            || (core.Any(part => part.Length > 1 && part[0] == '0')))
            throw new ArgumentException($"Invalid semantic version '{version}'. Expected major.minor.patch with optional prerelease/build metadata.", nameof(version));
        Major = major; Minor = minor; Patch = patch;
        Label = dash < 0 ? string.Empty : coreAndPre[dash..];
        if (Label.Length > 0 && !IsValidPrerelease(Label[1..]))
            throw new ArgumentException($"Invalid semantic version prerelease in '{version}'.", nameof(version));
    }

    private static bool IsValidPrerelease(string value) => value.Length > 0 && value.Split('.').All(id =>
        id.Length > 0 && id.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')
        && !(id.Length > 1 && id[0] == '0' && id.All(char.IsAsciiDigit)));

    public int CompareTo(SemanticVersion? other)
    {
        if (other is null) return 1;
        int cmp = Major.CompareTo(other.Major); if (cmp != 0) return cmp;
        cmp = Minor.CompareTo(other.Minor); if (cmp != 0) return cmp;
        cmp = Patch.CompareTo(other.Patch); if (cmp != 0) return cmp;
        if (Label.Length == 0 || other.Label.Length == 0)
            return Label.Length == other.Label.Length ? 0 : Label.Length == 0 ? 1 : -1;
        string[] left = Label[1..].Split('.'), right = other.Label[1..].Split('.');
        for (int i = 0; i < Math.Min(left.Length, right.Length); i++)
        {
            bool ln = uint.TryParse(left[i], out uint li), rn = uint.TryParse(right[i], out uint ri);
            cmp = ln && rn ? li.CompareTo(ri) : ln ? -1 : rn ? 1 : string.CompareOrdinal(left[i], right[i]);
            if (cmp != 0) return cmp;
        }
        return left.Length.CompareTo(right.Length);
    }

    public bool Equals(SemanticVersion? other) => other is not null && CompareTo(other) == 0;
    public override bool Equals(object? obj) => obj is SemanticVersion other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch, Label);
    public static bool operator <(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) < 0;
    public static bool operator >(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) > 0;
    public static bool operator <=(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) <= 0;
    public static bool operator >=(SemanticVersion left, SemanticVersion right) => left.CompareTo(right) >= 0;
    public override string ToString() => $"{Major}.{Minor}.{Patch}{Label}";
}
