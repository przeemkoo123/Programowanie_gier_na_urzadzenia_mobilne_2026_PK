using UnityEngine;

public class PlatformWalls : MonoBehaviour
{
    [SerializeField] private float wallHeight = 4.5f;
    [SerializeField] private float wallThickness = 0.25f;
    [SerializeField, Range(0f, 1f)] private float wallOpacity = 0.25f;

    private Material wallMaterial;
    private PhysicsMaterial wallPhysicsMaterial;

    private void Awake()
    {
        Collider platformCollider = GetComponent<Collider>();
        if (platformCollider == null)
        {
            Debug.LogError("PlatformWalls requires a Collider on the platform.", this);
            return;
        }

        Shader wallShader = Shader.Find("Universal Render Pipeline/Lit");
        if (wallShader == null)
        {
            Debug.LogError("Could not find the Universal Render Pipeline/Lit shader for platform walls.", this);
            return;
        }

        wallMaterial = new Material(wallShader);
        wallMaterial.SetFloat("_Surface", 1f);
        wallMaterial.SetFloat("_Blend", 0f);
        wallMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        wallMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        wallMaterial.SetFloat("_ZWrite", 0f);
        wallMaterial.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        wallMaterial.SetColor("_BaseColor", new Color(0.35f, 0.8f, 1f, wallOpacity));
        wallMaterial.SetOverrideTag("RenderType", "Transparent");
        wallMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        wallMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

        wallPhysicsMaterial = new PhysicsMaterial("Platform Wall Physics")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            bounciness = 1f,
            frictionCombine = PhysicsMaterialCombine.Average,
            bounceCombine = PhysicsMaterialCombine.Maximum
        };

        Bounds bounds = platformCollider.bounds;
        float centerY = bounds.max.y + wallHeight / 2f;

        CreateWall(
            "North Wall",
            new Vector3(bounds.center.x, centerY, bounds.max.z - wallThickness / 2f),
            new Vector3(bounds.size.x, wallHeight, wallThickness));
        CreateWall(
            "South Wall",
            new Vector3(bounds.center.x, centerY, bounds.min.z + wallThickness / 2f),
            new Vector3(bounds.size.x, wallHeight, wallThickness));
        CreateWall(
            "East Wall",
            new Vector3(bounds.max.x - wallThickness / 2f, centerY, bounds.center.z),
            new Vector3(wallThickness, wallHeight, bounds.size.z));
        CreateWall(
            "West Wall",
            new Vector3(bounds.min.x + wallThickness / 2f, centerY, bounds.center.z),
            new Vector3(wallThickness, wallHeight, bounds.size.z));
    }

    private void CreateWall(string wallName, Vector3 position, Vector3 scale)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = wallName;
        wall.transform.SetPositionAndRotation(position, Quaternion.identity);
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().sharedMaterial = wallMaterial;
        wall.GetComponent<Collider>().sharedMaterial = wallPhysicsMaterial;
    }

    private void OnDestroy()
    {
        if (wallMaterial != null)
        {
            Destroy(wallMaterial);
        }

        if (wallPhysicsMaterial != null)
        {
            Destroy(wallPhysicsMaterial);
        }
    }
}
