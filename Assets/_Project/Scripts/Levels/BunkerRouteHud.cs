using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace _Project.Scripts.Levels
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class BunkerRouteHud : MonoBehaviour
    {
        private Camera viewCamera;
        private Transform destination;
        private VisualElement header;
        private Label objective;
        private VisualElement marker;
        private Label markerText;
        private VisualElement result;
        private Button replayButton;

        internal void Initialize(Camera camera, string levelName)
        {
            viewCamera = camera;
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            header = root.Q("goal-header");
            header.Q<Label>("location").text = levelName;
            objective = root.Q<Label>("objective");
            marker = root.Q("route-marker");
            markerText = marker.Q<Label>();
            result = root.Q("result");
            replayButton = result.Q<Button>("replay");
            replayButton.clicked += Restart;
        }

        internal void ShowObjective(string text, string destinationName, Transform target)
        {
            objective.text = text;
            markerText.text = destinationName;
            destination = target;
            marker.style.display = target != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        internal void ShowVictory()
        {
            destination = null;
            header.style.display = DisplayStyle.None;
            marker.style.display = DisplayStyle.None;
            result.style.display = DisplayStyle.Flex;
            replayButton.Focus();
        }

        private void LateUpdate()
        {
            if (destination == null)
                return;

            Vector3 viewport = viewCamera.WorldToViewportPoint(destination.position);
            // Keep the destination visible at the edge while it is outside the camera view.
            float x = Mathf.Clamp(viewport.x, 0.15f, 0.85f);
            float y = Mathf.Clamp(1f - viewport.y, 0.20f, 0.90f);
            marker.style.left = Length.Percent(x * 100f);
            marker.style.top = Length.Percent(y * 100f);
        }

        private void Restart()
        {
            replayButton.SetEnabled(false);
            SceneManager.LoadSceneAsync("Level_01");
        }

        private void OnDestroy()
        {
            if (replayButton != null)
                replayButton.clicked -= Restart;
        }
    }
}
