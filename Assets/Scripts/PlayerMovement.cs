using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] float moveSpeed = 5f;

    void Update()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");




        Vector2 input = new Vector2(x, y);

        if (input.sqrMagnitude > 1f)
            input.Normalize();

        // bound player position between 0, grid width and height
        Vector3 delta = new Vector3(input.x, input.y, 0f) * moveSpeed * Time.deltaTime;
        Vector3 newPosition = transform.position + delta;
        newPosition.x = Mathf.Clamp(newPosition.x, 0f, GameManager.Instance.GetWorldGrid().Width);
        newPosition.y = Mathf.Clamp(newPosition.y, 0f, GameManager.Instance.GetWorldGrid().Height);

        transform.position = newPosition;


    }
}
