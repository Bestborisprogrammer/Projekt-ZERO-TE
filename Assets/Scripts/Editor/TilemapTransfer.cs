using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public static class TilemapTransfer
{
    [MenuItem("Tools/Transfer Desert Tiles")]
    public static void TransferTiles()
    {
        GameObject grid = Selection.activeGameObject;

        if (grid == null)
        {
            Debug.LogError("Select Grid in the Hierarchy.");
            return;
        }

        Tilemap source = grid.transform.Find("Bordermap")
            ?.GetComponent<Tilemap>();

        Tilemap target = grid.transform.Find("Tilemap")
            ?.GetComponent<Tilemap>();

        if (source == null || target == null)
        {
            Debug.LogError("Bordermap or Tilemap not found.");
            return;
        }

        Vector3 sourceX = source.CellToWorld(Vector3Int.right)
            - source.CellToWorld(Vector3Int.zero);

        Vector3 targetX = target.CellToWorld(Vector3Int.right)
            - target.CellToWorld(Vector3Int.zero);

        Vector3 sourceY = source.CellToWorld(Vector3Int.up)
            - source.CellToWorld(Vector3Int.zero);

        Vector3 targetY = target.CellToWorld(Vector3Int.up)
            - target.CellToWorld(Vector3Int.zero);

        if (Vector3.Distance(sourceX, targetX) > 0.001f ||
            Vector3.Distance(sourceY, targetY) > 0.001f)
        {
            Debug.LogError("Tilemap grid sizes do not match.");
            return;
        }

        List<Vector3Int> cells = new List<Vector3Int>();

        foreach (Vector3Int cell in source.cellBounds.allPositionsWithin)
        {
            if (source.HasTile(cell))
                cells.Add(cell);
        }

        if (cells.Count == 0)
        {
            Debug.LogWarning("No tiles found.");
            return;
        }

        Vector3Int firstSource = cells[0];

        Vector3Int firstTarget = target.WorldToCell(
            source.GetCellCenterWorld(firstSource));

        Vector3Int offset = firstTarget - firstSource;

        // Check for conflicts before transferring.
        foreach (Vector3Int cell in cells)
        {
            if (target.HasTile(cell + offset))
            {
                Debug.LogError(
                    "Transfer cancelled: Existing tile at "
                    + (cell + offset));
                return;
            }
        }

        Undo.RegisterCompleteObjectUndo(
            target, "Transfer Desert Tiles");

        foreach (Vector3Int cell in cells)
        {
            Vector3Int destination = cell + offset;

            target.SetTile(destination, source.GetTile(cell));

            target.SetTileFlags(destination, TileFlags.None);

            target.SetColor(
                destination, source.GetColor(cell));

            target.SetTransformMatrix(
                destination, source.GetTransformMatrix(cell));

            target.SetTileFlags(
                destination, source.GetTileFlags(cell));
        }

        target.RefreshAllTiles();

        EditorUtility.SetDirty(target);
        EditorSceneManager.MarkSceneDirty(target.gameObject.scene);

        Debug.Log("Successfully transferred "
            + cells.Count + " tiles.");
    }
}