using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CodeJumper.Models;
using CodeJumper.Services;
using CodeJumper.UI;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Operations;
using Microsoft.VisualStudio.Threading;

namespace CodeJumper.Commands
{
    public static class CodeJumperLogic
    {
        public static async Task ExecuteAsync(JumpMode mode)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            var docView = await VS.Documents.GetActiveDocumentViewAsync();
            if (docView?.TextView == null)
                return;

            var caretPosition = docView.TextView.Caret.Position.BufferPosition;
            string identifier = GetIdentifierAtPosition(docView, caretPosition);

            if (string.IsNullOrWhiteSpace(identifier))
            {
                await VS.StatusBar.ShowMessageAsync("Code Jumper: No identifier found under cursor");
                return;
            }

            string solutionDir = await GetSolutionDirectoryAsync();
            if (string.IsNullOrEmpty(solutionDir))
            {
                await VS.StatusBar.ShowMessageAsync("Code Jumper: No solution is open");
                return;
            }

            var config = JumpTableParser.GetConfig(solutionDir);
            if (config.Rules.Count == 0)
            {
                await VS.StatusBar.ShowMessageAsync("Code Jumper: No .jumptable file found or it contains no valid rules");
                return;
            }

            var targetRegexes = config.Rules
                .Select(r => JumpTableParser.ResolveTargetRegex(r, identifier, mode))
                .Where(t => t != null)
                .ToList();

            if (targetRegexes.Count == 0)
            {
                await VS.StatusBar.ShowMessageAsync($"Code Jumper: No rules match identifier: {identifier}");
                return;
            }

            await VS.StatusBar.ShowMessageAsync("Code Jumper: Searching...");

            var allResults = new List<SearchResult>();
            foreach (var regex in targetRegexes)
            {
                var results = await CodeSearcher.SearchAsync(solutionDir, regex, config.ExcludePatterns);
                allResults.AddRange(results);
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            if (allResults.Count == 0)
            {
                await VS.StatusBar.ShowMessageAsync($"Code Jumper: No matches found for: {identifier}");
            }
            else if (allResults.Count == 1)
            {
                await VS.StatusBar.ClearAsync();
                await NavigateToResultAsync(allResults[0]);
            }
            else
            {
                await VS.StatusBar.ClearAsync();
                ResultListWindow.Show(allResults, docView.TextView);
            }
        }

        private static string GetIdentifierAtPosition(DocumentView docView, SnapshotPoint position)
        {
            try
            {
                // Try using the text structure navigator for language-aware word detection
                var navigatorService = VS.GetMefServiceAsync<ITextStructureNavigatorSelectorService>().Result;
                if (navigatorService != null)
                {
                    var navigator = navigatorService.GetTextStructureNavigator(docView.TextView.TextBuffer);
                    var extent = navigator.GetExtentOfWord(position);
                    if (extent.IsSignificant)
                    {
                        var text = extent.Span.GetText();
                        if (IsValidIdentifier(text))
                            return text;
                    }
                }
            }
            catch
            {
                // Fall through to character scanning
            }

            // Fallback: character scanning
            return GetIdentifierByScanning(docView.TextView.TextSnapshot, position.Position);
        }

        private static string GetIdentifierByScanning(ITextSnapshot snapshot, int offset)
        {
            if (offset > snapshot.Length)
                return null;

            int start = offset;
            int end = offset;

            while (start > 0 && IsIdentifierChar(snapshot[start - 1]))
                start--;

            while (end < snapshot.Length && IsIdentifierChar(snapshot[end]))
                end++;

            if (start == end)
                return null;

            return snapshot.GetText(start, end - start);
        }

        private static bool IsIdentifierChar(char c) => char.IsLetterOrDigit(c) || c == '_';

        private static bool IsValidIdentifier(string text)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            foreach (char c in text)
            {
                if (!IsIdentifierChar(c))
                    return false;
            }
            return true;
        }

        public static async Task NavigateToResultAsync(SearchResult result)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

            var view = await VS.Documents.OpenViaProjectAsync(result.FilePath);
            if (view?.TextView == null)
            {
                // Fallback: open directly if not part of a project
                view = await VS.Documents.OpenAsync(result.FilePath);
            }

            if (view?.TextView != null)
            {
                var snapshot = view.TextView.TextSnapshot;
                if (result.Offset < snapshot.Length)
                {
                    var point = new SnapshotPoint(snapshot, result.Offset);
                    view.TextView.Caret.MoveTo(point);
                    view.TextView.ViewScroller.EnsureSpanVisible(
                        new SnapshotSpan(point, 0),
                        EnsureSpanVisibleOptions.AlwaysCenter);
                    view.TextView.VisualElement.Focus();
                }
            }
        }

        private static async Task<string> GetSolutionDirectoryAsync()
        {
            var solution = await VS.Solutions.GetCurrentSolutionAsync();
            if (solution != null && !string.IsNullOrEmpty(solution.FullPath))
            {
                return Path.GetDirectoryName(solution.FullPath);
            }

            // Fallback: try to get directory from the active document
            var docView = await VS.Documents.GetActiveDocumentViewAsync();
            if (docView?.FilePath != null)
            {
                var dir = Path.GetDirectoryName(docView.FilePath);
                // Walk up looking for .jumptable
                while (dir != null)
                {
                    if (File.Exists(Path.Combine(dir, ".jumptable")))
                        return dir;
                    dir = Path.GetDirectoryName(dir);
                }
            }

            return null;
        }
    }
}
