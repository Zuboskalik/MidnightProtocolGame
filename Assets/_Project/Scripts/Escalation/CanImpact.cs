using UnityEngine;
using UnityEngine.Audio;

namespace MidnightProtocol.Escalation
{
    public sealed class CanImpact : MonoBehaviour
    {
        private AudioClip clip;
        private AudioSource source;

        public void Configure(AudioClip impact, AudioMixerGroup group)
        {
            clip = impact;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.outputAudioMixerGroup = group;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.sqrMagnitude < 0.25f)
                return;

            source.PlayOneShot(clip, 0.7f);
            Destroy(this);
        }
    }
}
