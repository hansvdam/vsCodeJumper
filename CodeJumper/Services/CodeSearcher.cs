using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CodeJumper.Models;

namespace CodeJumper.Services
{
    public static class CodeSearcher
    {
        private static readonly HashSet<string> SkipDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "bin", "obj", ".vs", ".git", "node_modules", "packages", "TestResults",
            ".idea", ".gradle", "build", "__pycache__", ".nuget"
        };

        private static readonly HashSet<string> BinaryExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".dll", ".pdb", ".obj", ".o", ".so", ".dylib",
            ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".svg",
            ".zip", ".tar", ".gz", ".7z", ".rar",
            ".pdf", ".doc", ".docx", ".xls", ".xlsx",
            ".ttf", ".otf", ".woff", ".woff2", ".eot",
            ".mp3", ".mp4", ".avi", ".mov", ".wav",
            ".nupkg", ".vsix", ".snk", ".pfx"
        };

        public static Task<List<SearchResult>> SearchAsync(
            string solutionDir,
            string targetRegex,
            IReadOnlyList<Regex> excludePatterns,
            CancellationToken cancellationToken = default)
        {
            return Task.Run(() =>
            {
                var results = new ConcurrentBag<SearchResult>();
                Regex regex;
                try
                {
                    regex = new Regex(targetRegex, RegexOptions.Compiled);
                }
                catch (ArgumentException)
                {
                    return new List<SearchResult>();
                }

                var files = EnumerateSolutionFiles(solutionDir)
                    .Where(f => !excludePatterns.Any(ex => ex.IsMatch(f)))
                    .ToList();

                Parallel.ForEach(files, new ParallelOptions { CancellationToken = cancellationToken }, file =>
                {
                    try
                    {
                        string content = File.ReadAllText(file);
                        var matches = regex.Matches(content);

                        foreach (Match match in matches)
                        {
                            int lineNumber = CountLines(content, match.Index);
                            int lineStart = content.LastIndexOf('\n', Math.Max(match.Index - 1, 0)) + 1;
                            int lineEnd = content.IndexOf('\n', match.Index);
                            if (lineEnd < 0) lineEnd = content.Length;
                            string lineContent = content.Substring(lineStart, lineEnd - lineStart);

                            results.Add(new SearchResult(file, match.Index, lineNumber, match.Value, lineContent));
                        }
                    }
                    catch
                    {
                        // Skip unreadable files
                    }
                });

                return results.OrderBy(r => r.FilePath).ThenBy(r => r.LineNumber).ToList();
            }, cancellationToken);
        }

        private static int CountLines(string content, int upToIndex)
        {
            int count = 0;
            for (int i = 0; i < upToIndex && i < content.Length; i++)
            {
                if (content[i] == '\n')
                    count++;
            }
            return count;
        }

        private static IEnumerable<string> EnumerateSolutionFiles(string rootDir)
        {
            return EnumerateFilesRecursive(rootDir);
        }

        private static IEnumerable<string> EnumerateFilesRecursive(string directory)
        {
            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(directory);
            }
            catch
            {
                yield break;
            }

            foreach (var file in files)
            {
                var ext = Path.GetExtension(file);
                if (!BinaryExtensions.Contains(ext))
                    yield return file;
            }

            IEnumerable<string> subdirs;
            try
            {
                subdirs = Directory.EnumerateDirectories(directory);
            }
            catch
            {
                yield break;
            }

            foreach (var subdir in subdirs)
            {
                var dirName = Path.GetFileName(subdir);
                if (SkipDirectories.Contains(dirName))
                    continue;

                foreach (var file in EnumerateFilesRecursive(subdir))
                    yield return file;
            }
        }
    }
}
