using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SliderFloor : MonoBehaviour {

    public float scrollSpeed = 0.5F;
    public Renderer rend;
    private float scroll;
    private Material mat;
    static readonly int MainTexID = Shader.PropertyToID("_MainTex");
    void Start()
    {
        scroll = scrollSpeed;
        if (transform.parent.transform.localEulerAngles.y > 90) scroll *= -1;
        if (rend != null)
            mat = rend.material;
    }
    void Update()
    {
		if (mat == null)
			return;
        float offset = Time.time * scrollSpeed * 3;
        mat.SetTextureOffset(MainTexID, new Vector2(0, offset));
    }
    void OnTriggerEnter(Collider other)
    {
        if (other.tag != "floor" && other.tag != "grabbable")
        {
            GameObject go = null;
            if (other.tag == "Player")
            {
                go = other.transform.parent.gameObject;
            }
            else
            {
                go = other.gameObject;
            }
            if (go == null) return;
            SliderEffect se = go.GetComponent<SliderEffect>();
            if (se != null)
            {
                se.speed = scroll;
            }
            else
            {
                go.AddComponent<SliderEffect>().speed = scroll;
            }
        }
    }
    void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.tag == "enemy" )
        {
            GameObject go = other.gameObject;
            if (go.GetComponent<SliderEffect>())
            {
                go.GetComponent<SliderEffect>().speed = scroll;
            }
            else
            {
                go.AddComponent<SliderEffect>().speed = scroll;
            }
        }
    }
}
