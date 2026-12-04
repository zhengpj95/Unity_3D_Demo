
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
  [Header("Target")]
  [SerializeField] private Transform target;
  [SerializeField] private float targetHeight = 1.5f;

  [Header("Camera Distance")]
  [SerializeField] private float distance = 15f;
  [SerializeField] private float minDistance = 2f;
  [SerializeField] private float maxDistance = 15f;
  [SerializeField] private float zoomSpeed = 2f;

  [Header("Mouse Rotation")]
  [SerializeField] private float mouseSensitivity = 3f;
  [SerializeField] private float minPitch = -10f;
  [SerializeField] private float maxPitch = 70f;

  [Header("Follow")]
  [SerializeField] private float followSpeed = 50f;

  [Header("Obstacle Avoidance")]
  [SerializeField] private LayerMask collisionMask = ~0;   // 包含 Terrain 的层，排除 Player 自身
  [SerializeField] private float collisionRadius = 0.3f;
  [SerializeField] private float castStartOffset = 0.6f;  // 起点避开玩家自身碰撞
  [SerializeField] private float collisionBuffer = 0.2f;
  [SerializeField] private float recoverSpeed = 8f;        // 障碍消失后相机距离恢复速度

  private float currentDistance;

  //水平环绕角（绕 Y 轴）
  private float yaw;
  //俯仰角（绕 X 轴），初始 20° 表示略微俯视。
  private float pitch = 20f;

  private void Start()
  {
    // 初始化水平旋转为当前摄像机角度
    yaw = transform.eulerAngles.y;
    currentDistance = distance;
  }

  private void Update()
  {
    // 按照 Unity 的规则，输入在 Update 里读，相机位置放到 LateUpdate 里写，这样逻辑清晰。
    HandleMouseRotation();
    HandleZoom();
  }

  private void LateUpdate()
  {
    if (target == null)
      return;

    // 玩家观察中心
    Vector3 targetPosition = target.position + Vector3.up * targetHeight;

    // 根据鼠标旋转计算摄像机方向（forward 为视线方向，back 指向相机期望位置）
    Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
    Vector3 back = -(rotation * Vector3.forward);

    // 从观察点向相机期望位置做球体投射，检测 Terrain / 障碍物
    float desiredDistance = distance;
    float startOffset = Mathf.Max(castStartOffset, collisionRadius);
    Vector3 castStart = targetPosition + back * startOffset;
    float maxCastDistance = Mathf.Max(0f, desiredDistance - startOffset);

    bool blocked = false;
    float closestHit = maxCastDistance;
    if (maxCastDistance > 0f)
    {
      RaycastHit[] hits = Physics.SphereCastAll(
          castStart, collisionRadius, back, maxCastDistance,
          collisionMask, QueryTriggerInteraction.Ignore);
      foreach (RaycastHit hit in hits)
      {
        // 忽略玩家自身，只关心 Terrain / 障碍物
        if (hit.transform == target || hit.transform.IsChildOf(target))
          continue;
        if (hit.distance < closestHit)
          closestHit = hit.distance;
      }
      blocked = closestHit < maxCastDistance;
    }

    float allowedDistance = blocked
        ? Mathf.Max(minDistance, startOffset + closestHit - collisionBuffer)
        : desiredDistance;

    // 被遮挡时立刻拉近，避免插值过程中穿进坑壁；障碍消失后再平滑恢复
    currentDistance = blocked
        ? Mathf.Min(currentDistance, allowedDistance)
        : Mathf.MoveTowards(currentDistance, desiredDistance, recoverSpeed * Time.deltaTime);
    currentDistance = Mathf.Clamp(currentDistance, minDistance, maxDistance);

    Vector3 cameraPosition = targetPosition + back * currentDistance;

    transform.position = blocked
        ? cameraPosition
        : Vector3.Lerp(transform.position, cameraPosition, followSpeed * Time.deltaTime);

    // 摄像机朝向
    transform.rotation = rotation;
  }

  private void HandleMouseRotation()
  {
    // 按住鼠标右键才旋转视角
    if (!Input.GetMouseButton(1))
      return;

    float mouseX = Input.GetAxis("Mouse X");
    float mouseY = Input.GetAxis("Mouse Y");

    yaw += mouseX * mouseSensitivity;
    // 因为鼠标上移时 Unity 的 Mouse Y 为正，减掉后 pitch 变小，视线向上抬；符合常见 FPS/第三人称手感。
    pitch -= mouseY * mouseSensitivity;

    pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
  }

  private void HandleZoom()
  {
    float scroll = Input.GetAxis("Mouse ScrollWheel");

    distance -= scroll * zoomSpeed;
    distance = Mathf.Clamp(distance, minDistance, maxDistance);
  }
}
