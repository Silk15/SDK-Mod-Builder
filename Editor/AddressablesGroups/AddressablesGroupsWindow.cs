using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace ThunderRoad.Mods
{
    public class AddressablesGroupsWindow : EditorWindow
    {
        public static ModsConfig config;

        [SerializeField]
        public TreeViewState treeViewState;

        public static AddressablesGroupsTreeView groupsTreeView;
        public SearchField searchField;

        public static void TryRefresh()
        {
            if (groupsTreeView == null) return;
            groupsTreeView.Reload();
        }

        public void OnEnable()
        {
            config = ModsConfig.Instance;
            if (AddressableAssetSettingsDefaultObject.Settings != null)
            {
                LoadTreeView();
                LoadSearch();
            }
        }

        public void OnGUI()
        {
            if (AddressableAssetSettingsDefaultObject.Settings == null)
            {
                EditorGUILayout.HelpBox("Addressables settings not found. Please initialize Addressables first :(", MessageType.Error);
                if (GUILayout.Button("Create Addressables Settings")) AddressableAssetSettingsDefaultObject.GetSettings(true);
                return;
            }

            if (groupsTreeView == null)
            {
                LoadTreeView();
                LoadSearch();
            }

            using (new GUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Expand All", EditorStyles.toolbarButton)) groupsTreeView.ExpandAll();
                if (GUILayout.Button("Collapse All", EditorStyles.toolbarButton)) groupsTreeView.CollapseAll();
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton)) groupsTreeView.Reload();

                GUILayout.FlexibleSpace();
                using (EditorGUI.ChangeCheckScope changeCheck = new())
                {
                    config.warnIfNoLabels = EditorGUILayout.ToggleLeft("Warn If No Labels", config.warnIfNoLabels);
                    if (changeCheck.changed) EditorUtility.SetDirty(config);
                }

                bool newValue = EditorGUILayout.ToggleLeft("Draw Sub Assets", config.drawSubAssets);
                if (newValue != config.drawSubAssets)
                {
                    config.drawSubAssets = newValue;
                    EditorUtility.SetDirty(config);
                    groupsTreeView.Reload();
                }

                using (EditorGUI.ChangeCheckScope changeCheck = new())
                {
                    config.colorBackgrounds = EditorGUILayout.ToggleLeft("Color Backgrounds", config.colorBackgrounds);
                    if (changeCheck.changed) EditorUtility.SetDirty(config);
                }

                string newSearch = searchField.OnToolbarGUI(groupsTreeView.searchString);
                if (newSearch != groupsTreeView.searchString)
                {
                    groupsTreeView.searchString = newSearch;
                    groupsTreeView.Reload();
                }
            }

            Rect treeRect = GUILayoutUtility.GetRect(0, 100000, 0, 100000);
            treeRect.y -= 1;
            groupsTreeView.OnGUI(treeRect);
        }

        [MenuItem("Tools/Mods/Addressables Groups (SDK)")]
        public static void ShowWindow()
        {
            AddressablesGroupsWindow window = GetWindow<AddressablesGroupsWindow>("Addressables Groups (SDK)");
            window.minSize = new Vector2(350, 400);
            window.Show();
        }

        public void LoadTreeView()
        {
            if (treeViewState == null) treeViewState = new TreeViewState();
            groupsTreeView = new AddressablesGroupsTreeView(treeViewState, config);
        }

        public void LoadSearch()
        {
            searchField = new SearchField();
            searchField.downOrUpArrowKeyPressed += groupsTreeView.SetFocusAndEnsureSelectedItem;
        }
    }
}