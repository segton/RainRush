using UnityEngine;

public class RaceAudioEvents : MonoBehaviour
{
    [SerializeField] private RaceTracker raceTracker;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip lapCompleteSfx;
    [SerializeField] private AudioClip raceFinishSfx;

    private void Awake()
    {
        // Fallback if not assigned
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        if (raceTracker != null)
            raceTracker.OnPlayerFinished += HandlePlayerFinished;
    }

    private void OnDisable()
    {
        if (raceTracker != null)
            raceTracker.OnPlayerFinished -= HandlePlayerFinished;
    }

    private void HandlePlayerFinished(RaceParticipant player)
    {
        PlaySfx(raceFinishSfx);
    }

    public void PlayLapComplete()
    {
        PlaySfx(lapCompleteSfx);
    }

    private void PlaySfx(AudioClip clip)
    {
        if (audioSource == null || clip == null)
            return;

        audioSource.PlayOneShot(clip);
    }
}