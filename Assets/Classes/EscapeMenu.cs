using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using System;

public class EscapeMenu : MonoBehaviour
{
    UIDocument document;

    VisualElement background;
    VisualElement buttons;
    VisualElement settingsFrame;

    GlobalConfig globalConfig;

    public static bool gamePaused;

    public AudioSource buttonClickSound;

    public string[] languageKeys;

    bool documentVisible;

    void SetVisible(bool visible) 
    {
        documentVisible = visible;

        if (visible)
            document.rootVisualElement.style.display = DisplayStyle.Flex;
        else
            document.rootVisualElement.style.display = DisplayStyle.None;

        UnityEngine.Cursor.lockState = CursorLockMode.None;
    }

    void ButtonClick(ClickEvent evt) => buttonClickSound.Play();

    public class LabelElementBase<T> : TextElement
    {
        protected readonly Func<string> _getter;
        protected readonly Action<string> _setter;
    
        protected LabelElementBase(T uiElement, Func<T, string> getter, Action<T, string> setter)
        {
            _getter = () => getter(uiElement);
            _setter = value => setter(uiElement, value);
        }
    
        public override string text
        {
            get => _getter();
            set => _setter(value);
        }
    }

    public class DropDownText : LabelElementBase<DropdownField> 
    {
        public DropDownText(DropdownField field) : base(field, e => e.label, (e, v) => e.label = v) { }
    }
    public class ToggleText : LabelElementBase<Toggle> 
    {
        public ToggleText(Toggle toggle) : base(toggle, e => e.label, (e, v) => e.label = v) { }
    }
    public class SliderText : LabelElementBase<Slider> 
    {
        public SliderText(Slider slider) : base(slider, e => e.label, (e, v) => e.label = v) { }
    }

    void ConnectLocalization(TextElement label, string key) 
    {
        LocalizedString localizationString = new LocalizedString("UI", key);
        GameInterface.LocalizedStrings.ConnectLocalization(localizationString, (value) => label.text = value);
    }

    IEnumerator WaitForKeyPress(System.Action<KeyCode> onKeyDetected) 
    {
        while (true) 
        {
            foreach (KeyCode key in System.Enum.GetValues(typeof(KeyCode))) 
            {
                if (Input.GetKeyDown(key)) 
                {
                    onKeyDetected(key);
                    yield break;
                }
            }
            yield return null;
        }
    }

