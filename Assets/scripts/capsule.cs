using UnityEngine;

public class capsule : MonoBehaviour
{
    public Vector3 startPos; //położenie początkowe obiektu
    public Vector3 endPos; //położenie końcowe obiektu
    public float duration = 3;
    private float time = 0f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        time += Time.deltaTime;
        float t = Mathf.PingPong(time / duration, 1f);
        transform.position = Vector3.Lerp(startPos, endPos, t);
    }
}
