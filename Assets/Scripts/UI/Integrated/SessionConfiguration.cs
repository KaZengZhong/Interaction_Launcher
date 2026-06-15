using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Configuración de sesión VR: escribe session.json en la misma carpeta que parameters.json
public class SessionConfiguration : ConfigurationMenu
{
    [Header("Sesión")]
    [SerializeField] private TMP_Dropdown    sessionDropdown;   // lista de sesiones guardadas
    [SerializeField] private TMP_InputField  newSessionInput;   // campo para agregar nueva sesión
    [SerializeField] private Button          addSessionButton;
    [SerializeField] private Button          deleteSessionButton;

    [Header("Usuario")]
    [SerializeField] private TMP_InputField  userIdInput;

    [Header("Ambiente")]
    [SerializeField] private TMP_Dropdown    environmentDropdown; // Maze / Museum / Circular

    [Header("Online")]
    [SerializeField] private Toggle          onlineToggle;
    [SerializeField] private GameObject      ipRow;              // se oculta en modo offline
    [SerializeField] private TMP_InputField  ipInput;

    [Header("Alerta")]
    [SerializeField] private TMP_Text        alertText;

    // ---- estado interno ----
    private List<string> sessions = new List<string>();
    private string sessionJsonPath;

    private static readonly string[] EnvironmentNames = { "Maze", "Museum", "Circular" };

    private string SessionsDataPath =>
        Application.persistentDataPath + "/launcher_sessions.json";

    // ---- ConfigurationMenu ----

    public override void Initialize(int experienceId)
    {
        this.experienceId = experienceId;

        string buildFolder = Application.streamingAssetsPath + "/" + experienceId + "/build";
        if (!Directory.Exists(buildFolder)) Directory.CreateDirectory(buildFolder);
        sessionJsonPath = buildFolder + "/session.json";

        LoadSessions();
        LoadSessionJson();

        addSessionButton.onClick.AddListener(AddSession);
        deleteSessionButton.onClick.AddListener(DeleteSelectedSession);
        onlineToggle.onValueChanged.AddListener(_ => UpdateIPRowVisibility());
        UpdateIPRowVisibility();

        initialized = true;
    }

    // ---- Sesiones ----

    private void LoadSessions()
    {
        if (File.Exists(SessionsDataPath))
        {
            var wrapper = JsonUtility.FromJson<StringListWrapper>(File.ReadAllText(SessionsDataPath));
            if (wrapper?.items != null) sessions = wrapper.items;
        }
        RefreshSessionDropdown();
    }

    private void SaveSessions()
    {
        File.WriteAllText(SessionsDataPath, JsonUtility.ToJson(new StringListWrapper { items = sessions }));
    }

    private void RefreshSessionDropdown()
    {
        sessionDropdown.ClearOptions();
        if (sessions.Count == 0)
        {
            sessionDropdown.AddOptions(new List<string> { "— sin sesiones —" });
            sessionDropdown.interactable = false;
            deleteSessionButton.interactable = false;
        }
        else
        {
            sessionDropdown.AddOptions(new List<string>(sessions));
            sessionDropdown.interactable = true;
            deleteSessionButton.interactable = true;
        }
    }

    public void AddSession()
    {
        string name = newSessionInput.text.Trim();
        if (string.IsNullOrEmpty(name)) { ShowAlert("Escribe un nombre de sesión"); return; }
        name = char.ToUpper(name[0]) + name.Substring(1);
        if (sessions.Contains(name)) { ShowAlert("Esa sesión ya existe"); return; }

        sessions.Add(name);
        SaveSessions();
        RefreshSessionDropdown();
        sessionDropdown.value = sessions.Count - 1;
        newSessionInput.text = "";
        ClearAlert();
    }

    public void DeleteSelectedSession()
    {
        if (sessions.Count == 0) return;
        sessions.RemoveAt(sessionDropdown.value);
        SaveSessions();
        RefreshSessionDropdown();
    }

    // ---- Online / IP ----

    private void UpdateIPRowVisibility()
    {
        if (ipRow != null) ipRow.SetActive(onlineToggle.isOn);
    }

    // ---- Guardar session.json ----

    public void SaveSession()
    {
        if (sessions.Count == 0 || !sessionDropdown.interactable)
        {
            ShowAlert("Crea o selecciona una sesión"); return;
        }

        string sessionName = sessions[sessionDropdown.value];

        if (!int.TryParse(userIdInput.text.Trim(), out int userId) || userId < 0)
        {
            ShowAlert("User ID debe ser un número ≥ 0"); return;
        }

        var data = new SessionData
        {
            sessionName    = sessionName,
            userId         = userId,
            environmentName = EnvironmentNames[environmentDropdown.value],
            isOnlineSession = onlineToggle.isOn,
            ipAddress      = onlineToggle.isOn && ipInput != null ? ipInput.text.Trim() : ""
        };

        File.WriteAllText(sessionJsonPath, JsonUtility.ToJson(data, true));
        ShowAlert("Guardado correctamente");
    }

    // ---- Cargar session.json (pre-llenar al abrir) ----

    private void LoadSessionJson()
    {
        if (!File.Exists(sessionJsonPath)) return;

        try
        {
            var data = JsonUtility.FromJson<SessionData>(File.ReadAllText(sessionJsonPath));
            if (data == null) return;

            // Seleccionar sesión guardada en el dropdown
            int idx = sessions.IndexOf(data.sessionName);
            if (idx >= 0) sessionDropdown.value = idx;

            // User ID
            userIdInput.text = data.userId >= 0 ? data.userId.ToString() : "";

            // Ambiente
            int envIdx = System.Array.IndexOf(EnvironmentNames, data.environmentName);
            environmentDropdown.value = envIdx >= 0 ? envIdx : 0;

            // Online
            onlineToggle.isOn = data.isOnlineSession;
            if (ipInput != null) ipInput.text = data.ipAddress ?? "";
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SessionConfiguration] Error leyendo session.json: " + e.Message);
        }
    }

    // ---- Alerta ----

    private void ShowAlert(string msg)
    {
        if (alertText != null) alertText.text = msg;
    }

    private void ClearAlert()
    {
        if (alertText != null) alertText.text = "";
    }

    // ---- Clases de datos ----

    [System.Serializable]
    public class SessionData
    {
        public string sessionName    = "";
        public int    userId         = -1;
        public string environmentName = "Maze";
        public bool   isOnlineSession = false;
        public string ipAddress      = "";
    }

    [System.Serializable]
    private class StringListWrapper
    {
        public List<string> items;
    }
}
