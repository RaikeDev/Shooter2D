using _Project.Scripts.Objects;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace _Project.Scripts.Levels
{
    public sealed class StartLevelRoute : MonoBehaviour
    {
        [SerializeField] private Door door;
        [SerializeField] private BoxCollider2D accessCard;
        [SerializeField] private BoxCollider2D exit;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private UIDocument routeHud;

        private Label objective;
        private VisualElement cardMarker;
        private VisualElement doorMarker;
        private VisualElement exitMarker;
        private bool hasCard;
        private bool doorOpened;
        private bool loadingResult;

        private void Start()
        {
            VisualElement hud = routeHud.rootVisualElement;
            objective = hud.Q<Label>("objective");
            cardMarker = hud.Q("card-marker");
            doorMarker = hud.Q("door-marker");
            exitMarker = hud.Q("exit-marker");
        }

        private void LateUpdate()
        {
            // Keep both rooms in view even when the Game view narrows.
            viewCamera.orthographicSize = Mathf.Max(7.5f, 10.7f / viewCamera.aspect);
            PlaceMarker(cardMarker, accessCard.transform.position);
            PlaceMarker(doorMarker, door.ClosedBarrier.transform.TransformPoint(door.ClosedBarrier.offset));
            PlaceMarker(exitMarker, exit.transform.position);

            if (hasCard && !doorOpened && door.IsOpen)
            {
                doorOpened = true;
                objective.text = "Пройдите к выходу";
                doorMarker.RemoveFromClassList("route-marker--active");
                exitMarker.AddToClassList("route-marker--active");
            }
        }

        private void OnTriggerEnter2D(Collider2D contact)
        {
            if (contact == accessCard && !hasCard)
            {
                hasCard = true;
                accessCard.gameObject.SetActive(false);
                door.Unlock();
                cardMarker.style.display = DisplayStyle.None;
                doorMarker.AddToClassList("route-marker--active");
                objective.text = "Откройте дверь · E / Y";
            }
            else if (contact == exit && hasCard && (doorOpened || door.IsOpen) && !loadingResult)
            {
                loadingResult = true;
                SceneManager.LoadSceneAsync("FinishLevel");
            }
        }

        private void PlaceMarker(VisualElement marker, Vector3 position)
        {
            Vector3 viewport = viewCamera.WorldToViewportPoint(position);
            marker.style.left = Length.Percent(viewport.x * 100f);
            marker.style.top = Length.Percent((1f - viewport.y) * 100f);
        }
    }
}
