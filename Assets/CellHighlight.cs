using UnityEngine;
using TMPro;

public sealed class CellHighlight : MonoBehaviour
{
    [SerializeField] Texture2D highlightTexture;
    [SerializeField] float yOffset = 0.05f;
    [SerializeField] TextMeshProUGUI infoText;

    GameObject highlight;
    Grid grid;
    PollutionGrid pollutionGrid;

    int selectedCellX = -1;
    int selectedCellY = -1;

    void Awake()
    {
        highlight = new GameObject("CellHighlight");
        var renderer = highlight.AddComponent<SpriteRenderer>();

        var sprite = Sprite.Create(
            highlightTexture,
            new Rect(0, 0, highlightTexture.width, highlightTexture.height),
            new Vector2(0.5f, 0.5f),
            16f
        );

        renderer.sprite = sprite;
        renderer.sortingOrder = 100;
        highlight.transform.localScale = Vector3.one;

        highlight.transform.position = new Vector3(-1000f, -1000f, 0f);
    }

    void Start()
    {
        grid = GameManager.Instance?.GetWorldGrid();
        pollutionGrid = GameManager.Instance?.GetPollutionGrid();

        if (infoText != null)
        {
            infoText.text = "Click on a cell to view info";
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            int cellX = Mathf.FloorToInt(mouseWorldPos.x);
            int cellY = Mathf.FloorToInt(mouseWorldPos.y);

            if (grid == null || !grid.InBounds(cellX, cellY))
            {
                selectedCellX = -1;
                selectedCellY = -1;
                highlight.transform.position = new Vector3(-1000f, -1000f, 0f);
                if (infoText != null)
                {
                    infoText.text = "Click out of bounds";
                }
                return;
            }

            selectedCellX = cellX;
            selectedCellY = cellY;

            float highlightX = cellX + 0.5f;
            float highlightY = cellY + 0.5f + yOffset;
            highlight.transform.position = new Vector3(highlightX, highlightY, 0f);
        }

        if (selectedCellX >= 0 && selectedCellY >= 0 && grid != null && grid.InBounds(selectedCellX, selectedCellY))
        {
            UpdateInfoText();
        }
    }

    void UpdateInfoText()
    {
        if (infoText == null)
            return;

        infoText.text = grid.GetCellInfoText(selectedCellX, selectedCellY, pollutionGrid);
    }
}
