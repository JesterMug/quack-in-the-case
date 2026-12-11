using System.Collections.Generic;
using UnityEngine;

// Sprites and sounds that cutscene scripts refer to by name. Filled in by the editor's Story Builder.
[CreateAssetMenu(fileName = "CutsceneLibrary", menuName = "Quack/Cutscene Library")]
public class CutsceneLibrary : ScriptableObject
{
    public List<Sprite> sprites = new List<Sprite>();
    public List<AudioClip> clips = new List<AudioClip>();

    private Dictionary<string, Sprite> spriteLookup;
    private Dictionary<string, AudioClip> clipLookup;

    public Sprite GetSprite(string name)
    {
        if (spriteLookup == null)
        {
            spriteLookup = new Dictionary<string, Sprite>();
            foreach (Sprite sprite in sprites)
            {
                if (sprite != null)
                {
                    spriteLookup[sprite.name] = sprite;
                }
            }
        }
        if (spriteLookup.TryGetValue(name, out Sprite found))
        {
            return found;
        }
        Debug.LogWarning("Cutscene sprite not found: " + name);
        return null;
    }

    public AudioClip GetClip(string name)
    {
        if (clipLookup == null)
        {
            clipLookup = new Dictionary<string, AudioClip>();
            foreach (AudioClip clip in clips)
            {
                if (clip != null)
                {
                    clipLookup[clip.name] = clip;
                }
            }
        }
        if (clipLookup.TryGetValue(name, out AudioClip found))
        {
            return found;
        }
        Debug.LogWarning("Cutscene sound not found: " + name);
        return null;
    }
}
