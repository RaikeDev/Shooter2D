using UnityEngine;
using UnityEngine.SceneManagement;

namespace _Project.Scripts.Levels
{
    [DefaultExecutionOrder(-100)]
    public sealed class BunkerLevel : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D player;
        [SerializeField] private Camera viewCamera;
        [SerializeField, Range(0f, 55f)] private float viewPitch;
        [SerializeField] private Transform[] sharedWallFaces = System.Array.Empty<Transform>();
        [SerializeField] private SpriteRenderer stairDoorFace;
        [SerializeField] private Transform stairDoorSill;
        [SerializeField] private Vector2 startPoint;
        [SerializeField] private Rect cameraBounds;
        [SerializeField] private GameObject exitReadyLight;
        [SerializeField] private GameObject exitCompleteLight;
        [SerializeField] private BunkerRouteHud routeHud;
        [SerializeField] private Transform checkpoint;
        [SerializeField] private Transform exit;
        [SerializeField] private BoxCollider2D ladderUseZone;
        [SerializeField] private BunkerPowerConsole powerConsole;
        [SerializeField] private string nextScene;

        private Vector2 respawnPoint;
        private Vector3 cameraVelocity;
        private bool checkpointReached;
        private bool exitShown;
        private bool ladderPromptShown;
        private bool finished;
        private bool pendingRespawn;
        private float ignoreHazardsUntil;

        private bool CanExit => powerConsole != null ? powerConsole.IsPowered : checkpointReached;
        private bool IsLastLevel => string.IsNullOrEmpty(nextScene);
        private bool IsNearLadder => ladderUseZone != null && ladderUseZone.OverlapPoint(player.position);

        public void Configure(Rigidbody2D actor, Camera camera, Vector2 spawn, Rect bounds,
            GameObject readyLight, GameObject completeLight)
        {
            player = actor;
            viewCamera = camera;
            startPoint = spawn;
            cameraBounds = bounds;
            exitReadyLight = readyLight;
            exitCompleteLight = completeLight;
            InitializeView();
        }

        private void Awake()
        {
            respawnPoint = startPoint;
            InitializeView();
        }

        private void Start()
        {
            exitReadyLight.SetActive(false);
            routeHud.Initialize(viewCamera, IsLastLevel ? "ЛАБОРАТОРИЯ" : "БУНКЕР");
            if (powerConsole != null)
                routeHud.ShowObjective("Восстановите питание лаборатории (E / Y)", "ЩИТОК", powerConsole.transform);
            else
                routeHud.ShowObjective("Доберитесь до контрольной точки", "КОНТРОЛЬНАЯ ТОЧКА", checkpoint);
        }

        private void Update()
        {
            if (player == null || finished)
                return;

            // PlayerAttack must project the cursor using this frame's camera position.
            Vector3 target = CameraPosition(player.position);
            viewCamera.transform.position = Vector3.SmoothDamp(viewCamera.transform.position, target,
                ref cameraVelocity, 0.16f);

            if (!CanExit)
                return;

            bool nearLadder = IsNearLadder;
            if (exitShown && ladderPromptShown == nearLadder)
                return;

            exitShown = true;
            ladderPromptShown = nearLadder;
            exitReadyLight.SetActive(true);
            if (IsLastLevel)
                routeHud.ShowObjective("Доберитесь до финального шлюза", "ШЛЮЗ", exit);
            else
                routeHud.ShowObjective(nearLadder ? "Нажмите E или Y, чтобы спуститься" : "Доберитесь до лестницы вниз",
                    "ЛЕСТНИЦА ВНИЗ", nearLadder ? null : exit);
        }

        private void LateUpdate()
        {
            if (player == null)
                return;

            UpdateWallFaces();
            UpdateStairDoorLayer();
        }

        private void InitializeView()
        {
            viewCamera.transform.rotation = Quaternion.Euler(-viewPitch, 0f, 0f);
            viewCamera.transform.position = CameraPosition(startPoint);
            UpdateWallFaces();
            UpdateStairDoorLayer();
        }

        private void UpdateWallFaces()
        {
            foreach (Transform face in sharedWallFaces)
            {
                if (face == null)
                    continue;

                bool visible = player.position.y < face.position.y;
                if (face.gameObject.activeSelf != visible)
                    face.gameObject.SetActive(visible);
            }
        }

        private void UpdateStairDoorLayer()
        {
            if (stairDoorFace == null || stairDoorSill == null)
                return;

            float distance = player.position.y - stairDoorSill.position.y;
            bool behind = distance > 0f;
            stairDoorFace.sortingOrder = behind ? 35 : 23;

            // The stairwell lies behind the raised door when viewed from the main hall.
            Color tint = stairDoorFace.color;
            tint.a = behind ? Mathf.Lerp(.70f, 1f, Mathf.InverseLerp(.75f, 1.70f, distance)) : 1f;
            stairDoorFace.color = tint;
        }

        private Vector3 CameraPosition(Vector2 focus)
        {
            float halfHeight = viewCamera.orthographicSize;
            float halfWidth = halfHeight * viewCamera.aspect;
            float floorHalfHeight = halfHeight / Mathf.Cos(viewPitch * Mathf.Deg2Rad);
            var center = new Vector3(
                FrameAxis(focus.x, cameraBounds.xMin, cameraBounds.xMax, halfWidth),
                FrameAxis(focus.y, cameraBounds.yMin, cameraBounds.yMax, floorHalfHeight),
                0f);
            return center - viewCamera.transform.forward * 18f;
        }

        private static float FrameAxis(float position, float min, float max, float halfSize)
        {
            return max - min > 2f * halfSize
                ? Mathf.Clamp(position, min + halfSize, max - halfSize)
                : (min + max) * 0.5f;
        }

        internal bool IsPlayer(Collider2D contact)
        {
            return contact.attachedRigidbody == player && !contact.isTrigger;
        }

        internal void RecordCheckpoint(Vector2 position)
        {
            if (checkpointReached || finished)
                return;

            checkpointReached = true;
            respawnPoint = position;
        }

        internal void ResetAtCheckpoint()
        {
            if (finished || Time.time < ignoreHazardsUntil)
                return;

            ignoreHazardsUntil = Time.time + 0.5f;
            pendingRespawn = true;
        }

        private void FixedUpdate()
        {
            if (!pendingRespawn)
                return;

            pendingRespawn = false;
            player.linearVelocity = Vector2.zero;
            player.angularVelocity = 0;
            player.position = respawnPoint;
            cameraVelocity = Vector3.zero;
            viewCamera.transform.position = CameraPosition(respawnPoint);
        }

        internal bool TryDescend()
        {
            if (IsLastLevel || !CanExit || !IsNearLadder)
                return false;

            if (!finished)
            {
                CompleteExit();
                SceneManager.LoadSceneAsync(nextScene);
            }
            return true;
        }

        internal void ReachExit()
        {
            if (!IsLastLevel || finished || !CanExit)
                return;

            CompleteExit();
            player.gameObject.SetActive(false);
            routeHud.ShowVictory();
        }

        private void CompleteExit()
        {
            finished = true;
            exitReadyLight.SetActive(false);
            exitCompleteLight.SetActive(true);
        }
    }
}
