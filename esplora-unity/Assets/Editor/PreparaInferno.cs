using UnityEditor;
using UnityEngine;

// Impostazioni di importazione delle risorse generate per l'Inferno e per il Purgatorio (strumenti/figure_inferno.py, figure_purgatorio.py e texture_inferno.py):
// si applicano da sole a ogni importazione.
public class PreparaInferno : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("/Modelli/Anime/") && !assetPath.Contains("/Purgatorio/Figure/")) return;
        var m = (ModelImporter)assetImporter;
        m.materialImportMode = ModelImporterMaterialImportMode.None; m.animationType = ModelImporterAnimationType.None; m.importAnimation = false;
        m.importTangents = ModelImporterTangents.None; m.importBlendShapes = false; m.importCameras = false; m.importLights = false; m.importVisibility = false;
        m.meshCompression = ModelImporterMeshCompression.Medium; m.isReadable = true; m.optimizeMeshPolygons = true; m.optimizeMeshVertices = true; m.weldVertices = true;
        m.bakeAxisConversion = true; m.addCollider = false; m.generateSecondaryUV = false;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Modelli/Terra/")) return;
        var t = (TextureImporter)assetImporter; bool rumore = assetPath.EndsWith("Rumore.png");
        t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false;
        t.wrapMode = TextureWrapMode.Repeat; t.mipmapEnabled = true; t.anisoLevel = rumore ? 1 : 4; t.filterMode = rumore ? FilterMode.Bilinear : FilterMode.Trilinear;
        t.maxTextureSize = rumore ? 256 : 1024; t.npotScale = TextureImporterNPOTScale.None;
        t.textureCompression = rumore ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        t.crunchedCompression = !rumore; t.compressionQuality = 80;
    }
}
