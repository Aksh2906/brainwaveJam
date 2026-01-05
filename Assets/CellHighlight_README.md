# CellHighlight Setup Guide

## Component Overview
The `CellHighlight` script provides efficient cell highlighting based on mouse position with minimal update calls. It creates the highlight sprite directly from a PNG texture.

## Features
? **Efficient Updates**: Only updates when mouse moves to a different cell
? **Grid Integration**: Marks `isSelected` field in `WorldCell`
? **Flexible Raycasting**: Supports both layer-based and plane-based raycasting
? **Clean State Management**: Automatically clears previous selection
? **No Prefab Required**: Creates sprite directly from PNG texture

## Setup Instructions

### 1. Prepare Your Highlight PNG

1. Create or acquire a **16×16 pixel PNG image** for your cell highlight
   - Can be a simple colored square with transparency
   - Should have a transparent background
   - Example: White or yellow square with semi-transparent edges

2. Import into Unity:
   - Drag the PNG into your **Assets** folder
   - Select it and in Inspector set:
     - **Texture Type**: `Sprite (2D and UI)`
     - **Sprite Mode**: `Single`
     - **Filter Mode**: `Point` (for crisp pixels) or `Bilinear` (for smooth scaling)
     - **Apply** changes

### 2. Setup CellHighlight Component

1. Create an empty GameObject (e.g., "CellHighlighter")
2. Add the `CellHighlight` component
3. Assign your PNG texture to **Highlight Texture** field
4. Configure settings:
   - **Cell Size**: Match your world grid cell size (default: 1.0)
   - **Y Offset**: Height above ground (default: 0.1)
   - **Raycast Mask**: (Optional) Layer to raycast against

### 3. Configure Raycasting

#### Option A: Plane-Based (Default)
- Leave **Raycast Mask** set to "Nothing"
- Raycasts against horizontal plane at y=0

#### Option B: Layer-Based (Recommended for 3D terrain)
1. Create a layer called "Terrain"
2. Assign your ground mesh to this layer
3. Set **Raycast Mask** to "Terrain" layer

## Script Configuration

```csharp
[Header("Highlight Settings")]
[SerializeField] Texture2D highlightTexture; // Your 16x16 PNG
[SerializeField] float cellSize = 1f;        // World size of each cell
[SerializeField] LayerMask raycastMask;      // Optional: Layer to raycast against

[Header("Offset")]
[SerializeField] float yOffset = 0.1f;       // Height above ground
```

## How It Works

### Sprite Creation from Texture
```csharp
// Creates sprite directly from PNG at runtime
Sprite highlightSprite = Sprite.Create(
    highlightTexture,
    new Rect(0, 0, highlightTexture.width, highlightTexture.height),
    new Vector2(0.5f, 0.5f), // Pivot at center
    100f // Pixels per unit
);

highlightRenderer.sprite = highlightSprite;
```

### Update Optimization
```csharp
// Only processes when mouse moves to different cell
if (gridX == lastHighlightedX && gridY == lastHighlightedY)
    return; // Skip update
```

### Selection State Management
```csharp
// Clear previous selection
prevCell.isSelected = false;

// Set new selection
currentCell.isSelected = true;
```

### World Position to Grid Coordinates
```csharp
int gridX = Mathf.FloorToInt(mouseWorldPos.x / cellSize);
int gridY = Mathf.FloorToInt(mouseWorldPos.z / cellSize);
```

## Accessing Selected Cell

Other scripts can check if a cell is selected:

```csharp
WorldGrid worldGrid = GameManager.Instance.GetWorldGrid();
ref WorldCell cell = ref worldGrid.GetCell(x, y);

if (cell.isSelected)
{
    // Cell is currently highlighted
    Debug.Log($"Selected cell at ({cell.x}, {cell.y})");
}
```

## Example Usage Scenarios

### Building Placement
```csharp
void Update()
{
    if (Input.GetMouseButtonDown(0)) // Left click
    {
        WorldGrid worldGrid = GameManager.Instance.GetWorldGrid();
        
        for (int y = 0; y < worldGrid.Height; y++)
        {
            for (int x = 0; x < worldGrid.Width; x++)
            {
                ref WorldCell cell = ref worldGrid.GetCell(x, y);
                if (cell.isSelected)
                {
                    PlaceBuilding(x, y);
                    return;
                }
            }
        }
    }
}
```

### Show Cell Info
```csharp
void OnGUI()
{
    WorldGrid worldGrid = GameManager.Instance.GetWorldGrid();
    
    for (int y = 0; y < worldGrid.Height; y++)
    {
        for (int x = 0; x < worldGrid.Width; x++)
        {
            ref WorldCell cell = ref worldGrid.GetCell(x, y);
            if (cell.isSelected)
            {
                GUI.Label(new Rect(10, 10, 300, 20), 
                    $"Cell: ({x}, {y}) - Type: {cell.terrainType}");
                return;
            }
        }
    }
}
```

## Performance Characteristics

- **Update Calls**: Only when mouse moves to new cell
- **Grid Queries**: O(1) bounds check + O(1) cell access
- **Memory**: Single highlight GameObject instance
- **Raycasts**: 1 per frame when mouse moves
- **Sprite Creation**: Once at startup

## Troubleshooting

### Highlight doesn't appear
- Check Camera.main is assigned
- Verify highlightTexture is assigned and set as Sprite
- Check raycast is hitting valid surface
- Ensure GameManager.Instance is initialized
- Verify yOffset isn't positioning it outside view

### Highlight in wrong position
- Verify cellSize matches your world grid scale
- Check camera is orthographic or perspective with correct settings
- Adjust yOffset if sprite is below/above terrain
- Verify texture pivot is set to center (0.5, 0.5)

### Highlight appears stretched or wrong size
- Ensure texture is 16×16 pixels
- Adjust cellSize to match your world grid
- Check the scale calculation if using non-standard sizes
- Verify Sprite Mode is set to "Single" in Inspector

### Selection not updating
- Check WorldGrid is properly initialized in GameManager
- Verify grid bounds match your actual world size
- Debug with breakpoints in UpdateHighlight()

## Integration with Existing Systems

Works seamlessly with:
- ? **WorldGrid** (512×512 high-resolution)
- ? **PollutionGrid** (can sample pollution at selected cell)
- ? **MapGenerator** (highlights over generated terrain)
- ? **PlayerMovement** (independent systems)

## Quick Start Checklist

- [ ] Create or acquire 16×16 PNG highlight texture
- [ ] Import PNG as Sprite in Unity
- [ ] Create empty GameObject for CellHighlighter
- [ ] Add CellHighlight component
- [ ] Assign PNG texture to Highlight Texture field
- [ ] Set Cell Size to match your world grid
- [ ] Test hovering over cells
- [ ] Adjust yOffset if needed

## Future Enhancements

Possible additions:
- Multi-cell selection (drag box)
- Different highlight colors based on cell state
- Animation/pulsing effect
- Keyboard navigation support
- Highlight color tinting based on terrain type
