using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using System;
using UILabelElements;
using StringsLocalization;
using UnityExtens;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class CharacterEditor : UIMenuParent
{
    public static CharacterEditor Instance;

    public List<string> clothEquipment;
    public List<string> underwearEquipment;

    public Character.CharacterSerialized defaultCharacter;

    public VisualTreeAsset slidersListTemplate;

    public LocalizedStrings localizedStrings = new();

    public enum FieldGroup
    {
        Body,
        Head,
        Eyes,
        Hair,
        BodyColors,
        Makeup,
        Tats,
        Personality,
        Hands
    };

    [System.Flags]
    public enum FieldType
    {
        Slider = 1,
        ColorRGB = 2,
        Int = 4,
        Bool = 8,
        Hair_i = 16,
        Pupil_i = 32,
        Texture = 64,
        Makeup_i = 128,
        Nails_i = 256,
        Tats_i = 512,
        Personality_i = 1024,
        ColorRGBA = Slider | ColorRGB,
        Hair = Hair_i | Int,
        Pupil = Pupil_i | Int | Texture,
        Makeup = Makeup_i | Int | Texture | ColorRGBA,
        Nails = Nails_i | Int | Texture | ColorRGB,
        Tats = Tats_i | Int | Texture | ColorRGBA,
        Personality = Personality_i | Bool
    };

    [System.Serializable]
    public class FieldsSerialized
    {
        public FieldType type;
        public string localizationId;
        [Header("Slider")]
        public Character.CharacterComponents.SliderType sliderType;
        public string shapeKey;
        [Header("Color")]
        public int colorSlot;
        [Header("Texture")]
        public int textureSlot;
        [Header("Personality")]
        public string personalityField;
    }
    [System.Serializable]
    public class FieldsGroupSerialized
    {
        public List<FieldsSerialized> list;
    }

    public class VisualField
    {
        public VisualElement element;

        public DisplayStyle display
        {
            set => element.style.display = value;
        }

        public VisualField(VisualElement element)
        {
            this.element = element;
        }
    }

    public class ColorField : VisualField
    {
        public TextElement label => element.Q("slot") as TextElement;
        public VisualElement button => element.Q("preview");

        EventCallback<PointerDownEvent> onPointerDown = null;

        Color _color;

        public Color color 
        {
            get => _color;
            set => OnColorChanged.Invoke(value);
        }

        public event ColorMenu.ColorChanged OnColorChanged;

        public void RegisterEvents()
        {
            if (onPointerDown != null) return;

            onPointerDown = evt => {
                if (evt.button == 0) 
                {          
                    ColorMenu.Instance.SelectColor(newColor => OnColorChanged?.Invoke(newColor), color);
                }
            };

            button.RegisterCallback(onPointerDown);
        }

        public void UnregisterEvents()
        {
            if (onPointerDown != null)
            {
                button.UnregisterCallback(onPointerDown);
            }
        }

        public ColorField(VisualElement element) : base(element)
        {
            RegisterEvents();

            OnColorChanged += nc => {
                _color = nc;
                button.style.backgroundColor = color.RGB();
            };

            OnColorChanged?.Invoke(Color.white);
        }
    }

    public class SliderIntField : VisualField
    {
        public SliderInt sliderint;

        public SliderIntText text;
        public TextElement count => element.Q("count") as TextElement;

        public int lowValue 
        {
            get => sliderint.lowValue;
            set => sliderint.lowValue = value;
        }
        public int highValue 
        {
            get => sliderint.highValue;
            set => sliderint.highValue = value;
        }

        public int value
        {
            get => sliderint.value;
            set => sliderint.value = value;
        }

        public void UpdateCount() => count.text = value.ToString();

        public SliderIntField(VisualElement element) : base(element)
        {
            this.sliderint = element as SliderInt;

            this.text = new SliderIntText(sliderint);
        }
    }

    public ResourcesManager.SyncDictionary<FieldGroup, FieldsGroupSerialized> fields;

    Dictionary<FieldGroup, Button> groupButtons;

    ListView slidersList;

    FieldGroup currentGroup = FieldGroup.Body;

    public void ReloadGroupList()
    {
        if (fields.TryGetValue(currentGroup, out FieldsGroupSerialized fieldsGroup))
        {
            slidersList.itemsSource = fieldsGroup.list;
            slidersList.RefreshItems();
        }
    }

    Action<Character> currentListener;

    Toggle clothesToggle, underwearToggle, lightToggle;

    public void CompleteSession()
    {
        currentListener?.Invoke(currentCharacter);

        UnloadAssets();

        if (currentScene != null)
        {
            Destroy(currentScene.gameObject);
            currentScene = null;
        }

        Visible = false;
    }

    public void InitializeDocument()
    {
        VisualElement root = document.rootVisualElement;
        VisualElement slidersFrame = root.Q("sliders");

        slidersList = slidersFrame.Q("slidersList") as ListView;

        slidersList.makeItem = () => {
            VisualElement template = slidersListTemplate.Instantiate();
            return template.Q("root");
        };

        slidersList.bindItem = (element, index) => {
            List<FieldsSerialized> itemsSource = slidersList.itemsSource as List<FieldsSerialized>;
            FieldsSerialized field = itemsSource[index];

            TextElement localizationElement = null;
            
            Action unbindAction = null;
            Action sideLocalisationAction = null;

            Dictionary<FieldType, VisualElement> elements = new Dictionary<FieldType, VisualElement>
            {
                {FieldType.Slider, element.Q("slider")},
                {FieldType.Int, element.Q("int")},
                {FieldType.ColorRGB, element.Q("color")},
                {FieldType.Bool, element.Q("toggle")},
            };

            Slider slider = null;
            SliderIntField intslider = null;
            ColorField color = null;
            Toggle toggle = null;

            foreach (var (type, el) in elements)
            {
                el.style.display = field.type.HasFlag(type) ? DisplayStyle.Flex : DisplayStyle.None;
            }
        
            if (field.type.HasFlag(FieldType.Bool))
            {
                toggle = elements[FieldType.Bool] as Toggle;

                localizationElement = new ToggleText(toggle);
            }
            else if (field.type.HasFlag(FieldType.Int))
            {
                intslider = new SliderIntField(elements[FieldType.Int]);

                localizationElement = intslider.text;

                if (field.type.HasFlag(FieldType.Texture))
                {
                    EventCallback<ChangeEvent<int>> intChangeEvt = evt => {
                        if (currentCharacter != null)
                        {
                            currentCharacter.description.textureSlots[field.textureSlot] = intslider.value;
                            currentCharacter.UpdateTextureSlots(field.textureSlot);
                        }
                        intslider.UpdateCount();
                    };

                    intslider.sliderint.RegisterValueChangedCallback(intChangeEvt);
                    unbindAction = () => intslider.sliderint.UnregisterValueChangedCallback(intChangeEvt);

                    intslider.value = currentCharacter.description.textureSlots[field.textureSlot];

                    if (field.type.HasFlag(FieldType.ColorRGBA))
                    {
                        color = new ColorField(elements[FieldType.ColorRGB]);
                        slider = elements[FieldType.Slider] as Slider;

                        color.color = currentCharacter.description.colorSlots[field.colorSlot];

                        ColorMenu.ColorChanged colorChanged3 = newColor => {
                            newColor = newColor.RGB(slider.value);

                            currentCharacter.description.colorSlots[field.colorSlot] = newColor;
                            currentCharacter.UpdateColorSlots(field.colorSlot);
                        };

                        EventCallback<ChangeEvent<float>> floatChangeEvt3 = evt => {
                            Color newColor = color.color.RGB(slider.value);

                            currentCharacter.description.colorSlots[field.colorSlot] = newColor;
                            currentCharacter.UpdateColorSlots(field.colorSlot);
                        };

                        slider.RegisterValueChangedCallback(floatChangeEvt3);

                        color.OnColorChanged += colorChanged3;

                        Action lastUnbindAction = unbindAction;

                        unbindAction = () => {
                            color.OnColorChanged -= colorChanged3;
                            color.UnregisterEvents();

                            slider.UnregisterValueChangedCallback(floatChangeEvt3);

                            lastUnbindAction?.Invoke();
                        };

                        sideLocalisationAction = () => {
                            color.label.text = localizedStrings.GetCharacterLocalisation($"{field.localizationId}_color").GetLocalizedString();
                            slider.label = localizedStrings.GetCharacterLocalisation($"{field.localizationId}_alpha").GetLocalizedString();
                        };

                        slider.value = currentCharacter.description.colorSlots[field.colorSlot].a;

                    }
                }
            }
            else if (field.type.HasFlag(FieldType.ColorRGB))
            {
                color = new ColorField(elements[FieldType.ColorRGB]);

                color.color = currentCharacter.description.colorSlots[field.colorSlot];

                localizationElement = color.label;
            }
            else if (field.type.HasFlag(FieldType.Slider))
            {
                slider = elements[FieldType.Slider] as Slider;

                localizationElement = new SliderText(slider);
            }

            switch (field.type)
            {
                case FieldType.Personality:

                    EventCallback<ChangeEvent<bool>> boolChangeEvt = evt => {
                        if (currentCharacter != null)
                        {
                            currentCharacter.description.personality[field.personalityField] = toggle.value;
                        }
                    };

                    toggle.RegisterValueChangedCallback(boolChangeEvt);

                    unbindAction = () => toggle.UnregisterValueChangedCallback(boolChangeEvt);

                    toggle.value = currentCharacter.description.personality[field.personalityField];

                    break;
                case FieldType.Nails:
                    intslider.lowValue = 0;
                    intslider.highValue = ResourcesManager.Instance.nailsTextures.Count-1;

                    color = new ColorField(elements[FieldType.ColorRGB]);

                    ColorMenu.ColorChanged colorChanged3 = newColor => {
                        newColor = newColor.RGB();

                        currentCharacter.description.colorSlots[field.colorSlot] = newColor;
                        currentCharacter.UpdateColorSlots(field.colorSlot);
                    };

                    Action lastUnbindAction = unbindAction;

                    color.OnColorChanged += colorChanged3;

                    unbindAction = () => {
                        color.OnColorChanged -= colorChanged3;
                        color.UnregisterEvents();

                        lastUnbindAction?.Invoke();
                    };

                    sideLocalisationAction = () => {
                        color.label.text = localizedStrings.GetCharacterLocalisation($"{field.localizationId}_color").GetLocalizedString();
                    };

                    break;
                case FieldType.Tats:
                    intslider.lowValue = 0;
                    intslider.highValue = ResourcesManager.Instance.bodyTatsTextures.Count;

                    break;
                case FieldType.Makeup:
                    intslider.lowValue = 0;
                    intslider.highValue = ResourcesManager.Instance.faceMakeupTextures.Count;

                    break;
                case FieldType.Pupil:

                    intslider.lowValue = 0;
                    intslider.highValue = ResourcesManager.Instance.pupilsTextures.Count-1;

                    break;
                case FieldType.Hair:

                    if (ResourcesManager.Instance.Hairs.TryGetValue(currentCharacter.description.gender, out List<HairObject> hairs))
                    {
                        intslider.lowValue = 0;
                        intslider.highValue = hairs.Count;
                    }

                    EventCallback<ChangeEvent<int>> intChangeEvt = evt => {
                        if (currentCharacter != null)
                        {
                            currentCharacter.description.hairId = intslider.value;
                            currentCharacter.UpdateHairStyle();
                        }
                        intslider.UpdateCount();
                    };

                    intslider.sliderint.RegisterValueChangedCallback(intChangeEvt);
                    unbindAction = () => intslider.sliderint.UnregisterValueChangedCallback(intChangeEvt);

                    intslider.value = currentCharacter.description.hairId;

                    break;
                case FieldType.ColorRGBA:
                    slider = elements[FieldType.Slider] as Slider;

                    ColorMenu.ColorChanged colorChanged = newColor => {
                        newColor = newColor.RGB(slider.value);

                        currentCharacter.description.colorSlots[field.colorSlot] = newColor;
                        currentCharacter.UpdateColorSlots(field.colorSlot);
                    };

                    EventCallback<ChangeEvent<float>> floatChangeEvt = evt => {
                        Color newColor = color.color.RGB(slider.value);

                        currentCharacter.description.colorSlots[field.colorSlot] = newColor;
                        currentCharacter.UpdateColorSlots(field.colorSlot);
                    };

                    slider.RegisterValueChangedCallback(floatChangeEvt);

                    color.OnColorChanged += colorChanged;

                    unbindAction = () => {
                        color.OnColorChanged -= colorChanged;
                        color.UnregisterEvents();

                        slider.UnregisterValueChangedCallback(floatChangeEvt);
                    };

                    sideLocalisationAction = () => {
                        slider.label = localizedStrings.GetCharacterLocalisation($"{field.localizationId}_alpha").GetLocalizedString();
                    };

                    slider.value = currentCharacter.description.colorSlots[field.colorSlot].a;

                    break;
                case FieldType.ColorRGB:
                    ColorMenu.ColorChanged colorChanged2 = newColor => {
                        currentCharacter.description.colorSlots[field.colorSlot] = newColor;
                        currentCharacter.UpdateColorSlots(field.colorSlot);
                    };

                    color.OnColorChanged += colorChanged2;

                    unbindAction = () => {
                        color.OnColorChanged -= colorChanged2;
                        color.UnregisterEvents();
                    };

                    break;
                case FieldType.Slider:                        
                    EventCallback<ChangeEvent<float>> floatChangeEvt2 = evt => {
                        if (currentCharacter != null)
                        {
                            Character.BodySliders sliders = field.sliderType switch
                            {
                                Character.CharacterComponents.SliderType.Body => currentCharacter.description.bodySliders,
                                Character.CharacterComponents.SliderType.Head => currentCharacter.description.headSliders,
                                _ => null
                            };
                            sliders?.SetSlider(field.shapeKey, slider.value);
                        }
                    };

                    slider.RegisterValueChangedCallback(floatChangeEvt2);
                    unbindAction = () => slider.UnregisterValueChangedCallback(floatChangeEvt2);

                    break;
            }

            LocalizedString _localized = localizedStrings.GetCharacterLocalisation(field.localizationId);
            LocalizedString.ChangeHandler _stringChanged = LocalizedStrings.ConnectLocalization(_localized, (value) => {
                if (localizationElement != null)
                {
                    localizationElement.text = value;
                    sideLocalisationAction?.Invoke();
                }
            });

            element.userData = new GameInterface.listElementUserDataUnbind {
                localized = _localized,
                handler = _stringChanged,
                unbindAction = unbindAction
            };
        };
        slidersList.unbindItem = (element, index) => {
            var userData = element.userData as GameInterface.listElementUserDataUnbind;

            userData.localized.StringChanged -= userData.handler;

            userData.unbindAction?.Invoke();

            element.userData = null;
        };

        groupButtons = new Dictionary<FieldGroup, Button> {
            {FieldGroup.Body, root.Q("bodyButton") as Button},
            {FieldGroup.Head, root.Q("headButton") as Button},
            {FieldGroup.Hair, root.Q("hairButton") as Button},
            {FieldGroup.Eyes, root.Q("eyesButton") as Button},
            {FieldGroup.Hands, root.Q("handsButton") as Button},
            {FieldGroup.BodyColors, root.Q("bodyCButton") as Button},
            {FieldGroup.Makeup, root.Q("makeupButton") as Button},
            {FieldGroup.Tats, root.Q("tatsButton") as Button},
            {FieldGroup.Personality, root.Q("personalityButton") as Button},
        };

        foreach (var kvp in groupButtons)
        {
            Button button = kvp.Value;

            button.RegisterCallback<ClickEvent>(evt => {
                currentGroup = kvp.Key;
                ReloadGroupList();

                button.AddToClassList("buttonselected");

                foreach (var kvp1 in groupButtons)
                {
                    if (kvp1.Value != button)
                        kvp1.Value.RemoveFromClassList("buttonselected");
                }
            });

            EscapeMenu.ConnectLocalization(button, $"{button.name}_ce");
        }

        groupButtons[FieldGroup.Body].AddToClassList("buttonselected");
        ReloadGroupList();

        VisualElement settings = root.Q("settings");

        clothesToggle = settings.Q("clothesToggle") as Toggle;
        underwearToggle = settings.Q("underwearToggle") as Toggle;
        lightToggle = settings.Q("lightToggle") as Toggle;

        clothesToggle.RegisterValueChangedCallback(evt => {
            Clothes = clothesToggle.value;
            if (!Underwear && Clothes)
                underwearToggle.value = true;
        });
        underwearToggle.RegisterValueChangedCallback(evt => {
            Underwear = underwearToggle.value;
            if (!Underwear && Clothes)
                clothesToggle.value = false;
        });
        lightToggle.RegisterValueChangedCallback(evt => {
            currentScene.SceneLight = lightToggle.value;
        });

        Button donebutton = root.Q("doneButton") as Button;

        donebutton.RegisterCallback<ClickEvent>(evt => {
            SelectMenu.Instance.StartSession<string>("selectname", name => {
                print(name);
                CompleteSession();
            }, 2);
        });

        EscapeMenu.ConnectLocalizations(new List<(object Element, string id)> {
            (settings.Q("title") as TextElement, "scenesettings"),
            (donebutton , "done"),
            (root.Q("topbar").Q("mark0").Q("text") as TextElement , "mark0ce"),
            (new ToggleText(clothesToggle) , "clothestogglece"),
            (new ToggleText(underwearToggle) , "underweartogglece"),
            (new ToggleText(lightToggle) , "lighttogglece")
        });
    }

    [HideInInspector]
    public Character currentCharacter;

    AsyncOperationHandle<IList<GameObject>> objectsPreloadHandle;
    AsyncOperationHandle<IList<Texture2D>> texturesPreloadHandle;
    AsyncOperationHandle<IList<CroppedTexture>> croppedTexturesPreloadHandle;

    [HideInInspector] 
    public CharacterEditorScene currentScene;

    bool underwear;
    public bool Underwear
    {
        get => underwear;
        set
        {
            if (underwear != value && currentCharacter != null)
            {
                currentCharacter.inventory.AddListToList(currentCharacter.inventory.equipment, underwearEquipment, value);
            }
            underwear = value;
        }
    }

    bool clothes;
    public bool Clothes
    {
        get => clothes;
        set
        {
            if (clothes != value && currentCharacter != null)
            {
                currentCharacter.inventory.AddListToList(currentCharacter.inventory.equipment, clothEquipment, value);
            }
            clothes = value;
        }
    }

    void PreloadAssets()
    {
        objectsPreloadHandle = Addressables.LoadAssetsAsync<GameObject>("meshes", null);
        texturesPreloadHandle = Addressables.LoadAssetsAsync<Texture2D>("textures", null);
        croppedTexturesPreloadHandle = Addressables.LoadAssetsAsync<CroppedTexture>("croppedtextures", null);
        
        objectsPreloadHandle.Completed += (handle) =>
        {
            if (handle.Status == AsyncOperationStatus.Succeeded)
                Debug.Log($"[Editor] Все прически ({handle.Result.Count} шт.) успешно загружены в память.");
        };
        texturesPreloadHandle.Completed += (handle) =>
        {
            if (handle.Status == AsyncOperationStatus.Succeeded)
                Debug.Log($"[Editor] Все текстуры ({handle.Result.Count} шт.) успешно загружены в память.");
        };
        croppedTexturesPreloadHandle.Completed += (handle) =>
        {
            if (handle.Status == AsyncOperationStatus.Succeeded)
                Debug.Log($"[Editor] Все сжатые текстуры ({handle.Result.Count} шт.) успешно загружены в память.");
        };
    }
    void UnloadAssets()
    {
        if (objectsPreloadHandle.IsValid())
            Addressables.Release(objectsPreloadHandle);

        if (texturesPreloadHandle.IsValid())
            Addressables.Release(texturesPreloadHandle);

        if (croppedTexturesPreloadHandle.IsValid())
            Addressables.Release(croppedTexturesPreloadHandle);
    }

    public void StartSession(Action<Character> evt, Character character)
    {
        if (Visible) return;

        currentListener = evt;
        currentCharacter = character;

        character.characterComponents.SetRigidbodyEnabled(false);

        character.isPlayer = true;

        PlayerCamera.cameraMode = false;

        GameObject editorObject = Instantiate(ResourcesManager.Instance.characterEditorScene);

        currentScene = editorObject.GetComponent<CharacterEditorScene>();
        currentScene.AttachTo(character);

        currentScene.OnSceneLoad += () => lightToggle.value = true;

        PreloadAssets();

        clothesToggle.value = true;
        underwearToggle.value = true;

        Visible = true;
    }

    public void CreateEditSession(Action<Character.CharacterSerialized> serializedEvt, Character.CharacterSerialized serialized = null)
    {
        Character character = Character.CreateCharacter(serialized ?? defaultCharacter);

        Action<Character> evt = character => {
            serializedEvt?.Invoke(character.Serialized);

            Destroy(character.gameObject);
        };

        StartSession(evt, character);
    }

    protected override void Awake()
    {
        base.Awake();

        CharacterEditor.Instance = this;

        InitializeDocument();

        Visible = false;
    }
}
