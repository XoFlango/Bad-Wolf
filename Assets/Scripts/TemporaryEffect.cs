using UnityEngine;

public class TemporaryEffect : MonoBehaviour
{
    public float visualDuration = 0.52f;
    public AudioClip soundEffect;
    [Range(0f, 1f)]
    public float soundVolume = 0.9f;

    void Start()
    {
        float destroyDelay = visualDuration;

        if (soundEffect != null)
        {
            AudioSource src = GetComponent<AudioSource>();
            if (src == null) src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.PlayOneShot(soundEffect, soundVolume);

            destroyDelay = Mathf.Max(visualDuration, soundEffect.length + 0.05f);
        }

        StartCoroutine(HideVisualAfterDuration());
        Destroy(gameObject, destroyDelay);
    }

    private System.Collections.IEnumerator HideVisualAfterDuration()
    {
        yield return new WaitForSeconds(visualDuration);
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = false;
    }
}
