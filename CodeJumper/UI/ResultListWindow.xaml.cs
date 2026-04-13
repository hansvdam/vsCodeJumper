using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CodeJumper.Commands;
using CodeJumper.Models;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text.Editor;

namespace CodeJumper.UI
{
    public partial class ResultListWindow : Window
    {
        private readonly List<SearchResult> _results;

        private ResultListWindow(List<SearchResult> results, string title)
        {
            _results = results;
            InitializeComponent();

            TitleText.Text = title;

            foreach (var result in results)
            {
                ResultList.Items.Add(result.DisplayText);
            }

            if (ResultList.Items.Count > 0)
            {
                ResultList.SelectedIndex = 0;
            }
        }

        public static void Show(List<SearchResult> results, ITextView textView)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            var window = new ResultListWindow(results, $"Code Jumper: {results.Count} matches");

            // Position near the caret if possible
            try
            {
                if (textView is IWpfTextView wpfView)
                {
                    var caretLine = wpfView.Caret.ContainingTextViewLine;
                    var bounds = caretLine.GetCharacterBounds(wpfView.Caret.Position.BufferPosition);
                    var point = wpfView.VisualElement.PointToScreen(new Point(bounds.Left, bounds.Bottom));
                    window.Left = point.X;
                    window.Top = point.Y + 4;
                }
            }
            catch
            {
                // Fall back to center of screen
                window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            window.Show();

            // Focus the list so keyboard navigation works immediately
            window.ResultList.Focus();
        }

        private void OnDeactivated(object sender, EventArgs e)
        {
            Close();
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        }

        private void OnListPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter || e.Key == Key.Return)
            {
                e.Handled = true;
                NavigateToSelected();
            }
        }

        private void OnItemDoubleClick(object sender, MouseButtonEventArgs e)
        {
            NavigateToSelected();
        }

        private void NavigateToSelected()
        {
            int index = ResultList.SelectedIndex;
            if (index < 0 || index >= _results.Count)
                return;

            var result = _results[index];
            Close();

            _ = ThreadHelper.JoinableTaskFactory.RunAsync(async () =>
            {
                await CodeJumperLogic.NavigateToResultAsync(result);
            });
        }
    }
}
