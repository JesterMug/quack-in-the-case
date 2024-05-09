using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Obstacles : MonoBehaviour
{
    //references to obstacle spawn positions
    public GameObject leftObsPos;
    public GameObject rightObsPos;
    //the speed the obstacles travle down the road i.e. the speed the road is going
    private float speed = 10.0f;
    //what lane it is in?
    private bool left = true;
    //reference list of active obstacles
    public List<GameObject> obs;
    //reference to the current obstacle
    private GameObject currentObs;
    private Coroutine moveCoroutine;

    // Start is called before the first frame update
    void Start()
    {
        Spawner();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void Spawner(){
        if (obs == null || obs.Count == 0 || leftObsPos == null || rightObsPos == null)
        {
            return;
        }

        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
        }

        //random bool (true or false)=(left or right)
        if(Random.Range(0.0f, 1.0f)>0.5){
            left = true;
        }else{
            left = false;
        }
        //select random obstacle
        currentObs = obs[Random.Range(0,obs.Count)];

        //moving obstacles to spawn locations
        if(left == true){
            currentObs.transform.position = leftObsPos.transform.position;
        }else{
            currentObs.transform.position = rightObsPos.transform.position;
        }
        currentObs.SetActive(true);
        moveCoroutine = StartCoroutine(Move());
    }

    IEnumerator Move(){
        if (currentObs == null)
        {
            yield break;
        }

        //if the obstacle is higher than the y level -10, then move it down each frame
        while(currentObs.transform.position.y > -10){
            currentObs.transform.position += Vector3.down * speed * Time.deltaTime;
            yield return null;
        }

        //if the obstacle reaches y level -10 then repeat this script
        Spawner();
    }
}
