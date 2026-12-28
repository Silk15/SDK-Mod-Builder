using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using TriInspector.Utilities;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.IMGUI.Controls;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

using Debug = UnityEngine.Debug;

namespace ThunderRoad.Mods
{
    public class ModBuilderWindow : EditorWindow
    {
        public static Texture2D VerticalDots => EditorGUIUtility.FindTexture("d__Menu");
        public static Texture2D PlusMore => EditorGUIUtility.FindTexture("d_Toolbar Plus More");
        
        public ModsConfig config;
        public Vector2 scrollPosition;

        public SearchField searchField;
        public string search;

        public bool hidePrivateMods;
        public string gameExePath;
        public bool clearCache;
        public bool autoSave;
        public bool runGameAfterBuild;
        public bool checkBeforeBuilding;
        public string runGameArguments;
        public bool cleanDestination = true;

        [MenuItem("Tools/Mods/Mod Builder (SDK)")]
        public static void ShowWindow()
        {
            ModBuilderWindow window = GetWindow<ModBuilderWindow>("Mod Builder (SDK)");
            window.minSize = new Vector2(350, 400);
            window.Show();
        }

        public void OnEnable()
        {
            config = ModsConfig.Instance;
            searchField = new SearchField();
            gameExePath = EditorPrefs.GetString("TRAB.GameExePath");
            clearCache = EditorPrefs.GetBool("TRAB.ClearCache");
            autoSave = EditorPrefs.GetBool("TRMB.AutoSave");
            checkBeforeBuilding = EditorPrefs.GetBool("TRMB.CheckBeforeBuilding");
            runGameAfterBuild = EditorPrefs.GetBool("TRAB.RunGameAfterBuild");
            cleanDestination = EditorPrefs.GetBool("TRAB.CleanDestination");
            runGameArguments = EditorPrefs.GetString("TRAB.RunGameArguments");
            hidePrivateMods = EditorPrefs.GetBool("TRAB.HidePrivateMods");
        }

        public void OnGUI()
        {
            DrawToolbar();
            DrawScroll();

            GUI.backgroundColor = Color.white;
            DrawBottomMenu();
        }

        public void DrawToolbar()
        {
            using (new GUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Expand All", EditorStyles.toolbarButton, GUILayout.MinWidth(100f)))
                {
                    foreach (Mod mod in config.mods)
                    {
                        if (mod == null) continue;
                        mod.modFoldedOut = true;
                        EditorUtility.SetDirty(mod);
                    }
                    
                    AssetDatabase.SaveAssets();
                }

                if (GUILayout.Button("Collapse All", EditorStyles.toolbarButton, GUILayout.MinWidth(100f)))
                {
                    foreach (Mod mod in config.mods)
                    {
                        if (mod == null) continue;
                        mod.modFoldedOut = false;
                        EditorUtility.SetDirty(mod);
                    }
                    
                    AssetDatabase.SaveAssets();
                }

                using (EditorGUI.ChangeCheckScope changeCheck = new())
                {
                    config.colorBackgrounds = EditorGUILayout.ToggleLeft(new GUIContent("Color Backgrounds", "Adds color to everything, makes it easier on the eyes but can be distracting."), config.colorBackgrounds, GUILayout.MinWidth(10));
                    if (changeCheck.changed) EditorUtility.SetDirty(config);
                }

                using (EditorGUI.ChangeCheckScope changeCheck = new())
                {
                    autoSave = EditorGUILayout.ToggleLeft(new GUIContent("Auto Save", "Enables auto-saving for everything you change in the Mod Builder."), autoSave, GUILayout.MinWidth(10));
                    if (changeCheck.changed) EditorPrefs.SetBool("TRMB.AutoSave", autoSave);
                }

                using (EditorGUI.ChangeCheckScope changeCheck = new())
                {
                    checkBeforeBuilding = EditorGUILayout.ToggleLeft(new GUIContent("Check Before Building", "Enables an optional prompt to confirm you want to build the selected mods. If this is disabled, your mods will instantly build when you press the button."), checkBeforeBuilding, GUILayout.MinWidth(10));
                    if (changeCheck.changed) EditorPrefs.SetBool("TRMB.CheckBeforeBuilding", checkBeforeBuilding);
                }

                using (EditorGUI.ChangeCheckScope changeCheck = new())
                {
                    hidePrivateMods = EditorGUILayout.ToggleLeft(new GUIContent("Hide Private Mods", "Allows you to mark mods as private/WIP."), hidePrivateMods, GUILayout.MinWidth(10));
                    if (changeCheck.changed) EditorPrefs.SetBool("TRAB.HidePrivateMods", hidePrivateMods);
                }

                search = searchField.OnToolbarGUI(search);
            }
        }

