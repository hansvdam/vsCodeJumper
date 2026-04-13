using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CodeJumper.Models
{
    public class JumpTableConfig
    {
        public IReadOnlyList<JumpRule> Rules { get; }
        public IReadOnlyList<Regex> ExcludePatterns { get; }

        public JumpTableConfig(List<JumpRule> rules, List<Regex> excludePatterns)
        {
            Rules = rules.AsReadOnly();
            ExcludePatterns = excludePatterns.AsReadOnly();
        }
    }
}
