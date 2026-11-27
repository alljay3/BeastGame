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
    [InitializeOnLoadMethod]
    static void ApplyWebGLTemplate()
    {
        if (YG2.platform != "YandexGames") return;
        if (!AssetDatabase.IsValidFolder("Assets/WebGLTemplates/YandexGames")) return;
        if (PlayerSettings.WebGL.template == "PROJECT:YandexGames") return;

        PlayerSettings.WebGL.template = "PROJECT:YandexGames";
        AssetDatabase.SaveAssets();
        Debug.Log("[BeastGame] WebGL template set to YandexGames.");
    }
}
#endif
