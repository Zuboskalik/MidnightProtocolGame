using UnityEngine;

namespace MidnightProtocol.Escalation
{
    public sealed class CanImpact : MonoBehaviour
    {
        private AudioClip clip;

        public void Configure(AudioClip impact) => clip = impact;

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.sqrMagnitude < 0.25f)
                return;

            AudioSource.PlayClipAtPoint(clip, collision.GetContact(0).point, 0.7f * GamePreferences.Sfx);
            Destroy(this);
        }
    }
}
