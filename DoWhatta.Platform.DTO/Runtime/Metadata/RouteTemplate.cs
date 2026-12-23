using System.Text.RegularExpressions;

namespace DoWhatta.Platform.DTO.Runtime.Metadata
{
    /// <summary>
    /// A page route that may carry parameters in braces, e.g. <c>partner-tasks/{id}</c>. Used by the publish validator
    /// (is the template well formed, do two pages collide) and by the runtime (may the user open <c>partner-tasks/12</c>).
    /// A route without braces is a template with no parameters and only matches itself, so existing routes behave as before.
    /// </summary>
    public sealed class RouteTemplate
    {
        private static readonly Regex Param = new(@"^\{([A-Za-z_][A-Za-z0-9_]*)\}$", RegexOptions.Compiled);

        private readonly string[] _segments;

        private RouteTemplate(string[] segments, List<string> parameters)
        {
            _segments = segments;
            Parameters = parameters;
        }

        /// <summary>Parameter names in order of appearance. Empty for a plain route.</summary>
        public IReadOnlyList<string> Parameters { get; }

        public bool HasParameters => Parameters.Count > 0;

        /// <summary>
        /// Parses a route. Returns null and sets <paramref name="error"/> when a segment mixes text with braces
        /// (<c>task-{id}</c>), a parameter name is invalid, or a name is used twice.
        /// </summary>
        public static RouteTemplate? TryParse(string? route, out string? error)
        {
            error = null;
            var segments = (route ?? string.Empty).Trim().Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            var names = new List<string>();
            foreach (var s in segments)
            {
                if (!s.Contains('{') && !s.Contains('}')) continue;
                var m = Param.Match(s);
                if (!m.Success) { error = $"Segment '{s}' is not a valid parameter; use a whole segment like {{id}}."; return null; }
                if (names.Contains(m.Groups[1].Value, StringComparer.OrdinalIgnoreCase)) { error = $"Parameter '{m.Groups[1].Value}' is used twice."; return null; }
                names.Add(m.Groups[1].Value);
            }
            return new RouteTemplate(segments, names);
        }

        /// <summary>The route with every parameter name replaced by <c>{}</c>, so <c>a/{id}</c> and <c>a/{taskId}</c> compare equal.</summary>
        public string Shape => string.Join('/', _segments.Select(s => s.StartsWith('{') ? "{}" : s.ToLowerInvariant()));

        /// <summary>True when <paramref name="route"/> is this template filled in (literal segments compare case-insensitively).</summary>
        public bool Matches(string? route) => TryMatch(route, out _);

        /// <summary>Matches a concrete route and returns the values by parameter name (URL-decoded).</summary>
        public bool TryMatch(string? route, out Dictionary<string, string> values)
        {
            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var parts = (route ?? string.Empty).Trim().Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != _segments.Length) return false;
            var p = 0;
            for (var i = 0; i < parts.Length; i++)
            {
                if (_segments[i].StartsWith('{'))
                    values[Parameters[p++]] = Uri.UnescapeDataString(parts[i]);
                else if (!string.Equals(_segments[i], parts[i], StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }
    }
}
