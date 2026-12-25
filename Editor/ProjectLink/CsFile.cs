using System;
using System.IO;
using TriInspector;

namespace ThunderRoad.Mods.Editor
{
    [Serializable]
    [AutoLabelWidth]
    [DeclareBoxGroup("CsFile", HideTitle = true)]
    [DeclareHorizontalGroup("CsFile/Roots")]
    public class CsFile
    {
        [Group("CsFile/Roots")]
        [ReadOnly]
        public string externalPathRoot;

        [Group("CsFile/Roots")]
        [ReadOnly]
        public string internalPathRoot;

        [Group("CsFile")]
        [ReadOnly]
        public string localPath;

        protected FileSystemWatcher fileWatcher;

        public CsFile(string externalPathRoot, string internalPathRoot, string externalPath)
        {
            this.externalPathRoot = externalPathRoot;
            this.internalPathRoot = internalPathRoot;
            localPath = externalPath.Replace(externalPathRoot, "").Substring(1);
        }

        public string ExternalPath => @$"{externalPathRoot}\\{localPath}";
        public string InternalPath => @$"{internalPathRoot}\\{localPath}";

        public ProjectLink.ImportRequirement Sync()
        {
            if (!File.Exists(ExternalPath))
            {
                File.Delete(InternalPath);
                return ProjectLink.ImportRequirement.Delete;
            }

            if (File.Exists(InternalPath))
            {
                if (File.ReadAllText(ExternalPath).Equals(File.ReadAllText(InternalPath))) 
                    return ProjectLink.ImportRequirement.None;
                
                if (File.GetLastWriteTime(InternalPath) > File.GetLastWriteTime(ExternalPath))
                {
                    File.Delete(ExternalPath);
                    File.Copy(InternalPath, ExternalPath);
                }
                else
                {
                    File.Delete(InternalPath);
                    File.Copy(ExternalPath, InternalPath);
                }
            }
            
            else File.Copy(ExternalPath, InternalPath);
            return ProjectLink.ImportRequirement.Import;
        }
    }
}