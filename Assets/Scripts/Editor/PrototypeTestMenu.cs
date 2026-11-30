#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace AnimalArena
{
    /// <summary>Меню для запуска самопроверки прототипа без входа в Play Mode.</summary>
    public static class PrototypeTestMenu
    {
        [MenuItem("Tools/Animal Arena/Run Self-Tests")]
        public static void RunSelfTests()
        {
            PrototypeTests.RunAll();
        }

        [MenuItem("Tools/Animal Arena/Run Balance Report")]
        public static void RunBalanceReport()
        {
            BalanceSimulator.RunAll(5);
        }

        [MenuItem("Tools/Animal Arena/Run Quick Matchups")]
        public static void RunQuickMatchups()
        {
            BalanceSimulator.RunMatchups();
            BalanceSimulator.RunUniqueDuels(100);
        }

        [MenuItem("Tools/Animal Arena/Open Game Scene")]
        public static void OpenGameScene()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            Selection.activeGameObject = null;
            Debug.Log("Открой Play Mode: UI Animal Arena создаётся автоматически.");
        }

        [MenuItem("Tools/Animal Arena/Сбросить обучение")]
        public static void ResetTutorial()
        {
            Tutorial.ResetProgressFlag();
            Debug.Log("Обучение сброшено: следующий запуск начнётся с самого начала.");
        }
    }
}
#endif
