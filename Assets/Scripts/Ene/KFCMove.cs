using System.Collections;
using UnityEngine;

public class KFCMove : MonoBehaviour
{
    public enum SelectionMode { Sequential, Random, Manual }

    [Tooltip("Объект 'Bonnie', который будет перемещаться")]
    public Transform Chica;

    [Tooltip("Массив целевых позиций 'Bonnie Position'")]
    public Transform[] chicaPositions;

    [Tooltip("Режим выбора следующей позиции")]
    public SelectionMode selectionMode = SelectionMode.Sequential;

    [Tooltip("Индекс позиции при старте (используется в Manual или как стартовый при Sequential)")]
    public int startIndex = 0;

    [Tooltip("Частота перемещений в событиях в секунду. Если <= 0 — авто-перемещения отключены")]
    public float frequency = 0.5f;

    [Tooltip("Если > 0 — перемещение будет плавным за указанное время (секунды). 0 = мгновенно")]
    public float smoothDuration = 0.5f;

    [Tooltip("Применять ли вращение bonniePosition к bonnie")]
    public bool matchRotation = false;

    [Tooltip("Использовать локальные координаты (localPosition) вместо глобальных (position)")]
    public bool useLocalSpace = false;

    [Tooltip("Если true — сделать первое перемещение сразу при старте")]
    public bool moveOnStart = false;

    [Tooltip("Если true — перемещать только один раз (одноразовый режим)")]
    public bool oneShot = false;

    private Coroutine _autoRoutine;
    private Coroutine _moveRoutine;
    private Vector3 _startPos;
    private Quaternion _startRot;
    private bool _hasMoved = false;
    private int _currentIndex = 0;

    private void Awake()
    {
        if (Chica == null)
            Debug.LogWarning("[BonMove] bonnie не назначен.", this);

        if (chicaPositions == null || chicaPositions.Length == 0)
            Debug.LogWarning("[BonMove] bonniePositions не назначены.", this);

        if (Chica != null)
        {
            // Всегда сохраняем старт в мировых координатах
            _startPos = Chica.position;
            _startRot = Chica.rotation;
        }

        _currentIndex = Mathf.Clamp(startIndex, 0, Mathf.Max(0, (chicaPositions?.Length ?? 1) - 1));
    }

    private void Start()
    {
        if (moveOnStart)
            MoveOnce();

        if (frequency > 0f)
            _autoRoutine = StartCoroutine(AutoMoveRoutine());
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
        if (Chica == null || chicaPositions == null || chicaPositions.Length == 0) return;

        // Выполняем перемещение в текущий индекс
        if (smoothDuration <= 0f)
        {
            ApplyTarget(_currentIndex);
        }
        else
        {
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(MoveSmoothCoroutine(_currentIndex, smoothDuration));
        }

        _hasMoved = true;
    }

    // Переместить к следующей позиции (в зависимости от selectionMode)
    public void MoveNext()
    {
        if (chicaPositions == null || chicaPositions.Length == 0) return;

        if (selectionMode == SelectionMode.Random)
        {
            if (chicaPositions.Length == 1) _currentIndex = 0;
            else
            {
                int next;
                do
                {
                    next = Random.Range(0, chicaPositions.Length);
                } while (chicaPositions.Length > 1 && next == _currentIndex);
                _currentIndex = next;
            }
        }
        else // Sequential или Manual (Manual будет вести себя как Sequential при вызове MoveNext)
        {
            _currentIndex = (_currentIndex + 1) % chicaPositions.Length;
        }

        MoveOnce();
    }

    // Переместить к предыдущей позиции (только для Sequential/Manual логики)
    public void MovePrevious()
    {
        if (chicaPositions == null || chicaPositions.Length == 0) return;

        if (selectionMode == SelectionMode.Random)
        {
            MoveNext(); // для Random previous — просто другое случайное значение
            return;
        }

        _currentIndex = (_currentIndex - 1 + chicaPositions.Length) % chicaPositions.Length;
        MoveOnce();
    }

    // Переместить к конкретному индексу вручную
    public void MoveToIndex(int index)
    {
        if (chicaPositions == null || chicaPositions.Length == 0) return;
        if (index < 0 || index >= chicaPositions.Length) return;

        _currentIndex = index;
        MoveOnce();
    }

    private IEnumerator MoveSmoothCoroutine(int targetIndex, float duration)
    {
        if (Chica == null || chicaPositions == null || chicaPositions.Length == 0) yield break;

        Transform target = chicaPositions[targetIndex];
        if (target == null) yield break;

        // Интерполяция всегда в мировых координатах
        Vector3 fromWorld = Chica.position;
        Quaternion fromWorldRot = Chica.rotation;
        Vector3 toWorld = target.position;
        Quaternion toWorldRot = target.rotation;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float f = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            Vector3 curWorld = Vector3.Lerp(fromWorld, toWorld, f);

            Chica.position = curWorld;

            if (matchRotation)
            {
                Quaternion curWorldRot = Quaternion.Slerp(fromWorldRot, toWorldRot, f);
                Chica.rotation = curWorldRot;
            }

            yield return null;
        }

        ApplyTarget(targetIndex);
        _moveRoutine = null;
    }

    private void ApplyTarget(int index)
    {
        if (Chica == null || chicaPositions == null || chicaPositions.Length == 0) return;
        var target = chicaPositions[index];
        if (target == null) return;

        // Применяем ровно мировые значения из инспектора
        Chica.position = target.position;

        if (matchRotation)
            Chica.rotation = target.rotation;
    }

    private void OnDisable()
    {
        if (_autoRoutine != null)
            StopCoroutine(_autoRoutine);
        if (_moveRoutine != null)
            StopCoroutine(_moveRoutine);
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

    // Вернуть на стартовую позицию и индекс
    public void ResetToStart()
    {
        if (Chica == null) return;
        Chica.position = _startPos;
        Chica.rotation = _startRot;
        _hasMoved = false;
        _currentIndex = Mathf.Clamp(startIndex, 0, Mathf.Max(0, (chicaPositions?.Length ?? 1) - 1));
    }

    // Получить текущий индекс и состояние
    public int GetCurrentIndex() => _currentIndex;
    public bool HasMoved() => _hasMoved;
}