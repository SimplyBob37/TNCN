using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LodenSckren : MonoBehaviour
{
    [Tooltip("Время ожидания (в секундах) перед загрузкой сцены GamScen")]
    [SerializeField] private float delaySeconds = 3f;

    [Tooltip("Имя сцены для загрузки")]
    [SerializeField] private string targetSceneName = "GamScen";

    private void Start()
    {
        // Защитная проверка: ожидаем, что этот скрипт находится в сцене BootStrap
        var current = SceneManager.GetActiveScene().name;
        if (current != "BootStrap")
        {
            Debug.LogWarning($"[LodenSckren] текущая сцена \"{current}\" не равна \"BootStrap\". Скрипт всё равно выполнит задержку и попытается загрузить \"{targetSceneName}\".", this);
        }

        StartCoroutine(WaitAndLoad());
    }

    private IEnumerator WaitAndLoad()
    {
        if (delaySeconds > 0f)
            yield return new WaitForSeconds(delaySeconds);
        else
            yield return null;

        // Асинхронная загрузка сцены
        var op = SceneManager.LoadSceneAsync(targetSceneName);
        if (op == null)
        {
            Debug.LogError($"[LodenSckren] Не удалось начать загрузку сцены \"{targetSceneName}\". Проверьте, добавлена ли сцена в Build Settings.", this);
            yield break;
        }

        // Не переключаемся на новую сцену до её полной загрузки (по умолчанию behavior)
        while (!op.isDone)
            yield return null;
    }

    // Позволяет задать параметры из кода перед запуском
    public void ConfigureAndStart(float seconds, string sceneName)
    {
        delaySeconds = seconds;
        targetSceneName = sceneName;
        // Если уже запущена корутина — перезапустим
        StopAllCoroutines();
        StartCoroutine(WaitAndLoad());
    }
}