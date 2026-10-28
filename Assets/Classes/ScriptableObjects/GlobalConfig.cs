using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "GlobalConfig", menuName = "Configs/GlobalConfig")]
public class GlobalConfig : ScriptableObject
{
    static async void SetLanguage(string localeCode) 
    {
        await LocalizationSettings.InitializationOperation.Task;
        LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(localeCode);
    }

    [System.Serializable]
    public class Controls 
    {
        public KeyCode inventory;
        public KeyCode craft;
        public KeyCode run;
        public KeyCode changeCameraMode;
        public KeyCode jump;
    }

    [System.Serializable]
    public class TexturesConfig
    {
        public Vector2Int CharacterBodyTextureSize;
        public Vector2Int CharacterHeadTextureSize;

        public float NonPlayableCharacterTextureSizeFactor;
    }

    [System.Serializable]
    public class PlayerSettings 
    {
        static void UpdateResolution(PlayerSettings playerSettings)
        {
            Screen.SetResolution(playerSettings.screenWidth, playerSettings.screenHeight, playerSettings.screenMode);
        }

        public int _quality;
        public int quality 
        {
            get => _quality;
            set {
                _quality = value;
                QualitySettings.SetQualityLevel(value);
            }
        }

        public string _language;
        public string language 
        {
            get => _language;
            set {
                _language = value;
                SetLanguage(value);
            }
        }

        public FullScreenMode _screenMode;
        public FullScreenMode screenMode 
        {
            get => _screenMode;
            set {
                _screenMode = value;
                UpdateResolution(this);
            }
        }

        public int screenWidth;
        public int screenHeight;
        public Vector2Int resolution 
        {
            get => new Vector2Int(screenWidth, screenHeight);
            set {
                screenWidth = value.x;
                screenHeight = value.y;
                UpdateResolution(this);
            }
        }

        public Controls controls;
    }

    [System.Serializable]
    public struct CameraConstConfig
    {
        public float maxRadius;
        public float minRadius;
        public float runZoom;
        public Vector3 thirdCameraOffset;
        public float zoomSpeed;
        public float shakeForce;
	    public float shakeSideFactor;
        public float shakeSpeed;
    }

    [System.Serializable]
    public class CameraConfig 
    {
        public CameraConstConfig constConfig;

        public float mouseSensitivity;
        public float scrollSensitivity;
        public bool mouseInverse;
        public bool cameraShake;
    }

    public bool TestMode;

    public PlayerSettings playerSettings;
    public CameraConfig cameraConfig;
    public TexturesConfig texturesConfig;
}