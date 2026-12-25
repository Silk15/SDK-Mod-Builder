using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace ThunderRoad.Mods.Editor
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
            LoadTreeView();
            LoadSearch();
        }

        public void OnGUI()
        {
            if (AddressableAssetSettingsDefaultObject.Settings == null)
            {
                EditorGUILayout.HelpBox("Addressables settings not found. Please initialize Addressables first :(", MessageType.Error);
                if (GUILayout.Button("Create Addressables Settings")) AddressableAssetSettingsDefaultObject.GetSettings(true);
                return;
            }

            using (new GUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Expand All", EditorStyles.toolbarButton)) groupsTreeView.ExpandAll();
                if (GUILayout.Button("Collapse All", EditorStyles.toolbarButton)) groupsTreeView.CollapseAll();
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton)) groupsTreeView.Reload();

                GUILayout.FlexibleSpace();
                config.warnIfNoLabels = EditorGUILayout.ToggleLeft("Warn If No Labels", config.warnIfNoLabels);
                bool newValue = EditorGUILayout.ToggleLeft("Draw Sub Assets", config.drawSubAssets);
                if (newValue != config.drawSubAssets)
                {
                    config.drawSubAssets = newValue;
                    groupsTreeView.Reload();
                }

                config.colorBackgrounds = EditorGUILayout.ToggleLeft("Color Backgrounds", config.colorBackgrounds);
                groupsTreeView.searchString = searchField.OnToolbarGUI(groupsTreeView.searchString);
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