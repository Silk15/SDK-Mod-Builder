using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TriInspector.Utilities;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

using Object = UnityEngine.Object;

namespace ThunderRoad.Mods
{
    public class AddressablesGroupsTreeView : TreeView
    {
        public Dictionary<int, AddressableAssetEntry> entries = new();
        public Dictionary<int, Mod> modEntries = new();
        public ModsConfig config;

        public AddressableAssetSettings Settings => AddressableAssetSettingsDefaultObject.Settings;

        public AddressablesGroupsTreeView(TreeViewState state, ModsConfig config) : base(state, new MultiColumnHeader(CreateDefaultMultiColumnHeaderState()))
        {
            this.config = config;
            showBorder = true;

            multiColumnHeader.ResizeToFit();
            Reload();
        }

        protected override TreeViewItem BuildRoot()
        {
            modEntries.Clear();
            entries.Clear();
            UpdateSettings();
            AddressableTreeViewItem root = new()
            {
                id = 0,
                depth = -1,
                displayName = "Root",
                children = new List<TreeViewItem>()
            };

            int idCounter = 1;
            if (config.pinnedMod != null)
                MakeMod(config.pinnedMod, root, ref idCounter);

            foreach (Mod mod in config.mods)
            {
                if (mod != null && mod != config.pinnedMod)
                    MakeMod(mod, root, ref idCounter);
            }

            SetupDepthsFromParentsAndChildren(root);
            return root;
        }

        public void MakeMod(Mod mod, AddressableTreeViewItem root, ref int idCounter)
        {
            if (mod.isPrivateMod) return;
            bool isSearching = !string.IsNullOrEmpty(searchString);
            AddressableTreeViewItem modCategory = new()
            {
                id = idCounter++,
                depth = 0,
                displayName = mod.name,
                isInteractable = true
            };

            if (mod.addressableAssetGroups != null)
            {
                foreach (AddressableAssetGroup addressableAssetGroup in mod.addressableAssetGroups)
                {
                    if (addressableAssetGroup == null) continue;
                    AddressableTreeViewItem groupItem = new()
                    {
                        id = idCounter++,
                        depth = 1,
                        displayName = addressableAssetGroup.name,
                        isInteractable = !config.readonlyGroups.Contains(addressableAssetGroup)
                    };

                    foreach (AddressableAssetEntry addressableAssetEntry in addressableAssetGroup.entries)
                    {
                        if (addressableAssetEntry == null) continue;
                        if (isSearching && !addressableAssetEntry.address.Contains(searchString, StringComparison.OrdinalIgnoreCase)) continue;
                        AddressableTreeViewItem entryItem = new()
                        {
                            id = idCounter++,
                            depth = 2,
                            displayName = addressableAssetEntry.address,
                            isInteractable = !config.readonlyGroups.Contains(addressableAssetGroup)
                        };

                        Texture2D cachedIcon = AssetDatabase.GetCachedIcon(addressableAssetEntry.AssetPath) as Texture2D;
                        if (cachedIcon != null) entryItem.icon = cachedIcon;
                        groupItem.AddChild(entryItem);

                        entries[entryItem.id] = addressableAssetEntry;
                        if (config.drawSubAssets) DrawChildren(addressableAssetEntry, addressableAssetEntry.MainAsset, entryItem, ref idCounter);
                    }

                    if (!isSearching || groupItem.hasChildren)
                        modCategory.AddChild(groupItem);
                }
            }

            if (!isSearching || modCategory.hasChildren)
            {
                modEntries[modCategory.id] = mod;
                root.AddChild(modCategory);
            }
        }