        public void DrawScroll()
        {
            if (config.mods.Count == 0)
            {
                EditorGUILayout.LabelField("No Mod assets found! Use \"Tools/Mods/Convert (Asset Bundles -> Mods)\" to update your Asset Bundle Groups.");
                return;
            }

            if (config.pinnedMod != null)
                DrawMod(config.pinnedMod);
            
            using (GUILayout.ScrollViewScope scrollViewScope = new(scrollPosition, true, true, GUILayout.ExpandHeight(true)))
            {
                scrollPosition = scrollViewScope.scrollPosition;
                foreach (Mod mod in config.mods)
                {
                    if (mod == null || (mod.isPrivateMod && hidePrivateMods) || (config.pinnedMod != null && config.pinnedMod == mod)) continue;
                    DrawMod(mod);
                }
            }
        }

        public void DrawMod(Mod mod)
        {
            if (mod == null || mod.name == "Default" || !MatchesSearch(mod.name)) return;
            if (config.colorBackgrounds) GUI.backgroundColor = mod.Color == Color.clear ? Color.white : mod.Color;
            using (EditorGUILayout.VerticalScope verticalScope = new("helpbox"))
            {
                Event evt = Event.current;
                if (verticalScope.rect.Contains(evt.mousePosition) && evt.type == EventType.MouseDown && evt.button == 1)
                {
                    GenericMenu genericMenu = new();
                    bool pinned = config.pinnedMod != null && config.pinnedMod == mod;
                    genericMenu.AddItem(new(pinned ? "Unpin" : "Pin"), false, () =>
                    {
                        config.pinnedMod = pinned ? null : mod;
                        EditorUtility.SetDirty(config);
                        if (autoSave) AssetDatabase.SaveAssets();
                    });
                    
                    genericMenu.ShowAsContext();
                    evt.Use();
                }
                
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUIStyle menuButtonStyle = new(GUIStyle.none)
                    {
                        alignment = TextAnchor.MiddleCenter
                    };

                    Rect menuRect = GUILayoutUtility.GetRect(new GUIContent(VerticalDots), menuButtonStyle, GUILayout.Width(16f), GUILayout.Height(EditorGUIUtility.singleLineHeight));
                    if (GUI.Button(menuRect, new GUIContent(VerticalDots), menuButtonStyle))
                    {
                        GenericMenu menu = new();
                        menu.AddItem(new GUIContent("Rename Folder"), false, () => mod.RenameFolder());
                        menu.AddSeparator("");
                        menu.AddItem(new GUIContent("Remove"), false, () =>
                        {
                            bool sure = EditorUtility.DisplayDialog("Are You Sure?", "Are you sure you would like to delete this mod? This will not delete your Addressables or Jsons.", "Yes", "No");
                            if (!sure) return;

                            if (config.pinnedMod == mod) config.pinnedMod = null;
                            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(mod));
                            AssetDatabase.Refresh();
                            ModsConfig.Validate();
                        });

                        menu.ShowAsContext();
                    }
                    
                    mod.modFoldedOut = EditorGUILayout.Foldout(mod.modFoldedOut, new GUIContent(mod.modName, config.pinnedMod == mod ? EditorGUIUtility.IconContent("pinned").image : null, tooltip: config.pinnedMod == mod ? $"{mod.modName} (Pinned)" : mod.modName), true, EditorStyles.foldout);

                    GUILayout.FlexibleSpace();
                    int groupCount = mod.addressableAssetGroups != null ? mod.addressableAssetGroups.Count : 0;
                    if (groupCount > 0)
                    {
                        Rect addressableRect = GUILayoutUtility.GetRect(135f, EditorGUIUtility.singleLineHeight);
                        EditorGUI.LabelField(addressableRect, $"{groupCount} Addressable Group{(groupCount == 1 ? "" : "s")}", EditorStyles.label);
                    }
                    
                    if (config.colorBackgrounds)
                    {
                        Rect colorRect = GUILayoutUtility.GetRect(EditorGUIUtility.singleLineHeight, EditorGUIUtility.singleLineHeight, GUILayout.Width(EditorGUIUtility.singleLineHeight));
                        using (EditorGUI.ChangeCheckScope changeCheck = new())
                        {
                            Color newColor = EditorGUI.ColorField(colorRect, GUIContent.none, mod.Color, false, true, false);
                            if (changeCheck.changed)
                            {
                                mod.Color = newColor;
                                EditorUtility.SetDirty(mod);
                            }
                        }
                    }

                    if (!mod.modFoldedOut)
                    {
                        GUI.backgroundColor = Color.white;
                        return;
                    }
                }

