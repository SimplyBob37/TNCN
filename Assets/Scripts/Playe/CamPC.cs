using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CamPC : MonoBehaviour
{
    [Tooltip("“рансформ камеры, которую нужно переместить. ≈сли не указан Ч используетс€ Camera.main")]
    public Transform playCam;

    [Tooltip("÷елевой трансформ (CamPos), позици€ которого будет применена к playCam при клике")]
    public Transform camPos;

    [Tooltip("≈сли true Ч также примен€етс€ вращение camPos к playCam")]
    public bool matchRotation = true;

    [Tooltip("≈сли > 0 Ч перемещение будет плавным за указанное число секунд; 0 Ч мгновенно")]
    public float smoothDuration = 0f;

    Collider _collider;

    void Reset()
    {
        _collider = GetComponent<Collider>();
        if (_collider != null) _collider.isTrigger = true;
    }

    void Awake()
    {
        if (playCam == null && Camera.main != null)
            playCam = Camera.main.transform;

        _collider = GetComponent<Collider>();
    }

    void Update()
    {
        if (camPos == null || playCam == null) return;

        // ∆Єстка€ проверка клика по объекту через raycast от основной камеры.
        if (Input.GetMouseButtonDown(0))
        {
            var camForRay = Camera.main;
            if (camForRay == null) return;
            Ray ray = camForRay.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out var hit))
            {
                if (hit.collider == _collider)
                {
                    Activate();
                }
            }
        }
    }

    // —охран€ем совместимость с OnMouseDown (работает в большинстве случаев)
    void OnMouseDown()
    {
        Activate();
    }

    // ѕубличный метод Ч удобно вызывать извне (централизованный обработчик ввода)
    public void Activate()
    {
        if (camPos == null || playCam == null) return;

        if (smoothDuration <= 0f)
        {
            playCam.position = camPos.position;
            if (matchRotation) playCam.rotation = camPos.rotation;
        }
        else
        {
            StopAllCoroutines();
            StartCoroutine(MoveCameraSmooth(playCam, camPos.position, camPos.rotation, smoothDuration));
        }
    }

    IEnumerator MoveCameraSmooth(Transform cam, Vector3 targetPos, Quaternion targetRot, float duration)
    {
        Vector3 startPos = cam.position;
        Quaternion startRot = cam.rotation;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float f = Mathf.SmoothStep(0f, 1f, t / duration);
            cam.position = Vector3.Lerp(startPos, targetPos, f);
            if (matchRotation)
                cam.rotation = Quaternion.Slerp(startRot, targetRot, f);
            yield return null;
        }

        cam.position = targetPos;
        if (matchRotation) cam.rotation = targetRot;
    }
}