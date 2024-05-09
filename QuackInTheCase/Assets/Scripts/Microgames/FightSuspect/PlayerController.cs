using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public GameObject myHP;
    public GameObject suspect;
    public GameObject shield;
    public GameObject myPos;
    public GameObject god;
    public ParticleSystem shieldPS;
    public AudioSource shieldAudio;
    public ParticleSystem damagePS;
    public AudioSource damageAudio;
    private Vector3 target;
    private int strength = 25;
    private float coolDown = 2f;
    private bool blocking = false;
    private bool attacking = false;
    private bool canAttack = true;
    private GameManager gameManager;
    private Coroutine punchCoroutine;
    // Start is called before the first frame update
    void Start()
    {
        canAttack = true;
        if (god != null)
        {
            gameManager = god.GetComponent<GameManager>();
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetMouseButtonDown(0)){
            LeftClick();
        }
        if (Input.GetMouseButtonDown(1)){
            RightClickDown();
        }
        if (Input.GetMouseButtonUp(1)){
            RightClickUp();
        }
    }

    public void Hit(int power){ //when this is hit, if it is blocking reduce it's HP by the power of the hit else reduce the HP to 0
        if (myHP != null){
            if (blocking){
                myHP.GetComponent<HP>().EffectHP(-power);
                shieldPS.Play();
                shieldAudio.Play();
                damagePS.Play();
                damageAudio.Play();
            }
            else{
                damagePS.Play();
                damageAudio.Play();
                myHP.GetComponent<HP>().SetHP(0);
            }
        }
    }

    public void LeftClick(){ //when the left mouse button is clicked, if it is not blocking or attacking and it can attack the it attacks the suspect
        if (myHP != null && suspect != null && !blocking && !attacking && canAttack && (gameManager == null || !gameManager.IsPaused())){
            attacking = true;
            target = suspect.transform.position;
            if (punchCoroutine != null)
            {
                StopCoroutine(punchCoroutine);
            }
            punchCoroutine = StartCoroutine(Punch());
        }
    }

    public void RightClickDown(){ //when the right mouse button is pressed down, if it is not blocking or attacking, it blocks
        if (myHP != null && shield != null && !blocking && !attacking && (gameManager == null || !gameManager.IsPaused())){
            blocking = true;
            shield.SetActive(true);
        }
    }

    public void RightClickUp(){ //when the right button is relesed it stops blocking
        if (myHP != null && shield != null && blocking && !attacking && (gameManager == null || !gameManager.IsPaused())){
            blocking = false;
            shield.SetActive(false);
        }
    }

    IEnumerator Punch(){
        bool touched = false;
        while (attacking)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, 50 * Time.deltaTime);

            if (Mathf.Approximately(transform.position.x, target.x))
            {
                if (!touched)
                {
                    if (myPos != null)
                    {
                        target = myPos.transform.position;
                    }
                    touched = true;
                    SuspectController suspectController = suspect != null ? suspect.GetComponent<SuspectController>() : null;
                    if (suspectController != null)
                    {
                        suspectController.Hit(strength);
                    }
                }
                else
                {
                    attacking = false;
                    StartCoroutine(CoolDown(coolDown));
                }
            }

            yield return null;
        }
        punchCoroutine = null;
    }

    IEnumerator CoolDown(float time){//this can not attack until a set amount of time
        //Debug.Log("Cool down");
        canAttack = false;
        yield return new WaitForSeconds(time);
        canAttack = true;
    }
}
