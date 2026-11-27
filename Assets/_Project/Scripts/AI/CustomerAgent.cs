using System;
using MidnightProtocol.Events;
using MidnightProtocol.Store;
using UnityEngine;
using UnityEngine.AI;

namespace MidnightProtocol.AI
{
    public enum CustomerType { Normal, BlackCoat }
    public enum CustomerState { Enter, Shelf, Pick, Register, Wait, Exit }

    [RequireComponent(typeof(NavMeshAgent), typeof(AudioSource))]
    public sealed class CustomerAgent : MonoBehaviour
    {
        [SerializeField] private CustomerType customerType;
        [SerializeField, RequiredReference] private Transform headTarget;
        [SerializeField, RequiredReference] private Transform model;
        [SerializeField, RequiredReference] private AudioClip doorChime;
        [SerializeField, RequiredReference] private AudioClip impatientKnock;
        private NavMeshAgent agent;
        private AudioSource audioSource;
        private Quaternion modelRestRotation;
        private CheckoutCounter counter;
        private HallOccupancyTracker occupancy;
        private Vector3 shelf;
        private Vector3 register;
        private Vector3 exit;
        private Vector3 destination;
        private Vector3 sampledDestination;
        private ItemType[] order;
        private ShelfSlot stock;
        private int desiredCount;
        private GameObject carriedProduct;
        private float nextPathAttempt;
        private float stateStarted;
        private bool hasDestination;
        private bool waitingForService;
        private SubtitleEventChannelSO onSubtitleRequested;

        public CustomerType CustomerType => customerType;
        public CustomerState State { get; private set; }
        public Transform HeadTarget => headTarget;
        public float CheckoutWaitSeconds { get; private set; }
        public bool IsImpatient { get; private set; }
        public event Action BecameImpatient;

        internal void SetSubtitleChannel(SubtitleEventChannelSO channel) => onSubtitleRequested = channel;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            audioSource = GetComponent<AudioSource>();
            modelRestRotation = model.localRotation;
        }

        internal bool TryStart(CheckoutCounter checkout, HallOccupancyTracker tracker, Vector3 entrance,
            Vector3 shelfPoint, Vector3 registerPoint, Vector3 exitPoint, ShelfSlot shelfStock, int basketSize)
        {
            if (!agent.isOnNavMesh)
                return false;

            counter = checkout;
            occupancy = tracker;
            shelf = shelfPoint;
            register = registerPoint;
            exit = exitPoint;
            stock = shelfStock;
            desiredCount = basketSize;
            occupancy.Register(transform);
            MoveTo(CustomerState.Enter, entrance);
            return true;
        }

        private void Update()
        {
            if (occupancy == null || !agent.isOnNavMesh)
                return;

            switch (State)
            {
                case CustomerState.Enter:
                    if (Arrived())
                    {
                        audioSource.PlayOneShot(doorChime);
                        onSubtitleRequested?.Raise(new SubtitlePayload("[Звонок двери]", 2f));
                        MoveTo(CustomerState.Shelf, shelf);
                    }
                    break;
                case CustomerState.Shelf:
                    if (Arrived())
                    {
                        Face(stock.transform.position);
                        ChangeState(CustomerState.Pick);
                    }
                    break;
                case CustomerState.Pick:
                    if (Time.time - stateStarted >= 0.65f && stock.TryTake(desiredCount, out order))
                    {
                        carriedProduct = stock.CreateProductVisual(transform);
                        carriedProduct.name = "CarriedProduct";
                        carriedProduct.transform.localPosition = new Vector3(0.20f, 0.97f, 0.21f);
                        MoveTo(CustomerState.Register, register);
                    }
                    break;
                case CustomerState.Register:
                    if (Arrived() && counter.TryBeginService(order))
                    {
                        Face(counter.transform.position);
                        Destroy(carriedProduct);
                        waitingForService = true;
                        counter.ServiceCompleted += OnServiceCompleted;
                        ChangeState(CustomerState.Wait);
                    }
                    break;
                case CustomerState.Wait:
                    CheckoutWaitSeconds += Time.deltaTime;
                    if (!IsImpatient && CheckoutWaitSeconds >= 45f)
                    {
                        IsImpatient = true;
                        audioSource.PlayOneShot(impatientKnock);
                        BecameImpatient?.Invoke();
                    }
                    break;
                case CustomerState.Exit:
                    var nod = (Time.time - stateStarted) / 0.40f;
                    model.localRotation = nod < 1f
                        ? Quaternion.AngleAxis(8f * Mathf.Sin(nod * Mathf.PI), Vector3.right) * modelRestRotation
                        : modelRestRotation;
                    if (Arrived() && nod >= 1f)
                        Destroy(gameObject);
                    break;
            }
        }

        private void Face(Vector3 position)
        {
            var facing = position - transform.position;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(facing);
        }

        private void OnServiceCompleted()
        {
            DetachFromCheckout();
            MoveTo(CustomerState.Exit, exit);
        }

        private void OnDisable()
        {
            if (waitingForService && counter != null)
            {
                DetachFromCheckout();
                counter.CancelService();
            }
            if (occupancy != null)
                occupancy.Unregister(transform);
        }

        private void DetachFromCheckout()
        {
            counter.ServiceCompleted -= OnServiceCompleted;
            waitingForService = false;
        }

        private void ChangeState(CustomerState next)
        {
            State = next;
            stateStarted = Time.time;
            agent.isStopped = true;
        }

        private void MoveTo(CustomerState next, Vector3 point)
        {
            ChangeState(next);
            agent.ResetPath();
            destination = point;
            hasDestination = false;
            nextPathAttempt = 0f;
        }

        private bool Arrived()
        {
            var distance = agent.stoppingDistance + 0.06f;
            if (hasDestination && (agent.nextPosition - sampledDestination).sqrMagnitude <= distance * distance)
                return true;

            if (!agent.pathPending && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete) &&
                Time.time >= nextPathAttempt)
            {
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                var path = new NavMeshPath();
                nextPathAttempt = Time.time + 0.45f;
                hasDestination = NavMesh.SamplePosition(destination, out var hit, 0.45f, filter) &&
                    agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete &&
                    agent.SetPath(path);
                if (hasDestination)
                    sampledDestination = hit.position;
            }
            if (hasDestination)
                agent.isStopped = false;
            return false;
        }
    }
}
