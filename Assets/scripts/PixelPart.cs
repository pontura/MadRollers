using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PixelPart : MonoBehaviour {

	[SerializeField] MeshRenderer mr;
	//Color color;
    [SerializeField] private Rigidbody rb;

    public Rigidbody Rb
    {
        get { return rb; }
    }
	Color color;
	static readonly int ColorID = Shader.PropertyToID("_Color");
	static MaterialPropertyBlock propertyBlock;

	public void Init(Color newColor)
	{
		// Un Invoke viejo de un uso anterior no debe devolver al pool este pixel antes de tiempo:
		CancelInvoke ("Reset");
		Invoke ("Reset", 2);

		if (color == newColor)
			return;

		this.color = newColor;

		// Un solo MaterialPropertyBlock compartido (sin basura para el GC) y sin instanciar el material:
		if (propertyBlock == null)
			propertyBlock = new MaterialPropertyBlock();
		mr.GetPropertyBlock(propertyBlock);
		propertyBlock.SetColor(ColorID, color);
		mr.SetPropertyBlock(propertyBlock);
	}
	void Reset()
	{
		ObjectPool.instance.pixelsPool.Pool (this);
	}
}
