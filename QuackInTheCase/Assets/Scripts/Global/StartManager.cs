using System.Collections;
using UnityEngine;

public class StartManager : MonoBehaviour
{
    [Tooltip("Seconds the instructions card shows. Minigames with their own how-to-play card set this to 0.")]
    public float delay = 3.5f;
    public string musicToPlay;
    public GameObject game;
    public GameObject instructions;


    private void Awake()
    {
        game.SetActive(false);
        instructions.SetActive(true);
    }

    // Start is called before the first frame update
    void Start()
    {
        MusicPlayer();
        StartCoroutine(DelayStart());
    }

    // Shows the instructions for a few seconds; any key or click after a short moment skips straight in.
    private IEnumerator DelayStart()
    {
        float shown = 0f;
        while (shown < delay)
        {
            shown += Time.unscaledDeltaTime;
            if (shown > 0.4f && (Input.anyKeyDown || Input.GetMouseButtonDown(0)))
            {
                break;
            }
            yield return null;
        }
        instructions.SetActive(false);
        game.SetActive(true);
    }

    public void MusicPlayer()
    {
        AudioManager.Instance.PlayMusic(musicToPlay);
    }
}
