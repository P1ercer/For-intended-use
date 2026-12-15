using UnityEngine;
using UnityEngine.Tilemaps;

public class GroundDiggable : MonoBehaviour
{
    [SerializeField] private float trenchRadius = 0.45f;
    [SerializeField] private bool disableColliderWhenDug = true;

    private Tilemap tilemap;
    private Collider2D[] colliders;

    private void Awake()
    {
        tilemap = GetComponent<Tilemap>();
        colliders = GetComponents<Collider2D>();
    }

    public void Dig(Vector2 worldPosition)
    {
        if (tilemap != null)
        {
            DigTilemap(worldPosition);
            return;
        }

        DigCollider();
    }

    private void DigTilemap(Vector2 worldPosition)
    {
        Vector3Int impactCell = tilemap.WorldToCell(worldPosition);

        float cellSize = Mathf.Min(
            tilemap.cellSize.x,
            tilemap.cellSize.y);

        int cellRadius = Mathf.CeilToInt(
            trenchRadius / cellSize);

        for (int x = -cellRadius; x <= cellRadius; x++)
        {
            for (int y = -cellRadius; y <= cellRadius; y++)
            {
                Vector3Int cellPosition = impactCell +
                    new Vector3Int(x, y, 0);

                Vector3 cellWorldPosition =
                    tilemap.GetCellCenterWorld(cellPosition);

                if (Vector2.Distance(
                        cellWorldPosition,
                        worldPosition) <= trenchRadius)
                {
                    tilemap.SetTile(cellPosition, null);
                }
            }
        }

        tilemap.RefreshAllTiles();
        tilemap.CompressBounds();
    }

    private void DigCollider()
    {
        if (!disableColliderWhenDug)
        {
            return;
        }

        foreach (Collider2D surfaceCollider in colliders)
        {
            if (surfaceCollider != null)
            {
                surfaceCollider.enabled = false;
            }
        }
    }
}