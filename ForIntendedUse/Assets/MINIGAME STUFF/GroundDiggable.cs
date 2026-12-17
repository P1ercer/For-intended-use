using System.Collections.Generic;
using System.Collections;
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
    [SerializeField] private int colliderBlocksPerFrame = 128;
    [SerializeField] private int trenchEdgePoints = 16;
    [SerializeField] private float trenchSideArcDegrees = 70f;

    private Tilemap tilemap;
    private TilemapRenderer tilemapRenderer;
    private TilemapCollider2D tilemapCollider;
    private CompositeCollider2D compositeCollider;
    private Collider2D[] originalColliders;

    private readonly List<Vector2> holePositions =
        new List<Vector2>();

    private readonly List<float> holeRadii =
        new List<float>();

    private GameObject colliderRoot;
    private List<BoxCollider2D> colliderBlocks =
        new List<BoxCollider2D>();
    private readonly List<EdgeCollider2D> trenchEdges =
        new List<EdgeCollider2D>();
    private Sprite holeSprite;
    private Coroutine colliderRebuild;
    private bool generatedColliderReady;
    private bool originalCollidersDisabled;
    private PhysicsMaterial2D trenchPhysicsMaterial;

    private void Awake()
    {
        tilemap = GetComponent<Tilemap>();
        tilemapRenderer = GetComponent<TilemapRenderer>();
        tilemapCollider = GetComponent<TilemapCollider2D>();
        compositeCollider = GetComponent<CompositeCollider2D>();
        originalColliders = GetComponents<Collider2D>();

        tilemapRenderer.maskInteraction =
            SpriteMaskInteraction.VisibleOutsideMask;

        trenchPhysicsMaterial = new PhysicsMaterial2D("DiggableGround");
        trenchPhysicsMaterial.friction = 0f;
        trenchPhysicsMaterial.bounciness = 0f;

        // Keep the tilemap collider active while the generated collider is built.
        // This prevents the player from falling through the ground during startup
        // or while a replacement collider is being generated.
        colliderRebuild = StartCoroutine(RebuildCustomCollider());
    }

    private void LateUpdate()
    {
        if (originalCollidersDisabled ||
            !generatedColliderReady ||
            colliderRoot == null ||
            colliderBlocks.Count == 0)
        {
            return;
        }

        DisableOriginalColliders();
    }

    private SpriteMask CreateHoleMask(
        Vector2 worldPosition,
        float radius)
    {
        GameObject maskObject = new GameObject("DigHoleMask");

        maskObject.transform.position = worldPosition;

        SpriteMask mask = maskObject.AddComponent<SpriteMask>();
        if (holeSprite == null)
        {
            holeSprite = CreateCircleSprite();
        }

        mask.sprite = holeSprite;
        mask.alphaCutoff = 0.1f;
        mask.frontSortingLayerID = tilemapRenderer.sortingLayerID;
        mask.backSortingLayerID = tilemapRenderer.sortingLayerID;
        mask.frontSortingOrder = tilemapRenderer.sortingOrder + 1;
        mask.backSortingOrder = tilemapRenderer.sortingOrder - 1;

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
        Dig(worldPosition, trenchRadius);
    }

    public void Dig(Vector2 worldPosition, float radius)
    {
        radius = Mathf.Max(0.01f, radius);

        holePositions.Add(worldPosition);
        holeRadii.Add(radius);

        bool customColliderIsReady =
            generatedColliderReady && colliderRebuild == null;

        if (customColliderIsReady)
        {
            DisableOriginalColliders();
            DisableBlocksInsideHoles();
            RebuildTrenchEdges();
            Physics2D.SyncTransforms();
        }

        CreateHoleMask(worldPosition, radius);

        if (!customColliderIsReady)
        {
            // Keep the original collider active until the replacement has been
            // completely generated and activated.
            return;
        }
    }

    private IEnumerator RebuildCustomCollider()
    {
        GameObject newColliderRoot = new GameObject("GeneratedDigCollider");
        List<BoxCollider2D> newColliderBlocks =
            new List<BoxCollider2D>();
        newColliderRoot.transform.SetParent(transform, false);
        newColliderRoot.layer = gameObject.layer;
        newColliderRoot.SetActive(false);

        BoundsInt bounds = tilemap.cellBounds;
        int resolution = Mathf.Max(1, colliderResolution);
        int blocksCreated = 0;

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

                        if (IsOverlappingHole(blockCenter, blockSize))
                        {
                            continue;
                        }

                        CreateColliderBlock(
                            newColliderRoot.transform,
                            newColliderBlocks,
                            blockCenter,
                            blockSize);

                        blocksCreated++;
                        if (blocksCreated >= Mathf.Max(1, colliderBlocksPerFrame))
                        {
                            blocksCreated = 0;
                            yield return null;
                        }
                    }
                }
            }
        }

        newColliderRoot.SetActive(true);

        if (colliderRoot != null)
        {
            Destroy(colliderRoot);
        }

        colliderRoot = newColliderRoot;
        colliderBlocks = newColliderBlocks;
        colliderRebuild = null;
        DisableBlocksInsideHoles();
        generatedColliderReady = colliderBlocks.Count > 0;

        if (!generatedColliderReady)
        {
            Destroy(newColliderRoot);
            colliderRoot = null;
            colliderBlocks.Clear();
            yield break;
        }

        RebuildTrenchEdges();

        DisableOriginalColliders();
        Physics2D.SyncTransforms();
    }

    private void RebuildTrenchEdges()
    {
        for (int i = 0; i < trenchEdges.Count; i++)
        {
            if (trenchEdges[i] != null)
            {
                trenchEdges[i].enabled = false;
                Destroy(trenchEdges[i]);
            }
        }

        trenchEdges.Clear();

        for (int i = 0; i < holePositions.Count; i++)
        {
            CreateTrenchEdge(
                holePositions[i],
                holeRadii[i]);
        }
    }

    private void CreateTrenchEdge(
        Vector2 worldPosition,
        float radius)
    {
        if (colliderRoot == null)
        {
            return;
        }

        int pointCount = Mathf.Max(4, trenchEdgePoints);
        float probeDistance = Mathf.Max(
            0.03f,
            radius / pointCount);
        float sideArcRadians = Mathf.Clamp(
            trenchSideArcDegrees,
            1f,
            89f) * Mathf.Deg2Rad;
        List<Vector2> supportedSegment =
            new List<Vector2>();

        for (int i = 0; i < pointCount; i++)
        {
            float normalized = i / (float)(pointCount - 1);
            float angle = Mathf.Lerp(
                Mathf.PI,
                Mathf.PI * 2f,
                normalized);

            if (angle > Mathf.PI + sideArcRadians &&
                angle < Mathf.PI * 2f - sideArcRadians)
            {
                CreateTrenchEdgeSegment(supportedSegment);
                supportedSegment.Clear();
                continue;
            }

            Vector2 worldPoint = worldPosition + new Vector2(
                Mathf.Cos(angle) * radius,
                Mathf.Sin(angle) * radius);

            if (IsActiveGroundNear(
                    worldPoint,
                    worldPosition,
                    probeDistance))
            {
                supportedSegment.Add(
                    colliderRoot.transform.InverseTransformPoint(
                        worldPoint));
            }
            else
            {
                CreateTrenchEdgeSegment(supportedSegment);
                supportedSegment.Clear();
            }
        }

        CreateTrenchEdgeSegment(supportedSegment);
    }

    private bool IsActiveGroundNear(
        Vector2 worldPosition,
        Vector2 trenchCenter,
        float distance)
    {
        Vector2 radialDirection =
            (worldPosition - trenchCenter).normalized;
        Vector2 probePosition = worldPosition +
            radialDirection * distance;
        int groundMask = 1 << gameObject.layer;
        Collider2D collider = Physics2D.OverlapPoint(
            probePosition,
            groundMask);

        return collider is BoxCollider2D;
    }

    private void CreateTrenchEdgeSegment(
        List<Vector2> points)
    {
        if (points == null || points.Count < 2)
        {
            return;
        }

        EdgeCollider2D edge =
            colliderRoot.AddComponent<EdgeCollider2D>();
        edge.points = points.ToArray();
        edge.edgeRadius = 0.02f;
        edge.sharedMaterial = trenchPhysicsMaterial;
        trenchEdges.Add(edge);
    }

    private void DisableOriginalColliders()
    {
        if (originalCollidersDisabled)
        {
            return;
        }

        tilemapCollider.enabled = false;

        if (compositeCollider != null)
        {
            compositeCollider.enabled = false;
        }

        for (int i = 0; i < originalColliders.Length; i++)
        {
            if (originalColliders[i] != null &&
                originalColliders[i] != tilemapCollider &&
                originalColliders[i] != compositeCollider)
            {
                originalColliders[i].enabled = false;
            }
        }

        originalCollidersDisabled = true;
    }

    private void DisableBlocksInsideHoles()
    {
        for (int i = 0; i < colliderBlocks.Count; i++)
        {
            BoxCollider2D block = colliderBlocks[i];

            if (block != null &&
                IsOverlappingHole(
                    block.bounds.center,
                    block.bounds.size))
            {
                block.enabled = false;
            }
        }
    }

    private bool IsOverlappingHole(Vector2 center, Vector2 size)
    {
        for (int i = 0; i < holePositions.Count; i++)
        {
            Vector2 distanceFromCenter =
                holePositions[i] - center;
            Vector2 halfSize = size * 0.5f;
            float distanceX = Mathf.Max(
                Mathf.Abs(distanceFromCenter.x) - halfSize.x,
                0f);
            float distanceY = Mathf.Max(
                Mathf.Abs(distanceFromCenter.y) - halfSize.y,
                0f);

            if (distanceX * distanceX + distanceY * distanceY <=
                holeRadii[i] * holeRadii[i])
            {
                return true;
            }
        }

        return false;
    }

    private void CreateColliderBlock(
        Transform root,
        List<BoxCollider2D> blocks,
        Vector2 worldPosition,
        Vector2 worldSize)
    {
        GameObject block = new GameObject(
            "GeneratedDigColliderBlock");

        block.transform.SetParent(
            root,
            true);

        block.layer = gameObject.layer;
        block.transform.position = worldPosition;

        BoxCollider2D boxCollider =
            block.AddComponent<BoxCollider2D>();

        boxCollider.size = worldSize;
        boxCollider.sharedMaterial = trenchPhysicsMaterial;
        boxCollider.enabled = true;
        blocks.Add(boxCollider);
    }
}