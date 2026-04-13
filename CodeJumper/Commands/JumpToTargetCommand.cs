using System;
using CodeJumper.Models;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;
using Task = System.Threading.Tasks.Task;

namespace CodeJumper.Commands
{
    [Command(PackageIds.JumpToTargetCommandId)]
    internal sealed class JumpToTargetCommand : BaseCommand<JumpToTargetCommand>
    {
        protected override async Task ExecuteAsync(OleMenuCmdEventArgs e)
        {
            await CodeJumperLogic.ExecuteAsync(JumpMode.Primary);
        }
    }
}
