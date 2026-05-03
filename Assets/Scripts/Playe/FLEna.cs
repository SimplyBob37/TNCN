using UnityEngine;

public class FLEna : MonoBehaviour
{
    [Tooltip("Трансформ камеры; если не указан — используется Camera.main")]
    [SerializeField] private Transform playCam;

    [Tooltip("Компонент Light, который будет использован как фонарик. Если не указан, будет найден автоматически в дочерних объектах playCam.")]
    [SerializeField] private Light flashLight;

    [Tooltip("Если true — будет включаться/выключаться сам GameObject фонарика вместо свойства Light.enabled")]
    [SerializeField] private bool toggleGameObject = false;

    [Tooltip("Клавиша для переключения фонарика")]
    [SerializeField] private KeyCode toggleKey = KeyCode.F;

    [Tooltip("Если flashLight не найден автоматически, имя объекта для поиска (опционально)")]
    [SerializeField] private string flashLightObjectName = "FlashLight";

    private void Awake()
    {
        if (playCam == null && Camera.main != null)
            playCam = Camera.main.transform;

        if (flashLight == null && playCam != null)
        {
            // Попытка найти Light среди дочерних объектов камеры
            flashLight = playCam.GetComponentInChildren<Light>();

            // Если не найден, попробуем поиск по имени объекта
            if (flashLight == null && !string.IsNullOrEmpty(flashLightObjectName))
            {
                var tf = playCam.Find(flashLightObjectName);
                if (tf != null)
                    flashLight = tf.GetComponent<Light>();
            }
        }

        if (flashLight == null)
            Debug.LogWarning("[FLEna] FlashLight не найден. Перетащите Light в поле flashLight или создайте дочерний объект камеры с компонентом Light.", this);
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            ToggleFlashlight();
    }

    public void ToggleFlashlight()
    {
        if (flashLight == null)
            return;

        if (toggleGameObject)
        {
            flashLight.gameObject.SetActive(!flashLight.gameObject.activeSelf);
        }
        else
        {
            flashLight.enabled = !flashLight.enabled;
        }
    }

    public void SetFlashlight(bool enabled)
    {
        if (flashLight == null)
            return;

        if (toggleGameObject)
            flashLight.gameObject.SetActive(enabled);
        else
            flashLight.enabled = enabled;
    }

    public bool IsFlashlightOn()
    {
        if (flashLight == null) return false;
        return toggleGameObject ? flashLight.gameObject.activeSelf : flashLight.enabled;
    }
}
