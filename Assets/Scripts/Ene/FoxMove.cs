using System.Collections;
using UnityEngine;

public class FoxMove : MonoBehaviour
{
    public enum SelectionMode { Sequential, Random, Manual }

    [Tooltip("Объект 'Foxy', который будет перемещаться")]
    public Transform foxy;

    [Tooltip("Массив целевых позиций 'Fox Position'")]
    public Transform[] foxPositions;

    [Tooltip("Финальная позиция, задаётся отдельно от foxPositions")]
    public Transform finalPosition;

    [Tooltip("Режим выбора следующей позиции")]
    public SelectionMode selectionMode = SelectionMode.Sequential;

    [Tooltip("Индекс позиции при старте (используется в Manual или как стартовый при Sequential)")]
    public int startIndex = 0;

    [Tooltip("Частота перемещений в событиях в секунду. Если <= 0 — авто-перемещения отключены")]
    public float frequency = 0.5f;

    [Tooltip("Если > 0 — перемещение будет плавным за указанное время (секунды). 0 = мгновенно")]
    public float smoothDuration = 0.5f;

    [Tooltip("Применять ли вращение foxPosition к foxy")]
    public bool matchRotation = false;

    [Tooltip("Использовать локальные координаты (localPosition) вместо глобальных (position)")]
    public bool useLocalSpace = false;

    [Tooltip("Если true — сделать первое перемещение сразу при старте")]
    public bool moveOnStart = false;

    [Tooltip("Если true — перемещать только один раз (одноразовый режим)")]
    public bool oneShot = false;

    // --- Поля для логики "взгляда" (player look) ---
    [Tooltip("Время (в секундах), в течение которого игрок должен смотреть в коллайдер, чтобы вернуть объект на первую позицию")]
    public float lookHoldTime = 1f;

    [Tooltip("Максимальная дистанция проверки луча взгляда")]
    public float lookRayDistance = 100f;

    [Tooltip("Маска слоёв для луча взгляда (по умолчанию — все слои)")]
    public LayerMask lookLayerMask = ~0;

    [Tooltip("Трансформ камеры (Playcam). Если не указан — используется Camera.main.")]
    [SerializeField] private Transform playCam;

    // --- Новые поля: поведение на финальной позиции ---
    [Tooltip("Время (в секундах), которое foxy должна простоять на finalPosition, прежде чем вызвать PlayDead")]
    public float finalHoldTime = 5f;

    [Tooltip("Порог расстояния (в метрах). Если foxy отойдёт дальше — таймер сбрасывается")]
    public float finalPositionMoveThreshold = 0.05f;

    [Tooltip("Если true — при срабатывании игра замораживается (Time.timeScale = 0)")]
    public bool freezeOnFinal = true;

    [Tooltip("Ссылка на компонент PlayDead (назначьте в инспекторе). Скрипт будет попытаться вызвать метод Trigger / TriggerPlayDead / OnPlayDead")]
    [SerializeField] private PlayDead playDead;

    private Coroutine _autoRoutine;
    private Coroutine _moveRoutine;
    private Coroutine _finalStayRoutine;
    private Vector3 _startPos;
    private Quaternion _startRot;
    private bool _hasMoved = false;
    private int _currentIndex = 0;

    // Вспомогательные для проверки взгляда
    private float _lookHitTimer = 0f;

    private int FinalIndex => (foxPositions != null ? foxPositions.Length : 0);

    private void Awake()
    {
        if (foxy == null)
            Debug.LogWarning("[FoxMove] foxy не назначен.", this);

        if (foxPositions == null || foxPositions.Length == 0)
            Debug.LogWarning("[FoxMove] foxPositions не назначены.", this);

        if (foxy != null)
        {
            // Всегда сохраняем старт в мировых координатах
            _startPos = foxy.position;
            _startRot = foxy.rotation;
        }

        // Разрешаем стартовый индекс указывать на финальную позицию (индекс = foxPositions.Length) если finalPosition задан
        int maxAllowed = FinalIndex - 1; // last foxPositions index
        if (finalPosition != null) maxAllowed = FinalIndex; // allow final index
        maxAllowed = Mathf.Max(0, maxAllowed);
        _currentIndex = Mathf.Clamp(startIndex, 0, maxAllowed);

        // Автозаполнение playCam если не назначен в инспекторе
        if (playCam == null && Camera.main != null)
            playCam = Camera.main.transform;
    }

    private void Start()
    {
        if (moveOnStart)
            MoveOnce();

        if (frequency > 0f)
            _autoRoutine = StartCoroutine(AutoMoveRoutine());
    }

    private void Update()
    {
        // Проверяем взгляд игрока каждый кадр
        CheckPlayerLook();
    }

