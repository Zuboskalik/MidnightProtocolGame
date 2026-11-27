using System;
using MidnightProtocol.AI;
using UnityEngine;

namespace MidnightProtocol.Rules
{
    public sealed class R02_NoEyeContactBlackCoatValidator : RuleValidatorBase
    {
        private const float WarningStart = 0.10f;
        private const float ViolationThreshold = 0.40f;

        private Transform view;
        private Func<CustomerAgent> getActiveCustomer;
        private int sightMask;
        private CustomerAgent trackedCustomer;
        private float gazeTime;
        private bool reportedGaze;

        public float WarningIntensity { get; private set; }
        public event Action<float> WarningChanged;

        public void Configure(Transform cameraView, Func<CustomerAgent> activeCustomer)
        {
            view = cameraView;
            getActiveCustomer = activeCustomer;
            sightMask = LayerMask.GetMask("Walls", "Shelves", "CustomerHead");
        }

        protected override void OnTick(float dt)
        {
            var customer = getActiveCustomer();
            if (customer == null || !customer.isActiveAndEnabled || customer.CustomerType != CustomerType.BlackCoat)
            {
                ResetGaze();
                return;
            }

            if (trackedCustomer != customer)
            {
                ResetGaze();
                trackedCustomer = customer;
            }

            var head = customer.HeadTarget;
            var headPosition = head.position;
            var cameraPosition = view.position;
            var toHead = headPosition - cameraPosition;
            var inView = VisionMath.IsEyeContactCandidate(
                cameraPosition, view.forward, headPosition, customer.transform.forward) &&
                Physics.Raycast(cameraPosition, toHead, out var hit, toHead.magnitude, sightMask,
                    QueryTriggerInteraction.Ignore) && hit.collider.transform == head;

            gazeTime = Mathf.Clamp(gazeTime + (inView ? dt : -2f * dt), 0f, ViolationThreshold);
            if (gazeTime == 0f)
                reportedGaze = false;

            SetWarning(Mathf.InverseLerp(WarningStart, ViolationThreshold, gazeTime));
            if (!inView || reportedGaze || gazeTime < ViolationThreshold)
                return;

            reportedGaze = true;
            Violate(headPosition);
        }

        protected override void Unsubscribe() => ResetGaze();

        private void ResetGaze()
        {
            trackedCustomer = null;
            gazeTime = 0f;
            reportedGaze = false;
            SetWarning(0f);
        }

        private void SetWarning(float intensity)
        {
            if (intensity == WarningIntensity)
                return;
            WarningIntensity = intensity;
            WarningChanged?.Invoke(intensity);
        }
    }
}
