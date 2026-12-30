using System;
using System.Collections.Generic;

namespace Cmp30HxAllInOne
{
    internal static class ConflictOpKind
    {
        public const string File = "file";
        public const string Dir = "dir";
        public const string Task = "task";
        public const string Service = "service";
        public const string Boot = "boot";
        public const string RegKey = "regkey";
        public const string RegValue = "regvalue";
        public const string BootFallback = "bootfallback";
    }

    internal sealed class ConflictCleanupOp
    {
        public string Kind = "";
        public string Scope = "H";       // H = normal filesystem, E = ESP-relative
        public string Hive = "";         // for registry operations
        public string Target = "";       // path / task or service name / boot slot / key
        public string Target2 = "";      // registry value name / backup boot fallback / task path
        public string Target3 = "";      // installed 40HX EFI path (bootfallback)
        public string Note = "";
    }

    internal sealed class ConflictArtifact
    {
        public string KindLabel = "";
        public string Description = "";
        public string Location = "";
        public bool DirectConflict;
        public bool PotentialConflict;
        public string ConflictNote = "";
        public readonly List<ConflictCleanupOp> Ops = new List<ConflictCleanupOp>();
    }

    internal sealed class ConflictComponent
    {
        public string Id = "";
        public string Family = "";
        public string Title = "";
        public string PresenceText = "";
        public string ConflictLevel = "none"; // direct / potential / none
        public string ConflictText = "";
        public string ConflictReason = "";
        public bool CleanSupported;
        public bool SelectedByDefault;
        public readonly List<ConflictArtifact> Artifacts = new List<ConflictArtifact>();
        public readonly List<string> Warnings = new List<string>();

        public bool HasDirectConflict
        {
            get
            {
                foreach (ConflictArtifact a in Artifacts) if (a.DirectConflict) return true;
                return false;
            }
        }

        public bool HasPotentialConflict
        {
            get
            {
                foreach (ConflictArtifact a in Artifacts) if (a.PotentialConflict) return true;
                return false;
            }
        }

        public bool HasOperations
        {
            get
            {
                foreach (ConflictArtifact a in Artifacts) if (a.Ops.Count > 0) return true;
                return false;
            }
        }

        public List<ConflictCleanupOp> AllOps()
        {
            List<ConflictCleanupOp> result = new List<ConflictCleanupOp>();
            foreach (ConflictArtifact a in Artifacts) result.AddRange(a.Ops);
            return result;
        }
    }

    internal sealed class ConflictScanReport
    {
        public DateTime ScannedAt;
        public bool ProjectInstalled;
        public string HardwareSummary = "";
        public readonly List<ConflictComponent> Components = new List<ConflictComponent>();
        public readonly List<string> Warnings = new List<string>();

        public bool HasFindings
        {
            get { return Components.Count > 0; }
        }
    }

    internal sealed class ConflictBackupInfo
    {
        public string Directory = "";
        public string Created = "";
        public readonly List<string> Components = new List<string>();
    }

    internal sealed class ConflictCleanupResult
    {
        public bool Success;
        public bool Restored;
        public string BackupDir = "";
        public string Summary = "";
        public int ComponentsCleaned;
        public int ItemsRemoved;
        public int ItemsFailed;
        public readonly List<string> Messages = new List<string>();
    }
}
