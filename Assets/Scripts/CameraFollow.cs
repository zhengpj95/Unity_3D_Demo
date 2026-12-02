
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

  //水平环绕角（绕 Y 轴）
  private float yaw;
  //俯仰角（绕 X 轴），初始 20° 表示略微俯视。
  private float pitch = 20f;

  private void Start()
  {
    // 初始化水平旋转为当前摄像机角度
    yaw = transform.eulerAngles.y;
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

    // 根据鼠标旋转计算摄像机方向
    Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

    // 摄像机围绕目标旋转
    Vector3 cameraPosition = targetPosition - rotation * Vector3.forward * distance;

    // 平滑跟随位置。Vector3.Lerp(当前位置, 目标位置, t) 让相机不瞬间贴过去，而是有跟随感。
    transform.position = Vector3.Lerp(
        transform.position,
        cameraPosition,
        followSpeed * Time.deltaTime
    );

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