        public void DrawChildren(AddressableAssetEntry addressableAsset, Object mainAsset, AddressableTreeViewItem parent, ref int idCounter)
        {
            try
            {
                if (mainAsset == null) return;
                foreach (SubAssetReference subAssetReference in config.subAssetReferences)
                {
                    if (subAssetReference.IsSameType(mainAsset.GetType()))
                    {
                        foreach (Object asset in subAssetReference.GetSubAssets(mainAsset))
                        {
                            if (asset == null) continue;
                            AddressableTreeViewItem entryItem = new()
                            {
                                id = idCounter++,
                                depth = 3,
                                displayName = subAssetReference.GetName(addressableAsset, asset),
                                isInteractable = subAssetReference.AreSubAssetsInteractable()
                            };

                            GUIContent icon = subAssetReference.GetIcon(asset);
                            if (icon != null) entryItem.icon = icon.image as Texture2D;

                            parent.AddChild(entryItem);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public void UpdateSettings()
        {
            config.OnValidate();
            if (Settings == null) return;

            HashSet<AddressableAssetGroup> tracked = new(config.mods.Where(c => c != null && c.addressableAssetGroups != null).SelectMany(c => c.addressableAssetGroups));
            List<AddressableAssetGroup> untracked = Settings.groups.Where(g => g != null && !tracked.Contains(g)).ToList();
            if (untracked.Count > 0)
            {
                Mod defaultMod = config.GetDefaultMod();
                if (defaultMod != null)
                {
                    if (defaultMod.addressableAssetGroups == null) defaultMod.addressableAssetGroups = new();
                    defaultMod.addressableAssetGroups.AddRange(untracked);
                    EditorUtility.SetDirty(defaultMod);
                    EditorUtility.SetDirty(config);
                }
            }
        }

        protected override float GetCustomRowHeight(int row, TreeViewItem item) => 18f;

        protected override void RowGUI(RowGUIArgs args)
        {
            Mod mod = GetMod(args.item as AddressableTreeViewItem);
            bool isInteractable = true;
            if (args.item is AddressableTreeViewItem customItem) isInteractable = customItem.isInteractable;
            using (new EditorGUI.DisabledGroupScope(!isInteractable))
            {
                if (mod != null)
                {
                    if (args.item.depth >= 2)
                    {
                        if (!args.selected)
                        {
                            Color customBgColor = new(0.247f, 0.247f, 0.247f, 1.0f);
                            EditorGUI.DrawRect(args.rowRect, customBgColor);
                        }

                        if (entries.TryGetValue(args.item.id, out AddressableAssetEntry entry) && entry != null)
                            if (entry.labels.Count == 0 && config.warnIfNoLabels) GUI.color = config.noLabelsColor;
                    }

                    using (new TriGuiHelper.GuiColorScope(Color.white))
                    {
                        Rect tinyColorRect = args.rowRect;
                        tinyColorRect.width = 2f;
                        EditorGUI.DrawRect(tinyColorRect, mod.Color);

                        if (config.colorBackgrounds)
                        {
                            Color wholeColor = mod.Color;
                            wholeColor.a = 0.05f;
                            EditorGUI.DrawRect(args.rowRect, wholeColor);
                        }
                    }

                    for (int i = 0; i < args.GetNumVisibleColumns(); ++i)
                    {
                        Rect cellRect = args.GetCellRect(i);
                        int columnIndex = args.GetColumn(i);

                        if (columnIndex == 0)
                        {
                            base.RowGUI(new RowGUIArgs
                            {
                                item = args.item,
                                label = args.label,
                                row = args.row,
                                selected = args.selected,
                                focused = args.focused,
                                isRenaming = args.isRenaming,
                                rowRect = cellRect
                            });
                        }

                        else if (columnIndex == 1)
                        {
                            if (args.item.depth >= 2 && entries.TryGetValue(args.item.id, out AddressableAssetEntry entry) && entry != null)
                                DrawLabel(cellRect, entry);

                            if (args.item.parent.depth == 2 && entries.TryGetValue(args.item.parent.id, out entry) && entry != null)
                                using (new EditorGUI.DisabledGroupScope(true)) DrawLabel(cellRect, entry, true);
                        }

                        else if (columnIndex == 2 && args.item.depth == 0 && config.colorBackgrounds) DrawColor(cellRect, mod);
                    }
                }

                GUI.color = Color.white;
            }
        }

        public Mod GetMod(AddressableTreeViewItem item)
        {
            if (item == null) return null;
            AddressableTreeViewItem current = item;
            int depth = item.depth;
            while (depth > 0)
            {
                current = current.parent as AddressableTreeViewItem;
                if (current == null) return null;
                depth = current.depth;
            }

            if (modEntries.TryGetValue(current.id, out Mod mod)) return mod;
            return config.GetMod(current.displayName);
        }

        public void DrawLabel(Rect rect, AddressableAssetEntry entry, bool empty = false)
        {
            if (entry == null) return;
            Rect buttonRect = new(rect.x + 4, rect.y, rect.width - 8, rect.height + 4);
            string labelDisplay = entry.labels.Count == 0 ? "" : entry.labels.Count == 1 ? entry.labels.First() : $"{string.Join(", ", entry.labels)}";
            if (empty) labelDisplay = "";

            GUIStyle buttonStyle = new(EditorStyles.popup);
            if (entry.labels.Count > 0) buttonStyle.fontStyle = FontStyle.Bold;

            if (GUI.Button(buttonRect, labelDisplay, buttonStyle))
            {
                List<AddressableAssetEntry> targetEntries = GetSelection().Select(id => entries.TryGetValue(id, out AddressableAssetEntry selected) ? selected : null).Where(selected => selected != null && selected != entry).Distinct().ToList();
                targetEntries.Insert(0, entry);

                AssetLabelPopup popup = new(targetEntries, Settings, Reload);
                PopupWindow.Show(buttonRect, popup);
            }
        }

        public void DrawColor(Rect rect, Mod mod)
        {
            using (EditorGUI.ChangeCheckScope changeCheck = new())
            {
                Color newColor = EditorGUI.ColorField(rect, GUIContent.none, mod.Color, false, true, false);
                if (changeCheck.changed)
                {
                    mod.Color = newColor;
                    EditorUtility.SetDirty(mod);
                }
            }
        }

        protected override void DoubleClickedItem(int id)
        {
            base.DoubleClickedItem(id);
            if (entries.TryGetValue(id, out AddressableAssetEntry entry) && entry != null)
            {
                Object asset = AssetDatabase.LoadAssetAtPath<Object>(entry.AssetPath);
                if (asset != null)
                {
                    EditorGUIUtility.PingObject(asset);
                    Selection.activeObject = asset;
                }
            }
            else if (modEntries.TryGetValue(id, out Mod mod) && mod != null)
            {
                EditorGUIUtility.PingObject(mod);
                Selection.activeObject = mod;
            }
        }

        protected override void SelectionChanged(IList<int> selectedIds)
        {
            base.SelectionChanged(selectedIds);
            if (selectedIds.Count == 1)
            {
                AddressableTreeViewItem item = FindItem(selectedIds[0], rootItem) as AddressableTreeViewItem;
                if (item != null)
                {
                    if (item.depth == 1)
                    {
                        AddressableAssetGroup group = GetGroupFromItem(item);
                        if (group != null) Selection.activeObject = group;
                    }
                    else if (item.depth == 2)
                    {
                        if (entries.TryGetValue(item.id, out AddressableAssetEntry entry))
                        {
                            Object assetObject = AssetDatabase.LoadAssetAtPath<Object>(entry.AssetPath);
                            if (assetObject != null) Selection.activeObject = assetObject;
                        }
                    }

                    if (item.depth == 0)
                    {
                        if (modEntries.TryGetValue(item.id, out Mod mod))
                            Selection.activeObject = mod;
                    }
                }
            }
        }

        protected override bool CanRename(TreeViewItem item) => item is AddressableTreeViewItem addressableTreeViewItem && addressableTreeViewItem.isInteractable;

        protected override void KeyEvent()
        {
            base.KeyEvent();
            if (Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.Delete)
                {
                    DeleteSelectedItems(GetSelection());
                    Event.current.Use();
                }
                else if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                {
                    IList<int> selection = GetSelection();
                    if (selection.Count == 1)
                    {
                        DoubleClickedItem(selection[0]);
                        Event.current.Use();
                    }
                }
            }
        }

        public void DeleteSelectedItems(IList<int> ids)
        {
            if (ids == null || ids.Count == 0) return;
            List<AddressableTreeViewItem> sortedItems = new();
            foreach (int id in ids)
            {
                AddressableTreeViewItem item = FindItem(id, rootItem) as AddressableTreeViewItem;
                if (item != null) sortedItems.Add(item);
            }

            sortedItems.Sort((a, b) => b.depth.CompareTo(a.depth));

            bool configDirty = false;
            bool settingsDirty = false;
            bool assetsDeleted = false;
            foreach (AddressableTreeViewItem item in sortedItems)
            {
                if (item.depth == 2)
                {
                    bool response = EditorUtility.DisplayDialog("Warning", "Are you sure you would like to remove this asset?", "Yes", "No");
                    if (!response) continue;

                    if (entries.TryGetValue(item.id, out AddressableAssetEntry entry) && entry != null && entry.parentGroup != null)
                    {
                        AddressableAssetGroup group = entry.parentGroup;
                        group.RemoveAssetEntry(entry);
                        EditorUtility.SetDirty(group);
                        settingsDirty = true;
                    }
                }
                else if (item.depth == 1)
                {
                    bool response = EditorUtility.DisplayDialog("Warning", "Are you sure you would like to remove this group?", "Yes", "No");
                    if (!response) continue;

                    AddressableAssetGroup group = GetGroupFromItem(item);
                    if (group != null)
                    {
                        Settings.RemoveGroup(group);
                        settingsDirty = true;
                    }
                }
                else if (item.depth == 0)
                {
                    if (modEntries.TryGetValue(item.id, out Mod mod) && mod != null)
                    {
                        bool response = EditorUtility.DisplayDialog("Warning", "Are you sure you would like to remove this mod?", "Yes", "No");
                        if (!response) continue;
                        
                        if (config.pinnedMod == mod) config.pinnedMod = null;
                        config.mods.Remove(mod);
                        configDirty = true;
                        AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(mod));
                        assetsDeleted = true;
                    }
                }
            }

            if (configDirty) EditorUtility.SetDirty(config);
            if (settingsDirty) EditorUtility.SetDirty(Settings);
            AssetDatabase.SaveAssets();
            if (assetsDeleted) AssetDatabase.Refresh();
            Reload();
        }

        public static MultiColumnHeaderState CreateDefaultMultiColumnHeaderState()
        {
            MultiColumnHeaderState.Column[] columns =
            {
                new()
                {
                    headerContent = new GUIContent("Categories, Groups & Addresses"),
                    headerTextAlignment = TextAlignment.Center,
                    sortedAscending = true,
                    sortingArrowAlignment = TextAlignment.Right,
                    width = 350,
                    minWidth = 150,
                    autoResize = true,
                    allowToggleVisibility = true
                },
                new()
                {
                    headerContent = new GUIContent("Labels"),
                    headerTextAlignment = TextAlignment.Center,
                    width = 200,
                    minWidth = 100,
                    maxWidth = 400,
                    autoResize = true,
                    allowToggleVisibility = true
                },
                new()
                {
                    headerContent = new GUIContent("Colors"),
                    headerTextAlignment = TextAlignment.Center,
                    width = 60,
                    minWidth = 20,
                    maxWidth = 60,
                    autoResize = true,
                    allowToggleVisibility = true
                }
            };

            return new MultiColumnHeaderState(columns);
        }

        protected override void RenameEnded(RenameEndedArgs args)
        {
            if (!args.acceptedRename || string.IsNullOrWhiteSpace(args.newName))
                return;

            AddressableTreeViewItem item = FindItem(args.itemID, rootItem) as AddressableTreeViewItem;
            if (item == null) return;

            string trimmedName = args.newName.Trim();
            if (item.depth == 0)
            {
                if (!modEntries.TryGetValue(item.id, out Mod mod) || mod == null)
                    mod = config != null ? config.GetMod(args.originalName) : null;

                if (mod is Object modAsset)
                {
                    string path = AssetDatabase.GetAssetPath(modAsset);
                    if (!string.IsNullOrEmpty(path))
                    {
                        AssetDatabase.RenameAsset(path, trimmedName);
                        EditorUtility.SetDirty(modAsset);
                    }
                }

                if (config != null) EditorUtility.SetDirty(config);
            }
            else if (item.depth == 1)
            {
                AddressableAssetGroup group = GetGroupFromItem(item);
                if (group != null && group.Name != trimmedName)
                {
                    group.Name = trimmedName;
                    group.SetDirty(AddressableAssetSettings.ModificationEvent.GroupRenamed, group, true, true);
                    EditorUtility.SetDirty(group);
                }
            }
            else if (item.depth == 2)
            {
                if (entries.TryGetValue(item.id, out AddressableAssetEntry entry) && entry != null && entry.address != trimmedName)
                {
                    AddressableAssetGroup group = entry.parentGroup;
                    entry.SetAddress(trimmedName);
                    if (group != null) EditorUtility.SetDirty(group);
                }
            }

            AssetDatabase.SaveAssets();
            Reload();
        }

        public AddressableAssetGroup GetGroupFromItem(TreeViewItem item)
        {
            if (item == null || Settings == null) return null;
            string targetName = item.depth == 1 ? item.displayName : item.depth == 2 ? item.parent.displayName : string.Empty;
            return Settings.groups.FirstOrDefault(g => g != null && g.name == targetName);
        }

        protected override void ContextClicked()
        {
            GenericMenu menu = new();
            menu.AddItem(new GUIContent("Create/Mod (Category)"), false, () =>
            {
                ModsConfig.CreateNew();
                EditorUtility.SetDirty(config);
                Reload();
            });
            
            menu.AddItem(new GUIContent("Create/Addressable Group"), false, () =>
            {
                Settings.CreateGroup("New Group", false, false, true, Settings.DefaultGroup.Schemas);
                Reload();
            });

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Deselect All"), false, () => SetSelection(new List<int>()));
            menu.AddItem(new GUIContent("Collapse All"), false, () => CollapseAll());
            menu.AddItem(new GUIContent("Expand All"), false, () => ExpandAll());
            menu.AddItem(new GUIContent("Refresh"), false, () => Reload());
            menu.ShowAsContext();
        }

        protected override void ContextClickedItem(int id)
        {
            AddressableTreeViewItem item = FindItem(id, rootItem) as AddressableTreeViewItem;
            if (item == null || (!item.isInteractable && item.depth != 1)) return;

            GenericMenu menu = new();
            IList<int> currentSelection = GetSelection();

            if (currentSelection.Count > 1 && currentSelection.Contains(id))
            {
                List<AddressableTreeViewItem> items = currentSelection.Select(selId => FindItem(selId, rootItem) as AddressableTreeViewItem).Where(i => i != null).ToList();
                if (items.Any(i => i.depth == 2))
                {
                    List<AddressableAssetEntry> selectedEntries = items
                        .Where(i => i.depth == 2 && entries.ContainsKey(i.id) && entries[i.id] != null)
                        .Select(i => entries[i.id])
                        .Distinct()
                        .ToList();

                    foreach (string label in Settings.GetLabels())
                    {
                        bool allHaveLabel = selectedEntries.All(e => e.labels.Contains(label));
                        menu.AddItem(new GUIContent($"Labels/{label}"), allHaveLabel, () =>
                        {
                            bool shouldAdd = !allHaveLabel;
                            foreach (AddressableAssetEntry entry in selectedEntries)
                            {
                                entry.SetLabel(label, shouldAdd);
                                EditorUtility.SetDirty(entry.parentGroup);
                            }

                            EditorUtility.SetDirty(Settings);
                            AssetDatabase.SaveAssets();
                            Reload();
                        });
                    }

                    menu.AddSeparator("");
                    menu.AddItem(new GUIContent("Simplify Addresses"), false, () =>
                    {
                        foreach (AddressableAssetEntry entry in selectedEntries)
                        {
                            entry.SetAddress(Path.GetFileNameWithoutExtension(entry.AssetPath));
                            if (entry.parentGroup != null) EditorUtility.SetDirty(entry.parentGroup);
                        }

                        EditorUtility.SetDirty(Settings);
                        Reload();
                    });

                    menu.AddSeparator("");
                    menu.AddItem(new GUIContent("Remove"), false, () =>
                    {
                        for (int i = selectedEntries.Count - 1; i >= 0; i--)
                        {
                            AddressableAssetEntry entry = selectedEntries[i];
                            if (entry.parentGroup != null)
                            {
                                AddressableAssetGroup group = entry.parentGroup;
                                group.RemoveAssetEntry(entry);
                                EditorUtility.SetDirty(group);
                            }
                        }

                        EditorUtility.SetDirty(Settings);
                        Reload();
                    });
                }
            }
            else
            {
                if (item.depth == 0)
                {
                    menu.AddItem(new GUIContent("Create/Addressable Group"), false, () =>
                    {
                        AddressableAssetGroup group = Settings.CreateGroup("New Group", false, false, true, Settings.DefaultGroup.Schemas);
                        Mod mod = modEntries.TryGetValue(item.id, out Mod foundMod) ? foundMod : config.GetMod(item.displayName);
                        if (mod != null)
                        {
                            if (mod.addressableAssetGroups == null) mod.addressableAssetGroups = new();
                            mod.addressableAssetGroups.Add(group);
                            EditorUtility.SetDirty(mod);
                        }

                        EditorUtility.SetDirty(config);
                        AssetDatabase.SaveAssets();
                        Reload();
                    });
                    
                    menu.AddSeparator("");
                    menu.AddItem(new GUIContent("Remove"), false, () =>
                    {
                        Mod mod = modEntries.TryGetValue(item.id, out Mod foundMod) ? foundMod : config.GetMod(item.displayName);
                        if (mod == null) return;

                        bool sure = EditorUtility.DisplayDialog("Are You Sure?", "Are you sure you would like to delete this mod? This will not delete your Addressables or Jsons.", "Yes", "No");
                        if (!sure) return;

                        if (config.pinnedMod == mod) config.pinnedMod = null;
                        config.mods.Remove(mod);
                        AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(mod));
                        EditorUtility.SetDirty(config);
                        AssetDatabase.SaveAssets();
                        AssetDatabase.Refresh();
                        Reload();
                    });
                }
                else if (item.depth == 1)
                {
                    AddressableAssetGroup group = GetGroupFromItem(item);
                    bool contains = config.readonlyGroups.Contains(group);
                    string title = contains ? "Enable" : "Disable";
                    menu.AddItem(new GUIContent(title), false, () =>
                    {
                        if (contains) config.readonlyGroups.Remove(group);
                        else config.readonlyGroups.Add(group);
                        EditorUtility.SetDirty(config);
                        Reload();
                    });

                    menu.AddSeparator("");
                    menu.AddItem(new GUIContent("Remove"), false, () =>
                    {
                        if (group != null) Settings.RemoveGroup(group);
                        EditorUtility.SetDirty(Settings);
                        Reload();
                    });
                }
                else if (item.depth == 2)
                {
                    menu.AddItem(new GUIContent("Simplify Address"), false, () =>
                    {
                        if (entries.TryGetValue(item.id, out AddressableAssetEntry entry))
                        {
                            entry.SetAddress(Path.GetFileNameWithoutExtension(entry.AssetPath));
                            if (entry.parentGroup != null) EditorUtility.SetDirty(entry.parentGroup);
                            EditorUtility.SetDirty(Settings);
                            Reload();
                        }
                    });

                    menu.AddItem(new GUIContent("Copy Address"), false, () =>
                    {
                        if (entries.TryGetValue(item.id, out AddressableAssetEntry entry))
                            EditorGUIUtility.systemCopyBuffer = entry.address;
                    });

                    menu.AddSeparator("");
                    menu.AddItem(new GUIContent("Remove"), false, () =>
                    {
                        if (entries.TryGetValue(item.id, out AddressableAssetEntry entry) && entry != null && entry.parentGroup != null)
                        {
                            AddressableAssetGroup group = entry.parentGroup;
                            group.RemoveAssetEntry(entry);
                            EditorUtility.SetDirty(group);
                            Reload();
                        }
                    });
                }
            }

            menu.ShowAsContext();
            Event.current.Use();
        }

        protected override bool CanStartDrag(CanStartDragArgs args) => args.draggedItem is AddressableTreeViewItem treeViewItem && treeViewItem.isInteractable;

        protected override void SetupDragAndDrop(SetupDragAndDropArgs args)
        {
            List<AddressableTreeViewItem> draggedItems = args.draggedItemIDs.Select(id => FindItem(id, rootItem) as AddressableTreeViewItem).Where(i => i != null).ToList();
            DragAndDrop.PrepareStartDrag();
            
            DragAndDrop.SetGenericData("DraggedTreeItems", draggedItems);
            DragAndDrop.StartDrag("Move Items");
        }

        protected override DragAndDropVisualMode HandleDragAndDrop(DragAndDropArgs args)
        {
            if (DragAndDrop.objectReferences.Length > 0)
            {
                TreeViewItem targetItem = args.parentItem;
                if (targetItem == null)
                    return DragAndDropVisualMode.Rejected;

                AddressableAssetGroup targetGroup = null;
                if (targetItem is AddressableTreeViewItem customItem)
                {
                    if (customItem.depth == 1)
                        targetGroup = GetGroupFromItem(customItem);

                    else if (customItem.depth == 2)
                        targetGroup = GetGroupFromItem(customItem.parent);
                }

                if (targetGroup != null && !config.readonlyGroups.Contains(targetGroup))
                {
                    if (args.performDrop)
                    {
                        foreach (Object asset in DragAndDrop.objectReferences)
                        {
                            string path = AssetDatabase.GetAssetPath(asset);
                            if (string.IsNullOrEmpty(path)) continue;

                            string guid = AssetDatabase.AssetPathToGUID(path);
                            Settings.CreateOrMoveEntry(guid, targetGroup);
                        }

                        EditorUtility.SetDirty(Settings);
                        Reload();
                    }

                    return DragAndDropVisualMode.Copy;
                }

                return DragAndDropVisualMode.Rejected;
            }

            if (DragAndDrop.GetGenericData("DraggedTreeItems") is List<AddressableTreeViewItem> draggedItems && draggedItems.Count > 0)
            {
                int draggedDepth = draggedItems[0].depth;
                foreach (AddressableTreeViewItem draggedItem in draggedItems)
                {
                    if (draggedItem.depth != draggedDepth)
                        return DragAndDropVisualMode.Rejected;
                }

                if (draggedDepth == 0)
                {
                    TreeViewItem parentItem = args.parentItem;
                    if (parentItem != rootItem && parentItem != null) return DragAndDropVisualMode.Rejected;
                    if (args.performDrop)
                    {
                        List<Mod> modsToRemove = new();
                        foreach (AddressableTreeViewItem draggedItem in draggedItems)
                        {
                            if (modEntries.TryGetValue(draggedItem.id, out Mod mod) && mod != null)
                                modsToRemove.Add(mod);
                        }

                        int insertIndex = config.mods.Count;
                        if (args.insertAtIndex >= 0 && rootItem.children != null && args.insertAtIndex < rootItem.children.Count)
                        {
                            TreeViewItem targetChild = rootItem.children[args.insertAtIndex];
                            if (modEntries.TryGetValue(targetChild.id, out Mod targetMod) && targetMod != null)
                            {
                                int mappedIndex = config.mods.IndexOf(targetMod);
                                if (mappedIndex >= 0) insertIndex = mappedIndex;
                            }
                        }

                        foreach (Mod mod in modsToRemove)
                        {
                            int currentIndex = config.mods.IndexOf(mod);
                            if (currentIndex >= 0)
                            {
                                if (currentIndex < insertIndex) insertIndex--;
                                config.mods.RemoveAt(currentIndex);
                            }
                        }

                        insertIndex = Mathf.Clamp(insertIndex, 0, config.mods.Count);
                        config.mods.InsertRange(insertIndex, modsToRemove);
                        EditorUtility.SetDirty(config);
                        Reload();
                    }

                    return DragAndDropVisualMode.Move;
                }

                if (draggedDepth == 1)
                {
                    TreeViewItem targetParent = args.parentItem;
                    if (targetParent == null) return DragAndDropVisualMode.Rejected;

                    Mod targetMod = null;
                    int insertIndex = args.insertAtIndex;

                    if (targetParent.depth == 0)
                        targetMod = modEntries.TryGetValue(targetParent.id, out Mod foundMod) ? foundMod : config.GetMod(targetParent.displayName);

                    else if (targetParent.depth == 1)
                    {
                        targetMod = modEntries.TryGetValue(targetParent.parent.id, out Mod foundMod) ? foundMod : config.GetMod(targetParent.parent.displayName);
                        if (targetMod != null)
                        {
                            AddressableAssetGroup targetGroup = GetGroupFromItem(targetParent);
                            if (targetGroup != null) insertIndex = targetMod.addressableAssetGroups.IndexOf(targetGroup);
                        }
                    }

                    if (targetMod == null)
                        return DragAndDropVisualMode.Rejected;

                    if (args.performDrop)
                    {
                        List<AddressableAssetGroup> groupsToMove = new();
                        foreach (AddressableTreeViewItem item in draggedItems)
                        {
                            AddressableAssetGroup group = GetGroupFromItem(item);
                            if (group != null) groupsToMove.Add(group);
                        }

                        if (targetMod.addressableAssetGroups == null) targetMod.addressableAssetGroups = new();
                        if (insertIndex == -1) insertIndex = targetMod.addressableAssetGroups.Count;
                        foreach (Mod category in config.mods)
                        {
                            if (category == null || category.addressableAssetGroups == null) continue;
                            bool modifiedCategory = false;
                            foreach (AddressableAssetGroup group in groupsToMove)
                            {
                                if (category == targetMod)
                                {
                                    int currentIndex = category.addressableAssetGroups.IndexOf(group);
                                    if (currentIndex >= 0 && currentIndex < insertIndex) insertIndex--;
                                }

                                if (category.addressableAssetGroups.Remove(group))
                                    modifiedCategory = true;
                            }

                            if (modifiedCategory) EditorUtility.SetDirty(category);
                        }

                        insertIndex = Mathf.Clamp(insertIndex, 0, targetMod.addressableAssetGroups.Count);
                        targetMod.addressableAssetGroups.InsertRange(insertIndex, groupsToMove);
                        EditorUtility.SetDirty(targetMod);
                        EditorUtility.SetDirty(config);
                        AssetDatabase.SaveAssets();
                        Reload();
                    }

                    return DragAndDropVisualMode.Move;
                }

                if (draggedDepth == 2)
                {
                    TreeViewItem targetParent = args.parentItem;
                    if (targetParent == null) return DragAndDropVisualMode.Rejected;

                    AddressableAssetGroup targetGroup = null;
                    if (targetParent.depth == 1)
                        targetGroup = GetGroupFromItem(targetParent);

                    else if (targetParent.depth == 2)
                        targetGroup = GetGroupFromItem(targetParent.parent);

                    if (targetGroup == null || config.readonlyGroups.Contains(targetGroup))
                        return DragAndDropVisualMode.Rejected;

                    if (args.performDrop)
                    {
                        List<AddressableAssetEntry> entriesToMove = new();
                        foreach (AddressableTreeViewItem item in draggedItems)
                        {
                            if (entries.TryGetValue(item.id, out AddressableAssetEntry entry) && entry != null)
                                entriesToMove.Add(entry);
                        }

                        Settings.MoveEntries(entriesToMove, targetGroup);
                        EditorUtility.SetDirty(Settings);
                        Reload();
                    }

                    return DragAndDropVisualMode.Move;
                }
            }

            return DragAndDropVisualMode.Rejected;
        }
    }
}