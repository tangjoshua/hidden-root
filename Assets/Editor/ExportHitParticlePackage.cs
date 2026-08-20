using UnityEditor;
using UnityEngine;

public static class ExportHitParticlePackage
{
    [MenuItem("Tools/Export THR Hit ParticleFX Package")]
    public static void Export()
    {
        string[] assetPaths = new string[]
        {
            "Assets/THR_hit_particlefx.png",
            "Assets/Animations/THR_hit_particlefx_Animation.anim",
            "Assets/Animations/THR_hit_particlefx_Controller.controller",
            "Assets/Prefabs/THR_hit_particlefx.prefab"
        };

        string exportPath = "THR_hit_particlefx.unitypackage";
        AssetDatabase.ExportPackage(assetPaths, exportPath, ExportPackageOptions.IncludeDependencies);
        Debug.Log("Exported package to: " + exportPath);
    }
}



