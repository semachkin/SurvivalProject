using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;

public class GameCursor : MonoBehaviour
{
    public Material idleCursor;
    public Material handCursor;

    public float maxItemDistance;

    public Image cursorImage;

    void OnItemPressed(ItemComponent item) 
    {
        Character playerCharacter = PlayerCamera.playerCharacter;

        playerCharacter.AddToInventoryItems(item);

        StartCoroutine(ItemComponent.DestroyItem(item));
    }

    public static bool MouseRaycast(out RaycastHit hit, float maxDistance = Mathf.Infinity, int layers = Physics.DefaultRaycastLayers)
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        return Physics.Raycast(ray, out hit, maxDistance, layers);
    }

    void Update() 
    {
        cursorImage.enabled = Cursor.lockState == CursorLockMode.Locked;

        Action pressedAction = null;

        Material cursorMaterial = idleCursor;

        if (GameCursor.MouseRaycast(out RaycastHit hit, maxItemDistance, 1)) 
        {
            ItemComponent nearestItem = WorldItems.FindItem(hit.point, 0.3f);

            if (nearestItem) 
            {
                cursorMaterial = handCursor;
                pressedAction = () => OnItemPressed(nearestItem);
            }
        }

        cursorImage.material = cursorMaterial;

        if (Input.GetMouseButtonDown(0) )
            pressedAction?.Invoke();
    }
}
