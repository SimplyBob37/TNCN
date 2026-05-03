using System.Collections;
using UnityEngine;

public class BonMove : MonoBehaviour
{
    public enum SelectionMode { Sequential, Random, Manual }

    [Tooltip("Объект 'Bonnie', который будет перемещаться")]
    public Transform bonnie;

    [Tooltip("Массив целевых позиций 'Bonnie Position'")]
    public Transform[] bonniePositions;

    [Tooltip("Финальная позиция, задаётся отдельно от bonniePositions")]
    public Transform finalPosition;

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
        if (bonnie == null)
            Debug.LogWarning("[BonMove] bonnie не назначен.", this);

        if (bonniePositions == null || bonniePositions.Length == 0)
            Debug.LogWarning("[BonMove] bonniePositions не назначены.", this);

        if (bonnie != null)
        {
            // Всегда сохраняем старт в мировых координатах
            _startPos = bonnie.position;
            _startRot = bonnie.rotation;
        }

        _currentIndex = Mathf.Clamp(startIndex, 0, Mathf.Max(0, (bonniePositions?.Length ?? 1) - 1));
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
        if (bonnie == null || bonniePositions == null || bonniePositions.Length == 0) return;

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

    // Переход к финальной позиции (отдельное поле)
    public void MoveToFinal()
    {
        if (bonnie == null || finalPosition == null) return;

        if (smoothDuration <= 0f)
        {
            ApplyFinalTarget();
        }
        else
        {
            if (_moveRoutine != null) StopCoroutine(_moveRoutine);
            _moveRoutine = StartCoroutine(MoveSmoothToTransform(finalPosition, smoothDuration));
        }

        _hasMoved = true;
    }

    // Переместить к следующей позиции (в зависимости от selectionMode)
    public void MoveNext()
    {
        if (bonniePositions == null || bonniePositions.Length == 0) return;

        if (selectionMode == SelectionMode.Random)
        {
            if (bonniePositions.Length == 1) _currentIndex = 0;
            else
            {
                int next;
                do
                {
                    next = Random.Range(0, bonniePositions.Length);
                } while (bonniePositions.Length > 1 && next == _currentIndex);
                _currentIndex = next;
            }
        }
        else // Sequential или Manual (Manual будет вести себя как Sequential при вызове MoveNext)
        {
            _currentIndex = (_currentIndex + 1) % bonniePositions.Length;
        }

        MoveOnce();
    }

    // Переместить к предыдущей позиции (только для Sequential/Manual логики)
    public void MovePrevious()
    {
        if (bonniePositions == null || bonniePositions.Length == 0) return;

        if (selectionMode == SelectionMode.Random)
        {
            MoveNext(); // для Random previous — просто другое случайное значение
            return;
        }

        _currentIndex = (_currentIndex - 1 + bonniePositions.Length) % bonniePositions.Length;
        MoveOnce();
    }

    // Переместить к конкретному индексу вручную
    public void MoveToIndex(int index)
    {
        if (bonniePositions == null || bonniePositions.Length == 0) return;
        if (index < 0 || index >= bonniePositions.Length) return;

        _currentIndex = index;
        MoveOnce();
    }

    private IEnumerator MoveSmoothCoroutine(int targetIndex, float duration)
    {
        if (bonnie == null || bonniePositions == null || bonniePositions.Length == 0) yield break;

        Transform target = bonniePositions[targetIndex];
        if (target == null) yield break;

        // Интерполяция всегда в мировых координатах
        Vector3 fromWorld = bonnie.position;
        Quaternion fromWorldRot = bonnie.rotation;
        Vector3 toWorld = target.position;
        Quaternion toWorldRot = target.rotation;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float f = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            Vector3 curWorld = Vector3.Lerp(fromWorld, toWorld, f);

            bonnie.position = curWorld;

            if (matchRotation)
            {
                Quaternion curWorldRot = Quaternion.Slerp(fromWorldRot, toWorldRot, f);
                bonnie.rotation = curWorldRot;
            }

            yield return null;
        }

        ApplyTarget(targetIndex);
        _moveRoutine = null;
    }

    // Плавное перемещение к произвольному Transform (используется для finalPosition)
    private IEnumerator MoveSmoothToTransform(Transform target, float duration)
    {
        if (bonnie == null || target == null) yield break;

        Vector3 fromWorld = bonnie.position;
        Quaternion fromWorldRot = bonnie.rotation;
        Vector3 toWorld = target.position;
        Quaternion toWorldRot = target.rotation;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float f = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            Vector3 curWorld = Vector3.Lerp(fromWorld, toWorld, f);

            bonnie.position = curWorld;

            if (matchRotation)
            {
                Quaternion curWorldRot = Quaternion.Slerp(fromWorldRot, toWorldRot, f);
                bonnie.rotation = curWorldRot;
            }

            yield return null;
        }

        // После окончания применяем ровно значения финальной трансформы
        if (target != null)
        {
            bonnie.position = target.position;
            if (matchRotation) bonnie.rotation = target.rotation;
        }

        _moveRoutine = null;
    }

    private void ApplyTarget(int index)
    {
        if (bonnie == null || bonniePositions == null || bonniePositions.Length == 0) return;
        var target = bonniePositions[index];
        if (target == null) return;

        // Применяем ровно мировые значения из инспектора
        bonnie.position = target.position;

        if (matchRotation)
            bonnie.rotation = target.rotation;
    }

    private void ApplyFinalTarget()
    {
        if (bonnie == null || finalPosition == null) return;

        bonnie.position = finalPosition.position;
        if (matchRotation)
            bonnie.rotation = finalPosition.rotation;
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
        if (bonnie == null) return;
        bonnie.position = _startPos;
        bonnie.rotation = _startRot;
        _hasMoved = false;
        _currentIndex = Mathf.Clamp(startIndex, 0, Mathf.Max(0, (bonniePositions?.Length ?? 1) - 1));
    }

    // Получить текущий индекс и состояние
    public int GetCurrentIndex() => _currentIndex;
    public bool HasMoved() => _hasMoved;
}