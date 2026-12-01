using IngameDebugConsole;
using ReflectionOfAmber.Scripts.GlobalProject;
using UnityEngine;

namespace ReflectionOfAmber.Scripts.DebugHelper
{
    public class DebugConsoleService : MonoBehaviour
    {
        [SerializeField] private DebugLogManager consolePrefab;

        private void OnEnable()
        {
            DebugLogConsole.AddCommand<int, string>("polaroid.add",
                "Add polaroid film. amount must be positive. Example: polaroid.add 10",
                AddPolaroidFilm, "amount");
        }

        private void OnDisable()
        {
            DebugLogConsole.RemoveCommand<int, string>(AddPolaroidFilm);
        }

        public void OpenConsole()
        {
            var console = DebugLogManager.Instance;
            if (!console && consolePrefab)
            {
                console = Instantiate(consolePrefab);
                console.gameObject.tag = "FinalExclude";
            }

            if (!console)
            {
                Debug.LogWarning("Debug console prefab is not assigned.");
                return;
            }

            console.ShowLogWindow();
            DebugLogConsole.LogAllCommands();
        }

        private string AddPolaroidFilm(int amount)
        {
            if (amount <= 0)
                return "Error: amount must be a positive integer. Usage: polaroid.add 10";

            int current = SaveService.CameraFilmLeft;
            if ((long)current + amount > int.MaxValue)
                return "Error: this amount would exceed the maximum film count.";

            SaveService.CameraFilmLeft = current + amount;
            return $"Added {amount} polaroid frames. Film left: {SaveService.CameraFilmLeft}.";
        }
    }
}