    private void CheckPlayerLook()
    {
        // Если камера не задана — сбрасываем таймер и выходим
        if (playCam == null)
        {
            _lookHitTimer = 0f;
            return;
        }

        Ray ray = new Ray(playCam.position, playCam.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, lookRayDistance, lookLayerMask))
        {
            // Попадание должно быть в этот объект или его дочерние коллайдеры
            if (hit.collider != null)
            {
                var hitTransform = hit.collider.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform))
                {
                    _lookHitTimer += Time.deltaTime;
                    if (_lookHitTimer >= Mathf.Max(0.0001f, lookHoldTime))
                    {
                        MoveToIndex(0);
                        _lookHitTimer = 0f;
                    }
                    return;
                }
            }
        }

        // В остальных случаях сбрасываем таймер
        _lookHitTimer = 0f;
    }

    private IEnumerator AutoMoveRoutine()
    {
        float interval = 1f / frequency;
        while (true)
        {
            yield return new WaitForSeconds(interval);

            if (oneShot && _hasMoved)
                yield break;

            MoveNext();
            _hasMoved = true;

            if (oneShot)
                yield break;
        }
    }

    // Универсальный публичный вызов для единственного перемещения в текущую целевую позицию
    public void MoveOnce()
    {
        // любое движение прерывает ожидание на финальной позиции
        StopFinalStay();

        if (foxy == null) return;

        // Выполняем перемещение в текущий индекс (учитываем, что currentIndex может указывать на final)
        if (smoothDuration <= 0f)
        {
            if (_currentIndex == FinalIndex && finalPosition != null)
            {
                ApplyFinalTarget();
                StartFinalStay();
            }
            else
            {
                ApplyTarget(_currentIndex);
            }
        }
        else
        {
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(MoveSmoothCoroutine(_currentIndex, smoothDuration));
        }

        _hasMoved = true;
    }

    // Перейти к финальной позиции (отдельное поле)
    public void MoveToFinal()
    {
        // любое движение прерывает ожидание на финальной позиции
        StopFinalStay();

        if (foxy == null || finalPosition == null) return;

        _currentIndex = FinalIndex;
        MoveOnce();
    }

    // Переместить к следующей позиции (в зависимости от selectionMode)
    public void MoveNext()
    {
        // любое движение прерывает ожидание на финальной позиции
        StopFinalStay();

        int capacity = foxPositions != null ? foxPositions.Length : 0;
        int allowedCount = capacity + (finalPosition != null ? 1 : 0);
        if (allowedCount == 0) return;

        if (selectionMode == SelectionMode.Random)
        {
            if (allowedCount == 1) _currentIndex = 0;
            else
            {
                int next;
                do
                {
                    next = Random.Range(0, allowedCount); // 0 .. allowedCount-1, final index == capacity when final exists
                } while (allowedCount > 1 && next == _currentIndex);
                _currentIndex = next;
            }
        }
        else // Sequential или Manual
        {
            _currentIndex = (_currentIndex + 1) % allowedCount;
        }

        MoveOnce();
    }

    // Переместить к предыдущей позиции (только для Sequential/Manual логики)
    public void MovePrevious()
    {
        // любое движение прерывает ожидание на финальной позиции
        StopFinalStay();

        int capacity = foxPositions != null ? foxPositions.Length : 0;
        int allowedCount = capacity + (finalPosition != null ? 1 : 0);
        if (allowedCount == 0) return;

        if (selectionMode == SelectionMode.Random)
        {
            MoveNext(); // для Random previous — просто другое случайное значение
            return;
        }

        _currentIndex = (_currentIndex - 1 + allowedCount) % allowedCount;
        MoveOnce();
    }

    // Переместить к конкретному индексу вручную
    public void MoveToIndex(int index)
    {
        // любое движение прерывает ожидание на финальной позиции
        StopFinalStay();

        int capacity = foxPositions != null ? foxPositions.Length : 0;
        int allowedCount = capacity + (finalPosition != null ? 1 : 0);
        if (allowedCount == 0) return;
        if (index < 0 || index >= allowedCount) return;

        _currentIndex = index;
        MoveOnce();
    }

    private IEnumerator MoveSmoothCoroutine(int targetIndex, float duration)
    {
        if (foxy == null) yield break;

        // Определяем целевой Transform (для finalIndex используем finalPosition)
        Transform target = null;
        if (targetIndex == FinalIndex)
            target = finalPosition;
        else if (foxPositions != null && targetIndex >= 0 && targetIndex < foxPositions.Length)
            target = foxPositions[targetIndex];

        if (target == null) yield break;

        // Интерполяция всегда в мировых координатах
        Vector3 fromWorld = foxy.position;
        Quaternion fromWorldRot = foxy.rotation;
        Vector3 toWorld = target.position;
        Quaternion toWorldRot = target.rotation;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float f = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            Vector3 curWorld = Vector3.Lerp(fromWorld, toWorld, f);

            foxy.position = curWorld;

            if (matchRotation)
            {
                Quaternion curWorldRot = Quaternion.Slerp(fromWorldRot, toWorldRot, f);
                foxy.rotation = curWorldRot;
            }

            yield return null;
        }

        // Применяем точные значения после интерполяции
        if (targetIndex == FinalIndex)
        {
            ApplyFinalTarget();
            StartFinalStay();
        }
        else
        {
            ApplyTarget(targetIndex);
        }

        _moveRoutine = null;
    }

    private void ApplyTarget(int index)
    {
        if (foxy == null) return;
        if (foxPositions == null || foxPositions.Length == 0) return;
        if (index < 0 || index >= foxPositions.Length) return;

        var target = foxPositions[index];
        if (target == null) return;

        // Применяем ровно мировые значения из инспектора
        foxy.position = target.position;

        if (matchRotation)
            foxy.rotation = target.rotation;
    }

    private void ApplyFinalTarget()
    {
        if (foxy == null || finalPosition == null) return;

        foxy.position = finalPosition.position;
        if (matchRotation)
            foxy.rotation = finalPosition.rotation;
    }

    // Запустить корутину ожидания на финальной позиции
    private void StartFinalStay()
    {
        StopFinalStay();
        if (finalPosition == null || foxy == null) return;
        _finalStayRoutine = StartCoroutine(FinalStayCoroutine());
    }

    // Остановить ожидание на финальной позиции
    private void StopFinalStay()
    {
        if (_finalStayRoutine != null)
        {
            StopCoroutine(_finalStayRoutine);
            _finalStayRoutine = null;
        }

        // Восстанавливаем таймскор, если был заморожен
        if (freezeOnFinal)
            Time.timeScale = 1f;
    }

    private IEnumerator FinalStayCoroutine()
    {
        float timer = 0f;

        while (timer < finalHoldTime)
        {
            // Если foxy отходит слишком далеко — прерываем
            if (Vector3.Distance(foxy.position, finalPosition.position) > finalPositionMoveThreshold)
            {
                yield break;
            }

            timer += Time.deltaTime;
            yield return null;
        }

        // По истечении времени — вызываем PlayDead (если назначен)
        TriggerPlayDead();

        // Оставляем _finalStayRoutine как null — состояние достигнуто
        _finalStayRoutine = null;
    }

    // Попытаться вызвать логику PlayDead в назначенном компоненте
    private void TriggerPlayDead()
    {
        if (playDead == null)
            return;

        var type = playDead.GetType();

        // Попытки вызвать распространённые имена методов
        var mi = type.GetMethod("Trigger", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (mi != null)
        {
            mi.Invoke(playDead, null);
        }
        else
        {
            mi = type.GetMethod("TriggerPlayDead", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (mi != null)
            {
                mi.Invoke(playDead, null);
            }
            else
            {
                // fallback: отправляем сообщение — метод может называться иначе в вашем скрипте
                playDead.gameObject.SendMessage("OnPlayDead", SendMessageOptions.DontRequireReceiver);
            }
        }

        if (freezeOnFinal)
        {
            Time.timeScale = 0f;
        }
    }

    private void OnDisable()
    {
        if (_autoRoutine != null)
            StopCoroutine(_autoRoutine);
        if (_moveRoutine != null)
            StopCoroutine(_moveRoutine);
        StopFinalStay();
    }

    // Управление автоперемещением
    public void StartAuto()
    {
        if (_autoRoutine == null && frequency > 0f)
            _autoRoutine = StartCoroutine(AutoMoveRoutine());
    }

    public void StopAuto()
    {
        if (_autoRoutine != null)
        {
            StopCoroutine(_autoRoutine);
            _autoRoutine = null;
        }
    }

    // Управление паузой извне (удобно для UI-кнопки закрытия)
    public void UnfreezeFromUI()
    {
        if (freezeOnFinal)
        {
            Time.timeScale = 1f;
        }
    }

    // Вернуть на стартовую позицию и индекс
    public void ResetToStart()
    {
        // любое движение прерывает ожидание на финальной позиции
        StopFinalStay();

        if (foxy == null) return;
        foxy.position = _startPos;
        foxy.rotation = _startRot;
        _hasMoved = false;
        int maxAllowed = FinalIndex - 1;
        if (finalPosition != null) maxAllowed = FinalIndex;
        maxAllowed = Mathf.Max(0, maxAllowed);
        _currentIndex = Mathf.Clamp(startIndex, 0, maxAllowed);
    }

    // Получить текущий индекс и состояние
    public int GetCurrentIndex() => _currentIndex;
    public bool HasMoved() => _hasMoved;
}