#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

public class GASPContactCurvePostprocessor : AssetPostprocessor
{
    private void OnPostprocessGameObjectWithAnimatedUserProperties(
        GameObject go,
        EditorCurveBinding[] bindings)
    {
        if (go.GetComponent<Animator>() == null)
            return;

        if (go.GetComponent<FootContact>() == null)
            return;

        for (int i = 0; i < bindings.Length; i++)
        {
            if (bindings[i].propertyName == "contact_l")
            {
                bindings[i].path = "";
                bindings[i].type = typeof(FootContact);
                bindings[i].propertyName = "ContactL";
            }
            else if (bindings[i].propertyName == "contact_r")
            {
                bindings[i].path = "";
                bindings[i].type = typeof(FootContact);
                bindings[i].propertyName = "ContactR";
            }
        }
    }
}

#endif