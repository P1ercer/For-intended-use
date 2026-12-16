using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
[RequireComponent(typeof(TilemapRenderer))]
[RequireComponent(typeof(TilemapCollider2D))]
public class GroundDiggable : MonoBehaviour
{
    [Header("Digging")]
    [SerializeField] private float trenchRadius = 0.25f;

    [Header("Generated Collider")]
    [SerializeField] private int colliderResolution = 4;

    private Tilemap tilemap;
    private TilemapRenderer tilemapRenderer;
    private TilemapCollider2D tilemapCollider;

    private readonly List<Vector2> holePositions =
        new List<Vector2>();

    private readonly List<float> holeRadii =
        new List<float>();

    private GameObject colliderRoot;

    private void Awake()
    {
        tilemap = GetComponent<Tilemap>();
        tilemapRenderer = GetComponent<TilemapRenderer>();
        tilemapCollider = GetComponent<TilemapCollider2D>();

        tilemapRenderer.maskInteraction =
            SpriteMaskInteraction.VisibleOutsideMask;

        // The original collider is replaced by generated colliders.
        tilemapCollider.enabled = false;

        // Generate solid ground before the player starts falling.
        RebuildCustomCollider();
    }

    private SpriteMask CreateHoleMask(
        Vector2 worldPosition,
        float radius)
    {
        GameObject maskObject = new GameObject("DigHoleMask");

        maskObject.transform.position = worldPosition;

        SpriteMask mask = maskObject.AddComponent<SpriteMask>();
        mask.sprite = CreateCircleSprite();
        mask.alphaCutoff = 0.1f;

        maskObject.transform.localScale = new Vector3(
            radius * 2f,
            radius * 2f,
            1f);

        return mask;
    }

    private Sprite CreateCircleSprite()
    {
        const int textureSize = 64;

        Texture2D texture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false);

        Color[] pixels = new Color[
            textureSize * textureSize];

        Vector2 center = new Vector2(
            textureSize * 0.5f,
            textureSize * 0.5f);

        float radius = textureSize * 0.5f;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    center);

                pixels[y * textureSize + x] =
                    distance <= radius
                        ? Color.white
                        : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0, 0, textureSize, textureSize),
            new Vector2(0.5f, 0.5f),
            textureSize);
    }

    public void Dig(Vector2 worldPosition)
    {
        float radius = trenchRadius;

        holePositions.Add(worldPosition);
        holeRadii.Add(radius);

        CreateHoleMask(worldPosition, radius);
        RebuildCustomCollider();
    }

    private void RebuildCustomCollider()
    {
        if (colliderRoot != null)
        {
            Destroy(colliderRoot);
        }

        colliderRoot = new GameObject("GeneratedDigCollider");
        colliderRoot.transform.SetParent(transform, false);
        colliderRoot.layer = gameObject.layer;

        BoundsInt bounds = tilemap.cellBounds;
        int resolution = Mathf.Max(1, colliderResolution);

        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);

                if (!tilemap.HasTile(cell))
                {
                    continue;
                }

                Vector3 cellBottomLeft =
                    tilemap.CellToWorld(cell);

                Vector3 cellTopRight =
                    tilemap.CellToWorld(cell + Vector3Int.one);

                Vector2 cellSize = new Vector2(
                    Mathf.Abs(cellTopRight.x - cellBottomLeft.x),
                    Mathf.Abs(cellTopRight.y - cellBottomLeft.y));

                Vector2 blockSize = cellSize / resolution;

                for (int blockX = 0; blockX < resolution; blockX++)
                {
                    for (int blockY = 0; blockY < resolution; blockY++)
                    {
                        Vector2 blockCenter =
                            new Vector2(
                                cellBottomLeft.x,
                                cellBottomLeft.y) +
                            new Vector2(
                                (blockX + 0.5f) * blockSize.x,
                                (blockY + 0.5f) * blockSize.y);

                        if (IsInsideHole(blockCenter))
                        {
                            continue;
                        }

                        CreateColliderBlock(
                            blockCenter,
                            blockSize);
                    }
                }
            }
        }

        Physics2D.SyncTransforms();
    }

    private bool IsInsideHole(Vector2 worldPosition)
    {
        for (int i = 0; i < holePositions.Count; i++)
        {
            float distance = Vector2.Distance(
                worldPosition,
                holePositions[i]);

            if (distance <= holeRadii[i])
            {
                return true;
            }
        }

        return false;
    }

    private void CreateColliderBlock(
        Vector2 worldPosition,
        Vector2 worldSize)
    {
        GameObject block = new GameObject(
            "GeneratedDigColliderBlock");

        block.transform.SetParent(
            colliderRoot.transform,
            true);

        block.layer = gameObject.layer;
        block.transform.position = worldPosition;

        BoxCollider2D boxCollider =
            block.AddComponent<BoxCollider2D>();

        boxCollider.size = worldSize;
        boxCollider.enabled = true;
    }
}