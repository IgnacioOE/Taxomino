#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public partial class TileSpriteCatalog
{
    [ContextMenu("Cargar sprites de las carpetas")]
    private void LoadSpritesFromFolders()
    {
        if (values == null || values.Length != GameRules.MaxValue + 1)
        {
            Debug.LogError("El catalogo debe contener 7 grupos.", this);
            return;
        }

        Sprite[][] loadedSprites = new Sprite[values.Length][];
        HashSet<Sprite> usedSprites = new HashSet<Sprite>();
        for (int value = 0; value < values.Length; value++)
        {
            string folderPath = values[value] == null ? null : AssetDatabase.GetAssetPath(values[value].folder);
            if (string.IsNullOrEmpty(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
            {
                Debug.LogError("Asigna una carpeta valida al valor " + value + ".", this);
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath });
            List<string> paths = new List<string>();
            foreach (string guid in guids)
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }
            paths.Sort(StringComparer.Ordinal);

            List<Sprite> sprites = new List<Sprite>();
            foreach (string path in paths)
            {
                List<Sprite> textureSprites = new List<Sprite>();
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is Sprite sprite)
                    {
                        textureSprites.Add(sprite);
                    }
                }
                textureSprites.Sort((first, second) => string.CompareOrdinal(first.name, second.name));
                sprites.AddRange(textureSprites);
            }

            if (sprites.Count != ImagesPerValue)
            {
                Debug.LogError("La carpeta del valor " + value + " contiene " + sprites.Count
                    + " sprites. Debe contener " + ImagesPerValue + "; revisa la importacion de sus imagenes.", this);
                return;
            }
            foreach (Sprite sprite in sprites)
            {
                if (!usedSprites.Add(sprite))
                {
                    Debug.LogError("El sprite " + sprite.name + " esta repetido entre las carpetas del catalogo.", this);
                    return;
                }
            }
            loadedSprites[value] = sprites.ToArray();
        }

        Undo.RecordObject(this, "Cargar sprites del domino");
        for (int value = 0; value < values.Length; value++)
        {
            values[value].sprites = loadedSprites[value];
        }
        EditorUtility.SetDirty(this);
        Debug.Log("Catalogo cargado: 7 valores con " + ImagesPerValue + " imagenes distintas cada uno.", this);
    }
}
#endif
