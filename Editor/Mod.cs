using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ThunderRoad.Mods
{
    [CreateAssetMenu(fileName = "New Mod", menuName = "ThunderRoad/Mods/Mod")]
    public class Mod : AssetBundleGroup 
    {
        public List<SerializableCatalogCategory> catalogs;
        public List<ProjectLink> projectLinks;
        
        [HideInInspector]
        public Vector2 groupsScroll,  scriptsScroll;
        
        [HideInInspector]
        public bool compileConnectedProjects;
        
        // Ignore me, I'm just here to make sure stuff stays open without loads of SessionState bools
        public bool addressablesFoldedOut, catalogsFoldedOut, manifestFoldedOut, linksFoldedOut, infoFoldedOut, modFoldedOut;

        [HideInInspector]
        public bool hasCompiled;

        [HideInInspector]
        public bool isPrivateMod;
        
        [SerializeField]
        [HideInInspector]
        private Color color;
        
        public Color Color
        {
            get => color == Color.clear ? Color.white : color;
            set => color = value;
        }
        
        public void SetPrivate(bool value)
        {
            bool save = isPrivateMod != value;
            isPrivateMod = value;
            if (save)
            {
                EditorUtility.SetDirty(this);
                AssetDatabase.SaveAssets();
                AddressablesGroupsWindow.TryRefresh();
            }
        }

        public new void RenameFolder()
        {
            base.RenameFolder();
            modName = folderName;
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        public new void OnValidate()
        {
            base.OnValidate();
            isDefault = name == "Default";
            if (catalogs == null) catalogs = new();

            if (projectLinks == null) projectLinks = new();
            ClearMissingReferences(ref projectLinks, "project link");
            
            if (scriptBridges == null) scriptBridges = new();
            ClearMissingReferences(ref scriptBridges, "script bridge");
            
            
            if (addressableAssetGroups == null) addressableAssetGroups = new();
            ClearMissingReferences(ref addressableAssetGroups, "addressable asset group");
        }

        public void ClearMissingReferences<T>(ref List<T> list, string display) where T : UnityEngine.Object
        {
            if (list == null) return;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                T item = list[i];
                if (item == null)
                {
                    Debug.LogWarning($"[Mod][{name}] Removed missing {display} at index {i}!");
                    list.RemoveAt(i);
                }
            }
        }

        public void GetModJsons()
        {
            if (!Catalog.IsJsonLoaded())
            {
                bool result = EditorUtility.DisplayDialog("Load Json?", "Jsons are not loaded, would you like to load them now?", "Yes", "No");
                if (!result)
                {
                    Debug.LogWarning($"[Mod][{modName}] Cannot update mod Jsons, catalog is not loaded!");
                    return;
                }

                Catalog.EditorLoadAllJson();
            }
            
            if (catalogs == null) catalogs = new();
            catalogs.Clear();
            foreach (CatalogCategory catalogCategory in Catalog.data)
            {
                List<CatalogData> ownedData = new();
                foreach (CatalogData catalogData in catalogCategory.catalogDatas)
                {
                    if (catalogData.owner != null && catalogData.owner.Name == modName)
                        ownedData.Add(catalogData);
                }

                if (ownedData.Count == 0) continue;
                SerializableCatalogCategory newCategory = new(catalogCategory.category)
                {
                    catalogDatas = ownedData
                };
                
                catalogs.Add(newCategory);
            }
            
            Debug.Log($"[Mod][{modName}] Found {catalogs.Count} catalogs");
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        [Serializable]
        public class SerializableCatalogCategory : CatalogCategory
        {
            public bool expanded;
            
            public SerializableCatalogCategory(Category category) : base(category) => this.category = category;
        }
    }
}