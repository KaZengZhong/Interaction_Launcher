using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SessionConfiguration : ConfigurationMenu
{
    [Header("Sesión")]
    [SerializeField] private TMP_Dropdown    sessionDropdown;
    [SerializeField] private TMP_InputField  newSessionInput;
    [SerializeField] private Button          addSessionButton;
    [SerializeField] private Button          deleteSessionButton;

    [Header("Usuario")]
    [SerializeField] private TMP_InputField  userIdInput;

    [Header("Online")]
    [SerializeField] private Toggle          onlineToggle;
    [SerializeField] private GameObject      ipRow;
    [SerializeField] private TMP_InputField  ipInput;

    [Header("Laberinto")]
    [SerializeField] private TMP_Dropdown    skinDropdown;
    [SerializeField] private Toggle          noCeilingToggle;
    [SerializeField] private TMP_InputField  gridWidthInput;
    [SerializeField] private TMP_InputField  gridHeightInput;
    [SerializeField] private TMP_InputField  maxTotemsInput;

    [Header("Layout")]
    [SerializeField] private RectTransform   scrollContent;

    [Header("Guardar")]
    [SerializeField] private Button          saveButton;

    [Header("Alerta")]
    [SerializeField] private TMP_Text        alertText;

    // ---- constantes ----
private static readonly string[] SkinNames = { "Castillo", "Madera", "Granito", "Artistico", "Verde", "Transparente" };
    private const string DefaultGridWidth  = "10";
    private const string DefaultGridHeight = "10";
    private const int    MinGridSize       = 4;

    // ---- rutas ----
    private string sessionJsonPath;
    private string parametersPath;
    private List<string> sessions = new List<string>();

    private string SessionsDataPath =>
        Application.persistentDataPath + "/launcher_sessions.json";

    private string GetSessionParamsPath(string sessionName) =>
        Application.persistentDataPath + "/params_" + sessionName + ".json";

    // ---- ConfigurationMenu ----

    public override void Initialize(int experienceId)
    {
        this.experienceId = experienceId;

        string buildFolder = Application.streamingAssetsPath + "/" + experienceId + "/build";
        if (!Directory.Exists(buildFolder)) Directory.CreateDirectory(buildFolder);
        sessionJsonPath = buildFolder + "/session.json";
        parametersPath  = buildFolder + "/parameters.json";

        LoadSessions();
        LoadSessionJson();
        LoadParameters();
        SetPlaceholders();

        addSessionButton.onClick.AddListener(AddSession);
        deleteSessionButton.onClick.AddListener(DeleteSelectedSession);
        if (saveButton != null) saveButton.onClick.AddListener(Save);
        onlineToggle.onValueChanged.AddListener(_ => UpdateIPRowVisibility());
        gridWidthInput.onEndEdit.AddListener(_  => UpdateMaxTotemsHint());
        gridHeightInput.onEndEdit.AddListener(_ => UpdateMaxTotemsHint());
        sessionDropdown.onValueChanged.AddListener(_ => LoadParameters());
        UpdateIPRowVisibility();

        initialized = true;
        StartCoroutine(RefreshLayout());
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

    // ---- Placeholders / hints ----

    private void SetPlaceholders()
    {
        SetPlaceholder(gridWidthInput,  DefaultGridWidth);
        SetPlaceholder(gridHeightInput, DefaultGridHeight);
        UpdateMaxTotemsHint();
    }

    private void UpdateMaxTotemsHint()
    {
        int w, h;
        if (!int.TryParse(gridWidthInput.text,  out w)) int.TryParse(DefaultGridWidth,  out w);
        if (!int.TryParse(gridHeightInput.text, out h)) int.TryParse(DefaultGridHeight, out h);
        int estimated = Mathf.Max(0, w * h / 4);
        SetPlaceholder(maxTotemsInput, "Dejar vacío para todas las intersecciones");
    }

    private void SetPlaceholder(TMP_InputField field, string text)
    {
        if (field == null) return;
        TMP_Text ph = field.placeholder as TMP_Text;
        if (ph != null) ph.text = text;
    }

    // ---- Guardar ----

    public void Save()
    {
        if (sessions.Count == 0 || !sessionDropdown.interactable)
        {
            ShowAlert("Crea o selecciona una sesión"); return;
        }
        if (!int.TryParse(userIdInput.text.Trim(), out int userId) || userId < 0)
        {
            ShowAlert("User ID debe ser un número ≥ 0"); return;
        }

        var sessionData = new SessionData
        {
            sessionName     = sessions[sessionDropdown.value],
            userId          = userId,
            environmentName = "Maze",
            isOnlineSession = onlineToggle.isOn,
            ipAddress       = onlineToggle.isOn && ipInput != null ? ipInput.text.Trim() : ""
        };
        File.WriteAllText(sessionJsonPath, JsonUtility.ToJson(sessionData, true));

        var p = new MazeParameters();
        int.TryParse(gridWidthInput.text,  out p.gridWidth);
        int.TryParse(gridHeightInput.text, out p.gridHeight);
        if (!int.TryParse(maxTotemsInput.text, out p.maxTotems))
            p.maxTotems = -1;

        if (p.gridWidth < 0)  { ShowAlert("Grid Width no puede ser negativo"); return; }
        if (p.gridHeight < 0) { ShowAlert("Grid Height no puede ser negativo"); return; }
        if (p.maxTotems < -1) { ShowAlert("Max Totems no puede ser menor a -1"); return; }

        if (p.gridWidth  > 0 && p.gridWidth  < MinGridSize) p.gridWidth  = MinGridSize;
        if (p.gridHeight > 0 && p.gridHeight < MinGridSize) p.gridHeight = MinGridSize;
        p.skinName  = skinDropdown   != null ? SkinNames[skinDropdown.value] : "Dungeon";
        p.noCeiling = noCeilingToggle != null && noCeilingToggle.isOn;
        string json = JsonUtility.ToJson(p);
        File.WriteAllText(GetSessionParamsPath(sessions[sessionDropdown.value]), json);
        File.WriteAllText(parametersPath, json);

        ShowAlert("Guardado correctamente");
    }

    // ---- Cargar ----

    private void LoadSessionJson()
    {
        if (!File.Exists(sessionJsonPath)) return;
        try
        {
            var data = JsonUtility.FromJson<SessionData>(File.ReadAllText(sessionJsonPath));
            if (data == null) return;
            int idx = sessions.IndexOf(data.sessionName);
            if (idx >= 0) sessionDropdown.value = idx;
            userIdInput.text = data.userId >= 0 ? data.userId.ToString() : "";
            onlineToggle.isOn = data.isOnlineSession;
            if (ipInput != null) ipInput.text = data.ipAddress ?? "";
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SessionConfiguration] Error leyendo session.json: " + e.Message);
        }
    }

    private void LoadParameters()
    {
        if (sessions.Count == 0) return;
        string sessionName = sessions[sessionDropdown.value];
        string path = GetSessionParamsPath(sessionName);
        if (!File.Exists(path)) return;
        try
        {
            var p = JsonUtility.FromJson<MazeParameters>(File.ReadAllText(path));
            if (gridWidthInput  != null) gridWidthInput.text  = p.gridWidth  > 0 ? p.gridWidth.ToString()  : "";
            if (gridHeightInput != null) gridHeightInput.text = p.gridHeight > 0 ? p.gridHeight.ToString() : "";
            if (maxTotemsInput  != null) maxTotemsInput.text  = p.maxTotems >= 0 ? p.maxTotems.ToString()  : "";
            if (skinDropdown != null)
            {
                int idx = System.Array.IndexOf(SkinNames, p.skinName);
                skinDropdown.value = idx >= 0 ? idx : 0;
            }
            if (noCeilingToggle != null) noCeilingToggle.isOn = p.noCeiling;
        }
        catch { }
        UpdateMaxTotemsHint();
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
        public string sessionName     = "";
        public int    userId          = -1;
        public string environmentName = "Maze";
        public bool   isOnlineSession = false;
        public string ipAddress       = "";
    }

    [System.Serializable]
    private class MazeParameters
    {
        public int    gridWidth;
        public int    gridHeight;
        public int    maxTotems;
        public string skinName  = "Dungeon";
        public bool   noCeiling = false;
    }

    [System.Serializable]
    private class StringListWrapper
    {
        public List<string> items;
    }

    private System.Collections.IEnumerator RefreshLayout()
    {
        yield return null;
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        if (scrollContent != null)
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContent);
    }
}
