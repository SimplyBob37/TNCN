using UnityEngine;

public class LightSwitch : MonoBehaviour
{
    [Tooltip("Объект 'Switch' — по нему должен попадать клик (объект должен иметь Collider). Если не указан, скрипт работает на этом GameObject.")]
    [SerializeField] private Transform switchObject;

    [Tooltip("Целевая Light, которую нужно включать/выключать")]
    [SerializeField] private Light targetLight;

    [Tooltip("Если true — будет переключаться GameObject фонарика (activeSelf). Если false — будет переключаться свойство Light.enabled")]
    [SerializeField] private bool toggleGameObject = false;

    [Tooltip("Камера, от которой идёт луч клика. Если не указана — используется Camera.main")]
    [SerializeField] private Camera rayCamera;

    [Tooltip("Маска слоёв для клика (по умолчанию — все слои)")]
    [SerializeField] private LayerMask clickMask = ~0;

    [Tooltip("Максимальная дистанция для луча клика")]
    [SerializeField] private float maxDistance = 100f;

    private void Awake()
    {
        if (switchObject == null)
            switchObject = transform;

        if (rayCamera == null)
            rayCamera = Camera.main;
    }

    private void Update()
    {
        if (rayCamera == null) return;

        // ЛКМ
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = rayCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, clickMask))
            {
                // Попадание по самому switchObject или его дочерним объектам
                if (hit.collider != null && (hit.transform == switchObject || hit.transform.IsChildOf(switchObject)))
                {
                    ToggleLight();
                }
            }
        }
    }

    // Публичный метод для явного переключения из кода
    public void ToggleLight()
    {
        if (targetLight == null)
        {
            Debug.LogWarning("[LightSwitch] targetLight не назначен.", this);
            return;
        }

        if (toggleGameObject)
        {
            targetLight.gameObject.SetActive(!targetLight.gameObject.activeSelf);
        }
        else
        {
            targetLight.enabled = !targetLight.enabled;
        }
    }

    // Установить состояние явно
    public void SetLightState(bool enabled)
    {
        if (targetLight == null) return;

        if (toggleGameObject)
            targetLight.gameObject.SetActive(enabled);
        else
            targetLight.enabled = enabled;
    }
}