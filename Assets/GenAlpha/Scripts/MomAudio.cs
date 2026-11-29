using UnityEngine;
using System.Collections.Generic;

public class MomAudio : MonoBehaviour
{
    [SerializeField]
    private AudioSource footstep;
    [SerializeField]
    private AudioSource choreSource;
    [SerializeField]
    private AudioSource chaseMusic; //2D LOOPING SOURCE WITH THE CHASE TRACK
    [SerializeField]
    private AudioClip gaspClip;
    [SerializeField]
    private List<AudioClip> choreClips = new List<AudioClip>(); //dish clinks etc, played while she stands at a chore spot
    [SerializeField]
    private float wanderVolume = 1f;
    [SerializeField]
    private float wanderPitch = 1f;
    [SerializeField]
    private float investigateVolume = 1f; //LOUDER AND FASTER SO THE PLAYER KNOWS SHE HEARD THE BLARE
    [SerializeField]
    private float investigatePitch = 1.35f;
    [SerializeField]
    private float skipIntro = 1f; //seconds of the footstep clip that are too quiet to hear
    [SerializeField]
    private float minChoreGap = 1.5f;
    [SerializeField]
    private float maxChoreGap = 4f;

    private MomAI ai;

    //helpers
    private float nextChoreSound = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ai = GetComponent<MomAI>();
        if (ai == null || footstep == null)
        {
            Debug.LogError("MOM AUDIO NEEDS MOM AI AND A FOOTSTEP SOURCE");
            return;
        }
        footstep.loop = true;

        ai.onStateChanged.AddListener((MomAI.State state) =>
        {
            if (state != MomAI.State.Chasing)
            {
                if (chaseMusic != null && chaseMusic.isPlaying) chaseMusic.Stop();
                return;
            }

            if (choreSource != null && gaspClip != null) choreSource.PlayOneShot(gaspClip);
            if (chaseMusic != null && !chaseMusic.isPlaying) chaseMusic.Play();
        });
    }

    // Update is called once per frame
    void Update()
    {
        if (ai == null || footstep == null) return;

        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            if (footstep.isPlaying) footstep.Stop();
            if (chaseMusic != null && chaseMusic.isPlaying) chaseMusic.Stop();
            return;
        }

        if (!ai.IsMoving())
        {
            if (footstep.isPlaying) footstep.Pause();
            playChoreSounds();
            return;
        }

        if (!footstep.isPlaying) resumeFootsteps();

        if (ai.getCurrentState() == MomAI.State.Investigating || ai.getCurrentState() == MomAI.State.Chasing)
        {
            footstep.volume = investigateVolume;
            footstep.pitch = investigatePitch;
        }
        else
        {
            footstep.volume = wanderVolume;
            footstep.pitch = wanderPitch;
        }
    }

    //picks up where it paused, a fresh start skips ahead since the start of the clip is almost silent
    private void resumeFootsteps()
    {
        if (footstep.time > 0)
        {
            footstep.UnPause();
            return;
        }

        footstep.Play();
        footstep.time = Random.Range(skipIntro, footstep.clip.length * 0.9f);
    }

    private void playChoreSounds()
    {
        if (ai.getCurrentState() != MomAI.State.DoingChores) return;
        if (choreSource == null || choreClips.Count == 0) return;
        if (Time.time < nextChoreSound) return;

        nextChoreSound = Time.time + Random.Range(minChoreGap, maxChoreGap);
        AudioClip clip = choreClips[Random.Range(0, choreClips.Count)];
        if (clip != null) choreSource.PlayOneShot(clip);
    }
}
