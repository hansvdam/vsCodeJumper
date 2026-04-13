using System.Text.RegularExpressions;

namespace CodeJumper.Models
{
    public class JumpRule
    {
        public Regex SourcePattern { get; }
        public string TargetTemplate { get; }
        public string SecondaryTargetTemplate { get; }

        public JumpRule(Regex sourcePattern, string targetTemplate, string secondaryTargetTemplate = null)
        {
            SourcePattern = sourcePattern;
            TargetTemplate = targetTemplate;
            SecondaryTargetTemplate = secondaryTargetTemplate;
        }
    }
}
