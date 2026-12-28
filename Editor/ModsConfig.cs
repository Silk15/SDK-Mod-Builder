using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TriInspector;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace ThunderRoad.Mods
{
    [DeclareFoldoutGroup("Mods")]
    [DeclareFoldoutGroup("Customisation")]
    [DeclareHorizontalGroup("Customisation/horizontal")]
    [DeclareHorizontalGroup("path")]
    public class ModsConfig : ScriptableObject
    {
        public const string ConfigPath = "Assets/Personal/Mods/ModsConfig.asset";
        public const string DefaultModPath = "Assets/Personal/Mods";
        private static ModsConfig config;
        private bool pendingDefaultModCreation;
        
        [GroupNext("path")]
        [GUIColor(nameof(DirectoryColor))]
        public string modPath = "Assets/Personal/Mods";
        
        [GroupNext("Mods")]
        public List<Mod> mods = new();
        public Mod pinnedMod;

        [SerializeReference]
        public List<SubAssetReference> subAssetReferences = new();

        [ReadOnly]
        public List<AddressableAssetGroup> readonlyGroups = new();
        
        [GroupNext("Customisation")]
        public Mod defaultMod;
        public Color noLabelsColor = new(0.8f, 0.4f, 0.2f, 1.0f);

        [GroupNext("Customisation/horizontal")]
        public bool warnIfNoLabels = true;
        public bool drawSubAssets = true;
        public bool colorBackgrounds;
        
        public static ModsConfig Instance => config ?? LoadConfig();

        public static string ModPath
        {
            get
            {
                if (Directory.Exists(Instance.modPath))
                    return Instance.modPath;

                Debug.LogError($"[Mods] Path {Instance.modPath} not found! Default path will be used. Please ensure the directory you are trying to use exists.");
                return DefaultModPath;
            }
        }

        public static Color DirectoryColor() => Directory.Exists(Instance.modPath) ? Color.green : Color.red;

        public static void Validate() => Instance.OnValidate();
        
        [MenuItem("Tools/Mods/Convert (Asset Bundles -> Mods)", priority = -99)]
        public static void ConvertAssetBundlesToMods()
        {
            bool confirm = EditorUtility.DisplayDialog("Are you sure?", "This will convert every asset bundle in your project into a mod, moving them to \"Assets/Personal/Mods\". The regular Asset Bundle Builder window will still work but you won't be able to convert them back into bundles.", "Yes", "No");
            if (!confirm) return;

            List<string> modsConverted = new();
            string[] bundleGUIDs = AssetDatabase.FindAssets("t:AssetBundleGroup");
            foreach (string guid in bundleGUIDs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetBundleGroup group = AssetDatabase.LoadAssetAtPath<AssetBundleGroup>(path);
                if (group == null || group is Mod) continue;

                Mod mod = CreateNew(group.name);
                mod.folderName = group.folderName;
                mod.isDefault = group.isDefault;
                mod.addressableAssetGroups = group.addressableAssetGroups != null ? group.addressableAssetGroups.ToList() : new();
                mod.selected = group.selected;
                mod.exportAfterBuild = group.exportAfterBuild;
                mod.exportMode = group.exportMode;
                mod.zipCatalogFiles = group.zipCatalogFiles;
                mod.scriptBridges = group.scriptBridges != null ? group.scriptBridges.ToList() : new();
                mod.modName = group.modName;
                mod.modDescription = group.modDescription;
                mod.modAuthor = group.modAuthor;
                mod.modVersion = group.modVersion;
                mod.modThumbnail = group.modThumbnail;
                EditorUtility.SetDirty(mod);
                modsConverted.Add(mod.modName);
                AssetDatabase.DeleteAsset(path);
            }
            
            AssetDatabase.SaveAssets();
            Debug.Log($"[Mods] Converted {modsConverted.Count} Asset Bundles into Mods:\n -" + string.Join("\n -", modsConverted));
        }

        public static bool IsNameTaken(string name, out Mod mod)
        {
            for (int i = 0; i < Instance.mods.Count; i++)
            {
                if (Instance.mods[i] != null && Instance.mods[i].name == name)
                {
                    mod = Instance.mods[i];
                    return true;
                }
            }

            mod = null;
            return false;
        }

        public static Mod CreateNew(string name = "")
        {
            if (name == "") name = "New Mod";
            string newName = name;
            int identifier = 1;
            
            while (IsNameTaken(newName, out Mod _))
            {
                newName = name + identifier;
                identifier++;
            }
            
            if (!Directory.Exists(ModPath)) Directory.CreateDirectory(ModPath);
            string modFile = $"{ModPath}/{newName}.asset";
            Mod newMod = CreateInstance<Mod>();
            newMod.modName = newName;
            newMod.folderName = newName;
            newMod.addressableAssetGroups = new();

            AssetDatabase.CreateAsset(newMod, modFile);
            Instance.mods.Add(newMod);
            EditorUtility.SetDirty(Instance);
            AssetDatabase.SaveAssets();
            AddressablesGroupsWindow.TryRefresh();
            return newMod;
        }
            
        public static ModsConfig LoadConfig()
        {
            string directory = Path.GetDirectoryName(ConfigPath);
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);

            config = AssetDatabase.LoadAssetAtPath<ModsConfig>(ConfigPath);
            if (config == null)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:ModsConfig"))
                {
                    config = AssetDatabase.LoadAssetAtPath<ModsConfig>(AssetDatabase.GUIDToAssetPath(guid));
                    if (config != null) break;
                }
            }
            
            if (config == null)
            {
                config = CreateInstance<ModsConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
                AssetDatabase.SaveAssets();
            }
            
            return config;
        }

        public void OnValidate()
        {
            CheckDefaultMod(false);
            for (int i = mods.Count - 1; i >= 0; i--)
            {
                Mod mod = mods[i];
                if (mod == null)
                {
                    mods.RemoveAt(i);
                    continue;
                }
                
                mod.OnValidate();
                if (mod == defaultMod || mod.addressableAssetGroups == null || defaultMod == null || defaultMod.addressableAssetGroups == null) continue;
                for (int j = defaultMod.addressableAssetGroups.Count - 1; j >= 0; j--)
                {
                    AddressableAssetGroup group = defaultMod.addressableAssetGroups[j];
                    if (mod.addressableAssetGroups.Contains(group)) defaultMod.addressableAssetGroups.Remove(group);
                }
            }
            
            string[] guids = AssetDatabase.FindAssets("t:Mod");
            for (int i = 0; i < guids.Length; ++i)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                Mod mod = AssetDatabase.LoadAssetAtPath<Mod>(path);
                if (mod != null && !mods.Contains(mod)) mods.Add(mod);
            }
            
            subAssetReferences.Clear();
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException e)
                {
                    types = e.Types;
                }

                foreach (Type type in types)
                {
                    if (type == null || type.IsAbstract || !type.IsSubclassOf(typeof(SubAssetReference))) continue;
                    SubAssetReference subAssetReference = (SubAssetReference)Activator.CreateInstance(type);
                    subAssetReferences.Add(subAssetReference);
                }
            }
        }

        public void CheckDefaultMod(bool allowCreate = true)
        {
            if (defaultMod == null) defaultMod = GetMod("Default");
            if (defaultMod == null)
            {
                if (allowCreate)
                {
                    defaultMod = CreateNew("Default");
                }
                else if (!pendingDefaultModCreation)
                {
                    pendingDefaultModCreation = true;
                    EditorApplication.delayCall += CreateDefaultModDelayed;
                }
            }

            if (defaultMod == null) return;
            int index = mods.IndexOf(defaultMod);
            if (index > 0)
            {
                mods.RemoveAt(index);
                mods.Insert(0, defaultMod);
            }
            
            if (!mods.Contains(defaultMod)) mods.Insert(0, defaultMod);
        }

        private void CreateDefaultModDelayed()
        {
            pendingDefaultModCreation = false;
            if (this == null) return;
            CheckDefaultMod(true);
            EditorUtility.SetDirty(this);
        }

        public Mod GetMod(string name)
        {
            for (int i = 0; i < mods.Count; i++)
            {
                if (mods[i] != null && mods[i].name == name)
                    return mods[i];
            }

            return null;
        }

        public Mod GetDefaultMod()
        {
            CheckDefaultMod(true);
            return defaultMod;
        }
    }
}