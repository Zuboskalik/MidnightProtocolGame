using MidnightProtocol.Events;
using UnityEngine;
using UnityEngine.AI;

namespace MidnightProtocol.AI
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class StalkerEntity : MonoBehaviour
    {
        [SerializeField, RequiredReference] private GameObject model;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private LayerMask contactBlockers;
        [SerializeField] private AudioSource footsteps;
        [SerializeField] private SubtitleEventChannelSO subtitles;

        private NavMeshAgent agent;
        private Transform target;
        private float previewUntil;
        private float nextRepath;
        private float nextStep;

        public bool IsHunting => agent.enabled;
        public bool IsVisible => model.activeSelf;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            var tint = new MaterialPropertyBlock();
            var color = new Color(0.036f, 0.024f, 0.03f);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.GetPropertyBlock(tint);
                tint.SetColor("_BaseColor", color);
                tint.SetColor("_Color", color);
                renderer.SetPropertyBlock(tint);
            }
            Hide();
        }

        public void ShowSilhouette(Transform player)
        {
            Place(player);
            previewUntil = Time.time + 3f;
        }

        public void StartHunt(Transform player)
        {
            Place(player);
            agent.enabled = true;
            nextRepath = 0f;
            nextStep = 0f;
        }

        public void Hide()
        {
            agent.enabled = false;
            model.SetActive(false);
            target = null;
            if (footsteps != null)
                footsteps.Stop();
        }

        public void WaitAtDoor(Transform point)
        {
            Hide();
            transform.SetPositionAndRotation(point.position, point.rotation);
            model.SetActive(true);
        }

        public bool HasReachedPlayer()
        {
            const float reach = 1.2f;
            if (!IsHunting || !agent.isOnNavMesh || (target.position - transform.position).sqrMagnitude > reach * reach)
                return false;

            var chest = Vector3.up * 0.85f;
            return !Physics.Linecast(transform.position + chest, target.position + chest, contactBlockers,
                QueryTriggerInteraction.Ignore);
        }

        private void Place(Transform player)
        {
            Hide();
            target = player;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            var bestDistance = -1f;
            foreach (var point in spawnPoints)
            {
                if (!NavMesh.SamplePosition(point.position, out var hit, 0.6f, filter))
                    continue;

                var distance = (hit.position - player.position).sqrMagnitude;
                if (distance <= bestDistance)
                    continue;

                bestDistance = distance;
                transform.SetPositionAndRotation(hit.position, point.rotation);
            }

            if (bestDistance < 0f)
                throw new System.InvalidOperationException("Для сущности не найдена точка на NavMesh.");

            model.SetActive(true);
        }

        private void Update()
        {
            if (target == null)
                return;

            if (!IsHunting)
            {
                if (Time.time >= previewUntil || (target.position - transform.position).sqrMagnitude <= 2.25f * 2.25f)
                    Hide();
                return;
            }

            if (!agent.isOnNavMesh)
                return;
            if (footsteps != null && agent.velocity.sqrMagnitude > 0.25f && Time.time >= nextStep)
            {
                footsteps.PlayOneShot(footsteps.clip);
                subtitles?.Raise(new SubtitlePayload("[Шаги в проходе]", 1f));
                nextStep = Time.time + 0.58f;
            }
            if (Time.time < nextRepath)
                return;
            nextRepath = Time.time + 0.15f;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (NavMesh.SamplePosition(target.position, out var destination, 0.9f, filter))
                agent.SetDestination(destination.position);
        }
    }
}
