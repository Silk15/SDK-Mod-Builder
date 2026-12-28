using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TriInspector;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace ThunderRoad.Mods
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

        public static readonly ConcurrentQueue<ProjectLink> PendingSyncs = new();
        public bool syncQueued;
        
        [Group("CsProj/Path")]
        [HideLabel]
        public string csProjPath;
        
        [ShowIf(nameof(linkState), LinkState.Linked)]
        [ReadOnly]
        [HideLabel]
        [Group("CsProj/Asmdef")]
        public string assemblyDefinitionPath;

        [EnumToggleButtons]
        [HideLabel]
        [Group("CsProj/Buttons")]
        [OnValueChanged(nameof(RefreshLinkState))]
        public LinkState linkState = LinkState.Unlinked;

        [ShowIf(nameof(linkState), LinkState.Linked)]
        [Group("Files")]
        [HideReferencePicker]
        public List<CsFile> csFiles = new();

        [ShowIf(nameof(linkState), LinkState.Linked)]
        [Group("Files")]
        [Tooltip("Use this to control what platform your scripts are compiled to. Editor is the default so that it's ignored when building mods.")]
        public List<string> includedPlatforms = new()
        {
            "Editor"
        };

        [HideInInspector]
        public Mod connectedMod;

        protected FileSystemWatcher folderWatcher;
        
        public string CsProjFolder => string.IsNullOrEmpty(csProjPath) ? string.Empty : Path.GetDirectoryName(csProjPath);
        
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
            EditorUtility.SetDirty(this);
        }

        [Group("CsProj/Asmdef")]
        [Button("Select Asmdef")]
        public void SelectAsmdef()
        {
            if (string.IsNullOrEmpty(assemblyDefinitionPath) || !File.Exists(assemblyDefinitionPath))
            {
                Debug.LogWarning($"[ProjectLink {name}] Asmdef not found at: {assemblyDefinitionPath}");
                return;
            }

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string relativePath = Path.GetRelativePath(projectRoot, assemblyDefinitionPath).Replace('\\', '/');
            UnityEngine.Object asmdef = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(relativePath);
            if (asmdef != null)
            {
                EditorGUIUtility.PingObject(asmdef);
                Selection.activeObject = asmdef;
            }
        }

        public void RefreshLinkState() => UpdateSubscriptionState(linkState, false);

        public void UpdateSubscriptionState(LinkState state, bool force)
        {
            int current = csFiles.Count;
            if (File.Exists(csProjPath) && state == LinkState.Linked && (force || folderWatcher == null))
            {
                CreateWatcher();
                EnsureUpdateHook();
                CollectAllCsFiles(CsProjFolder);
                SyncAllFiles();
            }

            if (state == LinkState.Unlinked && (force || folderWatcher != null))
            {
                RemoveWatcher();
                assemblyDefinitionPath = "";
                csFiles = new List<CsFile>();
            }
            
            Debug.Log($"{(connectedMod != null ? $"[{connectedMod.modName}][ProjectLink {name}]" : $"[ProjectLink {name}]")} Updated after recompilation to {state}! ({current} -> {csFiles.Count}) file{(csFiles.Count == 1 ? "" : "s")} linked.");
        }

        public void SetWatchersEnabled(bool enabled)
        {
            if (enabled && linkState == LinkState.Linked && folderWatcher == null && File.Exists(csProjPath))
            {
                CreateWatcher();
                EnsureUpdateHook();
            }

            if (folderWatcher != null)
                folderWatcher.EnableRaisingEvents = enabled;
        }

        public void CreateWatcher()
        {
            RemoveWatcher();
            if (string.IsNullOrEmpty(CsProjFolder) || !Directory.Exists(CsProjFolder)) return;

            folderWatcher = new FileSystemWatcher(CsProjFolder);
            folderWatcher.IncludeSubdirectories = true;
            folderWatcher.Filter = "*.*";
            folderWatcher.Created += FileCreated;
            folderWatcher.Changed += FileChanged;
            folderWatcher.Renamed += FileRenamed;
            folderWatcher.Deleted += FileDeleted;
            folderWatcher.EnableRaisingEvents = !ProjectLinkPause.Paused;
        }

        public void RemoveWatcher()
        {
            if (folderWatcher == null) return;
            try
            {
                folderWatcher.EnableRaisingEvents = false;
                folderWatcher.Created -= FileCreated;
                folderWatcher.Changed -= FileChanged;
                folderWatcher.Renamed -= FileRenamed;
                folderWatcher.Deleted -= FileDeleted;
                folderWatcher.Dispose();
            }
            catch (Exception)
            {
                
            }
            finally
            {
                folderWatcher = null;
            }
        }

        private void FileCreated(object sender, FileSystemEventArgs e) => TrySync();
        private void FileChanged(object sender, FileSystemEventArgs e) => TrySync();
        private void FileRenamed(object sender, RenamedEventArgs e)    => TrySync();
        private void FileDeleted(object sender, FileSystemEventArgs e) => TrySync();

        private void TrySync()
        {
            if (ProjectLinkPause.Paused || syncQueued) return;
            syncQueued = true;
            PendingSyncs.Enqueue(this);
        }

        private static void EnsureUpdateHook()
        {
            EditorApplication.update -= SyncPending;
            EditorApplication.update += SyncPending;
        }

        private static void SyncPending()
        {
            if (PendingSyncs.IsEmpty) return;
            while (PendingSyncs.TryDequeue(out ProjectLink link))
            {
                if (link == null) continue;
                link.syncQueued = false;
                if (!ProjectLinkPause.Paused && link.linkState == LinkState.Linked)
                    link.ForceSync();
            }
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
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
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
                        string filePath = Path.GetRelativePath(projectRoot, csFile.InternalPath).Replace('\\', '/');
                        AssetDatabase.ImportAsset(filePath);
                        break;
                    
                    case ImportRequirement.None:
                        break;
                }
            }

            (string assemblyName, string rootNamespace) info = GetAssemblyInfo();
            if (info.assemblyName != null)
            {
                if (assemblyDefinitionPath.IsNullOrEmptyOrWhitespace()) assemblyDefinitionPath = Path.GetDirectoryName(Path.Combine(projectRoot, AssetDatabase.GetAssetPath(this)));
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
            if (string.IsNullOrEmpty(pathRoot) || !Directory.Exists(pathRoot))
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
            string fullPath = Path.Combine(pathRoot, path.TrimStart('\\', '/'));
            string fullDirectory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(fullDirectory) && !Directory.Exists(fullDirectory))
                Directory.CreateDirectory(fullDirectory);
        }

        private static void BeforeAssemblyReload()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= BeforeAssemblyReload;
            EditorApplication.update -= SyncPending;
            while (PendingSyncs.TryDequeue(out ProjectLink link))
                if (link != null) link.syncQueued = false;

            RunOnAllProjectLinks(scriptSyncer => scriptSyncer.UpdateSubscriptionState(LinkState.Unlinked, true));
        }

        [DidReloadScripts]
        public static void AfterPostProcess()
        {
            EnsureUpdateHook();
            if (!ProjectLinkPause.Paused)
                RunOnAllProjectLinks(s => s.UpdateSubscriptionState(s.linkState, true));

            #pragma warning disable UDR0001
            AssemblyReloadEvents.beforeAssemblyReload -= BeforeAssemblyReload;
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