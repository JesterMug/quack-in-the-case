using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PickIndicator : MonoBehaviour
{
    private Vector3 target;
    public GameObject leftEdge;
    public GameObject rightEdge;
    private bool canMove;
    private int currentColour;
    private Coroutine moveCoroutine;

    // Start is called before the first frame update
    void Start()
    {
        transform.position = leftEdge.transform.position;
        target = rightEdge.transform.position;
        canMove = true;
        moveCoroutine = StartCoroutine(Move(false));
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    IEnumerator Move(bool left){
        while (canMove){
            transform.position = Vector3.MoveTowards (transform.position, target, 8f * Time.deltaTime); //default speed = 8, testing speed = 2
            if (Mathf.Abs(transform.position.x - target.x) < 0.01f && !left){
                transform.position = new Vector3(target.x, transform.position.y, transform.position.z);
                target = leftEdge.transform.position;
                left = true;
            }else if (Mathf.Abs(transform.position.x - target.x) < 0.01f && left){
                transform.position = new Vector3(target.x, transform.position.y, transform.position.z);
                target = rightEdge.transform.position;
                left = false;
            }
            yield return null;
        }
        moveCoroutine = null;
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        switch(collision.gameObject.name){
            case "Green":
                //Debug.Log("Green");
                currentColour = 1;
                break;
            case "Yellow":
                //Debug.Log("Yellow");
                currentColour = 2;
                break;
            case "Orange":
                //Debug.Log("Orange");
                currentColour = 3;
                break;
            case "Red":
                //Debug.Log("Red");
                currentColour = 4;
                break;
            default:
                //Debug.Log("No Colour");
                currentColour = 0;
                break;
        }
    }

    public int GetColour(){
        return currentColour;
    }
}