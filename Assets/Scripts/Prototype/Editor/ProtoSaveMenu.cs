using UnityEditor;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>Editor menu for the prototype's save file (coins, best wave). Editor only, never in a build.</summary>
    public static class ProtoSaveMenu
    {
        [MenuItem("Ninia/Reset Prototype Save")]
        static void ResetSave()
        {
            if (!EditorUtility.DisplayDialog("Reset prototype save",
                    $"Delete the save (coins, best wave)?\n{ProtoSave.FilePath}", "Delete", "Cancel")) return;
            ProtoSave.Reset();
            Debug.Log("Prototype save reset.");
        }

        [MenuItem("Ninia/Show Prototype Save File")]
        static void ShowSave() => EditorUtility.RevealInFinder(ProtoSave.FilePath);
    }
}