    void InitializeDocument() 
    {
        document = GetComponent<UIDocument>();

        background = document.rootVisualElement.Q("Background");
        buttons = background.Q("Buttons");
        settingsFrame = background.Q("SettingsFrame");

        VisualElement[] settingsFrames = new VisualElement[] { 
            settingsFrame.Q("SettingsView"), settingsFrame.Q("ControlsView"), settingsFrame.Q("CameraView")
        };

        void ShowSettingsFrame(int frame)
        {
            for (int i = 0; i < settingsFrames.Length; i++)
                settingsFrames[i].style.display = i == frame ? DisplayStyle.Flex : DisplayStyle.None;
        }

        settingsFrame.visible = false;

        document.rootVisualElement.Query<Button>().ToList().ForEach(x => {
            x.RegisterCallback<ClickEvent>(ButtonClick);
        });

        buttons.Q("Resume").RegisterCallback<ClickEvent>(evt => {
            SetVisible(false);
            Pause(false);
        });
        buttons.Q("Settings").RegisterCallback<ClickEvent>(evt => {
            buttons.visible = false;
            settingsFrame.visible = true;
        });

        settingsFrame.Q("ApplyButton").RegisterCallback<ClickEvent>(evt => {
            buttons.visible = true;
            settingsFrame.visible = false;
        });
        settingsFrame.Q("VideoButton").RegisterCallback<ClickEvent>(evt => ShowSettingsFrame(0));
        settingsFrame.Q("ControlsButton").RegisterCallback<ClickEvent>(evt => ShowSettingsFrame(1));
        settingsFrame.Q("CameraButton").RegisterCallback<ClickEvent>(evt => ShowSettingsFrame(2));

        DropdownField graphicsLevel = settingsFrame.Q("GraphicsLevelDropdown") as DropdownField;
        DropdownField language = settingsFrame.Q("LanguageDropdown") as DropdownField;
        DropdownField screenMode = settingsFrame.Q("ScreenDropdown") as DropdownField;
        DropdownField resolution = settingsFrame.Q("ResolutionDropdown") as DropdownField;

        graphicsLevel.choices.Clear();
        graphicsLevel.choices = new List<string>(QualitySettings.names);

        graphicsLevel.RegisterValueChangedCallback(evt => {
            globalConfig.playerSettings.quality = graphicsLevel.index;
        });
        language.RegisterValueChangedCallback(evt => {
            string key = languageKeys[language.index];
            globalConfig.playerSettings.language = key;
        });

        screenMode.RegisterValueChangedCallback(evt => {
            FullScreenMode mode = screenMode.value switch {
                "Fullscreen" => FullScreenMode.FullScreenWindow,
                "Windowed" => FullScreenMode.Windowed,
                _ => FullScreenMode.ExclusiveFullScreen
            };

            globalConfig.playerSettings.screenMode = mode;
        });

        resolution.choices.Clear();
        resolution.choices = new List<string>();

        foreach (Resolution res in Screen.resolutions)
        {
            if (res.width > 200 && res.height > 200)
                resolution.choices.Add(res.ToString());
        }

        resolution.RegisterValueChangedCallback(evt => {
            int diff = Screen.resolutions.Length - resolution.choices.Count;
            Resolution res = Screen.resolutions[resolution.index + diff];

            globalConfig.playerSettings.resolution = new Vector2Int(res.width, res.height);
        });

        graphicsLevel.index = globalConfig.playerSettings.quality;
		language.index = Array.IndexOf(languageKeys, globalConfig.playerSettings.language);

        resolution.index = resolution.choices.Count - 1;

        bool waitingKey = false;

        foreach (var field in typeof(GlobalConfig.Controls).GetFields()) 
        {
            string name = field.Name;
            KeyCode key = (KeyCode)field.GetValue(globalConfig.playerSettings.controls);
            VisualElement buttonFrame = settingsFrames[1].Q($"{name}Button");

            if (buttonFrame == null) continue;

            Button keyButton = buttonFrame.Q("KeyButton") as Button;

            ConnectLocalization(buttonFrame.Q("KeyName") as Label, $"{name}_controls");
            
            keyButton.text = key.ToString();
            keyButton.RegisterCallback<ClickEvent>(evt => {
                if (waitingKey) return;
                waitingKey = true;
			    StartCoroutine(WaitForKeyPress(key => {
                    field.SetValue(globalConfig.playerSettings.controls, key);
                    keyButton.text = key.ToString();
                    waitingKey = false;
                }));
            });
        }

        Toggle cameraShakeToggle = settingsFrame.Q("CameraShakeToggle") as Toggle;
        Toggle mouseInverseToggle = settingsFrame.Q("MouseInverseToggle") as Toggle;
        Slider mouseSensitivitySlider = settingsFrame.Q("MouseSensitivitySlider") as Slider;

        cameraShakeToggle.RegisterValueChangedCallback(evt => {
            globalConfig.cameraConfig.cameraShake = cameraShakeToggle.value;
        });
        mouseInverseToggle.RegisterValueChangedCallback(evt => {
            globalConfig.cameraConfig.mouseInverse = mouseInverseToggle.value;
        });
        mouseSensitivitySlider.RegisterValueChangedCallback(evt => {
            globalConfig.cameraConfig.mouseSensitivity = mouseSensitivitySlider.value;
        });

        cameraShakeToggle.value = globalConfig.cameraConfig.cameraShake;
        mouseInverseToggle.value = globalConfig.cameraConfig.mouseInverse;
        mouseSensitivitySlider.value = globalConfig.cameraConfig.mouseSensitivity;

        ConnectLocalization(buttons.Q("Resume") as Button, "resume");
        ConnectLocalization(buttons.Q("Settings") as Button, "settings");
        ConnectLocalization(settingsFrame.Q("ApplyButton") as Button, "apply");
        ConnectLocalization(new DropDownText(graphicsLevel), "graphics");
        ConnectLocalization(new DropDownText(language), "language");
        ConnectLocalization(new DropDownText(screenMode), "fullscreen");
        ConnectLocalization(new DropDownText(resolution), "resolution");
        ConnectLocalization(settingsFrame.Q("ControlsButton") as Button, "controls_button");
        ConnectLocalization(settingsFrame.Q("CameraButton") as Button, "camera_settings_button");
        ConnectLocalization(settingsFrame.Q("VideoButton") as Button, "video_settings_button");
        ConnectLocalization(new ToggleText(cameraShakeToggle), "camera_shake");
        ConnectLocalization(new ToggleText(mouseInverseToggle), "mouse_inverse");
        ConnectLocalization(new SliderText(mouseSensitivitySlider), "mouse_sensitivity");

        SetVisible(false);
    }

    public void Pause(bool paused) 
    {
        gamePaused = paused;
        if (gamePaused)
            Time.timeScale = 0;
        else
            Time.timeScale = 1;
    }

    void Awake()
    {
        globalConfig = ResourcesManager.Instance.globalConfig;

        InitializeDocument();

        gamePaused = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) 
        {
            SetVisible(!documentVisible);
            Pause(!gamePaused);
        }
    }
}
