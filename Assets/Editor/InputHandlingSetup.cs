using UnityEditor;
using UnityEngine;

/// <summary>Вмикає "Both" для Active Input Handling, щоб працював стандартний UnityEngine.Input.</summary>
public static class InputHandlingSetup
{
    [MenuItem("Labs/Setup/Enable legacy Input (Both)")]
    public static void EnableBoth()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0)
        {
            Debug.LogError("[Labs] ProjectSettings.asset not found");
            return;
        }

        var so = new SerializedObject(assets[0]);
        SerializedProperty prop = so.FindProperty("activeInputHandler");
        if (prop == null)
        {
            Debug.LogError("[Labs] activeInputHandler property not found");
            return;
        }

        if (prop.intValue == 2)
        {
            Debug.Log("[Labs] Active Input Handling is already 'Both'");
            return;
        }

        prop.intValue = 2; // 0 = Old, 1 = New, 2 = Both
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log("[Labs] Active Input Handling set to 'Both'. Restart the Editor if it asks for it.");
    }
}