                using (new TriGuiHelper.GuiColorScope(Color.white))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (EditorGUI.ChangeCheckScope changeCheckScope = new())
                        {
                            DrawBar(false);
                            mod.selected = EditorGUILayout.ToggleLeft(new GUIContent("Build", "Whether this mod will be built and exported when you press \"Build Selected Mods\""), mod.selected, GUILayout.Width(70), GUILayout.MinWidth(10f));
                            mod.compileConnectedProjects = EditorGUILayout.ToggleLeft(new GUIContent("Compile Connected Projects", $"Whether to run compilation on every selected Script Bridge asset and export the assemblies to {(Common.IsAndroidPlatform ? "your headset's Mods folder" : "your game's Mods folder")}"), mod.compileConnectedProjects, GUILayout.Width(190), GUILayout.MinWidth(10f));
                            if (mod.addressableAssetGroups != null && mod.addressableAssetGroups.Count > 0)
                            {
                                DrawBar();
                                GUILayout.Label("Mod Addressables Groups", GUILayout.ExpandWidth(true), GUILayout.MinWidth(200));
                            }

                            GUILayout.FlexibleSpace();

                            DrawBar();
                            mod.exportAfterBuild = EditorGUILayout.ToggleLeft(new GUIContent("Export", $"Whether to export all the built files to {(Common.IsAndroidPlatform ? "your headset's Mods folder" : "your game's Mods folder")}"), mod.exportAfterBuild, GUILayout.Width(80f), GUILayout.MinWidth(10f));
                            DrawBar();
                            mod.exportMode = (AssetBundleBuilderGUI.ExportMode)EditorGUILayout.EnumPopup(GUIContent.none, mod.exportMode, GUILayout.Width(80f));
                            GUILayout.Space(4f);
                            DrawBar();
                            mod.zipCatalogFiles = EditorGUILayout.ToggleLeft(new GUIContent("Export Jsons", $"Whether to export all your mod's Json files to {(Common.IsAndroidPlatform ? "your headset's Mods folder" : "your game's Mods folder")}"), mod.zipCatalogFiles, GUILayout.Width(100f), GUILayout.MinWidth(10f));
                            DrawBar(false);

                            if (changeCheckScope.changed)
                            {
                                EditorUtility.SetDirty(mod);
                                AssetDatabase.SaveAssets();
                            }
                        }
                    }

