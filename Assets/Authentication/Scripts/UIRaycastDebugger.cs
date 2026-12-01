using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIRaycastDebugger : MonoBehaviour
{
    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current == null)
            {
                Debug.LogError("❌ No EventSystem found");
                return;
            }

            PointerEventData pointerData =
                new PointerEventData(EventSystem.current);

            pointerData.position = Input.mousePosition;

            List<RaycastResult> results =
                new List<RaycastResult>();

            EventSystem.current.RaycastAll(pointerData, results);

            Debug.Log(
                "========== UI CLICK =========="
            );

            Debug.Log(
                "Raycast objects count: " + results.Count
            );

            foreach (RaycastResult result in results)
            {
                Debug.Log(
                    "🎯 HIT: " +
                    result.gameObject.name +
                    " | Parent: " +
                    (result.gameObject.transform.parent != null
                        ? result.gameObject.transform.parent.name
                        : "None")
                );
            }

            Debug.Log(
                "=============================="
            );
        }
    }
}