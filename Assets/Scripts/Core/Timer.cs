using System.Collections;
using UnityEngine;

public class Timer : MonoBehaviour
{
    [Tooltip("Время в секундах до срабатывания таймера")]
    public float triggerTime = 10f;

    [Tooltip("Автоматически запускать отсчёт при старте")]
    public bool startOnAwake = true;

    [Tooltip("Если true — срабатывает только один раз")]
    public bool oneShot = true;

    [Tooltip("UI объект, который будет показан (должен иметь CanvasGroup для плавного скрытия).")]
    public GameObject uiObject;

    [Tooltip("Время (сек) в течение которого UI будет оставаться полностью видимым перед началом затемнения")]
    public float displayDuration = 2f;

    [Tooltip("Длительность плавного исчезания (фэйд-аут) в секундах")]
    public float fadeDuration = 1f;

    // Внутренние
    private float _elapsed = 0f;
    private bool _running = false;
    private bool _triggered = false;
    private CanvasGroup _canvasGroup;
    private Coroutine _showRoutine;

    private void Awake()
    {
        if (uiObject == null)
        {
            Debug.LogWarning("[Timer] uiObject не назначен.", this);
        }
        else
        {
            _canvasGroup = uiObject.GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                // Если CanvasGroup отсутствует — добавим автоматически
                _canvasGroup = uiObject.AddComponent<CanvasGroup>();
            }

            // По умолчанию скрываем UI
            _canvasGroup.alpha = 0f;
            uiObject.SetActive(false);
        }
    }

    private void Start()
    {
        if (startOnAwake)
            StartTimer();
    }

    private void Update()
    {
        if (!_running || _triggered) return;

        _elapsed += Time.deltaTime;
        if (_elapsed >= triggerTime)
        {
            _triggered = true;
            _running = false;
            TriggerUI();
        }
    }

    private void TriggerUI()
    {
        if (uiObject == null) return;

        if (_showRoutine != null) StopCoroutine(_showRoutine);
        _showRoutine = StartCoroutine(ShowAndFadeRoutine());
    }

    private IEnumerator ShowAndFadeRoutine()
    {
        uiObject.SetActive(true);

        // мгновенно сделать полностью видимым
        _canvasGroup.alpha = 1f;

        // ждать время показа
        if (displayDuration > 0f)
            yield return new WaitForSeconds(displayDuration);
        else
            yield return null;

        // плавный фэйд-аут
        if (fadeDuration > 0f)
        {
            float t = 0f;
            float start = _canvasGroup.alpha;
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Lerp(start, 0f, Mathf.Clamp01(t / fadeDuration));
                yield return null;
            }
        }

        _canvasGroup.alpha = 0f;
        uiObject.SetActive(false);

        _showRoutine = null;

        // если не одноразовый — можно перезапустить таймер автоматически
        if (!oneShot)
        {
            ResetTimer();
            StartTimer();
        }
    }

    // Управление из кода:
    public void StartTimer()
    {
        _elapsed = 0f;
        _running = true;
        _triggered = false;
    }

    public void StopTimer()
    {
        _running = false;
    }

    public void ResetTimer()
    {
        _elapsed = 0f;
        _triggered = false;
        _running = false;
    }

    // сразу показать UI (как будто таймер сработал)
    public void TriggerNow()
    {
        _elapsed = triggerTime;
        _triggered = true;
        _running = false;
        TriggerUI();
    }
}