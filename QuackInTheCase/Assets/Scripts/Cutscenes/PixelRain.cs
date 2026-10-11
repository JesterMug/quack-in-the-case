using UnityEngine;

// Chunky diagonal rain drawn with stretched white pixels, kept in front of the camera.
public class PixelRain : MonoBehaviour
{
    private const int DropCount = 90;
    private Transform[] drops;
    private float[] speeds;
    private Camera cam;

    public void Init(Sprite pixel, Camera camera)
    {
        cam = camera;
        drops = new Transform[DropCount];
        speeds = new float[DropCount];
        for (int i = 0; i < DropCount; i++)
        {
            SpriteRenderer drop = new GameObject("Drop").AddComponent<SpriteRenderer>();
            drop.sprite = pixel;
            drop.color = new Color(0.75f, 0.85f, 1f, Random.Range(0.35f, 0.7f));
            drop.sortingOrder = 40;
            drop.transform.SetParent(transform, false);
            drop.transform.localScale = new Vector3(0.06f, Random.Range(0.35f, 0.6f), 1);
            drop.transform.rotation = Quaternion.Euler(0, 0, 12);
            drops[i] = drop.transform;
            speeds[i] = Random.Range(12f, 18f);
            Respawn(i, true);
        }
    }

    private void Respawn(int i, bool anywhere)
    {
        float h = cam.orthographicSize;
        float w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        float y = anywhere ? Random.Range(-h, h) : h + Random.Range(0.2f, 2f);
        drops[i].position = new Vector3(c.x + Random.Range(-w - 1, w + 1), c.y + y, 0);
    }

    private void Update()
    {
        if (drops == null)
        {
            return;
        }
        float bottom = cam.transform.position.y - cam.orthographicSize - 1;
        for (int i = 0; i < drops.Length; i++)
        {
            drops[i].position += new Vector3(-0.2f, -1f, 0) * speeds[i] * Time.deltaTime;
            if (drops[i].position.y < bottom)
            {
                Respawn(i, false);
            }
        }
    }
}
