using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public sealed class PlayerController2D : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 5f;

    private Rigidbody2D body;
    private InputAction moveAction;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;

        // Unity enables project-wide actions and manages their lifetime.
        moveAction = InputSystem.actions.FindAction("Player/Move", throwIfNotFound: true);
    }

    private void FixedUpdate()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();
        body.linearVelocity = Vector2.ClampMagnitude(input, 1f) * moveSpeed;
    }

    private void OnDisable()
    {
        body.linearVelocity = Vector2.zero;
    }
}
