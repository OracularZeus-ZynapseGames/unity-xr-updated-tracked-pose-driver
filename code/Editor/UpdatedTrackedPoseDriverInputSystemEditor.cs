// button script

using UnityEngine;
using UnityEditor;
using UnityEngine.InputSystem.XR;

[CustomEditor(typeof(UpdatedTrackedPoseDriverInputSystem))]
public class UpdatedTrackedPoseDriverInputSystemEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var driver = (UpdatedTrackedPoseDriverInputSystem)target;

        EditorGUILayout.Space();

        if (GUILayout.Button("Transfer from TrackedPoseDriver"))
        {
            var original = driver.GetComponent<TrackedPoseDriver>();

            if (original == null)
            {
                Debug.LogWarning("No TrackedPoseDriver found.", driver);
                return;
            }

            Undo.RecordObject(driver, "Transfer");

            driver.TransferSettings(original);

            if (driver.deleteOriginal)
                Undo.DestroyObjectImmediate(original);

            EditorUtility.SetDirty(driver);

            Debug.Log("Transferred TrackedPoseDriver settings.", driver);
        }
    }
}
