using UnityEngine;


// player can befrom position 0 , 512 to position 0 , 512 on the map
// for map marker normalise this to anotehr set of values from x = x1 to x2 and y = y1 to y2

public class PlayerMapMarker : MonoBehaviour
{
    float mapSize  = 1f; 
    PlayerMovement player;
    Vector3 startPos; 
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        startPos = transform.localPosition;


    }

    // Update is called once per frame
    void Update()
    {
      // move with Camera 
      Vector2 offset  = new Vector2(player.transform.position.x / 512f * mapSize, player.transform.position.y / 512f * mapSize);
     transform.localPosition = new Vector3( startPos.x + offset.x,startPos.y+  offset.y, 0f);


    }
}
