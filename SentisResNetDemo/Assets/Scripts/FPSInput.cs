using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[AddComponentMenu("Control Scripts/FPS_Input")]
public class FPS_Input : MonoBehaviour
// works exclusively with character controller
{
    [Header("Movements Attributes")]
    [Range(1.0f, 10.0f)]
    [SerializeField] float _speed = 5.0f;
    [SerializeField] float _gravity = -9.8f;

    [SerializeField] float _jumpSpeed = 15.0f;

    float _verticalVelocity;

    CharacterController _controller;

    // 额外加一个基础速度，用来做 Shift 冲刺时恢复
    float _baseSpeed;

    void Start()
    {
        _controller = GetComponent<CharacterController>();
        _baseSpeed = _speed;
        // _controller.isGrounded();  // 这一行本来也不能这么用，就注释掉是对的
    }

    void Update()
    {
        // —— 冲刺逻辑：按住 Shift 才加速，松开恢复原速度 ——
        if (Input.GetKey(KeyCode.LeftShift))
        {
            _speed = _baseSpeed + 5.0f;
        }
        else
        {
            _speed = _baseSpeed;
        }

        // Gather Input info
        float deltaX = Input.GetAxis("Horizontal") * _speed;
        float deltaZ = Input.GetAxis("Vertical") * _speed;

        // Create movement Vector
        Vector3 movement = new Vector3(deltaX, 0.0f, deltaZ);

        // Clamp diagonal speed
        movement = Vector3.ClampMagnitude(movement, _speed);

        // Jumping Behavior
        if (_controller.isGrounded)
        {
            // 在地面上时，把垂直速度压一个很小的负数/零，防止无限加速下落
            _verticalVelocity = -1.0f;

            // ✅ 拼写修正：GetButtonDown（不是 GetBottonDown）
            if (Input.GetButtonDown("Jump"))
            {
                _verticalVelocity = _jumpSpeed;
            }
        }
        else
        {
            // 在空中：持续施加重力（加速度）
            _verticalVelocity += _gravity * 5.0f * Time.deltaTime;
        }

        // Apply gravity after X and Z have been clamped
        movement.y = _verticalVelocity;

        // Consider Frame Rate
        movement *= Time.deltaTime;

        // Convert movement vector to the rotation of the player
        movement = transform.TransformDirection(movement);

        // Move!
        _controller.Move(movement);
    }
}
