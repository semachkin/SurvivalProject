using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityExtens;

public class CharacterEditorScene : MonoBehaviour
{
    public Transform[] cameraViews;

    int currentView = 0;
    float viewDistance = 0;

    public float maxDistnace = 5;
    public float cameraSpeed = 2;
    public float rotationSpeed = 1;

    GlobalConfig globalConfig;
    Transform curCamera;

    Transform character;

    bool rotationStatus;

    Light sceneLight;

    public delegate void SceneLoad();

    public event SceneLoad OnSceneLoad;

    void Update()
    {
        float wheelDelta = Input.mouseScrollDelta.y;

		if (Input.GetKey(KeyCode.RightArrow))
			wheelDelta += 0.5f;
		if (Input.GetKey(KeyCode.LeftArrow))
			wheelDelta -= 0.5f;

        int viewDelta = 0;
		if (Input.GetKey(KeyCode.DownArrow))
			viewDelta += 1;
		if (Input.GetKey(KeyCode.UpArrow))
			viewDelta -= 1;

        viewDistance = Mathf.Clamp01(viewDistance + wheelDelta * globalConfig.cameraConfig.mouseSensitivity);

        ChangeView(currentView - viewDelta);

        Transform view = cameraViews[currentView];

        Quaternion rotation = view.rotation;
        Vector3 position = view.position + rotation * (Vector3.back * maxDistnace * viewDistance);

        curCamera.position = Vector3.Lerp(curCamera.position, position, Time.deltaTime * cameraSpeed);
        curCamera.rotation = Quaternion.Lerp(curCamera.rotation, rotation, Time.deltaTime * cameraSpeed);

        if (rotationStatus)
        {
            float mouseDeltaX = -Input.GetAxis("Mouse X");

            character.rotation *= Quaternion.AngleAxis(mouseDeltaX * rotationSpeed, Vector3.up);
        }

        CursorWrapper.Enabled = rotationStatus;

        if (Input.GetMouseButtonDown(1) )
        {
            if (GameCursor.MouseRaycast(out RaycastHit hit) && (hit.transform == character || hit.transform.IsDescendantOf(character))) 
            {
                rotationStatus = true;
            }
        }
        else if (Input.GetMouseButtonUp(1) && rotationStatus)
        {
            rotationStatus = false;
        }
    }

    public void AttachTo(Character character)
    {
        this.character = character.transform;

        transform.position = character.characterComponents.cameraPoint.position;
        transform.rotation = character.characterComponents.cameraPoint.rotation;
    }

    const float viewChangeCooldown = 0.5f;
    float lastChangeTime = 0;

    void ChangeView(int idx)
    {
        idx %= cameraViews.Length;
        if (idx < 0)
            idx = cameraViews.Length - 1;
        
        if (Time.time > (lastChangeTime + viewChangeCooldown) && idx != currentView)
        {
            currentView = idx;
            lastChangeTime = Time.time;
        }
    }

    public bool SceneLight 
    {
        get => sceneLight.enabled;
        set => sceneLight.enabled = value;
    }

    void Start()
    {
        curCamera = Camera.main.transform;
        globalConfig = ResourcesManager.Instance.globalConfig;

        curCamera.position = cameraViews[currentView].position;
        curCamera.rotation = cameraViews[currentView].rotation;

        sceneLight = transform.RecursiveFind<Light>().GetComponent<Light>();

        OnSceneLoad?.Invoke();
    }
}
