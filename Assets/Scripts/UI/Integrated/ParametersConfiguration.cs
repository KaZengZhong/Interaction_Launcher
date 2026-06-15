using System.IO;
using TMPro;
using UnityEngine;

public class ParametersConfiguration : ConfigurationMenu
{
    [Header("Laberinto")]
    [SerializeField] private TMP_InputField gridWidthInput;
    [SerializeField] private TMP_InputField gridHeightInput;
    [SerializeField] private TMP_InputField maxTotemsInput;
    [SerializeField] private TMP_Dropdown   skinDropdown; // opciones: Madera, Castillo, Simple, Artistico, Bosque, Verde, Infierno, Cueva

    private const string DefaultGridWidth  = "12";
    private const string DefaultGridHeight = "12";
    private const int    MinGridSize       = 4;

    private static readonly string[] SkinNames = { "Madera", "Castillo", "Simple", "Artistico", "Bosque", "Verde", "Infierno", "Cueva" };

    private string parametersPath;

    #region Initialize
    public override void Initialize(int experienceId)
    {
        this.experienceId = experienceId;
        parametersPath = Application.streamingAssetsPath + "/" + experienceId + "/build/parameters.json";
        SetPlaceholders();
        LoadParameters();
        gridWidthInput.onEndEdit.AddListener(_  => UpdateMaxTotemsHint());
        gridHeightInput.onEndEdit.AddListener(_ => UpdateMaxTotemsHint());
        RefreshConfigurationMenu();
        initialized = true;
    }
    #endregion

    #region Hints
    private void SetPlaceholders()
    {
        SetPlaceholder(gridWidthInput,  DefaultGridWidth + " (mín " + MinGridSize + ")");
        SetPlaceholder(gridHeightInput, DefaultGridHeight + " (mín " + MinGridSize + ")");
        UpdateMaxTotemsHint();
    }

    private void UpdateMaxTotemsHint()
    {
        int w, h;
        if (!int.TryParse(gridWidthInput.text,  out w)) int.TryParse(DefaultGridWidth,  out w);
        if (!int.TryParse(gridHeightInput.text, out h)) int.TryParse(DefaultGridHeight, out h);
        int estimated = Mathf.Max(0, w * h / 4);
        SetPlaceholder(maxTotemsInput, "vacío = todos (est. " + estimated + "), 0 = ninguno");
    }

    private void SetPlaceholder(TMP_InputField field, string text)
    {
        TMP_Text ph = field.placeholder as TMP_Text;
        if (ph != null) ph.text = text;
    }
    #endregion

    #region Persistence
    private void LoadParameters()
    {
        if (!File.Exists(parametersPath))
        {
            gridWidthInput.text  = "";
            gridHeightInput.text = "";
            maxTotemsInput.text  = "";
            UpdateMaxTotemsHint();
            return;
        }

        try
        {
            string json = File.ReadAllText(parametersPath);
            MazeParameters p = JsonUtility.FromJson<MazeParameters>(json);
            gridWidthInput.text  = p.gridWidth  > 0 ? p.gridWidth.ToString()  : "";
            gridHeightInput.text = p.gridHeight > 0 ? p.gridHeight.ToString() : "";
            maxTotemsInput.text  = p.maxTotems >= 0 ? p.maxTotems.ToString()  : "";
            if (skinDropdown != null)
            {
                int idx = System.Array.IndexOf(SkinNames, p.skinName);
                skinDropdown.value = idx >= 0 ? idx : 0;
            }
        }
        catch { }
        UpdateMaxTotemsHint();
    }

    public void SaveParameters()
    {
        MazeParameters p = new MazeParameters();
        int.TryParse(gridWidthInput.text,  out p.gridWidth);
        int.TryParse(gridHeightInput.text, out p.gridHeight);
        if (!int.TryParse(maxTotemsInput.text, out p.maxTotems))
            p.maxTotems = -1; // vacío = todos

        if (p.gridWidth  > 0 && p.gridWidth  < MinGridSize) p.gridWidth  = MinGridSize;
        if (p.gridHeight > 0 && p.gridHeight < MinGridSize) p.gridHeight = MinGridSize;

        p.skinName = skinDropdown != null ? SkinNames[skinDropdown.value] : "Dungeon";

        string buildFolder = Path.GetDirectoryName(parametersPath);
        if (!Directory.Exists(buildFolder))
            Directory.CreateDirectory(buildFolder);

        File.WriteAllText(parametersPath, JsonUtility.ToJson(p));
    }

    [System.Serializable]
    private class MazeParameters
    {
        public int    gridWidth;
        public int    gridHeight;
        public int    maxTotems;
        public string skinName = "Dungeon";
    }
    #endregion
}
