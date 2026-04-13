using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using CodeJumper.Models;

namespace CodeJumper.Services
{
    public static class JumpTableParser
    {
        private const string Separator = " -> ";
        private const string ExcludePrefix = "!exclude ";

        private static JumpTableConfig _cachedConfig;
        private static DateTime _cachedModTime;
        private static string _cachedPath;
        private static readonly object _lock = new object();

        public static JumpTableConfig GetConfig(string solutionDirectory)
        {
            string filePath = FindJumpTableFile(solutionDirectory);
            if (filePath == null)
                return new JumpTableConfig(new List<JumpRule>(), new List<Regex>());

            lock (_lock)
            {
                var modTime = File.GetLastWriteTimeUtc(filePath);
                if (filePath == _cachedPath && modTime == _cachedModTime && _cachedConfig != null)
                    return _cachedConfig;

                string content = File.ReadAllText(filePath, Encoding.UTF8);
                var config = ParseJumpTable(content);

                _cachedPath = filePath;
                _cachedModTime = modTime;
                _cachedConfig = config;
                return config;
            }
        }

        private static string FindJumpTableFile(string solutionDirectory)
        {
            if (string.IsNullOrEmpty(solutionDirectory))
                return null;

            // Check solution directory first
            string path = Path.Combine(solutionDirectory, ".jumptable");
            if (File.Exists(path))
                return path;

            // Check immediate subdirectories (project roots within the solution)
            try
            {
                foreach (var dir in Directory.EnumerateDirectories(solutionDirectory))
                {
                    path = Path.Combine(dir, ".jumptable");
                    if (File.Exists(path))
                        return path;
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Skip inaccessible directories
            }

            return null;
        }

        public static JumpTableConfig ParseJumpTable(string content)
        {
            var rules = new List<JumpRule>();
            var excludePatterns = new List<Regex>();

            foreach (var rawLine in content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    continue;

                if (line.StartsWith(ExcludePrefix))
                {
                    var pattern = line.Substring(ExcludePrefix.Length).Trim();
                    if (!string.IsNullOrEmpty(pattern))
                    {
                        try
                        {
                            excludePatterns.Add(new Regex(pattern, RegexOptions.Compiled));
                        }
                        catch (ArgumentException)
                        {
                            // Invalid regex — skip
                        }
                    }
                    continue;
                }

                var parts = SplitWithLimit(line, Separator, 3);
                if (parts.Length < 2)
                    continue;

                var sourceRegex = parts[0];
                var targetTemplate = parts[1];
                var secondaryTargetTemplate = parts.Length > 2 && !string.IsNullOrWhiteSpace(parts[2])
                    ? parts[2]
                    : null;

                try
                {
                    rules.Add(new JumpRule(
                        new Regex(sourceRegex, RegexOptions.Compiled),
                        targetTemplate,
                        secondaryTargetTemplate));
                }
                catch (ArgumentException)
                {
                    // Invalid regex — skip
                }
            }

            return new JumpTableConfig(rules, excludePatterns);
        }

        public static string ResolveTargetRegex(JumpRule rule, string identifier, JumpMode mode)
        {
            string template;
            switch (mode)
            {
                case JumpMode.Primary:
                    template = rule.TargetTemplate;
                    break;
                case JumpMode.Secondary:
                    template = rule.SecondaryTargetTemplate;
                    break;
                default:
                    return null;
            }

            if (template == null)
                return null;

            var match = rule.SourcePattern.Match(identifier);
            if (!match.Success || match.Value != identifier)
                return null;

            var result = template.Replace("$0", match.Groups[0].Value);
            for (int i = 1; i <= match.Groups.Count - 1; i++)
            {
                if (match.Groups[i].Success)
                    result = result.Replace($"${i}", match.Groups[i].Value);
            }
            return result;
        }

        private static string[] SplitWithLimit(string input, string separator, int limit)
        {
            var parts = new List<string>();
            int startIndex = 0;

            while (parts.Count < limit - 1)
            {
                int index = input.IndexOf(separator, startIndex, StringComparison.Ordinal);
                if (index < 0)
                    break;

                parts.Add(input.Substring(startIndex, index - startIndex));
                startIndex = index + separator.Length;
            }

            parts.Add(input.Substring(startIndex));
            return parts.ToArray();
        }
    }
}
