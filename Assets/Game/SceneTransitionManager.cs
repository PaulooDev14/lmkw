using Assets.Game.Events;
using Core.Events;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private CharacterController playerController;

    [Header("Config")]
    [SerializeField] private string persistentSceneName = "PersistentScene";
    private bool _isTransitioning;
    public bool IsTransitioning => _isTransitioning;

    private void Awake()
    {
        if(player == null)
        {
            Debug.LogError("[SceneTransition] Player não atribuído.");
            enabled = false;
            return;
        }

        if (playerController == null)
            playerController = player.GetComponent<CharacterController>();
    }


    private void OnEnable()
    {
        EventBus<EnvironmentChangedEvent>.Subscribe(OnEnvironmentTransitionRequested);
    }
    private void OnDisable()
    {
        EventBus<EnvironmentChangedEvent>.Unsubscribe(OnEnvironmentTransitionRequested);
    }

    private void OnEnvironmentTransitionRequested(EnvironmentChangedEvent e)
    {
        ChangeEnvironment(e.TargetScene, e.SpawnPoint);
    }

    public void ChangeEnvironment(
      string targetSceneName,
      string spawnPointName)
    {
        if (_isTransitioning)
            return;

        if (string.IsNullOrWhiteSpace(targetSceneName) ||
            string.IsNullOrWhiteSpace(spawnPointName))
        {
            Debug.LogError("[SceneTransition] Nome de cena ou spawn inválido.");
            return;
        }

        StartCoroutine(
            ChangeEnvironmentRoutine(targetSceneName, spawnPointName)
        );
    }

    private IEnumerator ChangeEnvironmentRoutine(
        string targetSceneName,
        string spawnPointName)
    {
        _isTransitioning = true;

        Scene previousEnvironment = SceneManager.GetActiveScene();

        if (!previousEnvironment.IsValid() ||
            !previousEnvironment.isLoaded ||
            previousEnvironment.name == persistentSceneName)
        {
            Debug.LogError("[SceneTransition] Ambiente atual inválido.");
            _isTransitioning = false;
            yield break;
        }

        if (previousEnvironment.name == targetSceneName)
        {
            Debug.LogWarning("[SceneTransition] O ambiente solicitado já está ativo.");
            _isTransitioning = false;
            yield break;
        }

        Scene alreadyLoaded = SceneManager.GetSceneByName(targetSceneName);

        if (alreadyLoaded.isLoaded)
        {
            Debug.LogError("[SceneTransition] O ambiente de destino já está carregado.");
            _isTransitioning = false;
            yield break;
        }

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
            targetSceneName,
            LoadSceneMode.Additive
        );

        if (loadOperation == null)
        {
            Debug.LogError($"[SceneTransition] Falha ao iniciar o carregamento de {targetSceneName}.");
            _isTransitioning = false;
            yield break;
        }

        yield return loadOperation;

        Scene targetEnvironment = SceneManager.GetSceneByName(targetSceneName);

        if (!targetEnvironment.IsValid() || !targetEnvironment.isLoaded)
        {
            Debug.LogError("[SceneTransition] Ambiente não encontrado após carregamento.");
            _isTransitioning = false;
            yield break;
        }

        Transform spawnPoint = FindSpawnPoint(
            targetEnvironment,
            spawnPointName
        );

        if (spawnPoint == null)
        {
            Debug.LogError(
                $"[SceneTransition] SpawnPoint '{spawnPointName}' não encontrado."
            );

            AsyncOperation rollback = SceneManager.UnloadSceneAsync(
                targetEnvironment
            );

            if (rollback != null)
                yield return rollback;

            _isTransitioning = false;
            yield break;
        }


        SceneManager.SetActiveScene(targetEnvironment);


        bool controllerWasEnabled =
            playerController != null && playerController.enabled;

        if (controllerWasEnabled)
            playerController.enabled = false;

        player.SetPositionAndRotation(
            spawnPoint.position,
            spawnPoint.rotation
        );

        if (controllerWasEnabled)
            playerController.enabled = true;


        AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(
            previousEnvironment
        );

        if (unloadOperation != null)
            yield return unloadOperation;

        Debug.Log(
            $"[SceneTransition] {previousEnvironment.name} -> {targetSceneName}"
        );

        _isTransitioning = false;
    }

    private Transform FindSpawnPoint(Scene environment, string spawnName)
    {
        foreach (GameObject root in environment.GetRootGameObjects())
        {
            if (root.name != "Environment")
                continue;

            Transform spawnContainer = root.transform.Find("SpawnPoints");

            if (spawnContainer == null)
                return null;

            return spawnContainer.Find(spawnName);
        }

        return null;
    }
}
