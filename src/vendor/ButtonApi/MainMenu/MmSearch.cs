using System;
using System.Collections.Generic;
using Il2CppTMPro;
using UnityEngine;

namespace VRTool.ButtonApi.MainMenu
{
    /// <summary>
    /// Makes the "Search for settings" field work on our Main Menu pages (Infinium, VRC Tweaks...).
    /// </summary>
    /// <remarks>
    /// Our pages are clones of VRChat's Settings page, so they carry VRChat's search field - but
    /// VRChat's search only knows VRChat's own settings list, and our rows were never in it. Typing
    /// "Flight" found nothing and went nowhere.
    ///
    /// So we read the field ourselves (a TMP_InputField at
    /// ScrollRect_Content/Header_MM_H2/RightItemContainer/Search Field/Layout/KeyboardInput) and filter
    /// our own content: while there is a query, EVERY tab's section is shown, only rows whose text
    /// matches stay (a category whose name matches keeps all its rows), empty categories and sections
    /// hide, and VRChat's "no results" panel shows when nothing matched. Clearing the field puts every
    /// row back and returns to the tab that was open. Only objects we built are ever switched.
    /// Re-asserted a few times a second while a query is up, because VRChat's own search component
    /// reacts to the same field.
    /// </remarks>
    internal static class MmSearch
    {
        private const string FieldPath =
            "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container/ScrollRect_Content/Header_MM_H2/RightItemContainer/Search Field/Layout/KeyboardInput";

        private const string NoResultsPath =
            "Menu_MM_DynamicSidePanel/Panel_SectionList/ScrollRect_Navigation_Container/ScrollRect_Content/Viewport/Panel_NoSearchResults_Message";

        private sealed class State
        {
            internal Controls.Menu Menu;
            internal TMP_InputField Field;
            internal string Query = string.Empty;
            internal Controls.SubMenu Before;
            internal float ReassertAt;
            internal readonly List<GameObject> Hidden = new();
        }

        private static readonly List<State> States = new();

        internal static void Register(Controls.Menu menu)
        {
            if (menu == null) return;
            foreach (State s in States) if (s.Menu == menu) return;
            States.Add(new State { Menu = menu });
        }

        /// <summary>Per frame from the Main Menu tick. Cheap: one field read per open page of ours.</summary>
        internal static void Tick()
        {
            for (int i = 0; i < States.Count; i++)
            {
                State s = States[i];
                try
                {
                    GameObject root = s.Menu?.GetGameObject();
                    if (root == null || !root.activeInHierarchy) continue;

                    if (s.Field == null)
                    {
                        s.Field = root.transform.Find(FieldPath)?.GetComponent<TMP_InputField>();
                        if (s.Field == null) continue;
                    }

                    string q = Clean(s.Field.text);
                    if (q != s.Query)
                    {
                        if (s.Query.Length == 0 && q.Length > 0) s.Before = s.Menu.CurrentSubMenu;
                        s.Query = q;
                        Apply(s);
                    }
                    else if (q.Length > 0 && Time.unscaledTime >= s.ReassertAt)
                    {
                        Apply(s);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warn("[MmSearch] " + ex.Message);
                }
            }
        }

        private static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.Replace("​", string.Empty).Trim();
        }

        private static void Apply(State s)
        {
            s.ReassertAt = Time.unscaledTime + 0.3f;
            Transform content = s.Menu.GetContentLayout();
            if (content == null) return;

            // Put back whatever the last query hid.
            foreach (GameObject go in s.Hidden) if (go != null) go.SetActive(true);
            s.Hidden.Clear();

            GameObject noResults = s.Menu.GetGameObject().transform.Find(NoResultsPath)?.gameObject;

            if (s.Query.Length == 0)
            {
                if (noResults != null) noResults.SetActive(false);
                content.gameObject.SetActive(true);
                Controls.SubMenu back = s.Before ?? s.Menu.CurrentSubMenu;
                if (back != null) s.Menu.ShowSubMenu(back);
                s.Before = null;
                return;
            }

            string q = s.Query.ToLowerInvariant();
            int matches = 0;

            for (int i = 0; i < content.childCount; i++)
            {
                Transform section = content.GetChild(i);
                if (section == null || section.name.Contains("ExtraSpace")) continue;

                int inSection = 0;
                for (int c = 0; c < section.childCount; c++)
                {
                    Transform category = section.GetChild(c);
                    if (category == null) continue;

                    string catName = CategoryName(category).ToLowerInvariant();
                    bool catMatches = catName.Length > 0 && catName.Contains(q);

                    Transform rows = category.Find("Settings_Panel_1/VerticalLayoutGroup");
                    int inCategory = 0;

                    if (rows == null)
                    {
                        // A custom block (keybinds, wheel...): one unit, matched on all its text.
                        bool hit = catMatches || AllText(category).Contains(q);
                        if (hit) inCategory = 1;
                    }
                    else
                    {
                        for (int r = 0; r < rows.childCount; r++)
                        {
                            Transform row = rows.GetChild(r);
                            if (row == null || !row.gameObject.activeSelf) continue;
                            if (row.name == "Background_Info") continue;

                            bool hit = catMatches || AllText(row).Contains(q);
                            if (hit) inCategory++;
                            else Hide(s, row.gameObject);
                        }
                    }

                    if (inCategory == 0) Hide(s, category.gameObject);
                    inSection += inCategory;
                }

                // Every section with a match is shown at once - the results span all tabs.
                if (inSection > 0)
                {
                    if (!section.gameObject.activeSelf) { section.gameObject.SetActive(true); }
                }
                else if (section.gameObject.activeSelf)
                {
                    Hide(s, section.gameObject);
                }

                matches += inSection;
            }

            content.gameObject.SetActive(true);
            if (noResults != null) noResults.SetActive(matches == 0);
        }

        private static void Hide(State s, GameObject go)
        {
            if (go == null || !go.activeSelf) return;
            go.SetActive(false);
            s.Hidden.Add(go);
        }

        private static string CategoryName(Transform category)
        {
            Transform label = category.Find("MM_Foldout/Label");
            var tmp = label != null ? label.GetComponent<TextMeshProUGUI>() : null;
            return tmp != null ? (tmp.text ?? string.Empty) : string.Empty;
        }

        private static string AllText(Transform t)
        {
            var sb = new System.Text.StringBuilder();
            foreach (TextMeshProUGUI tmp in t.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (tmp != null && !string.IsNullOrEmpty(tmp.text)) sb.Append(tmp.text).Append(' ');
            return sb.ToString().ToLowerInvariant();
        }
    }
}
