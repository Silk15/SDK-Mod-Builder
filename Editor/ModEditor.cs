using System;
using System.Linq;
using TriInspector.Utilities;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace ThunderRoad.Mods.Editor
{
    [CustomEditor(typeof(Mod), isFallback = false)]
    public class ModEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            Mod mod = (Mod)target;
            if (mod.zipCatalogFiles && mod.catalogs.Count == 0 && Catalog.IsJsonLoaded()) mod.GetModJsons();
            DrawToolbar(mod);

            GUI.backgroundColor = mod.Color;
            GUILayout.Space(4f);
            DrawMod(mod);
            GUILayout.Space(4f);
            DrawManifest(mod);
            GUILayout.Space(4f);
            DrawProjectLinks(mod);
            GUI.backgroundColor = Color.white;
        }

        public void OnEnable() => finishedDefaultHeaderGUI += FinishedDefaultHeaderGUI;

        public void OnDestroy() => finishedDefaultHeaderGUI -= FinishedDefaultHeaderGUI;

        private void FinishedDefaultHeaderGUI(UnityEditor.Editor obj)
        {
            if (obj is ModEditor modEditor && modEditor == this)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    Mod mod = modEditor.target as Mod;
                    mod.SetPrivate(EditorGUILayout.ToggleLeft("Private", mod.isPrivateMod));
                    GUILayout.FlexibleSpace();
                    Rect rect = GUILayoutUtility.GetRect(135f, EditorGUIUtility.singleLineHeight);
                    EditorGUI.LabelField(rect, $"{mod.addressableAssetGroups.Count} Addressable Group{(mod.addressableAssetGroups.Count == 1 ? "" : "s")}", EditorStyles.label);
                    if (ModsConfig.Instance.colorBackgrounds)
                    {
                        Rect colorRect = GUILayoutUtility.GetRect(EditorGUIUtility.singleLineHeight, EditorGUIUtility.singleLineHeight, GUILayout.Width(EditorGUIUtility.singleLineHeight));
                        mod.Color = EditorGUI.ColorField(colorRect, GUIContent.none, mod.Color, false, true, false);
                    }
                }
            }
        }

        public void DrawToolbar(Mod mod)
        {
            using (new GUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Update Addressables", EditorStyles.toolbarButton))
                {
                    mod.addressableAssetGroups.Clear();
                    foreach (string id in AssetDatabase.FindAssets("t:AddressableAssetGroup"))
                    {
                        string path = AssetDatabase.GUIDToAssetPath(id);
                        AddressableAssetGroup addressableAssetGroup = AssetDatabase.LoadAssetAtPath<AddressableAssetGroup>(path);
                        if (addressableAssetGroup == null) continue;
                        if (addressableAssetGroup.name.ToLower().Contains(mod.modName.ToLower()) || mod.modName.ToLower().Contains(addressableAssetGroup.name.ToLower().SplitAndTakeFirst("_")))
                        {
                            if (ModsConfig.Instance.mods.All(m => !m.addressableAssetGroups.Contains(addressableAssetGroup)))
                                mod.addressableAssetGroups.Add(addressableAssetGroup);
                        }
                    }

                    AddressablesGroupsWindow.TryRefresh();
                }

                if (GUILayout.Button(new GUIContent("Get Mod Jsons", "Looks through every Json and finds ones belonging to this mod asset. Useful for quickly assigning everything you need. This is also automatically checked."), EditorStyles.toolbarButton))
                    mod.GetModJsons();

                if (GUILayout.Button(new GUIContent("Open Json Folder", "Opens the folder all of your mod's Jsons are saved to, optionally letting you create it."), EditorStyles.toolbarButton))
                    mod.OpenCatalogFolder();

                if (GUILayout.Button(new GUIContent("Update Manifest", "Refreshes the saved manifest in your mod's Json folder."), EditorStyles.toolbarButton))
                    mod.CreateModCatalogFolder();

                if (GUILayout.Button(new GUIContent("Rename", "Allows you to rename your mod, changing the built folder name and Json folder."), EditorStyles.toolbarButton))
                    mod.RenameFolder();

                if (GUILayout.Button(new GUIContent("Check Labels", "Validates all the linked addressable group's assets. If anything is missing both High and Low it will be flagged."), EditorStyles.toolbarButton))
                    mod.CheckLabels();
            }
        }

        public void DrawMod(Mod mod)
        {
            using (new EditorGUILayout.VerticalScope("helpbox"))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(15f);
                    mod.infoFoldedOut = EditorGUILayout.Foldout(mod.infoFoldedOut, mod.name, true, EditorStyles.foldout);
                    if (!mod.infoFoldedOut) return;
                }

                DrawExpandedView(mod);
            }
        }

        public void DrawExpandedView(Mod mod)
        {
            if (!mod.infoFoldedOut) return;
            using (new EditorGUI.IndentLevelScope(EditorGUI.indentLevel + 1))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(15f);
                    DrawAddressableGroups(mod);
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(15f);
                    DrawCatalogs(mod);
                }
            }
        }

        public void DrawAddressableGroups(Mod mod)
        {
            using (new EditorGUILayout.VerticalScope("helpbox"))
            {
                mod.addressablesFoldedOut = EditorGUILayout.Foldout(mod.addressablesFoldedOut, "Addressables Groups", true);
                if (mod.addressablesFoldedOut)
                {
                    foreach (AddressableAssetGroup addressableAssetGroup in mod.addressableAssetGroups)
                        EditorGUILayout.ObjectField(addressableAssetGroup, typeof(AddressableAssetGroup), false);
                }
            }
        }

        public void DrawCatalogs(Mod mod)
        {
            using (new EditorGUILayout.VerticalScope("helpbox"))
            {
                mod.catalogsFoldedOut = EditorGUILayout.Foldout(mod.catalogsFoldedOut, "Catalogs", true);
                if (mod.catalogsFoldedOut)
                {
                    if (mod.catalogs.Count == 0)
                    {
                        EditorGUILayout.HelpBox($"No catalogs found, use the Update Jsons button to find all Jsons belonging to {mod.modName}.", MessageType.None);
                        return;
                    }

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(15f);
                        using (new EditorGUILayout.VerticalScope())
                        {
                            for (int i = 0; i < mod.catalogs.Count; i++)
                                DrawCatalogCategory(mod.catalogs[i]);
                        }
                    }
                }
            }
        }

        public void DrawCatalogCategory(Mod.SerializableCatalogCategory category)
        {
            using (new EditorGUILayout.VerticalScope("helpbox"))
            {
                category.expanded = EditorGUILayout.Foldout(category.expanded, category.category.ToString(), true);

                if (!category.expanded) return;
                foreach (CatalogData catalogData in category.catalogDatas)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(catalogData.id);
                        if (GUILayout.Button("Open")) EditorUtility.RevealInFinder(catalogData.realFilePath);
                    }
                }
            }
        }

        public void DrawManifest(Mod mod)
        {
            using (new EditorGUILayout.VerticalScope("helpbox"))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(15f);
                    mod.manifestFoldedOut = EditorGUILayout.Foldout(mod.manifestFoldedOut, "Manifest", true);
                }

                if (mod.manifestFoldedOut)
                {
                    mod.modAuthor = EditorGUILayout.TextField("Author", mod.modAuthor);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField("Description", GUILayout.MaxWidth(EditorGUIUtility.labelWidth));
                        mod.modDescription = EditorGUILayout.TextArea(mod.modDescription);
                    }

                    mod.modVersion = EditorGUILayout.TextField("Version", mod.modVersion);
                    mod.modThumbnail = EditorGUILayout.TextField("Thumbnail", mod.modThumbnail);
                }
            }
        }

        public void DrawProjectLinks(Mod mod)
        {
            using (new EditorGUILayout.VerticalScope("helpbox"))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(15f);
                    mod.linksFoldedOut = EditorGUILayout.Foldout(mod.linksFoldedOut, "Project Links & Script Bridges", true);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button(ModBuilderWindow.PlusMore, EditorStyles.label))
                    {
                        GenericMenu menu = new();
                        foreach (string projectLinkGuid in AssetDatabase.FindAssets($"t:{typeof(ProjectLink).Name}"))
                        {
                            string scriptSyncerPath = AssetDatabase.GUIDToAssetPath(projectLinkGuid);
                            if (AssetDatabase.LoadAssetAtPath<ProjectLink>(scriptSyncerPath) is ProjectLink projectLink)
                                menu.AddItem(new GUIContent(projectLink.name), false, () =>
                                {
                                    mod.projectLinks.Add(projectLink);
                                    EditorUtility.SetDirty(mod);
                                    AssetDatabase.SaveAssets();
                                });
                        }
                        menu.AddSeparator("");

                        foreach (string scriptBridgeGuid in AssetDatabase.FindAssets($"t:{typeof(ScriptBridge).Name}"))
                        {
                            string scriptSyncerPath = AssetDatabase.GUIDToAssetPath(scriptBridgeGuid);
                            if (AssetDatabase.LoadAssetAtPath<ScriptBridge>(scriptSyncerPath) is ScriptBridge scriptBridge)
                                menu.AddItem(new GUIContent(scriptBridge.name), false, () =>
                                {
                                    mod.scriptBridges.Add(scriptBridge);
                                    EditorUtility.SetDirty(mod);
                                    AssetDatabase.SaveAssets();
                                });
                        }

                        menu.ShowAsContext();
                    }
                }

                if (mod.linksFoldedOut)
                {
                    if (mod.projectLinks != null && mod.projectLinks.Count > 0)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUILayout.Space(15f);
                            EditorGUILayout.LabelField("Project Links", EditorStyles.boldLabel);
                        }

                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUILayout.Space(15f);
                            using (new EditorGUILayout.VerticalScope())
                            {
                                foreach (ProjectLink projectLink in mod.projectLinks)
                                {
                                    if (projectLink == null) continue;
                                    using (new EditorGUILayout.VerticalScope("helpbox"))
                                    {
                                        using (new EditorGUILayout.HorizontalScope())
                                        {
                                            EditorGUILayout.LabelField(projectLink.name, EditorStyles.boldLabel);
                                            GUILayout.FlexibleSpace();

                                            if (GUILayout.Button("Select", GUILayout.ExpandWidth(true), GUILayout.MaxWidth(80f)))
                                                Selection.activeObject = projectLink;
                                        }

                                        using (new EditorGUILayout.HorizontalScope())
                                        {
                                            using (new EditorGUI.DisabledScope(true))
                                                EditorGUILayout.TextField(projectLink.csProjPath, GUILayout.ExpandWidth(true));
                                            projectLink.linkState = (ProjectLink.LinkState)EditorGUILayout.EnumPopup(projectLink.linkState, GUILayout.MaxWidth(80f));
                                        }
                                    }
                                }
                            }
                        }
                    }

                    if (mod.scriptBridges.Count == 0) return;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(15f);
                        EditorGUILayout.LabelField("Script Bridges", EditorStyles.boldLabel);
                    }

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(15f);
                        using (new EditorGUILayout.VerticalScope())
                        {
                            foreach (ScriptBridge scriptBridge in mod.scriptBridges)
                            {
                                if (scriptBridge == null) continue;
                                using (new EditorGUILayout.VerticalScope("helpbox"))
                                {
                                    using (new EditorGUILayout.HorizontalScope())
                                    {
                                        EditorGUILayout.LabelField(scriptBridge.name, EditorStyles.boldLabel);
                                        GUILayout.FlexibleSpace();

                                        if (GUILayout.Button("Select", GUILayout.ExpandWidth(true), GUILayout.MaxWidth(80f)))
                                            Selection.activeObject = scriptBridge;
                                    }

                                    using (new EditorGUILayout.HorizontalScope())
                                    {
                                        using (new EditorGUI.DisabledScope(true))
                                            EditorGUILayout.TextField(scriptBridge.csProjPath, GUILayout.ExpandWidth(true));
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}