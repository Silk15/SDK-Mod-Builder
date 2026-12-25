using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TriInspector;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace ThunderRoad.Mods.Editor
{
    [CreateAssetMenu(menuName = "ThunderRoad/Mods/Project Link")]
    [DeclareFoldoutGroup("CsProj")]
    [DeclareBoxGroup("Files")]
    [DeclareHorizontalGroup("CsProj/Path")]
    [DeclareHorizontalGroup("CsProj/Buttons")]
    [DeclareHorizontalGroup("CsProj/Asmdef")]
    [DeclareHorizontalGroup("Platforms")]
    public class ProjectLink : ScriptableObject
    {
        private const string AssemblyDefinitionTemplate = @"
            {
                ""name"": ""{AssemblyName}"",
                ""rootNamespace"": ""{RootNamespace}"",
                ""references"": {References},
                ""includePlatforms"": [],
                ""excludePlatforms"": [],
                ""allowUnsafeCode"": false,
                ""overrideReferences"": false,
                ""precompiledReferences"": [],
                ""autoReferenced"": true,
                ""defineConstraints"": [],
                ""versionDefines"": [],
                ""noEngineReferences"": false
            }";
        
        [Group("CsProj/Path")]
        [HideLabel]
        public string csProjPath;
        
        [TriInspector.ShowIf(nameof(linkState), LinkState.Linked)]
        [ReadOnly]
        [HideLabel]
        [Group("CsProj/Asmdef")]
        public string assemblyDefinitionPath;

        [EnumToggleButtons]
        [HideLabel]
        [Group("CsProj/Buttons")]
        [OnValueChanged(nameof(RefreshLinkState))]
        public LinkState linkState = LinkState.Unlinked;

        [TriInspector.ShowIf(nameof(linkState), LinkState.Linked)]
        [Group("Files")]
        [HideReferencePicker]
        public List<CsFile> csFiles = new();

        [TriInspector.ShowIf(nameof(linkState), LinkState.Linked)]
        [Group("Files")]
        [Tooltip("Use this to control what platform your scripts are compiled to. Editor is the default so that it's ignored when building mods.")]
        public List<string> includedPlatforms = new()
        {
            "Editor"
        };

        [HideInInspector]
        public Mod connectedMod;

        protected FileSystemWatcher folderWatcher;
        
        public string CsProjFolder
        {
            get
            {
                string folderPath = csProjPath.Replace(Path.GetFileName(csProjPath), "");
                folderPath = folderPath.Substring(0, folderPath.Length - 1);
                return $@"{folderPath}";
            }
        }
        
        public static List<ProjectLink> GetAllLinks()
        {
            List<ProjectLink> links = new();
            foreach (string guid in AssetDatabase.FindAssets($"t:ProjectLink"))
            {
                if (AssetDatabase.LoadAssetAtPath<ProjectLink>(AssetDatabase.GUIDToAssetPath(guid)) is ProjectLink link)
                    links.Add(link);
            }
            return links;
        }

        [Group("CsProj/Path")]
        [Button("Select CsProj")]
        public void ChangePath()
        {
            string assetFolder = Path.GetDirectoryName(Path.Combine(Path.GetDirectoryName(Application.dataPath), AssetDatabase.GetAssetPath(this)));
            string newPath = EditorUtility.OpenFilePanel("Select csproj file...", assetFolder, "csproj");
            if (newPath.IsNullOrEmptyOrWhitespace()) return;
            csProjPath = newPath;
        }

        [Group("CsProj/Asmdef")]
        [Button("Select Asmdef")]
        public void SelectAsmdef() => File.Open(assemblyDefinitionPath, FileMode.Open);

        public void RefreshLinkState() => UpdateSubscriptionState(linkState, false);

        public void UpdateSubscriptionState(LinkState state, bool force)
        {
            int current = csFiles.Count;
            if (File.Exists(csProjPath) && state == LinkState.Linked && (force || folderWatcher == null))
            {
                folderWatcher = new FileSystemWatcher(CsProjFolder);
                folderWatcher.IncludeSubdirectories = true;
                folderWatcher.Filter = "*.*";
                folderWatcher.Created += FileCreated;
                folderWatcher.Changed += FileChanged;
                folderWatcher.Renamed += FileRenamed;
                folderWatcher.Deleted += FileDeleted;
                folderWatcher.EnableRaisingEvents = true;
                CollectAllCsFiles(CsProjFolder);
                SyncAllFiles();
            }

            if (state == LinkState.Unlinked && (force || folderWatcher != null))
            {
                try
                {
                    folderWatcher.EnableRaisingEvents = false;
                    folderWatcher.Created -= FileCreated;
                    folderWatcher.Changed -= FileChanged;
                    folderWatcher.Renamed -= FileRenamed;
                    folderWatcher.Deleted -= FileDeleted;
                    folderWatcher.Dispose();
                    folderWatcher = null;
                    assemblyDefinitionPath = "";
                    csFiles = new List<CsFile>();
                }
                catch (Exception)
                {
                    
                }
            }
            
            Debug.Log($"{(connectedMod != null ? $"[{connectedMod.modName}][ProjectLink {name}]" : $"[ProjectLink {name}]")} Updated after recompilation to {state}! ({current} -> {csFiles.Count}) file{(csFiles.Count == 1 ? "" : "s")} linked.");
        }

        public void SetWatchersEnabled(bool enabled)
        {
            if (folderWatcher != null) 
                folderWatcher.EnableRaisingEvents = enabled;
        }

        private void FileCreated(object sender, FileSystemEventArgs e) => RequestSync(true);
        private void FileChanged(object sender, FileSystemEventArgs e) => RequestSync(false);
        private void FileRenamed(object sender, RenamedEventArgs e)    => RequestSync(true);
        private void FileDeleted(object sender, FileSystemEventArgs e) => RequestSync(true);

        private void RequestSync(bool collectFirst)
        {
            if (ProjectLinkPause.Paused) return;

            if (collectFirst) CollectAllCsFiles(CsProjFolder);
            ForceSync();
        }

        public void ForceSync()
        {
            if (ProjectLinkPause.Paused) return;
            CollectAllCsFiles(CsProjFolder);
            SyncAllFiles();
        }
        
        private (string assemblyName, string rootNamespace) GetAssemblyInfo()
        {
            if (!File.Exists(csProjPath)) return (null, null);
            XDocument xmlDoc = XDocument.Load(csProjPath);
            XNamespace ns = xmlDoc.Root.GetDefaultNamespace();
            
            string assemblyName = xmlDoc.Root.Element(ns + "PropertyGroup")?.Element(ns + "AssemblyName")?.Value;
            string rootNamespace = xmlDoc.Root.Element(ns + "PropertyGroup")?.Element(ns + "RootNamespace")?.Value;
            return (assemblyName, rootNamespace);
        }

        private string GetAssemblyDefText((string assemblyName, string rootNamespace) info)
        {
            string references = "[";
            foreach (string assetGuid in AssetDatabase.FindAssets("t:AssemblyDefinitionAsset"))
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(assetGuid);
                if (!assetPath.Contains("ThunderRoad") && !assetPath.Contains("TriInspector")) continue;
                if (assetPath.Contains("Editor")) continue;
                if (references[^1] != '[') references += ",";
                references += $" \"GUID:{assetGuid}\"";
            }

            references += " ]";
            return AssemblyDefinitionTemplate.Replace("{AssemblyName}", info.assemblyName).Replace("{RootNamespace}", info.rootNamespace).Replace("{References}", references);
        }

        private void SyncAllFiles()
        {
            for (int i = csFiles.Count - 1; i >= 0; i--)
            {
                CsFile csFile = csFiles[i];
                EnsureCompleteLocalPathExists(csFile.InternalPath.Replace(csFile.localPath, ""), csFile.localPath);
                switch (csFile.Sync())
                {
                    case ImportRequirement.Delete:
                        csFiles.RemoveAt(i);
                        break;
                    
                    case ImportRequirement.Import:
                        string filePath = csFile.InternalPath.Substring(csFile.InternalPath.IndexOf("Assets"));
                        AssetDatabase.ImportAsset(filePath);
                        break;
                    
                    case ImportRequirement.None:
                        break;
                }
            }

            (string assemblyName, string rootNamespace) info = GetAssemblyInfo();
            if (info.assemblyName != null)
            {
                if (assemblyDefinitionPath.IsNullOrEmptyOrWhitespace()) assemblyDefinitionPath = Path.GetDirectoryName(Path.Combine(Path.GetDirectoryName(Application.dataPath), AssetDatabase.GetAssetPath(this)));
                if (assemblyDefinitionPath.Contains(".asmdef"))
                {
                    if (File.Exists(assemblyDefinitionPath)) File.Delete(assemblyDefinitionPath);
                    assemblyDefinitionPath = Path.GetDirectoryName(assemblyDefinitionPath);
                }

                assemblyDefinitionPath = Path.Combine(assemblyDefinitionPath, $"{info.assemblyName}.asmdef");
                string asmDefText = GetAssemblyDefText(info);
                
                string platformList = string.Join(", ", includedPlatforms.Select(s => $"\"{s}\""));
                string replacementLine = $"\"includePlatforms\": [{platformList}],";
                asmDefText = asmDefText.Replace("\"includePlatforms\": [],", replacementLine);
                File.WriteAllText(assemblyDefinitionPath, asmDefText);
            }

            AssetDatabase.Refresh();
        }

        public void CollectAllCsFiles(string pathRoot)
        {
            string assetFolder = Path.GetDirectoryName(Path.Combine(Path.GetDirectoryName(Application.dataPath), AssetDatabase.GetAssetPath(this)));
            csFiles = new List<CsFile>();
            if (!Directory.Exists(pathRoot))
            {
                Debug.LogWarning($"[Mods] Couldn't find directory: {pathRoot}");
                return;
            }
            
            string[] filePaths = Directory.GetFiles($@"{pathRoot}", "*.cs", SearchOption.AllDirectories);
            foreach (string filePath in filePaths)
            {
                string fileText = File.ReadAllText(filePath);
                if (fileText.Contains("assembly: global::"))
                    continue;

                if (fileText.Contains("assembly: AssemblyTitle"))
                    continue;

                csFiles.Add(new CsFile(pathRoot, assetFolder, filePath));
            }
        }

        private void EnsureCompleteLocalPathExists(string pathRoot, string path)
        {
            string[] pathParts = path.Split('\\');
            string enteredPath = pathRoot;
            for (int i = 0; i < pathParts.Length; i++)
            {
                if (i == pathParts.Length - 1) break;
                enteredPath = $"{enteredPath}\\{pathParts[i]}";
                if (!Directory.Exists(enteredPath)) Directory.CreateDirectory(enteredPath);
            }
        }

        private static void BeforeAssemblyReload()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= BeforeAssemblyReload;
            RunOnAllProjectLinks(scriptSyncer => scriptSyncer.UpdateSubscriptionState(LinkState.Unlinked, true));
        }

        [DidReloadScripts]
        public static void AfterPostProcess()
        {
            if (!ProjectLinkPause.Paused)
                RunOnAllProjectLinks(s => s.UpdateSubscriptionState(s.linkState, true));

            #pragma warning disable UDR0001
            AssemblyReloadEvents.beforeAssemblyReload += BeforeAssemblyReload;
            #pragma warning restore UDR0001
        }

        private static void RunOnAllProjectLinks(Action<ProjectLink> action)
        {
            foreach (string scriptSyncerGuid in AssetDatabase.FindAssets($"t:{typeof(ProjectLink).Name}"))
            {
                string scriptSyncerPath = AssetDatabase.GUIDToAssetPath(scriptSyncerGuid);
                if (AssetDatabase.LoadAssetAtPath<ProjectLink>(scriptSyncerPath) is ProjectLink projectLink) action?.Invoke(projectLink);
            }
        }
        
        public enum ImportRequirement
        {
            None,
            Import,
            Delete
        }

        public enum LinkState
        {
            Unlinked,
            Linked
        }
    }
}