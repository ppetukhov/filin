using System.Collections.Immutable;

namespace Release.Automation;

/// <summary>
/// Parses the supported subset of MSBuild conditions that select target frameworks.
/// </summary>
static class TargetFrameworkCondition
{
    const string TargetFrameworkProperty = "$(TargetFramework)";

    /// <summary>
    /// Returns target frameworks matched by the condition. An empty array means the condition is absent and matches all target frameworks.
    /// </summary>
    public static ImmutableArray<string> Parse(string? condition)
    {
        if (string.IsNullOrWhiteSpace(condition))
        {
            return [];
        }

        var normalized = StripOuterParentheses(condition.Trim());
        var parts = SplitTopLevelOr(normalized);
        var targetFrameworks = ImmutableHashSet.CreateBuilder<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var part in parts)
        {
            var expression = StripOuterParentheses(part.Trim());
            var equalityIndex = expression.IndexOf("==", StringComparison.Ordinal);

            if (equalityIndex < 0)
            {
                throw CreateUnsupportedConditionException(condition);
            }

            var left = Unquote(expression[..equalityIndex].Trim());
            var right = Unquote(expression[(equalityIndex + 2)..].Trim());

            if (!string.Equals(left, TargetFrameworkProperty, StringComparison.OrdinalIgnoreCase)
                || right.Length == 0
                || right.Contains("$(", StringComparison.Ordinal))
            {
                throw CreateUnsupportedConditionException(condition);
            }

            _ = targetFrameworks.Add(right);
        }

        return [.. targetFrameworks];
    }

    public static ImmutableArray<string> Intersect(ImmutableArray<string> left, ImmutableArray<string> right)
    {
        if (left.IsEmpty)
        {
            return right;
        }

        if (right.IsEmpty)
        {
            return left;
        }

        return [.. left.Where(tfm => right.Contains(tfm, StringComparer.OrdinalIgnoreCase))];
    }

    static string StripOuterParentheses(string value)
    {
        var result = value;

        while (result.Length >= 2 && result[0] == '(' && result[^1] == ')' && IsWrappingParentheses(result))
        {
            result = result[1..^1].Trim();
        }

        return result;
    }

    static bool IsWrappingParentheses(string value)
    {
        var depth = 0;

        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '(')
            {
                depth++;
            }
            else if (value[i] == ')')
            {
                depth--;

                if (depth == 0 && i != value.Length - 1)
                {
                    return false;
                }
            }
        }

        return depth == 0;
    }

    static List<string> SplitTopLevelOr(string condition)
    {
        var parts = new List<string>();
        var start = 0;
        var depth = 0;

        for (var i = 0; i < condition.Length; i++)
        {
            var c = condition[i];

            if (c == '(')
            {
                depth++;
            }
            else if (c == ')')
            {
                depth--;
            }
            else if (depth == 0 && IsOrSeparator(condition, i))
            {
                parts.Add(condition[start..i]);
                i += 4; // skip " Or "
                start = i;
            }
        }

        parts.Add(condition[start..]);
        return parts;
    }

    static bool IsOrSeparator(string condition, int index)
    {
        const string separator = " Or ";

        return index + separator.Length <= condition.Length
            && string.Compare(condition, index, separator, 0, separator.Length, StringComparison.OrdinalIgnoreCase) == 0;
    }

    static string Unquote(string value) =>
        value.Length >= 2
        && ((value[0] == '\'' && value[^1] == '\'') || (value[0] == '"' && value[^1] == '"'))
            ? value[1..^1].Trim()
            : value;

    static InvalidDataException CreateUnsupportedConditionException(string condition) =>
        new($"Unsupported target framework condition '{condition}'. Use equality checks against '$(TargetFramework)', optionally joined with 'Or'.");
}
