using UnityEngine;
using UnityEngine.AI;

namespace XRBoxing
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class BoxingBot : MonoBehaviour
    {
        private static readonly int Moving = Animator.StringToHash("Moving");
        private static readonly int Punch = Animator.StringToHash("Punch");
        private static readonly int HitHead = Animator.StringToHash("HitHead");
        private static readonly int HitBody = Animator.StringToHash("HitBody");
        private static readonly int Knock = Animator.StringToHash("Knock");
        private static readonly int Getup = Animator.StringToHash("Getup");

        private BoxingArena arena;
        private NavMeshAgent agent;
        private Animator animator;
        private Transform head;
        private Transform chest;
        private int health = 5;
        private float nextAttack;
        private float impactAt = float.PositiveInfinity;
        private float recoverAt;
        private float reactUntil;
        private float nextPathAt;
        private const float Reach = 1.3f;
        public enum State { Idle, Chase, Attack, Stunned }
        public State CurrentState { get; private set; }

        public void BeginRound(BoxingArena match, Vector3 spawn, Quaternion rotation)
        {
            arena = match;
            animator = GetComponentInChildren<Animator>();
            animator.Rebind();
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            agent = GetComponent<NavMeshAgent>();
            agent.radius = 0.34f;
            agent.height = 1.75f;
            agent.speed = 2.15f;
            agent.angularSpeed = 480;
            agent.stoppingDistance = 0.93f;
            agent.acceleration = 12;
            agent.updateRotation = false;
            agent.enabled = false;
            transform.SetPositionAndRotation(spawn, rotation);
            agent.enabled = true;
            if (agent.isOnNavMesh)
                agent.ResetPath();
            health = 5;
            nextAttack = reactUntil = nextPathAt = recoverAt = 0;
            impactAt = float.PositiveInfinity;
            SetState(State.Idle);
        }

        private void Update()
        {
            if (!arena || !agent.isOnNavMesh)
                return;

            if (!arena.RoundActive)
            {
                SetState(State.Idle);
                impactAt = float.PositiveInfinity;
                return;
            }

            if (health == 0)
            {
                if (Time.time >= recoverAt)
                {
                    health = 5;
                    animator.SetTrigger(Getup);
                    nextAttack = Time.time + 1f;
                    reactUntil = nextAttack;
                }
                else
                    return;
            }

            Vector3 target = arena.PlayerPosition;
            Vector3 heading = target - transform.position;
            heading.y = 0;
            float distance = heading.magnitude;
            bool canStrike = distance <= Reach && ClearLine();
            if (Time.time >= impactAt)
            {
                impactAt = float.PositiveInfinity;
                if (canStrike)
                    arena.DamagePlayer(10);
            }

            if (Time.time < reactUntil)
                SetState(State.Idle);
            else if (canStrike)
            {
                SetState(State.Attack);
                Face(heading);
                if (Time.time >= nextAttack)
                {
                    animator.SetTrigger(Punch);
                    impactAt = Time.time + 0.32f;
                    nextAttack = Time.time + 1.5f;
                }
            }
            else if (distance <= 10)
            {
                SetState(State.Chase);
                if (Time.time >= nextPathAt)
                {
                    nextPathAt = Time.time + 0.15f;
                    if (NavMesh.SamplePosition(target, out var point, 1.4f, NavMesh.AllAreas))
                        agent.SetDestination(point.position);
                }
                Face(agent.desiredVelocity.sqrMagnitude > 0.01f ? agent.desiredVelocity : heading);
            }
            else
                SetState(State.Idle);

            animator.SetBool(Moving, CurrentState == State.Chase && agent.velocity.sqrMagnitude > 0.03f);
        }

        private bool ClearLine()
        {
            Vector3 origin = transform.position + Vector3.up * 1.2f;
            var delta = arena.Head.position - origin;
            return !Physics.Raycast(origin, delta.normalized, out var hit, delta.magnitude,
                       Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                   || hit.collider.GetComponentInParent<BoxingPlayer>() != null;
        }

        private void Face(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), 480 * Time.deltaTime);
        }

        private void SetState(State next)
        {
            CurrentState = next;
            if (agent.isOnNavMesh)
                agent.isStopped = next != State.Chase;
            if (next != State.Chase)
                animator.SetBool(Moving, false);
        }

        private Vector3 ChestPosition => chest ? chest.position : transform.position + Vector3.up * 1.15f;

#if UNITY_EDITOR
        internal bool TryGetSimulatorPunchTarget(out Vector3 target)
        {
            target = ChestPosition;
            return health > 0;
        }
#endif

        public bool TryContact(Vector3 start, Vector3 travel, out float fraction, out bool hitHead)
        {
            fraction = float.PositiveInfinity;
            hitHead = false;
            if (health <= 0 || !arena.RoundActive)
                return false;

            Vector3 headPosition = head ? head.position : transform.position + Vector3.up * 1.65f;
            float headHit = ContactFraction(start, travel, headPosition, 0.25f);
            float bodyHit = ContactFraction(start, travel, ChestPosition, 0.36f);
            hitHead = headHit <= bodyHit;
            fraction = Mathf.Min(headHit, bodyHit);
            return fraction <= 1;
        }

        private static float ContactFraction(Vector3 start, Vector3 travel, Vector3 center, float radius)
        {
            Vector3 offset = start - center;
            float distance = Vector3.Dot(offset, offset) - radius * radius;
            float approach = Vector3.Dot(offset, travel);
            // A hand already inside a hit area must withdraw before it can hit again.
            if (distance <= 0 || approach >= 0)
                return float.PositiveInfinity;
            float scale = travel.sqrMagnitude;
            float discriminant = approach * approach - scale * distance;
            return discriminant < 0 ? float.PositiveInfinity : (-approach - Mathf.Sqrt(discriminant)) / scale;
        }

        public bool Hit(bool hitHead)
        {
            if (health == 0 || Time.time < reactUntil)
                return false;

            health = Mathf.Max(0, health - (hitHead ? 2 : 1));
            animator.ResetTrigger(Punch);
            impactAt = float.PositiveInfinity;
            if (health == 0)
            {
                SetState(State.Stunned);
                animator.SetTrigger(Knock);
                recoverAt = Time.time + 3.5f;
                arena.RecordKnockout();
            }
            else
            {
                SetState(State.Idle);
                animator.SetTrigger(hitHead ? HitHead : HitBody);
                reactUntil = Time.time + 0.32f;
                nextAttack = Mathf.Max(nextAttack, reactUntil + 0.15f);
            }
            return true;
        }
    }
}
