using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class TokenLights : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] MapFog fog;
    [SerializeField] MapBoard map;
    [SerializeField] TableAmbience ambience;
    [SerializeField] Shader shader;
    [SerializeField] float height = 0.03f;
    [SerializeField] Color color = new Color(1f, 0.78f, 0.5f, 1f);
    [SerializeField, Range(0f, 2f)] float strength = 0.9f;

    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly Quaternion FlatOnTable = Quaternion.Euler(90f, 0f, 0f);

    Mesh mesh;
    Material material;
    RenderParams renderParams;
    float shownBlend = -1f;

    void Awake()
    {
        mesh = map.GetComponent<MeshFilter>().sharedMesh;
        material = new Material(shader);
        renderParams = new RenderParams(material)
        {
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false
        };
    }

    void OnDestroy() => Destroy(material);

    void LateUpdate()
    {
        float blend = ambience.Active ? ambience.Blend : 0f;
        if (blend <= 0.001f) return;

        if (blend != shownBlend)
        {
            shownBlend = blend;
            material.SetColor(ColorId, color * (strength * blend));
        }

        IReadOnlyList<TokenView> list = tokens.Tokens;
        for (int i = 0; i < list.Count; i++)
        {
            TokenView token = list[i];
            TokenData data = token.Data;
            if (data == null) continue;

            float near = fog.VisionOf(data).Near;
            if (near <= 0f) continue;

            float diameter = (near + data.size * map.CellSize * 0.5f) * 2f;
            Vector3 position = token.transform.position;
            position.y = height;
            Graphics.RenderMesh(renderParams, mesh, 0, Matrix4x4.TRS(position, FlatOnTable, new Vector3(diameter, diameter, 1f)));
        }
    }
}
