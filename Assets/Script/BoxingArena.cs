using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Unity.XR.CoreUtils;

namespace XRBoxing
{
    [RequireComponent(typeof(XROrigin))]
    public sealed class BoxingArena : MonoBehaviour
    {
        [SerializeField] private Transform playerSpawn;
        [SerializeField] private Transform obstacles;
        [SerializeField] private Transform collectibles;
        [SerializeField] private BoxingBot[] bots;

        private readonly List<Transform> coins = new List<Transform>();
        private readonly Dictionary<BoxingBot, Pose> botSpawns = new Dictionary<BoxingBot, Pose>();
        private BoxCollider[] surfaces;
        private readonly List<NavMeshBuildSource> navigation = new List<NavMeshBuildSource>();
        private NavMeshData navData;
        private NavMeshDataInstance navInstance;
        private BoxingPlayer player;
        private Text status;
        private Image damageFlash;
        private float flash;
        private int health;
        private int score;
        private int knockouts;
        private int landedPunches;
        public bool RoundActive { get; private set; }
        public Transform Head => player.Head;
        public Vector3 PlayerPosition => player.Position;

        private void Awake()
        {
            var origin = GetComponent<XROrigin>();
            player = gameObject.AddComponent<BoxingPlayer>();
            player.Configure(this, origin.Camera.transform,
                origin.CameraFloorOffsetObject.transform.Find("Left Controller"),
                origin.CameraFloorOffsetObject.transform.Find("Right Controller"));
            CreateHud(origin.Camera);
            surfaces = obstacles.GetComponentsInChildren<BoxCollider>();
            foreach (var bot in bots)
                botSpawns.Add(bot, new Pose(bot.transform.position, bot.transform.rotation));
            StartRound();
        }

        private void StartRound()
        {
            coins.Clear();
            health = 100;
            score = 0;
            knockouts = 0;
            landedPunches = 0;
            flash = 0;
            player.ResetPosition(playerSpawn.position);
            if (!navInstance.valid)
                BuildNavigation();
            foreach (Transform coin in collectibles)
            {
                coin.gameObject.SetActive(true);
                coins.Add(coin);
            }
            foreach (var bot in bots)
            {
                var spawn = botSpawns[bot];
                if (NavMesh.SamplePosition(spawn.position, out var point, 2, NavMesh.AllAreas))
                    bot.BeginRound(this, point.position, spawn.rotation);
                else
                    Debug.LogError($"No NavMesh spawn for {bot.name}.", bot);
            }
            RoundActive = true;
            RefreshHud();
        }

        private void BuildNavigation()
        {
            navigation.Clear();
            var bounds = surfaces[0].bounds;
            foreach (var surface in surfaces)
            {
                bounds.Encapsulate(surface.bounds);
                var pose = surface.transform;
                var scale = pose.lossyScale;
                navigation.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    size = Vector3.Scale(surface.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))),
                    transform = Matrix4x4.TRS(pose.TransformPoint(surface.center), pose.rotation, Vector3.one)
                });
            }
            bounds.Expand(new Vector3(4, 8, 4));
            navData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), navigation,
                bounds, Vector3.zero, Quaternion.identity);
            if (navData)
                navInstance = NavMesh.AddNavMeshData(navData);
        }

        private void Update()
        {
            flash = Mathf.MoveTowards(flash, 0, Time.unscaledDeltaTime * 2.3f);
            damageFlash.color = new Color(1, 0.04f, 0.04f, flash);
            if (!RoundActive)
                return;

            for (int index = coins.Count - 1; index >= 0; index--)
            {
                var coin = coins[index];
                coin.Rotate(0, 90 * Time.deltaTime, 0);
                Vector3 delta = coin.position - PlayerPosition;
                delta.y = 0;
                if (delta.sqrMagnitude > 0.45f * 0.45f)
                    continue;

                coin.gameObject.SetActive(false);
                coins.RemoveAt(index);
                score++;
                if (coins.Count == 0)
                    RoundActive = false;
                RefreshHud();
            }
        }

        public void Restart()
        {
            if (!RoundActive)
                StartRound();
        }

