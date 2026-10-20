using System;
using UnityEngine;

public class Capsule : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public Vector3 startPos;
    public Vector3 endPos;
    public float duration = 5f;
    private float time = 0f;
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
