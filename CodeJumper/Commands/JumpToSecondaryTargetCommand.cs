using System;
using CodeJumper.Models;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;
using Task = System.Threading.Tasks.Task;

namespace CodeJumper.Commands
{
    [Command(PackageIds.JumpToSecondaryTargetCommandId)]
    internal sealed class JumpToSecondaryTargetCommand : BaseCommand<JumpToSecondaryTargetCommand>
    {
        protected override async Task ExecuteAsync(OleMenuCmdEventArgs e)
        {
            await CodeJumperLogic.ExecuteAsync(JumpMode.Secondary);
        }
    }
}