                    GUILayout.Space(2f);
                    Rect rectSplit = GUILayoutUtility.GetRect(0, position.width, 1f, 1f);
                    EditorGUI.DrawRect(rectSplit, new(0.12941176470588237f, 0.12941176470588237f, 0.12941176470588237f, 1f));
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUI.DisabledScope(true))
                            EditorGUILayout.ObjectField(GUIContent.none, mod, typeof(Mod), true, GUILayout.Height(EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing * 2 + 14), GUILayout.Width(270));

                        if (mod.addressableAssetGroups != null && mod.addressableAssetGroups.Count > 0)
                            DrawModAddressables(mod);

                        GUILayout.FlexibleSpace();
                        using (new EditorGUILayout.VerticalScope())
                        {
                            if (GUILayout.Button("Open Windows Folder", GUILayout.Width(182f), GUILayout.Height(EditorGUIUtility.singleLineHeight + 8)))
                            {
                                AssetBundleBuilder.exportFolderName = mod.folderName;
                                string path = AssetBundleBuilder.assetsLocalPath;
                                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
                                EditorUtility.RevealInFinder(path);
                            }

                            if (GUILayout.Button("Open Catalog Folder", GUILayout.Width(182f), GUILayout.Height(EditorGUIUtility.singleLineHeight + 8)))
                                mod.OpenCatalogFolder();
                        }

                        using (new EditorGUILayout.VerticalScope())
                        {
                            if (GUILayout.Button(new GUIContent("Export Jsondb", "Manually exports all of your mod's jsons to a \".jsondb\" archive folder"), GUILayout.Width(112f), GUILayout.Height(EditorGUIUtility.singleLineHeight + 8))) ExportJsondb(mod);
                            if (GUILayout.Button(new GUIContent("Export Jsons", "Manually exports all of your mod's jsons in their raw folders"), GUILayout.Width(112f), GUILayout.Height(EditorGUIUtility.singleLineHeight + 8))) ExportJsons(mod);
                        }
                    }
                }
            }
            
            GUI.backgroundColor = Color.white;
        }

        public void DrawModAddressables(Mod mod)
        {
            float height = EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing * 2 + 16;

            using (new EditorGUILayout.VerticalScope())
            using (EditorGUILayout.ScrollViewScope scrollViewScope = new(mod.groupsScroll, GUILayout.Height(height)))
            {
                mod.groupsScroll = scrollViewScope.scrollPosition;
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int i = 0; i < mod.addressableAssetGroups.Count; i++)
                    {
                        if (i % 2 == 0) EditorGUILayout.BeginVertical();
                        using (new EditorGUI.DisabledScope(true)) EditorGUILayout.ObjectField(GUIContent.none, mod.addressableAssetGroups[i], typeof(AddressableAssetGroup), true);
                        if (i % 2 == 1 || i == mod.addressableAssetGroups.Count - 1) EditorGUILayout.EndVertical();
                    }
                }
            }
        }

        public void DrawBottomMenu()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope("helpbox", GUILayout.ExpandWidth(true)))
                {
                    GUILayout.Label("Building", EditorStyles.boldLabel);
                    if (GUILayout.Button(new GUIContent("Build Selected Mods", "Builds every mod you have selected. This checks the \"Build\" option next to the title")))
                    {
                        if (checkBeforeBuilding)
                        {
                            int count = config.mods.Count(m => m != null && m.selected);
                            bool result = EditorUtility.DisplayDialog("Are You Sure?", $"This will build {count} {(count == 1 ? "mod" : "mods")} and may take a while.", "Yes", "No");
                            if (!result) return;
                        }

                        if (autoSave)
                        {
                            AssetDatabase.SaveAssets();
                            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                        }
                        
                        EditorApplication.delayCall += DelayCall;
                    }

                    GUILayout.Space(2f);
                    using (EditorGUI.ChangeCheckScope changeCheck = new())
                    {
                        clearCache = EditorGUILayout.ToggleLeft(new GUIContent("Clear Build Cache", "If checked, cached files from previous builds will be deleted before your mods are built"), clearCache);
                        if (changeCheck.changed) EditorPrefs.SetBool("TRAB.ClearCache", clearCache);
                    }
                }
                
                using (new EditorGUILayout.VerticalScope("helpbox", GUILayout.ExpandWidth(true)))
                {
                    GUILayout.Label("Scripts", EditorStyles.boldLabel);
                    if (GUILayout.Button(new GUIContent("Refresh Links", "Force-syncs every Project Link asset in your project, causing them to check differences and recompile")))
                    {
                        foreach (ProjectLink projectLink in ProjectLink.GetAllLinks())
                            projectLink.ForceSync();
                    }
                    
                    GUILayout.Space(5f);
                    ProjectLinkPause.Paused = GUILayout.Toggle(ProjectLinkPause.Paused, new GUIContent("Pause Script Syncing", "Temporarily stops ProjectLink file watching & script recompilation."), EditorStyles.toggle);
                }

                using (new EditorGUILayout.VerticalScope("helpbox", GUILayout.ExpandWidth(true)))
                {
                    GUILayout.Label(new GUIContent("Set Platform", "Changes the editor's current platform"), EditorStyles.boldLabel);
                    if (GUILayout.Button(new GUIContent("Windows", "Windows build mode (PCVR)"))) SDKTools.SetWindowsQualityAndPlatform();
                    if (GUILayout.Button(new GUIContent("Android", "Android build mode (Nomad)"))) SDKTools.SetAndroidQualityAndPlatform();
                    GUILayout.Space(1f);
                }

                using (new EditorGUILayout.VerticalScope("helpbox", GUILayout.ExpandWidth(true)))
                {
                    GUILayout.Label("Management", EditorStyles.boldLabel);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUILayout.VerticalScope())
                        {
                            if (GUILayout.Button(new GUIContent("Create New Mod", "Creates a new mod file and requests a name")))
                            {
                                if (!EditorInputDialog.Show("Create New Mod", "Please type a name for the new mod.", "NewMod", "OK", "Cancel", out string assetName)) return;
                                if (ModsConfig.IsNameTaken(assetName, out Mod mod))
                                {
                                    EditorUtility.DisplayDialog($"Mod Already Exists", $"A mod with the name {mod?.modName} already exists. Please choose a different name", "Ok");
                                    return;
                                }

                                ModsConfig.CreateNew(assetName);
                            }

                            if (GUILayout.Button(new GUIContent("Open Addressables Window", "Opens the SDK Addressables Groups tab"))) EditorApplication.ExecuteMenuItem("Tools/Mods/Addressables Groups (SDK)");
                        }

                        if (GUILayout.Button(new GUIContent(EditorGUIUtility.FindTexture("d_console.warnicon"), "Validate all bundles to remove missing entries and groups"), GUILayout.Width(EditorGUIUtility.singleLineHeight * 2.2f), GUILayout.Height(EditorGUIUtility.singleLineHeight * 2.2f)))
                        {
                            if (AddressableAssetSettingsDefaultObject.Settings != null)
                            {
                                AddressableAssetSettingsDefaultObject.Settings.RemoveMissingAddressableReferences();
                                EditorUtility.SetDirty(AddressableAssetSettingsDefaultObject.Settings);
                            }

                            foreach (Mod mod in config.mods)
                            {
                                if (mod == null || mod.addressableAssetGroups == null) continue;
                                mod.addressableAssetGroups.RemoveAll(r => r == null);
                                EditorUtility.SetDirty(mod);
                            }

                            config.OnValidate();
                            EditorUtility.SetDirty(config);
                        }
                        
                        GUILayout.Space(1f);
                    }
                }
            }

            using (new EditorGUILayout.VerticalScope("helpbox"))
            {
                GUILayout.Label(new GUIContent("Export Parameters", "Options for what happens during and after a build"), EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (EditorGUI.ChangeCheckScope changeCheck = new())
                    {
                        runGameAfterBuild = EditorGUILayout.ToggleLeft(new GUIContent("Run Game After Build", $"Whether to launch Blade & Sorcery{(Common.IsAndroidPlatform ? ": (Nomad)" : "")} after building"), runGameAfterBuild, GUILayout.Width(160));
                        if (changeCheck.changed) EditorPrefs.SetBool("TRAB.RunGameAfterBuild", runGameAfterBuild);
                    }

                    using (EditorGUI.ChangeCheckScope changeCheck = new())
                    {
                        cleanDestination = EditorGUILayout.ToggleLeft(new GUIContent("Clean Destination", "If enabled, all old mod files in the build location will be cleared before copying new files over"), cleanDestination, GUILayout.Width(160));
                        if (changeCheck.changed) EditorPrefs.SetBool("TRAB.CleanDestination", cleanDestination);
                    }
                    
                    GUILayout.FlexibleSpace();
                }

                GUILayout.Space(4f);

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(new GUIContent("Launch Arguments", "Arguments given to the game on launch, for quickly skipping the main menu or loading into a level"), EditorStyles.boldLabel, GUILayout.Width(120));
                    using (EditorGUI.ChangeCheckScope changeCheck = new())
                    {
                        runGameArguments = GUILayout.TextField(runGameArguments, GUILayout.ExpandWidth(true));
                        if (changeCheck.changed) EditorPrefs.SetString("TRAB.RunGameArguments", runGameArguments);
                    }

                    if (GUILayout.Button("Run Game", GUILayout.Width(90)))
                    {
                        SetBuilderSettings();
                        MethodInfo runGame = typeof(AssetBundleBuilderGUI).GetMethod("RunGame", BindingFlags.Static | BindingFlags.NonPublic);
                        runGame?.Invoke(null, null);
                    }

                    if (GUILayout.Button("Stop Game", GUILayout.Width(90)))
                    {
                        SetBuilderSettings();
                        MethodInfo stopGame = typeof(AssetBundleBuilderGUI).GetMethod("StopGame", BindingFlags.Static | BindingFlags.NonPublic);
                        stopGame?.Invoke(null, null);
                    }
                }

                GUILayout.Space(4f);
                Rect bar = GUILayoutUtility.GetRect(1f, 999f, 1, 1, GUILayout.ExpandWidth(true));
                EditorGUI.DrawRect(bar, new(0.12941176470588237f, 0.12941176470588237f, 0.12941176470588237f, 1f));
                GUILayout.Space(4f);

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(new GUIContent("Game Exe Path"), EditorStyles.boldLabel, GUILayout.Width(120));
                    if (GUILayout.Button(gameExePath, new GUIStyle("textField")))
                    {
                        gameExePath = EditorUtility.OpenFilePanel("Select game executable", "", "exe");
                        if (!AssetBundleBuilderGUI.CheckGameExe(gameExePath))
                        {
                            gameExePath = null;
                        }

                        EditorPrefs.SetString("TRAB.GameExePath", gameExePath);
                    }
                }
            }
        }

        public void SetBuilderSettings()
        {
            AssetBundleBuilderGUI.clearCache = clearCache;
            AssetBundleBuilderGUI.gameExePath = gameExePath;
            AssetBundleBuilderGUI.cleanDestination = cleanDestination;
            AssetBundleBuilderGUI.runGameArguments = runGameArguments;
            AssetBundleBuilderGUI.runGameAfterBuild = runGameAfterBuild;
        }

        private void DelayCall()
        {
            EditorApplication.delayCall -= DelayCall;
            foreach (Mod mod in config.mods)
            {
                if (mod == null) continue;
                if (string.IsNullOrEmpty(mod.folderName)) mod.folderName = mod.name;
            }

            Mod firstSelectedMod = config.mods.FirstOrDefault(m => m != null && m.selected);
            if (firstSelectedMod != null) AssetBundleBuilder.exportFolderName = firstSelectedMod.folderName;

            AssetBundleBuilderGUI.assetBundleGroups.Clear();
            AssetBundleBuilderGUI.assetBundleGroups.AddRange(config.mods.Where(m => m != null));
            SetBuilderSettings();

            foreach (Mod mod in config.mods)
            {
                if (mod == null || !mod.selected) continue;
                AssetBundleBuilder.exportFolderName = mod.folderName;

                if (mod.isMod && mod.compileConnectedProjects && !mod.scriptBridges.IsNullOrEmpty())
                {
                    ScriptBridge[] validBridges = mod.scriptBridges.Where(sb => sb != null).ToArray();
                    if (validBridges.Length == 0) continue;

                    Debug.Log($"[Mods] Building mod assemblies to destination: {AssetBundleBuilder.assembliesLocalPath}");
                    ConcurrentBag<ScriptBridge.BuildResult> results = new();
                    ScriptBridge.BuildTarget buildTarget = Common.IsAndroidPlatform ? ScriptBridge.BuildTarget.Android : ScriptBridge.BuildTarget.Windows;

                    int totalValid = validBridges.Length;
                    string buildPath = mod.GetAssemblyStagingPath(buildTarget);

                    try
                    {
                        Task buildDllsTask = Task.Run(() =>
                        {
                            foreach (ScriptBridge scriptBridge in validBridges)
                            {
                                try
                                {
                                    scriptBridge.BuildDlls(buildPath, buildTarget, result => results.Add(result));
                                }
                                catch (Exception ex)
                                {
                                    Debug.LogException(ex);
                                    results.Add(ScriptBridge.BuildResult.Exception);
                                }
                            }
                        });

                        while (!buildDllsTask.IsCompleted || results.Count < totalValid)
                        {
                            int builtCount = results.Count;
                            if (EditorUtility.DisplayCancelableProgressBar("Build Assemblies", $"Waiting for assemblies to finish building... {builtCount}/{totalValid} built.", (float)builtCount / totalValid))
                            {
                                Debug.LogWarning("[Mods] Assembly build cancelled by user.");
                                return;
                            }

                            Thread.Sleep(50);
                        }
                    }
                    finally
                    {
                        EditorUtility.ClearProgressBar();
                    }

                    if (results.Contains(ScriptBridge.BuildResult.Exception) || results.Contains(ScriptBridge.BuildResult.Failure))
                    {
                        Debug.LogError("[Mods] Assembly build failed, aborting asset build, check the console for more information.");
                        return;
                    }
                }
            }

            MethodInfo methodInfo = typeof(AssetBundleBuilderGUI).GetMethod("BuildSelected", BindingFlags.Static | BindingFlags.NonPublic);
            methodInfo?.Invoke(null, null);
        }

        public void OnDestroy() => EditorApplication.delayCall -= DelayCall;

        public bool MatchesSearch(string name)
        {
            if (string.IsNullOrEmpty(search)) return true;
            if (name.ToLower().Contains(search.ToLower())) return true;
            return false;
        }

        public void DrawBar(bool drawSpace = true)
        {
            Rect bar = GUILayoutUtility.GetRect(1f, 1f, 0, EditorGUIUtility.singleLineHeight + 4);
            bar.width = 1f;
            bar.y += 2f;
            EditorGUI.DrawRect(bar, new(0.12941176470588237f, 0.12941176470588237f, 0.12941176470588237f, 1f));
            if (drawSpace) GUILayout.Space(4f);
        }

        public void ExportJsons(AssetBundleGroup assetBundleGroup)
        {
            SetBuilderSettings();
            if (string.IsNullOrEmpty(AssetBundleBuilderGUI.gameExePath))
            {
                Debug.LogError("[Mods] Game executable path is not set!");
                return;
            }

            string catalogFullPath = Path.Combine(Directory.GetCurrentDirectory(), ThunderRoadSettings.current.catalogsEditorPath, "Mods", assetBundleGroup.folderName);
            if (!Directory.Exists(catalogFullPath))
            {
                Debug.LogError($"[Mods] Catalog folder does not exist: {catalogFullPath}");
                return;
            }

            string exeDirectory = Path.GetDirectoryName(AssetBundleBuilderGUI.gameExePath);
            string destinationDir = Path.Combine(exeDirectory, $"{Path.GetFileNameWithoutExtension(AssetBundleBuilderGUI.gameExePath)}_Data/StreamingAssets/Mods", assetBundleGroup.folderName);

            if (!Directory.Exists(destinationDir))
                Directory.CreateDirectory(destinationDir);

            foreach (string sourcePath in Directory.GetFiles(catalogFullPath, "*", SearchOption.AllDirectories))
            {
                string relativePath = Path.GetRelativePath(catalogFullPath, sourcePath);
                string destPath = Path.Combine(destinationDir, relativePath);

                string destSubDir = Path.GetDirectoryName(destPath);
                if (!Directory.Exists(destSubDir))
                    Directory.CreateDirectory(destSubDir);

                File.Copy(sourcePath, destPath, overwrite: true);
                Debug.Log($"[Mods] Copied {sourcePath} to {destPath}");
            }
        }

        public void ExportJsondb(AssetBundleGroup assetBundleGroup)
        {
            SetBuilderSettings();
            if (string.IsNullOrEmpty(AssetBundleBuilderGUI.gameExePath))
            {
                Debug.LogError("[Mods] Game executable path is not set!");
                return;
            }

            string catalogFullPath = Path.Combine(Directory.GetCurrentDirectory(), ThunderRoadSettings.current.catalogsEditorPath, "Mods", assetBundleGroup.folderName);
            if (!Directory.Exists(catalogFullPath))
            {
                Debug.LogError($"[Mods] Catalog folder does not exist: {catalogFullPath}");
                return;
            }

            string jsonDbPath = AssetBundleBuilderGUI.ZipCatalogFiles(catalogFullPath, assetBundleGroup.folderName);

            string exeDirectory = Path.GetDirectoryName(AssetBundleBuilderGUI.gameExePath);
            string destinationDir = Path.Combine(exeDirectory, $"{Path.GetFileNameWithoutExtension(AssetBundleBuilderGUI.gameExePath)}_Data/StreamingAssets/Mods", assetBundleGroup.folderName);

            if (!Directory.Exists(destinationDir))
                Directory.CreateDirectory(destinationDir);

            string sourceFile = Path.Combine(jsonDbPath, $"{assetBundleGroup.folderName}.jsondb");
            string destFile = Path.Combine(destinationDir, $"{assetBundleGroup.folderName}.jsondb");

            File.Copy(sourceFile, destFile, overwrite: true);
            Debug.Log($"[Mods] Copied {sourceFile} to {destFile}");
        }
    }
}