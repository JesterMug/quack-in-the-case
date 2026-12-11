using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class CreditsAnimation : MonoBehaviour
{

    private float speed;
    private bool rollCredits = false;
    private Vector3 initialPosition = new Vector3(0f, -1000f, 0f);

    void Update()
    {
        if (rollCredits && !PartyCentred())
        {
            transform.Translate(Vector3.up * speed * Time.deltaTime);
        }

        if (Input.GetMouseButton(0))
        {
            speed = 300;
        }
        else
        {
            speed = 40;
        }
    }

    // Stop scrolling once the dance party at the end of the credits reaches the middle of the screen.
    private bool PartyCentred()
    {
        CreditsDanceParty party = GetComponent<CreditsDanceParty>();
        if (party == null || party.Party == null) return false;
        RectTransform credits = (RectTransform)transform;
        float partyY = credits.anchoredPosition.y + party.Party.anchoredPosition.y;
        // stop a little below centre, so the sound credits above the party stay fully on screen
        return partyY >= -190f;
    }

    private IEnumerator Delay()
    {
        yield return new WaitForSeconds(1.0f);
        rollCredits = true;
    }

    public void SetCredits()
    {
        AudioManager.Instance.StopMusic();
        GetComponent<RectTransform>().anchoredPosition = initialPosition;
        StartCoroutine(Delay());
    }

    public void StopCredits()
    {
        AudioManager.Instance.PlayMusic("MenuMusic");
        rollCredits = false;
    }
}
