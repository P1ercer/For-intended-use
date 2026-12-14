using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
[RequireComponent(typeof(TilemapCollider2D))]
public class GroundDiggable : MonoBehaviour
{
    [SerializeField] private float trenchRadius = 0.45f;

    private Tilemap tilemap;

    private void Awake()
    {
        tilemap = GetComponent<Tilemap>();
    }

    public void Dig(Vector2 worldPosition)
    {
        Vector3Int impactCell = tilemap.WorldToCell(worldPosition);
        int cellRadius = Mathf.CeilToInt(trenchRadius / tilemap.cellSize.x);

        for (int x = -cellRadius; x <= cellRadius; x++)
        {
            for (int y = -cellRadius; y <= cellRadius; y++)
            {
                Vector3Int cellPosition = impactCell + new Vector3Int(x, y, 0);
                Vector3 cellWorldPosition = tilemap.GetCellCenterWorld(cellPosition);

                if (Vector2.Distance(cellWorldPosition, worldPosition) <= trenchRadius)
                {
                    tilemap.SetTile(cellPosition, null);
                }
            }
        }

        tilemap.RefreshAllTiles();
        tilemap.CompressBounds();
    }
}