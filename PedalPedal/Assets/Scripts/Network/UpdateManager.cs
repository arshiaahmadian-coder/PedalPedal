
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class UpdateManager : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private string versionUrl;
    [SerializeField] private int requestTimeout = 10;

    [Header("References")]
    [SerializeField] private GameObject updateWindow;

    [Serializable]
    private class VersionData
    {
        public string latestVersion;
    }

    private bool _isChecking;

    private void Start()
    {
        updateWindow.SetActive(false);

        CheckForUpdate();
    }

    public void CheckForUpdate()
    {
        if (_isChecking)
            return;

        StartCoroutine(CheckUpdateRoutine());
    }

    private IEnumerator CheckUpdateRoutine()
    {
        _isChecking = true;

        using (UnityWebRequest request =
               UnityWebRequest.Get(versionUrl))
        {
            request.timeout = requestTimeout;

            yield return request.SendWebRequest();

            _isChecking = false;

            // Check connection errors
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning(
                    "[UpdateManager] " + request.error);

                yield break;
            }

            VersionData data;

            // Read JSON data
            try
            {
                data = JsonUtility.FromJson<VersionData>(
                    request.downloadHandler.text);
            }
            catch (Exception e)
            {
                Debug.LogWarning(
                    "[UpdateManager] Invalid JSON: " + e.Message);

                yield break;
            }

            // Validate version numbers
            if (data == null ||
                !Version.TryParse(data.latestVersion,
                    out Version latestVersion) ||
                !Version.TryParse(Application.version,
                    out Version currentVersion))
            {
                Debug.LogWarning(
                    "[UpdateManager] Invalid version number.");

                yield break;
            }

            Debug.Log(
                "[UpdateManager] Current version: "
                + currentVersion);

            Debug.Log(
                "[UpdateManager] Latest version: "
                + latestVersion);

            // Compare installed and published versions
            if (latestVersion > currentVersion)
            {
                ShowUpdateWindow();
            }
            else
            {
                Debug.Log("[UpdateManager] Game is up to date.");
            }
        }
    }

    public void ShowUpdateWindow()
    {
        updateWindow.SetActive(true);
    }

    public void CloseUpdateWindow()
    {
        updateWindow.SetActive(false);
    }

    public void UpdateGame()
    {
        Application.OpenURL(
            "https://cafebazaar.ir/app/com.ArshiaGames.ZallAndRudabeh");
    }
}
