using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class TreeFade : MonoBehaviour
{
    public Transform player;

    [Range(0f, 1f)]
    public float fadedAlpha = 0.4f;

    public float fadeSpeed = 5f;

    private Tilemap tilemap;
    private List<Vector3Int> treeCells = new List<Vector3Int>();

    void Start()
    {
        tilemap = GetComponent<Tilemap>();

        foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
        {
            if (tilemap.HasTile(cell))
            {
                treeCells.Add(cell);
                tilemap.RemoveTileFlags(cell, TileFlags.LockColor);
            }
        }
    }

    void Update()
    {
        if (player == null) return;

        foreach (Vector3Int cell in treeCells)
        {
            Sprite sprite = tilemap.GetSprite(cell);
            if (sprite == null) continue;

            Vector3 localPosition =
                tilemap.GetCellCenterLocal(cell);

            Vector3 playerLocal =
                tilemap.transform.InverseTransformPoint(player.position);

            Bounds bounds = sprite.bounds;

            Vector3 difference = playerLocal - localPosition;

            bool behindTree =
                difference.x >= bounds.min.x &&
                difference.x <= bounds.max.x &&
                difference.y >= bounds.min.y &&
                difference.y <= bounds.max.y;

            Color color = tilemap.GetColor(cell);

            float targetAlpha = behindTree ? fadedAlpha : 1f;

            color.a = Mathf.MoveTowards(
                color.a,
                targetAlpha,
                fadeSpeed * Time.deltaTime
            );

            tilemap.SetColor(cell, color);
        }
    }
}