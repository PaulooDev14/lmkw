using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EnvironmentBootstrap : MonoBehaviour
{
    [SerializeField] private string initialEnvironment = "SampleScene";
    // Start is called once before the first execution of Update after the MonoBehaviour is created
   
    private IEnumerator Start()
    {
        Scene environment = SceneManager.GetSceneByName(initialEnvironment);

        if (!environment.isLoaded)
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(
                initialEnvironment,
                LoadSceneMode.Additive
            );

            if (operation == null)
            {
                Debug.LogError($"Falha ao carregar {initialEnvironment}");
                yield break;
            }

            yield return operation;

            environment = SceneManager.GetSceneByName(initialEnvironment);
        }

        if (environment.IsValid() && environment.isLoaded)
        {
            SceneManager.SetActiveScene(environment);
            Debug.Log($"Ambiente ativo: {initialEnvironment}");
        }

    }
    
}
