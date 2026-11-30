using UnityEngine;

[DisallowMultipleComponent]
public class SceneMusic : MonoBehaviour
{
    [SerializeField] private AudioClip musicClip;
    [Range(0f, 1f)] [SerializeField] private float volume = 0.35f;

    private AudioSource musicSource;

    private void Awake()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        musicSource.clip = musicClip;
        musicSource.volume = volume;
        if (musicClip != null) musicSource.Play();
    }

    private void Update()
    {
        musicSource.volume = volume;
    }

    private void OnDisable()
    {
        if (musicSource != null) musicSource.Stop();
    }
}
