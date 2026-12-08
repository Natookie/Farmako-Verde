using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Renderer))]
public class FadeApplier : MonoBehaviour
{
    [SerializeField] private Material fadeMaterialOverride;

    static readonly HashSet<string> SkipProps = new HashSet<string>
    {
        "_Surface", "_Blend", "_SrcBlend", "_DstBlend",
        "_ZWrite", "_ZTest", "_Cull", "_CullMode",
        "_AlphaClip", "_AlphaClipThreshold", "_AlphaToMask",
        "_QueueOffset", "_RenderQueue", "_RenderType",
        "_ReceivesShadow", "_CastShadows",
    };

    void Start(){
        ApplyFadeMaterial();
    }

    void ApplyFadeMaterial(){
        Renderer rend = GetComponent<Renderer>();
        if(rend == null) return;

        Material fadeSource = fadeMaterialOverride != null
            ? fadeMaterialOverride
            : GameAssets.Instance.fadeMat;

        if(fadeSource == null){
            Debug.LogWarning($"[FadeApplier] No fade material assigned on {name}", this);
            return;
        }

        Material newMat = new Material(fadeSource);
        newMat.name = fadeSource.name + " (Instance)";

        Material original = rend.sharedMaterial;

        if(original != null){
            CopyMaterialProperties(original, newMat);
        }
        rend.sharedMaterial = newMat;
    }

    static void CopyMaterialProperties(Material source, Material target){
        Shader srcShader = source.shader;
        int count = srcShader.GetPropertyCount();

        for(int i = 0; i < count; i++){
            string propName = srcShader.GetPropertyName(i);
            if(SkipProps.Contains(propName)) continue;
            if(!target.HasProperty(propName)) continue;

            var type = srcShader.GetPropertyType(i);

            switch (type){
                case UnityEngine.Rendering.ShaderPropertyType.Texture:
                    target.SetTexture(propName, source.GetTexture(propName));
                    target.SetTextureScale(propName, source.GetTextureScale(propName));
                    target.SetTextureOffset(propName, source.GetTextureOffset(propName));
                    break;

                case UnityEngine.Rendering.ShaderPropertyType.Color:
                    target.SetColor(propName, source.GetColor(propName));
                    break;

                case UnityEngine.Rendering.ShaderPropertyType.Float:
                case UnityEngine.Rendering.ShaderPropertyType.Range:
                    target.SetFloat(propName, source.GetFloat(propName));
                    break;

                case UnityEngine.Rendering.ShaderPropertyType.Vector:
                    target.SetVector(propName, source.GetVector(propName));
                    break;

                case UnityEngine.Rendering.ShaderPropertyType.Int:
                    target.SetInt(propName, source.GetInt(propName));
                    break;
            }
        }
    }
}