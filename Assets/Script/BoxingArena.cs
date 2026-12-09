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
        [SerializeField] private GameObject boxerModel;
        [SerializeField] private RuntimeAnimatorController boxerController;

        private static readonly Vector3[] CoinPositions =
        {
            new Vector3(-4, 0.9f, 0), new Vector3(4, 0.9f, 0),
            new Vector3(0, 0.9f, 1), new Vector3(-3, 0.9f, 5), new Vector3(3, 0.9f, 5)
        };

        private readonly List<Transform> coins = new List<Transform>();
        private readonly List<BoxingBot> bots = new List<BoxingBot>();
        private readonly List<NavMeshBuildSource> navigation = new List<NavMeshBuildSource>();
        private MaterialPropertyBlock surfaceColor;
        private GameObject round;
        private NavMeshData navData;
        private NavMeshDataInstance navInstance;
        private BoxingPlayer player;
        private Text status;
        private Image damageFlash;
        private float flash;
        private int health;
        private int score;
        private int knockouts;
        public bool RoundActive { get; private set; }
        public Transform Head => player.Head;
        public Vector3 PlayerPosition => player.Position;

        private void Awake()
        {
            surfaceColor = new MaterialPropertyBlock();
            var origin = GetComponent<XROrigin>();
            player = gameObject.AddComponent<BoxingPlayer>();
            player.Configure(this, origin.Camera.transform,
                origin.CameraFloorOffsetObject.transform.Find("Left Controller"),
                origin.CameraFloorOffsetObject.transform.Find("Right Controller"));
            CreateHud(origin.Camera);
            StartRound();
        }

        private void StartRound()
        {
            if (round)
            {
                round.SetActive(false);
                Destroy(round);
                ReleaseNavMesh();
            }

            navigation.Clear();
            coins.Clear();
            bots.Clear();
            round = new GameObject("Boxing Arena");
            health = 100;
            score = 0;
            knockouts = 0;
            flash = 0;
            player.ResetPosition(new Vector3(0, 0.08f, -4));
            CreateBox("Floor", new Vector3(0, -0.25f, 0), new Vector3(14, 0.5f, 15), new Color(0.25f, 0.33f, 0.37f));
            var wallColor = new Color(0.28f, 0.48f, 0.55f);
            CreateBox("West wall", new Vector3(-7, 0.65f, 0), new Vector3(0.25f, 1.3f, 15), wallColor);
            CreateBox("East wall", new Vector3(7, 0.65f, 0), new Vector3(0.25f, 1.3f, 15), wallColor);
            CreateBox("South wall", new Vector3(0, 0.65f, -7.5f), new Vector3(14, 1.3f, 0.25f), wallColor);
            CreateBox("North wall", new Vector3(0, 0.65f, 7.5f), new Vector3(14, 1.3f, 0.25f), wallColor);
            CreateBox("West obstacle", new Vector3(-2.4f, 0.85f, 1.8f), new Vector3(1.4f, 1.7f, 3.2f), wallColor);
            CreateBox("East obstacle", new Vector3(2.4f, 0.85f, 1.8f), new Vector3(1.4f, 1.7f, 3.2f), wallColor);

            navData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), navigation,
                new Bounds(Vector3.zero, new Vector3(18, 8, 20)), Vector3.zero, Quaternion.identity);
            if (navData)
                navInstance = NavMesh.AddNavMeshData(navData);

            foreach (var position in CoinPositions)
            {
                var coin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                coin.name = "Collectible";
                coin.transform.SetParent(round.transform);
                coin.transform.position = position;
                coin.transform.localScale = Vector3.one * 0.32f;
                coin.GetComponent<Collider>().enabled = false;
                SetColor(coin, new Color(1f, 0.73f, 0.2f));
                coins.Add(coin.transform);
            }

            SpawnBot("Boxer A", new Vector3(-3.5f, 0, 4));
            SpawnBot("Boxer B", new Vector3(3.5f, 0, 4));
            RoundActive = true;
            RefreshHud();
        }

        private void CreateBox(string label, Vector3 position, Vector3 size, Color color)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label;
            box.transform.SetParent(round.transform);
            box.transform.position = position;
            box.transform.localScale = size;
            SetColor(box, color);
            navigation.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = size,
                transform = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one)
            });
        }

        private void SetColor(GameObject surface, Color color)
        {
            surfaceColor.SetColor("_Color", color);
            surface.GetComponent<Renderer>().SetPropertyBlock(surfaceColor);
        }

        private void SpawnBot(string label, Vector3 position)
        {
            if (!NavMesh.SamplePosition(position, out var spawn, 2, NavMesh.AllAreas))
            {
                Debug.LogError($"No NavMesh spawn for {label}.", this);
                return;
            }

            var root = new GameObject(label);
            root.transform.SetParent(round.transform);
            root.transform.position = spawn.position;
            var visual = Instantiate(boxerModel, root.transform);
            var animator = visual.GetComponent<Animator>();
            animator.runtimeAnimatorController = boxerController;
            animator.applyRootMotion = false;
            var bot = root.AddComponent<BoxingBot>();
            bot.Configure(this, animator);
            bots.Add(bot);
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

                Destroy(coin.gameObject);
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

        public Vector3 ResolvePunch(Vector3 start, Vector3 end, Vector3 velocity)
        {
            if (!RoundActive || velocity.sqrMagnitude < 1.15f * 1.15f)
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

            return struck && struck.Hit(head) ? travel : Vector3.zero;
        }

        public void DamagePlayer(int amount)
        {
            if (!RoundActive)
                return;
            health = Mathf.Max(0, health - amount);
            flash = 0.55f;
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

        private void RefreshHud()
        {
            status.text = $"HP {health}    |    Collect {score}/{CoinPositions.Length}    |    KO {knockouts}";
            if (!RoundActive)
                status.text += health == 0 ? "\nRound over • Press A to restart" : "\nAll collected • Press A to restart";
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
