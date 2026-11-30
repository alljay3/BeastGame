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

        [MenuItem("Tools/Animal Arena/Run Stamina Report")]
        public static void RunStaminaReport()
        {
            BalanceSimulator.RunStaminaReport();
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

        /// <summary>
        /// Полный сброс: локальное сохранение и отметка обучения. Если игрок авторизован,
        /// при следующем запуске свежий профиль перезапишет облачное сохранение.
        /// </summary>
        [MenuItem("Tools/Animal Arena/Полный сброс прогресса")]
        public static void ResetAllProgress()
        {
            PlayerPrefs.DeleteKey(SaveManager.PrefsKey);
            Tutorial.ResetProgressFlag();
            PlayerPrefs.Save();

            Debug.Log("[AnimalArena] Полный сброс выполнен. Локальное сохранение: " +
                      (PlayerPrefs.HasKey(SaveManager.PrefsKey) ? "осталось" : "удалено") +
                      " · обучение: " +
                      (PlayerPrefs.HasKey(Tutorial.PrefsKey) ? "пройдено" : "сброшено") +
                      ". Облако перезапишется при следующем запуске.");
        }
    }
}
#endif
