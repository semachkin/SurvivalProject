using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using System;
using UILabelElements;
using StringsLocalization;

namespace UILabelElements
{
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
    public class SliderIntText : LabelElementBase<SliderInt> 
    {
        public SliderIntText(SliderInt sliderint) : base(sliderint, e => e.label, (e, v) => e.label = v) { }
    }

    public class UIMenuParent : MonoBehaviour
    {
        [HideInInspector]
        public GlobalConfig globalConfig;
        [HideInInspector]
        public UIDocument document;

        public const float soundsCooldownTime = 0.06f;

        float lastSoundTime = 0;

        void TryPlaySound(AudioSource sound)
        {
            if (Time.unscaledTime < lastSoundTime + soundsCooldownTime) return;

            sound.Play();

            lastSoundTime = Time.unscaledTime;
        }

        public void InitializeAudio()
        {
            ResourcesManager.UISounds sounds = ResourcesManager.Instance.uiSounds;

            VisualElement root = document.rootVisualElement;

            root.RegisterCallback<ClickEvent>(evt => {
                if (evt.target is Button)
                {
                    sounds.click.Play();
                }
            });
            root.RegisterCallback<ChangeEvent<float>>(evt => {
                if (evt.target is Slider)
                {
                    TryPlaySound(sounds.slide);
                }
            });
            root.RegisterCallback<ChangeEvent<int>>(evt => {
                if (evt.target is SliderInt)
                {
                    TryPlaySound(sounds.slide);
                }
            });
        }

        bool _visible;
        public virtual bool Visible 
        {
            get => _visible;
            set 
            {
                _visible = value;

                if (Visible)
                    document.rootVisualElement.style.display = DisplayStyle.Flex;
                else
                    document.rootVisualElement.style.display = DisplayStyle.None;
            }
        }

        protected virtual void Awake()
        {
            document = GetComponent<UIDocument>();

            globalConfig = ResourcesManager.Instance.globalConfig;

            InitializeAudio();
        }
    }
}

public class EscapeMenu : UIMenuParent
{
    public static EscapeMenu Instance;

    public bool EscapeKeybind = true;

    public static bool gamePaused;

    public string[] languageKeys;

    public SettingsMenu settingsMenu;

    VisualElement buttons;
    VisualElement background;

    public Menu[] menus;

    public enum Menus
    {
        None,
        Buttons,
        Settings
    }

    public object activeMenuInitiator;

    [HideInInspector]
    public Menus lastActiveMenu = Menus.None;
    [HideInInspector]
    public Menus ActiveMenu = Menus.None;

    public delegate void MenuDelegate(Menus menu, object initiator);

    public event MenuDelegate MenuCloseEvent;

    public void SetActiveMenu(Menus menuEnum, object initiator = null)
    {
        MenuCloseEvent?.Invoke(ActiveMenu, activeMenuInitiator);

        foreach (Menu menu in menus)
        {
            menu.Visible = false;
        }
        Menu activeMenu = menuEnum switch 
        {
            Menus.Settings => settingsMenu,
            _ => null
        };

        buttons.visible = menuEnum == Menus.Buttons;

        Visible = menuEnum != Menus.None;

        if (activeMenu != null)
        {
            activeMenu.Visible = true;
        }

        activeMenuInitiator = initiator;
        lastActiveMenu = ActiveMenu;
        ActiveMenu = menuEnum;
    }

    public static void ConnectLocalization(TextElement label, string key) 
    {
        LocalizedString localizationString = new LocalizedString("UI", key);
        LocalizedStrings.ConnectLocalization(localizationString, (value) => label.text = value);
    }

    public static void ConnectLocalizations(List<(object Element, string id)> localizations)
    {
        foreach (var item in localizations)
        {
            if (item.Element is TextElement)
            {
                EscapeMenu.ConnectLocalization(item.Element as TextElement, item.id);
            }
        }
    }

    public class Menu
    {
        public EscapeMenu escapeMenu;

        public VisualElement root;

        public VisualElement[] frames;

        public void ShowFrame(int frame)
        {
            for (int i = 0; i < frames.Length; i++)
                frames[i].style.display = i == frame ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public bool Visible
        {
            get => root.visible;
            set => root.visible = value;
        }

        public Menu(EscapeMenu escapeMenu, VisualElement root, bool initialVisible)
        {
            this.escapeMenu = escapeMenu;
            this.root = root;

            root.visible = initialVisible;
        }
    }

    public class SettingsMenu : Menu
    {
        DropdownField graphicsLevel;
        DropdownField language;
        DropdownField screenMode;
        DropdownField resolution;

        bool controlsWaitingKey = false;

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

