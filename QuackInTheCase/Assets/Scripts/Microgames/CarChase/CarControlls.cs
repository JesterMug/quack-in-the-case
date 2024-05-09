using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CarControlls : MonoBehaviour
{
    //referneces to empty game objects that indicate the lane posisions
    public GameObject leftLanePos;
    public GameObject rightLanePos;
    public GameObject god;
    //what lane is the car currntly in?
    private bool leftLane = true;
    //speed the car changes lane
    private float speed = 40.0f;

    //collision check
    private bool hitOb = false;

    public GameObject Explosion;
    private bool playedSound;
    private Coroutine laneChangeCoroutine;
    private AudioSource laneChangeAudio;
    private GameManager gameManager;

    // Start is called before the first frame update
    void Start()
    {
        hitOb = false;
        if (Explosion != null)
        {
            Explosion.SetActive(false);
        }
        laneChangeAudio = gameObject.GetComponent<AudioSource>();
        if (god != null)
        {
            gameManager = god.GetComponent<GameManager>();
        }
    }

    // Update is called once per frame
    void Update()
    {
        bool canControl = !hitOb && (gameManager == null || !gameManager.IsPaused());

        //left arrow key
        if (canControl && (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))){
            //print("left arrow");
            playedSound = false;
            StartLaneChange(Left());
        }
        //right arrow key
        if (canControl && (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))){
            //print("right arrow");
            playedSound = false;
            StartLaneChange(Right());
        }
    }

    private void StartLaneChange(IEnumerator laneRoutine)
    {
        if (laneChangeCoroutine != null)
        {
            StopCoroutine(laneChangeCoroutine);
        }

        laneChangeCoroutine = StartCoroutine(laneRoutine);
    }

    IEnumerator Left(){
        //check if they are in the right lane
        if(!leftLane){
            if(!playedSound){
            if (laneChangeAudio != null)
            {
                laneChangeAudio.Play();
            }
            playedSound = true;
            }
            while (transform.position.x > leftLanePos.transform.position.x)
            {
                //move car closer to left lane
                transform.position = Vector3.MoveTowards(transform.position, leftLanePos.transform.position, speed * Time.deltaTime);
                yield return null;
            }
            leftLane = true;
        }
        laneChangeCoroutine = null;
    }

    IEnumerator Right(){
        //check if they are in the left lane
        if(leftLane){
            if(!playedSound){
            if (laneChangeAudio != null)
            {
                laneChangeAudio.Play();
            }
            playedSound = true;
            }
            while (transform.position.x < rightLanePos.transform.position.x)
            {
                //move car closer to right lane
                transform.position = Vector3.MoveTowards(transform.position, rightLanePos.transform.position, speed * Time.deltaTime);
                yield return null;
            }
            leftLane = false;
        }
        laneChangeCoroutine = null;
    }

    void OnTriggerEnter2D(Collider2D collision){
        //Debug.Log("collide");
        if(collision.gameObject.tag == "Obstacle"){
            //Debug.Log("hit");
            hitOb = true;
            if (laneChangeCoroutine != null)
            {
                StopCoroutine(laneChangeCoroutine);
                laneChangeCoroutine = null;
            }
            if (Explosion != null)
            {
                Explosion.SetActive(true);
            }
            gameObject.GetComponent<SpriteRenderer>().enabled = false;
        }
    }

    public bool HitStatus()
    {
        return hitOb;
    }
}