#if UNITY_EDITOR
        internal Vector3 GetSimulatorPunchEnd(Vector3 guard, Vector3 forward)
        {
            Vector3 end = guard + forward * 1.45f;
            float nearest = 1.65f * 1.65f;
            foreach (var bot in bots)
            {
                if (!bot.TryGetSimulatorPunchTarget(out Vector3 chest))
                    continue;
                Vector3 direction = chest - guard;
                Vector3 planar = Vector3.ProjectOnPlane(direction, Vector3.up);
                if (direction.sqrMagnitude >= nearest || Vector3.Dot(planar.normalized, forward) < 0.5f)
                    continue;
                nearest = direction.sqrMagnitude;
                end = chest;
            }
            return end;
        }
#endif

        public Vector3 ResolvePunch(Vector3 start, Vector3 end)
        {
            if (!RoundActive)
                return Vector3.zero;

            Vector3 travel = end - start;
            if (travel.sqrMagnitude < 0.000001f)
                return Vector3.zero;
            float length = travel.magnitude;
            float closest = length + 0.001f;
            if (Physics.SphereCast(start, 0.09f, travel / length, out var wall, length,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                closest = wall.distance;

            BoxingBot struck = null;
            bool head = false;
            foreach (var bot in bots)
            {
                if (bot.TryContact(start, travel, out float fraction, out bool hitHead)
                    && fraction * length < closest)
                {
                    closest = fraction * length;
                    struck = bot;
                    head = hitHead;
                }
            }

            if (!struck || !struck.Hit(head))
                return Vector3.zero;
            landedPunches++;
            RefreshHud();
            return travel;
        }

        public void DamagePlayer(int amount)
        {
            if (!RoundActive)
                return;
            flash = 0.55f;
            if (player.PracticeMode)
                return;
            health = Mathf.Max(0, health - amount);
            RoundActive = health > 0;
            RefreshHud();
        }

        public void RecordKnockout()
        {
            knockouts++;
            RefreshHud();
        }

        private void CreateHud(Camera camera)
        {
            var hud = new GameObject("Boxing HUD", typeof(Canvas));
            hud.transform.SetParent(camera.transform, false);
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 0.35f;
            canvas.sortingOrder = 20;
            var scaler = hud.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 540);

            damageFlash = new GameObject("Damage flash", typeof(Image)).GetComponent<Image>();
            damageFlash.transform.SetParent(hud.transform, false);
            damageFlash.rectTransform.anchorMin = Vector2.zero;
            damageFlash.rectTransform.anchorMax = Vector2.one;
            damageFlash.rectTransform.offsetMin = Vector2.zero;
            damageFlash.rectTransform.offsetMax = Vector2.zero;
            damageFlash.color = Color.clear;
            damageFlash.raycastTarget = false;

            status = new GameObject("Round status", typeof(Text)).GetComponent<Text>();
            status.transform.SetParent(hud.transform, false);
            status.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            status.fontSize = 22;
            status.alignment = TextAnchor.UpperCenter;
            status.color = Color.white;
            status.raycastTarget = false;
            var shadow = status.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            status.rectTransform.anchorMin = new Vector2(0.08f, 0.52f);
            status.rectTransform.anchorMax = new Vector2(0.92f, 0.81f);
            status.rectTransform.offsetMin = Vector2.zero;
            status.rectTransform.offsetMax = Vector2.zero;
        }

        internal void RefreshHud()
        {
            status.text = $"HP {health}    |    Collect {score}/{collectibles.childCount}    |    Hits {landedPunches}    |    KO {knockouts}";
            if (player.SimulatorActive)
                status.text += player.PracticeMode ? "\nPractice: ON (F)    |    J: Punch" : "\nPractice: OFF (F)    |    J: Punch";
            if (!RoundActive)
                status.text += (health == 0 ? "\nRound over" : "\nAll collected")
                    + (player.SimulatorActive ? " • Press Enter to restart" : " • Press A to restart");
        }

        private void ReleaseNavMesh()
        {
            if (navInstance.valid)
                navInstance.Remove();
            if (navData)
                Destroy(navData);
        }

        private void OnDestroy() => ReleaseNavMesh();
    }
}
