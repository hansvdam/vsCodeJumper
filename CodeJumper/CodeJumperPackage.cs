using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Community.VisualStudio.Toolkit;
using Microsoft.VisualStudio.Shell;

namespace CodeJumper
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [InstalledProductRegistration(Vsix.Name, Vsix.Description, Vsix.Version)]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [Guid(PackageGuids.CodeJumperPackageString)]
    public sealed class CodeJumperPackage : ToolkitPackage
    {
        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await this.RegisterCommandsAsync();
        }
    }

    public static class Vsix
    {
        public const string Name = "Code Jumper";
        public const string Description = "Jump from an identifier to related code using regex-based rules defined in a .jumptable file.";
        public const string Version = "1.0.0";
    }

    public static class PackageGuids
    {
        public const string CodeJumperPackageString = "7A3E4BC4-4D2F-4B5A-9C3E-1F6D8A2B5C7E";
        public static readonly Guid CodeJumperPackage = new Guid(CodeJumperPackageString);

        public const string CodeJumperCmdSetString = "8B4F5DC6-3E1A-4C7D-B2F9-5A6E3D4C8B1F";
        public static readonly Guid CodeJumperCmdSet = new Guid(CodeJumperCmdSetString);
    }

    public static class PackageIds
    {
        public const int CodeJumperMenuGroup = 0x1020;
        public const int JumpToTargetCommandId = 0x0100;
        public const int JumpToSecondaryTargetCommandId = 0x0101;
    }
}
