#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using YG;

/// <summary>
/// Выбирает WebGL-шаблон Yandex Games, когда активна платформа YandexGames.
/// Шаблон нужен для загрузки /sdk.js — без него реклама, авторизация и облако
/// в собранном WebGL не работают.
/// </summary>
public static class PluginYGSetup
{
    const string YandexTemplate = "PROJECT:YandexGames";

    [InitializeOnLoadMethod]
    static void ApplyWebGLTemplate()
    {
        if (YG2.platform != "YandexGames") return;
        if (!AssetDatabase.IsValidFolder("Assets/WebGLTemplates/YandexGames")) return;

        bool changed = false;

        // Глобальная настройка PlayerSettings.
        if (PlayerSettings.WebGL.template != YandexTemplate)
        {
            PlayerSettings.WebGL.template = YandexTemplate;
            changed = true;
        }

        // Unity 6 Build Profiles хранят собственные копии PlayerSettings и перекрывают
        // глобальное значение. Без этой правки сборка берёт стандартный шаблон Unity,
        // а PluginYG не находит в нём свои элементы и падает на постобработке.
        if (ApplyTemplateToActiveBuildProfile()) changed = true;

        if (changed)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("[BeastGame] WebGL template set to YandexGames.");
        }
    }

    static bool ApplyTemplateToActiveBuildProfile()
    {
        var profile = UnityEditor.Build.Profile.BuildProfile.GetActiveBuildProfile();
        if (profile == null) return false;

        var serialized = new SerializedObject(profile);
        var settings = serialized.FindProperty("m_PlayerSettingsYaml.m_Settings");
        if (settings == null || !settings.isArray) return false;

        string desired = "|   webGLTemplate: " + YandexTemplate;
        for (int i = 0; i < settings.arraySize; i++)
        {
            var line = settings.GetArrayElementAtIndex(i).FindPropertyRelative("line");
            if (line == null || string.IsNullOrEmpty(line.stringValue)) continue;
            if (!line.stringValue.Contains("webGLTemplate:")) continue;
            if (line.stringValue == desired) return false;

            line.stringValue = desired;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            return true;
        }

        return false;
    }
}
#endif
