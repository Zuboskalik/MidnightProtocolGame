using UnityEngine;

namespace MidnightProtocol.Rules
{
    public static class VisionMath
    {
        public static bool IsTurnedAway(Vector3 viewForward, Vector3 checkoutForward)
        {
            viewForward.y = 0f;
            checkoutForward.y = 0f;
            return viewForward.sqrMagnitude > 0.000001f && checkoutForward.sqrMagnitude > 0.000001f &&
                Vector3.Dot(viewForward.normalized, checkoutForward.normalized) < 0.20f;
        }

        public static bool IsEyeContactCandidate(
            Vector3 cameraPosition, Vector3 cameraForward, Vector3 headPosition, Vector3 customerForward)
        {
            var toHead = headPosition - cameraPosition;
            var distanceSquared = toHead.sqrMagnitude;
            if (distanceSquared <= 0f || distanceSquared > 7f * 7f)
                return false;

            var direction = toHead / Mathf.Sqrt(distanceSquared);
            return Vector3.Dot(cameraForward, direction) >= 0.95f &&
                Vector3.Dot(customerForward, -direction) >= 0.30f;
        }
    }
}