        void InitializeControls(GlobalConfig globalConfig)
        {
            VisualElement controls = frames[1];

            foreach (var field in typeof(GlobalConfig.Controls).GetFields()) 
            {
                string name = field.Name;
                KeyCode key = (KeyCode)field.GetValue(globalConfig.playerSettings.controls);
                VisualElement buttonFrame = controls.Q($"{name}Button");

                if (buttonFrame == null) continue;
            
                Button keyButton = buttonFrame.Q("KeyButton") as Button;
            
                keyButton.text = key.ToString();
                keyButton.RegisterCallback<ClickEvent>(evt => {
                    if (controlsWaitingKey) return;
                    controlsWaitingKey = true;

			        escapeMenu.StartCoroutine(WaitForKeyPress(key => {
                        field.SetValue(globalConfig.playerSettings.controls, key);
                        keyButton.text = key.ToString();
                        controlsWaitingKey = false;
                    }));
                });

                EscapeMenu.ConnectLocalization(buttonFrame.Q("KeyName") as TextElement, $"{name}_controls");
            }
        }

        public SettingsMenu(EscapeMenu escapeMenu, VisualElement root, bool initialVisible = false) : base(escapeMenu, root, initialVisible)
        {
            GlobalConfig globalConfig = ResourcesManager.Instance.globalConfig;

            frames = new VisualElement[] 
            { 
                root.Q("SettingsView"), 
                root.Q("ControlsView"), 
                root.Q("CameraView")
            };

            root.Q("VideoButton").RegisterCallback<ClickEvent>(evt => ShowFrame(0));
            root.Q("ControlsButton").RegisterCallback<ClickEvent>(evt => ShowFrame(1));
            root.Q("CameraButton").RegisterCallback<ClickEvent>(evt => ShowFrame(2));

            InitializeControls(globalConfig);

            root.Q("ApplyButton").RegisterCallback<ClickEvent>(evt => escapeMenu.SetActiveMenu(escapeMenu.lastActiveMenu));

            graphicsLevel = root.Q("GraphicsLevelDropdown") as DropdownField;

            graphicsLevel.choices.Clear();
            graphicsLevel.choices = new List<string>(QualitySettings.names);

            graphicsLevel.RegisterValueChangedCallback(evt => {
                globalConfig.playerSettings.quality = graphicsLevel.index;
            });

            language = root.Q("LanguageDropdown") as DropdownField;

            language.RegisterValueChangedCallback(evt => {
                string key = escapeMenu.languageKeys[language.index];
                globalConfig.playerSettings.language = key;
            });

            screenMode = root.Q("ScreenDropdown") as DropdownField;

            screenMode.RegisterValueChangedCallback(evt => {
                FullScreenMode mode = screenMode.value switch {
                    "Fullscreen" => FullScreenMode.FullScreenWindow,
                    "Windowed" => FullScreenMode.Windowed,
                    _ => FullScreenMode.ExclusiveFullScreen
                };

                globalConfig.playerSettings.screenMode = mode;
            });

            resolution = root.Q("ResolutionDropdown") as DropdownField;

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

            Toggle cameraShakeToggle = root.Q("CameraShakeToggle") as Toggle;
            Toggle mouseInverseToggle = root.Q("MouseInverseToggle") as Toggle;
            Slider mouseSensitivitySlider = root.Q("MouseSensitivitySlider") as Slider;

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

            EscapeMenu.ConnectLocalizations(new List<(object Element, string id)> {
                (root.Q("ApplyButton") , "apply"),
                (new DropDownText(graphicsLevel), "graphics"),
                (new DropDownText(language), "language"),
                (new DropDownText(screenMode), "fullscreen"),
                (new DropDownText(resolution), "resolution"),
                (root.Q("ControlsButton"), "controls_button"),
                (root.Q("CameraButton"), "camera_settings_button"),
                (root.Q("VideoButton"), "video_settings_button"),
                (new ToggleText(cameraShakeToggle), "camera_shake"),
                (new ToggleText(mouseInverseToggle), "mouse_inverse"),
                (new SliderText(mouseSensitivitySlider), "mouse_sensitivity")
            });
        }
    }

    void InitializeDocument() 
    {
        background = document.rootVisualElement.Q("Background");
        buttons = background.Q("Buttons");

        settingsMenu = new SettingsMenu(this, background.Q("SettingsFrame"));

        buttons.Q("Resume").RegisterCallback<ClickEvent>(evt => {
            Visible = false;
            Pause(false);
        });

        buttons.Q("Settings").RegisterCallback<ClickEvent>(evt => SetActiveMenu(Menus.Settings));
  
        EscapeMenu.ConnectLocalizations(new List<(object Element, string id)> {
            (buttons.Q("Resume"), "resume"),
            (buttons.Q("Settings"), "settings"),
        });

        menus = new Menu[]
        {
            settingsMenu
        };
    }

    float lastTimeScale;

    public void Pause(bool paused) 
    {
        if (!gamePaused && paused)
        {
            lastTimeScale = Time.timeScale;
        }
        else if (gamePaused == paused)
        {
            return;
        }

        Time.timeScale = paused ? 0 : lastTimeScale;

        gamePaused = paused;
    }

    protected override void Awake()
    {
        base.Awake();

        EscapeMenu.Instance = this;

        InitializeDocument();

        Visible = false;
        gamePaused = false;
    }

    void Update()
    {
        if (EscapeKeybind && Input.GetKeyDown(KeyCode.Escape)) 
        {
            if (Visible)
            {
                SetActiveMenu(Menus.None);
            }
            else
            {
                SetActiveMenu(Menus.Buttons);
            }
            Pause(!gamePaused);
        }
    }
}
