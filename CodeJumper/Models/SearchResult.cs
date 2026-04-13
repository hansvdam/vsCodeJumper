using System.IO;

namespace CodeJumper.Models
{
    public class SearchResult
    {
        public string FilePath { get; }
        public int Offset { get; }
        public int LineNumber { get; }
        public string MatchedText { get; }
        public string LineContent { get; }

        public string DisplayText => $"{Path.GetFileName(FilePath)}:{LineNumber + 1}  {LineContent.Trim()}";

        public SearchResult(string filePath, int offset, int lineNumber, string matchedText, string lineContent)
        {
            FilePath = filePath;
            Offset = offset;
            LineNumber = lineNumber;
            MatchedText = matchedText;
            LineContent = lineContent;
        }
    }
}
