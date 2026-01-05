using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;

    private Animator animator;
    private Vector2 movement;
    private int direction;
    private int lastDirection = -1;

    void Awake()
    {
        animator = GetComponent<Animator>();
        animator.SetInteger("Direction", 0); // Default to facing up
    }

    void Update()
    {
        ReadInput();
        MovePlayer();
        UpdateAnimation();
    }

    void ReadInput()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");

        movement = new Vector2(x, y);

        // Normalize only if moving to prevent speed boost, 
        // but keep it inside an if-statement to handle direction persistence
        if (movement.sqrMagnitude > 0.001f)
        {
            movement.Normalize();
            direction = GetDirectionIndex(movement);
        }
    }

    void MovePlayer()
    {
        // transform.Translate moves the object without physics interactions
        transform.Translate(movement * moveSpeed * Time.deltaTime);
    }

    void UpdateAnimation()
    {
        bool isMoving = movement.sqrMagnitude > 0.001f;
        
        animator.SetBool("IsMoving", isMoving);
        
        // BUG FIX: Only update the Animator's Direction if we are actually moving.
        // This stops the player from "snapping" to a different direction the frame they stop.
        if (isMoving && direction != lastDirection)
        {
            animator.SetInteger("Direction", direction);
            lastDirection = direction;
        }
    }

    int GetDirectionIndex(Vector2 dir)
    {
        // Keeping your angle logic exactly as requested
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        angle = (angle + 360f) % 360f;

        if (angle < 22.5f || angle >= 337.5f) return 2; // Right
        if (angle < 67.5f)  return 3;                   // DownRight
        if (angle < 112.5f) return 4;                   // Down
        if (angle < 157.5f) return 5;                   // DownLeft
        if (angle < 202.5f) return 6;                   // Left
        if (angle < 247.5f) return 7;                   // UpLeft
        if (angle < 292.5f) return 0;                   // Up
        return 1;                                       // UpRight
    }
}