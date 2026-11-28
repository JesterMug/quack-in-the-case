using UnityEngine;
using UnityEngine.UI;

// After the story's ending, the menu opens straight onto its own credits, exactly as if the
// Credits button had been pressed.
public class MenuCreditsLauncher : MonoBehaviour
{
    public Button creditsButton;

    private System.Collections.IEnumerator Start()
    {
        if (!StoryFlow.PlayCreditsOnMenu || creditsButton == null)
        {
            yield break;
        }
        StoryFlow.PlayCreditsOnMenu = false;
        // wait a frame so the menu has finished starting (and starting its music) before the credits take over
        yield return null;
        creditsButton.onClick.Invoke();
    }
}
