using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TileSpriteCatalog", menuName = "Domino/Tile Sprite Catalog")]
public partial class TileSpriteCatalog : ScriptableObject
{
    // Cada valor aparece una vez con los otros seis y dos veces en su doble.
    private const int ImagesPerValue = GameRules.MaxValue + 2;

    [Serializable]
    private class ValueImages
    {
#if UNITY_EDITOR
        [Tooltip("Carpeta del proyecto que representa este valor.")]
        public UnityEngine.Object folder;
#endif
        public Sprite[] sprites = new Sprite[ImagesPerValue];
    }

    [Tooltip("Element 0 representa el numero 0, Element 1 el numero 1, hasta el 6.")]
    [SerializeField] private ValueImages[] values =
    {
        new ValueImages(), new ValueImages(), new ValueImages(), new ValueImages(),
        new ValueImages(), new ValueImages(), new ValueImages()
    };

    public bool TryValidate(out string error)
    {
        if (values == null || values.Length != GameRules.MaxValue + 1)
        {
            error = "El catalogo necesita exactamente 7 grupos, uno por valor del 0 al 6.";
            return false;
        }

        HashSet<Sprite> usedSprites = new HashSet<Sprite>();
        for (int value = 0; value < values.Length; value++)
        {
            ValueImages group = values[value];
            if (group == null || group.sprites == null || group.sprites.Length != ImagesPerValue)
            {
                error = "El valor " + value + " necesita " + ImagesPerValue + " sprites.";
                return false;
            }

            foreach (Sprite sprite in group.sprites)
            {
                if (sprite == null)
                {
                    error = "Faltan sprites en el valor " + value + ". Carga sus imagenes desde la carpeta.";
                    return false;
                }
                if (!usedSprites.Add(sprite))
                {
                    error = "El sprite " + sprite.name + " esta repetido en el catalogo. Usa imagenes distintas.";
                    return false;
                }
            }
        }

        error = null;
        return true;
    }

    public Sprite GetSprite(int value, int tileId, int side, int visualSeed)
    {
        if (value < 0 || value > GameRules.MaxValue || tileId < 0 || side < 0 || side > 1)
        {
            throw new ArgumentOutOfRangeException("Los valores, la ficha o el lado no son validos.");
        }
        if (!TryValidate(out string error))
        {
            throw new InvalidOperationException(error);
        }

        int occurrence = GetOccurrenceIndex(value, tileId, side);
        int[] spriteIndices = new int[ImagesPerValue];
        for (int i = 0; i < spriteIndices.Length; i++) spriteIndices[i] = i;

        // La misma permutacion se aplica a las ocho apariciones de este valor.
        // Depende de la semilla compartida, nunca del orden en que se muestran las manos.
        uint randomState;
        unchecked { randomState = (uint)visualSeed ^ ((uint)(value + 1) * 0x9E3779B9u); }
        for (int i = spriteIndices.Length - 1; i > 0; i--)
        {
            int randomIndex = (int)(NextRandom(ref randomState) % (uint)(i + 1));
            int index = spriteIndices[i];
            spriteIndices[i] = spriteIndices[randomIndex];
            spriteIndices[randomIndex] = index;
        }
        return values[value].sprites[spriteIndices[occurrence]];
    }

    private static int GetOccurrenceIndex(int value, int tileId, int side)
    {
        int currentTileId = 0;
        int occurrence = 0;
        // Mismo orden canonico que GameSetup: [0,0], [0,1], ..., [6,6].
        for (int first = 0; first <= GameRules.MaxValue; first++)
        {
            for (int second = first; second <= GameRules.MaxValue; second++)
            {
                for (int currentSide = 0; currentSide < 2; currentSide++)
                {
                    int currentValue = currentSide == 0 ? first : second;
                    if (currentTileId == tileId && currentSide == side)
                    {
                        if (currentValue != value)
                            throw new ArgumentException("El valor no coincide con el lado de la ficha.");
                        return occurrence;
                    }
                    if (currentValue == value) occurrence++;
                }
                currentTileId++;
            }
        }
        throw new ArgumentOutOfRangeException(nameof(tileId));
    }

    private static uint NextRandom(ref uint state)
    {
        unchecked
        {
            state += 0x9E3779B9u;
            uint hash = state;
            hash ^= hash >> 16;
            hash *= 0x7FEB352Du;
            hash ^= hash >> 15;
            hash *= 0x846CA68Bu;
            hash ^= hash >> 16;
            return hash;
        }
    }
}
