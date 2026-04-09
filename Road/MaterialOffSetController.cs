using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class MaterialOffsetController : MonoBehaviour
{
    public Vector2 tiling = Vector2.one;
    public Vector2 offset;

    private Renderer rend;
    private MaterialPropertyBlock block;

    private static readonly int BaseMap_ST = Shader.PropertyToID("_BaseMap_ST");

    void Awake()
    {
        rend = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        rend.GetPropertyBlock(block);

        // ST = (tiling.x, tiling.y, offset.x, offset.y)
        block.SetVector(BaseMap_ST, new Vector4(
            tiling.x,
            tiling.y,
            offset.x,
            offset.y
        ));

        rend.SetPropertyBlock(block);
    }
}