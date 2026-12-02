using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
  [Header("Movement")]
  [SerializeField] private float moveSpeed = 5f;
  [SerializeField] private float walkSpeed = 2.5f;        // 与 Blend Tree 中 Walking_A 阈值 2.5 对齐
  [SerializeField] private KeyCode walkKey = KeyCode.LeftShift;
  [SerializeField] private float acceleration = 25f;      // 起步加速度
  [SerializeField] private float deceleration = 16f;      // 停步减速度（越小停得越缓）
  [SerializeField] private Transform cameraTransform;

  [Header("Jump")]
  [SerializeField] private float jumpForce = 5f;
  [SerializeField] private Transform groundCheck;         // 脚底检测点
  [SerializeField] private float checkRadius = 0.25f;     // 检测射线长度
  [SerializeField] private LayerMask groundLayer;         // 地面图层
  [SerializeField] private float jumpGroundIgnoreDuration = 0.15f; // 起跳瞬间屏蔽接地检测，避免首帧误判落地

  [Header("Animation")]
  [SerializeField] private Animator animator;
  [SerializeField] private Transform modelRoot;
  [SerializeField] private string speedParam = "Speed";
  [SerializeField] private string isGroundedParam = "IsGrounded";
  [SerializeField] private string jumpParam = "Jump";
  [SerializeField] private float turnSpeed = 12f;
  [SerializeField] private float startDampTime = 0.08f;   // 起步动画过渡时间
  [SerializeField] private float stopDampTime = 0.12f;    // 停步动画缓冲时间（避免过长导致原地踏步）

  private Rigidbody rb;
  private bool isGrounded;
  private bool isWalking;
  private float jumpGroundIgnoreTimer;
  private Vector2 moveInput;
  private int speedParamHash;
  private int isGroundedParamHash;
  private int jumpParamHash;

  private void Awake()
  {
    rb = GetComponent<Rigidbody>();
    rb.freezeRotation = true; // 防止受物理碰撞翻倒

    if (cameraTransform == null && Camera.main != null)
    {
      cameraTransform = Camera.main.transform;
    }

    if (animator == null)
    {
      animator = GetComponentInChildren<Animator>();
    }
    if (modelRoot == null && animator != null)
    {
      modelRoot = animator.transform;
    }

    speedParamHash = Animator.StringToHash(speedParam);
    isGroundedParamHash = Animator.StringToHash(isGroundedParam);
    jumpParamHash = Animator.StringToHash(jumpParam);
  }

  private void Update()
  {
    UpdateGrounded();

    // 1. 获取并归一化水平/垂直输入（防止斜向输入模长为 1.414）
    Vector2 rawInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    moveInput = Vector2.ClampMagnitude(rawInput, 1f);
    isWalking = Input.GetKey(walkKey);

    // 2. 按下空格且在地面上时执行跳跃
    if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
    {
      Jump();
    }

    // 3. 更新动画参数
    UpdateAnimation();
  }

  private void FixedUpdate()
  {
    Move();
  }

  private void UpdateGrounded()
  {
    bool wasGrounded = isGrounded;

    if (jumpGroundIgnoreTimer > 0f)
    {
      jumpGroundIgnoreTimer -= Time.deltaTime;
      isGrounded = false;
      return;
    }

    if (groundCheck != null)
    {
      isGrounded = Physics.Raycast(
                       groundCheck.position + Vector3.up * 0.05f,
                       Vector3.down,
                       out RaycastHit hit,
                       checkRadius + 0.05f,
                       groundLayer,
                       QueryTriggerInteraction.Ignore) &&
                   hit.normal.y > 0.5f;
    }

    if (!wasGrounded && isGrounded && animator != null)
    {
      animator.ResetTrigger(jumpParamHash);
    }
  }

  private void UpdateAnimation()
  {
    if (animator == null)
      return;

    // 使用输入意图速度而非 rb.velocity：避免“物理加减速 + SetFloat 阻尼”双重平滑，也避免顶墙时被卡成 Idle
    float currentMaxSpeed = isWalking ? walkSpeed : moveSpeed;
    float targetSpeed = moveInput.magnitude * currentMaxSpeed;
    float currentDampTime = (moveInput.sqrMagnitude > 0.01f) ? startDampTime : stopDampTime;

    animator.SetFloat(speedParamHash, targetSpeed, currentDampTime, Time.deltaTime);

    // 阻尼是渐近衰减，接近 0 时直接归零，防止 Blend Tree 长期残留极小权重
    if (targetSpeed <= 0.01f && animator.GetFloat(speedParamHash) < 0.05f)
    {
      animator.SetFloat(speedParamHash, 0f);
    }

    animator.SetBool(isGroundedParamHash, isGrounded);
  }

  private void Move()
  {
    if (cameraTransform == null)
      return;

    Vector3 cameraForward = cameraTransform.forward;
    Vector3 cameraRight = cameraTransform.right;

    cameraForward.y = 0f;
    cameraRight.y = 0f;

    cameraForward.Normalize();
    cameraRight.Normalize();

    Vector3 moveDirection =
        cameraForward * moveInput.y +
        cameraRight * moveInput.x;

    moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

    float currentMaxSpeed = isWalking ? walkSpeed : moveSpeed;
    Vector3 targetVelocity = moveDirection * currentMaxSpeed;
    Vector3 currentHorizontal = new Vector3(rb.velocity.x, 0f, rb.velocity.z);

    float rate = (moveDirection.sqrMagnitude > 0.01f) ? acceleration : deceleration;
    Vector3 smoothedHorizontal = Vector3.MoveTowards(
        currentHorizontal,
        targetVelocity,
        rate * Time.fixedDeltaTime
    );

    rb.velocity = new Vector3(smoothedHorizontal.x, rb.velocity.y, smoothedHorizontal.z);

    // 模型朝向平滑旋转（FixedUpdate 中使用 Time.fixedDeltaTime）
    if (modelRoot != null && moveDirection.sqrMagnitude > 0.01f)
    {
      Quaternion targetRotation = Quaternion.LookRotation(moveDirection.normalized, Vector3.up);
      modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, targetRotation, turnSpeed * Time.fixedDeltaTime);
    }
  }

  private void Jump()
  {
    // 清零 Y 轴速度确保每次跳跃高度一致
    Vector3 velocity = rb.velocity;
    velocity.y = 0f;
    rb.velocity = velocity;

    rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
    isGrounded = false;
    jumpGroundIgnoreTimer = jumpGroundIgnoreDuration;

    if (animator != null)
    {
      animator.SetBool(isGroundedParamHash, false);
      animator.SetTrigger(jumpParamHash);
    }
  }

  // 在 Scene 视图画出射线，方便调试检测距离
  private void OnDrawGizmosSelected()
  {
    if (groundCheck != null)
    {
      Gizmos.color = isGrounded ? Color.green : Color.red;
      Vector3 start = groundCheck.position + Vector3.up * 0.05f;
      Gizmos.DrawLine(start, start + Vector3.down * (checkRadius + 0.05f));
    }
  }
}
