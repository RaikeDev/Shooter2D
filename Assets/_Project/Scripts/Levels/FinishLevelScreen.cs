using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace _Project.Scripts.Levels
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class FinishLevelScreen : MonoBehaviour
    {
        private Button replayButton;

        private void Start()
        {
            replayButton = GetComponent<UIDocument>().rootVisualElement.Q<Button>("replay");
            replayButton.clicked += Replay;
            replayButton.Focus();
        }

        private void OnDestroy()
        {
            if (replayButton != null)
                replayButton.clicked -= Replay;
        }

        private void Replay()
        {
            replayButton.SetEnabled(false);
            SceneManager.LoadSceneAsync("StartLevel");
        }
    }
}
