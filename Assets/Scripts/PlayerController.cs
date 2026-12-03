using Core.Events;
using Assets.Game.Events;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movimentação")]
    public float speed = 2.5f;
    public float runSpeed = 4.5f;
    public float jumpVelocity = 4.5f;
    public float meshTurnSpeed = 12.0f;
    public float acceleration = 12.0f;
    public float deceleration = 18.0f;
    public float gravity = -9.81f;
    public bool canMove;

    [Header("Referências")]
    public Transform yawPivot;
    public Transform mesh;
    
    private Vector3 _velocity;
    private CharacterController _controller;
    private Vector3 _horizontalVelocity;
    void Start()
    {
        _controller = GetComponent<CharacterController>();
        canMove = true;
    }
    void OnEnable() => EventBus<BattleStateChangedEvent>.Subscribe(OnBattleStateChanged);
    void OnDisable() => EventBus<BattleStateChangedEvent>.Unsubscribe(OnBattleStateChanged);

    private void OnBattleStateChanged(BattleStateChangedEvent e)
    {
        canMove = (e.NewState == BattleState.Exploration);
    }

    // Update is called once per frame
    void Update()
    {
        float dt = Time.deltaTime;
        bool isRunning = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        float currentSpeed = isRunning ? runSpeed : speed;

        //if(_controller.isGrounded && _velocity.y < 0f)
        //{
        //    _velocity.y = -2f;
        //}

        //if (_controller.isGrounded && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        //{
        //    _velocity.y = Mathf.Sqrt(-2f * gravity * 1.5f);
        //}

        _velocity.y += gravity * dt;

        Vector2 input = Vector2.zero;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.dKey.isPressed) input.x += 1f;
            if (Keyboard.current.aKey.isPressed) input.x -= 1f;
            if (Keyboard.current.wKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed) input.y -= 1f;
        }

        Vector3 forward = yawPivot.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = yawPivot.right;
        right.y = 0f;
        right.Normalize();

        Vector3 direction = (forward * input.y + right * input.x);
        if (direction.sqrMagnitude > 0.0001f)
            direction.Normalize();

        Vector3 targetVelocity = direction * currentSpeed;
        float accel = (targetVelocity.sqrMagnitude > 0.0001f) ? acceleration : deceleration;
        float accelWeight = 1.0f - Mathf.Exp(-accel * dt);

        _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, targetVelocity, accelWeight);

        Vector3 finalMove = (_horizontalVelocity + Vector3.up * _velocity.y) * dt;
        
        if(!canMove)
        {
            finalMove = Vector3.zero;
            _horizontalVelocity = Vector3.zero;
        }
        _controller.Move(finalMove);

        if (direction.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            float turnWeight = 1.0f - Mathf.Exp(-meshTurnSpeed * dt);
            mesh.rotation = Quaternion.Slerp(mesh.rotation, targetRotation, turnWeight);
        }

    }
}
