#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Editor-only test helper: on every press, logs which UI objects are under the pointer (top first).
// Used to find invisible objects that block clicks. Not included in builds.
public sealed class DevClickProbe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install(){var go=new GameObject("DevClickProbe");DontDestroyOnLoad(go);go.AddComponent<DevClickProbe>();}
    private readonly List<RaycastResult> hits=new List<RaycastResult>();
    private void Update()
    {
        var p=Pointer.current;if(p==null||!p.press.wasPressedThisFrame||EventSystem.current==null)return;
        var data=new PointerEventData(EventSystem.current){position=p.position.ReadValue()};hits.Clear();EventSystem.current.RaycastAll(data,hits);
        var sb=new System.Text.StringBuilder("[ClickProbe] "+data.position+" -> ");
        for(int i=0;i<hits.Count&&i<4;i++)sb.Append(hits[i].gameObject.name).Append(" (").Append(hits[i].gameObject.transform.parent?hits[i].gameObject.transform.parent.name:"-").Append(") | ");
        if(hits.Count==0)sb.Append("nothing");Debug.Log(sb.ToString());
    }
}
#endif
