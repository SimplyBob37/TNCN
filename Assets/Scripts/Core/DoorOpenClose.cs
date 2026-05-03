using System.Collections;
using UnityEngine;

public class DoorOpenClose : MonoBehaviour
{
    [Tooltip("Трансформ двери, которую нужно опустить/поднять")]
    public Transform door;

    [Tooltip("Объект-кнопка, по которому кликают (должен иметь Collider)")]
    public Transform buttonObject;

    [Tooltip("На сколько метров опускается дверь вниз (локально или глобально в зависимости от useLocalSpace)")]
    public float dropDistance = 1.0f;

    [Tooltip("Длительность анимации опускания/подъёма в секундах")]
    public float duration = 1.0f;

    [Tooltip("Если true — смещение применяется в локальном пространстве door.localPosition")]
    public bool useLocalSpace = false;

    [Tooltip("Если true — второй клик вернёт дверь в исходное положение (переключатель)")]
    public bool toggleOnClick = true;

    [Tooltip("Если true — опускание выполняется только один раз и далее не повторяется")]
    public bool oneShot = false;

    private Vector3 _closedPos;
    private Vector3 _openPos;
    private bool _isOpen = false;
    private Collider _buttonCollider;

    void Awake()
    {
        if (door == null)
        {
            Debug.LogWarning("[DoorOpenClose] Door не задан.", this);
            enabled = false;
            return;
        }

        if (buttonObject == null)
        {
            Debug.LogWarning("[DoorOpenClose] ButtonObject не задан.", this);
            enabled = false;
            return;
        }

        _buttonCollider = buttonObject.GetComponent<Collider>();
        if (_buttonCollider == null)
            Debug.LogWarning("[DoorOpenClose] У ButtonObject отсутствует Collider — добавьте Collider, чтобы обнаруживать клики.", buttonObject);

        // Сохраняем исходную позицию и вычисляем целевую
        _closedPos = useLocalSpace ? door.localPosition : door.position;
        var down = Vector3.down * Mathf.Abs(dropDistance);
        _openPos = useLocalSpace ? _closedPos + down : _closedPos + down;
    }

    void Update()
    {
        // Обрабатываем клик левой кнопкой мыши
        if (Input.GetMouseButtonDown(0))
        {
            var cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out var hit))
            {
                if (_buttonCollider != null && hit.collider == _buttonCollider)
                {
                    OnButtonClicked();
                }
            }
        }
    }

    // Вызов при клике по кнопке
    public void OnButtonClicked()
    {
        if (oneShot && _isOpen) return;

        if (toggleOnClick)
        {
            if (_isOpen) StartCoroutine(MoveDoor(_openPos, _closedPos, duration));
            else StartCoroutine(MoveDoor(_closedPos, _openPos, duration));

            _isOpen = !_isOpen;
        }
        else
        {
            // Всегда опускаем (игнорируем текущее состояние). Если нужен возврат — используйте toggleOnClick = true.
            StartCoroutine(MoveDoor(_closedPos, _openPos, duration));
            _isOpen = true;
        }
    }

    IEnumerator MoveDoor(Vector3 fromPos, Vector3 toPos, float time)
    {
        if (door == null) yield break;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float f = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / time));
            var cur = Vector3.Lerp(fromPos, toPos, f);
            if (useLocalSpace) door.localPosition = cur;
            else door.position = cur;
            yield return null;
        }

        if (useLocalSpace) door.localPosition = toPos;
        else door.position = toPos;
    }

    // Удобные публичные методы
    public void Open() => StartCoroutine(MoveDoor(useLocalSpace ? door.localPosition : door.position, _openPos, duration));
    public void Close() => StartCoroutine(MoveDoor(useLocalSpace ? door.localPosition : door.position, _closedPos, duration));
}