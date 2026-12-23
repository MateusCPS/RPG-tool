using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class UIStyleTool
{
    [MenuItem("Tools/Mesa Virtual/Montar seleção de tokens")]
    static void SetupSelection()
    {
        var tokens = Object.FindAnyObjectByType<TokenManager>(FindObjectsInactive.Include);
        var cam = Object.FindAnyObjectByType<TableCameraController>(FindObjectsInactive.Include);
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/__Project/Art/HighLightMaterial.mat");
        if (tokens == null || cam == null || material == null)
        {
            Debug.LogError("UIStyleTool: TokenManager, TableCameraController ou HighLightMaterial não encontrados.");
            return;
        }

        Undo.SetCurrentGroupName("Montar seleção de tokens");
        int group = Undo.GetCurrentGroup();

        var box = Object.FindAnyObjectByType<SelectionBox>(FindObjectsInactive.Include);
        if (box == null)
        {
            var boxObject = new GameObject("SelectionBox");
            Undo.RegisterCreatedObjectUndo(boxObject, "Criar SelectionBox");
            box = Undo.AddComponent<SelectionBox>(boxObject);
        }
        SetReference(box, "tokens", tokens);
        SetReference(box, "cam", cam.GetComponent<Camera>());
        SetReference(box, "template", material);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(tokens.gameObject.scene);
        Debug.Log("UIStyleTool: seleção de tokens montada.");
    }
}
